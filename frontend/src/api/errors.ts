import axios from 'axios'
import { useLocaleStore } from '../stores/locale'

export function errorMessage(error: unknown): string {
  const { t } = useLocaleStore()
  if (axios.isAxiosError(error)) {
    const status = error.response?.status
    if (status === 401) return t('error.unauthorized')
    if (status === 403) return t('error.forbidden')
    if (status === 404) return t('error.notFound')
    if (status === 409) return t('error.conflict')
    if (status === 400) return t('error.invalid')
    if (!error.response) return t('error.network')
  }
  return t('error.generic')
}
