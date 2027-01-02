import { ref } from 'vue'
import { authPasswordPolicy } from '../api/generated/sdk.gen'
import type { PasswordPolicyResponse } from '../api/generated/types.gen'
import { authClient } from '../api/http'
import { errorMessage } from '../api/errors'

export function usePasswordPolicy() {
  const policy = ref<PasswordPolicyResponse | null>(null)
  const policyLoading = ref(false)
  const policyError = ref('')

  async function loadPolicy() {
    if (policyLoading.value) return
    policy.value = null
    policyLoading.value = true
    policyError.value = ''
    try {
      const { data } = await authPasswordPolicy({ client: authClient, throwOnError: true })
      const [minimum, maximum, unique] = [data.minimumLength, data.maximumLength, data.requiredUniqueChars].map(Number)
      if (!Number.isInteger(minimum) || !Number.isInteger(maximum) || !Number.isInteger(unique) ||
          minimum < 1 || maximum < minimum || unique < 0 || unique > maximum ||
          [data.requireUppercase, data.requireLowercase, data.requireDigit, data.requireNonAlphanumeric].some(flag => typeof flag !== 'boolean')) {
        throw new Error('Invalid password policy response')
      }
      policy.value = data
    } catch (error) {
      policyError.value = errorMessage(error)
    } finally {
      policyLoading.value = false
    }
  }

  return { policy, policyLoading, policyError, loadPolicy }
}
