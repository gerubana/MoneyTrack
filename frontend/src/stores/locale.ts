import { defineStore } from 'pinia'
import { ref } from 'vue'
import { localizationGet, localizationPreference } from '../api/generated/sdk.gen'
import type { LanguageOption } from '../api/generated/types.gen'
import { authClient } from '../api/http'

const connectionMessages: Record<string, [string, string]> = {
  'connection.starting': ['正在連線至 MoneyTrack', 'Connecting to MoneyTrack'],
  'connection.wait': ['正在等待伺服器回應，服務可能正在啟動。', 'Waiting for the server. The service may be starting.'],
  'connection.failed': ['無法連線至伺服器', 'Unable to connect to the server'],
  'connection.retryHint': ['請確認網路連線，稍後重新連線。', 'Check your internet connection and try again.'],
  'connection.retry': ['重新連線', 'Reconnect'],
}

function initialLocale() {
  try {
    const previous = sessionStorage.getItem('moneytrack.locale')
    if (previous === 'zh-TW' || previous === 'en-US') return previous
  } catch { /* Use the browser language if storage is unavailable. */ }
  return navigator.language.toLowerCase().startsWith('en') ? 'en-US' : 'zh-TW'
}

export const useLocaleStore = defineStore('locale', () => {
  const locale = ref(initialLocale())
  const languages = ref<LanguageOption[]>([])
  const messages = ref<Record<string, string>>({})
  let requestId = 0

  function t(key: string) {
    return messages.value[key] ?? connectionMessages[key]?.[locale.value === 'en-US' ? 1 : 0] ?? key
  }

  async function load(preferred?: string | null) {
    const id = ++requestId
    const { data } = await localizationGet({
      client: authClient,
      query: { locale: preferred || navigator.language },
      throwOnError: true,
    })
    if (id !== requestId) return
    locale.value = data.locale
    languages.value = data.languages
    messages.value = data.messages
    document.documentElement.lang = data.locale
    try { sessionStorage.setItem('moneytrack.locale', data.locale) } catch { /* The DB preference remains authoritative. */ }
  }

  async function select(value: string) {
    await localizationPreference({ body: { locale: value }, throwOnError: true })
    await load(value)
  }

  return { locale, languages, t, load, select }
})
