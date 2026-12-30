import axios, { type InternalAxiosRequestConfig } from 'axios'
import { client } from './generated/client.gen'
import { createClient } from './generated/client'

export const csrfHeaders = { 'X-MoneyTrack-CSRF': '1' }
export const authClient = createClient({ baseURL: '', withCredentials: true, timeout: 15000 })
client.setConfig({ baseURL: '', withCredentials: true, timeout: 15000 })

type RetryConfig = InternalAxiosRequestConfig & { moneytrackRetried?: boolean; moneytrackSession?: number }

export function installAuthInterceptor(
  getToken: () => string | null,
  getSession: () => number,
  refresh: () => Promise<string | null>,
  onUnauthorized: () => void,
) {
  client.instance.interceptors.request.use((config: RetryConfig) => {
    config.moneytrackSession ??= getSession()
    const token = getToken()
    if (token) config.headers.set('Authorization', `Bearer ${token}`)
    return config
  })
  client.instance.interceptors.response.use(undefined, async (error) => {
    if (!axios.isAxiosError(error) || error.response?.status !== 401 || !error.config) throw error
    const config = error.config as RetryConfig
    if (config.moneytrackSession !== getSession()) throw error
    if (config.moneytrackRetried) {
      onUnauthorized()
      throw error
    }
    config.moneytrackRetried = true
    const previous = config.headers.get('Authorization')
    const latest = getToken()
    const token = latest && previous !== `Bearer ${latest}` ? latest : await refresh()
    if (!token || config.moneytrackSession !== getSession()) throw error
    config.headers.set('Authorization', `Bearer ${token}`)
    return client.instance.request(config)
  })
}
