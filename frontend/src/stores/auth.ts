import { defineStore } from 'pinia'
import { computed, ref } from 'vue'
import { authGuest, authLogin, authLogout, authRefresh, authRegister, authSession, transactionsDashboard } from '../api/generated/sdk.gen'
import type { UserResponse, LedgerDashboard, TokenResponse } from '../api/generated/types.gen'
import { authClient, csrfHeaders, installAuthInterceptor } from '../api/http'
import { useLocaleStore } from './locale'
import axios from 'axios'

export const useAuthStore = defineStore('auth', () => {
  const accessToken = ref<string | null>(null)
  const user = ref<UserResponse | null>(null)
  const initialized = ref(false)
  const authenticated = computed(() => !!accessToken.value && !!user.value)
  const isGuest = computed(() => !!user.value?.isGuest)
  const locale = useLocaleStore()
  let initialLedger: LedgerDashboard | null = null
  let session = 0
  let refreshPromise: Promise<string | null> | null = null
  let guestPromise: Promise<void> | null = null
  let initializePromise: Promise<void> | null = null
  let signingOut = false

  function clear() {
    session++
    initialLedger = null
    accessToken.value = null
    user.value = null
  }

  function refresh(): Promise<string | null> {
    if (signingOut) return Promise.resolve(null)
    if (refreshPromise) return refreshPromise
    const currentSession = session
    refreshPromise = (async () => {
      try {
        const result = await authRefresh({ client: authClient, headers: csrfHeaders, throwOnError: true })
        if (currentSession !== session || signingOut) return null
        accessToken.value = result.data.accessToken
        user.value = result.data.user
        return accessToken.value
      } catch (error) {
        if (!axios.isAxiosError(error) || error.response?.status !== 401) throw error
        if (currentSession === session) clear()
        return null
      } finally {
        refreshPromise = null
      }
    })()
    return refreshPromise
  }

  installAuthInterceptor(() => accessToken.value, () => session, refresh, clear)

  async function acceptSession(data: TokenResponse, preloadLedger = false) {
    accessToken.value = data.accessToken
    user.value = data.user
    const currentSession = session
    const [dashboard] = await Promise.all([
      preloadLedger ? data.initialLedger ?? transactionsDashboard({ query: { size: 20 }, throwOnError: true }).then(result => result.data) : null,
      locale.load(data.user.locale)
    ])
    if (currentSession === session && dashboard) initialLedger = dashboard
  }

  function takeInitialLedger() {
    const value = initialLedger
    initialLedger = null
    return value
  }

  function ensureGuest(): Promise<void> {
    if (authenticated.value) return Promise.resolve()
    if (guestPromise) return guestPromise
    guestPromise = (async () => {
      await refreshPromise
      const result = await authGuest({ client: authClient, headers: csrfHeaders, throwOnError: true })
      clear()
      await acceptSession(result.data)
    })().finally(() => { guestPromise = null })
    return guestPromise
  }

  function initialize(preloadLedger = false) {
    if (initialized.value) return Promise.resolve()
    if (initializePromise) return initializePromise
    initializePromise = (async () => {
      try {
        const result = await authSession({ client: authClient, headers: csrfHeaders, throwOnError: true })
        await acceptSession(result.data, preloadLedger)
        initialized.value = true
      } finally {
        initializePromise = null
      }
    })()
    return initializePromise
  }

  async function register(email: string, password: string) {
    await authRegister({ client: authClient, headers: csrfHeaders, body: { email, password }, throwOnError: true })
  }

  async function login(email: string, password: string) {
    await refreshPromise
    await guestPromise
    const result = await authLogin({ client: authClient, headers: csrfHeaders, body: { email, password }, throwOnError: true })
    clear()
    try {
      await acceptSession(result.data)
    } catch (e) {
      try { await authLogout({ client: authClient, headers: csrfHeaders, throwOnError: true }) } catch { /* preserve the login error */ }
      clear()
      throw e
    }
    initialized.value = true
  }

  async function logout() {
    signingOut = true
    try {
      await refreshPromise
      await authLogout({ client: authClient, headers: csrfHeaders, throwOnError: true })
      clear()
    } finally {
      signingOut = false
    }
  }

  return { accessToken, user, authenticated, isGuest, initialized, initialize, takeInitialLedger, ensureGuest, register, login, logout }
})
