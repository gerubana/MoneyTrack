import { defineStore } from 'pinia'
import { ref } from 'vue'
import { localizationGet, localizationPreference } from '../api/generated/sdk.gen'
import type { LanguageOption } from '../api/generated/types.gen'

export const useLocaleStore = defineStore('locale', () => {
  const locale = ref('zh-TW')
  const languages = ref<LanguageOption[]>([])
  const messages = ref<Record<string, string>>({})
  let requestId = 0

  function t(key: string) {
    return messages.value[key] ?? key
  }

  async function load(preferred?: string | null) {
    const id = ++requestId
    const { data } = await localizationGet({
      query: { locale: preferred || navigator.language },
      throwOnError: true,
    })
    if (id !== requestId) return
    locale.value = data.locale
    languages.value = data.languages
    messages.value = data.messages
    document.documentElement.lang = data.locale
  }

  async function select(value: string) {
    await localizationPreference({ body: { locale: value }, throwOnError: true })
    await load(value)
  }

  return { locale, languages, t, load, select }
})
