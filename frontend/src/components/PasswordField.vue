<script setup lang="ts">
import { computed, ref } from 'vue'
import { matVisibility, matVisibilityOff } from '@quasar/extras/material-icons'
import type { PasswordPolicyResponse } from '../api/generated/types.gen'
import { useLocaleStore } from '../stores/locale'

const value = defineModel<string>({ required: true })
const props = withDefaults(defineProps<{
  label: string
  name: string
  autocomplete: string
  policy?: PasswordPolicyResponse | null
  enforcePolicy?: boolean
  serverErrors?: string[]
}>(), { enforcePolicy: false, serverErrors: () => [] })

const { t } = useLocaleStore()
const visible = ref(false)
const maximumLength = computed(() => Number(props.policy?.maximumLength ?? 128))

// Identity evaluates ASCII character classes and UTF-16 character counts.
const requirements = computed(() => {
  const policy = props.policy
  if (!props.enforcePolicy || !policy) return []
  const minimumLength = Number(policy.minimumLength)
  const requiredUniqueChars = Number(policy.requiredUniqueChars)
  return [
    { valid: (text: string) => text.length >= minimumLength, message: t('auth.passwordMin').replace('{count}', String(minimumLength)) },
    { valid: (text: string) => !policy.requireUppercase || /[A-Z]/.test(text), message: policy.requireUppercase ? t('auth.passwordUpper') : '' },
    { valid: (text: string) => !policy.requireLowercase || /[a-z]/.test(text), message: policy.requireLowercase ? t('auth.passwordLower') : '' },
    { valid: (text: string) => !policy.requireDigit || /[0-9]/.test(text), message: policy.requireDigit ? t('auth.passwordDigit') : '' },
    { valid: (text: string) => !policy.requireNonAlphanumeric || /[^A-Za-z0-9]/.test(text), message: policy.requireNonAlphanumeric ? t('auth.passwordSymbol') : '' },
    { valid: (text: string) => new Set(text.split('')).size >= requiredUniqueChars, message: requiredUniqueChars > 1 ? t('auth.passwordUnique').replace('{count}', String(requiredUniqueChars)) : '' },
  ].filter(requirement => requirement.message)
})

const hint = computed(() => {
  const policy = props.policy
  if (!props.enforcePolicy || !policy) return undefined
  if (Number(policy.minimumLength) === 8 && policy.requireUppercase && policy.requireLowercase &&
      policy.requireDigit && policy.requireNonAlphanumeric && Number(policy.requiredUniqueChars) <= 1) {
    return t('auth.passwordHint')
  }
  return t('auth.passwordMin').replace('{count}', String(policy.minimumLength))
})

function validate(text: string): true | string {
  if (!text || !text.trim()) return t('auth.passwordRequired')
  if (props.enforcePolicy && !props.policy) return t('auth.passwordPolicyUnavailable')
  const errors = requirements.value.filter(requirement => !requirement.valid(text)).map(requirement => requirement.message)
  if (text.length > maximumLength.value) errors.push(t('auth.passwordMax').replace('{count}', String(maximumLength.value)))
  return errors.length ? errors.join('\n') : true
}
</script>

<template>
  <q-input v-model="value" outlined :label="label" :aria-label="label" :name="name"
    :type="visible ? 'text' : 'password'" :autocomplete="autocomplete" :maxlength="maximumLength"
    lazy-rules hide-bottom-space :rules="[validate]" :hint="hint || undefined"
    :error="serverErrors.length > 0" :error-message="serverErrors.join('\n')">
    <template #append>
      <q-btn flat round dense type="button" :icon="visible ? matVisibilityOff : matVisibility"
        :aria-label="t(visible ? 'auth.passwordHide' : 'auth.passwordShow')" :aria-pressed="visible" @click="visible = !visible">
        <q-tooltip>{{ t(visible ? 'auth.passwordHide' : 'auth.passwordShow') }}</q-tooltip>
      </q-btn>
    </template>
  </q-input>
</template>
