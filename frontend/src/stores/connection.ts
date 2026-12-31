import axios from 'axios'
import { defineStore } from 'pinia'
import { ref } from 'vue'

export const isConnectionError = (error: unknown) => axios.isAxiosError(error)
  && !axios.isCancel(error) && (!error.response || error.response.status >= 500)

export const useConnectionStore = defineStore('connection', () => {
  const state = ref<'starting' | 'ready' | 'error'>('starting')
  const backendVersion = ref<string | null>(null)
  let pending: Promise<boolean> | undefined

  function fail() {
    if (state.value === 'ready') state.value = 'error'
  }

  async function waitForServer() {
    for (let attempt = 0; attempt < 3; attempt++) {
      try {
        const response = await axios.get('/api/status', { timeout: 12000 })
        if (response.data?.service === 'MoneyTrack' && response.data?.status === 'ready') {
          backendVersion.value = typeof response.data.version === 'string' ? response.data.version : null
          return
        }
      } catch (error) {
        if (!isConnectionError(error)) throw error
      }
      if (attempt < 2) await new Promise(resolve => setTimeout(resolve, 1000))
    }
    throw new Error('MoneyTrack service is unavailable')
  }

  function initialize(session: () => Promise<void>): Promise<boolean> {
    if (state.value === 'ready') return Promise.resolve(true)
    if (state.value === 'error') return Promise.resolve(false)
    if (pending) return pending
    pending = (async () => {
      try {
        await waitForServer()
        await session()
        state.value = 'ready'
        return true
      } catch {
        state.value = 'error'
        return false
      } finally {
        pending = undefined
      }
    })()
    return pending
  }

  return { state, backendVersion, initialize, fail }
})
