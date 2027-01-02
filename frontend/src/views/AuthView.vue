<script setup lang="ts">
import { matLogin, matPersonAdd, matPersonOutline, matRefresh } from '@quasar/extras/material-icons'
import { computed, ref, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { useAuthStore } from '../stores/auth'
import { useLocaleStore } from '../stores/locale'
import { apiErrorDetails, remainingErrorMessage, type FieldErrors } from '../api/errors'
import PasswordField from '../components/PasswordField.vue'
import { usePasswordPolicy } from '../composables/usePasswordPolicy'

const auth = useAuthStore()
const locale = useLocaleStore()
const t = locale.t
const route = useRoute()
const router = useRouter()
const register = computed(() => route.name === 'register')
const email = ref('')
const password = ref('')
const error = ref('')
const fieldErrors = ref<FieldErrors>({})
const busy = ref(false)
const { policy, policyLoading, policyError, loadPolicy } = usePasswordPolicy()

watch(register, isRegistration => {
  error.value = ''
  fieldErrors.value = {}
  if (isRegistration) void loadPolicy()
}, { immediate: true })

// Matches AccountEmail.Pattern in the API contract.
const emailPattern = /^(?=[^@]{1,64}@)[A-Za-z0-9_+\-]+(?:\.[A-Za-z0-9_+\-]+)*@(?:[A-Za-z0-9](?:[A-Za-z0-9\-]{0,61}[A-Za-z0-9])?\.)+(?:[A-Za-z]{2,63}|[xX][nN]--[A-Za-z0-9](?:[A-Za-z0-9\-]{0,57}[A-Za-z0-9])?)$/
const emailRules = [
  (value: string) => !!value || t('auth.emailRequired'),
  (value: string) => (typeof value === 'string' && value.length <= 254 && emailPattern.test(value)) || t('auth.emailInvalid'),
]

async function submit() {
  if (register.value && !policy.value) return
  error.value = ''
  fieldErrors.value = {}
  busy.value = true
  try {
    if (register.value) await auth.register(email.value, password.value)
    await auth.login(email.value, password.value)
    await router.replace({ name: 'ledger' })
  } catch (e) {
    const details = apiErrorDetails(e)
    fieldErrors.value = details.fields
    error.value = remainingErrorMessage(details, ['email', 'password'])
  } finally {
    busy.value = false
  }
}
</script>

<template>
  <main class="row auth-shell">
    <section class="col-12 col-sm-6 auth-intro column justify-between">
      <div class="brand"><span class="brand-icon">M</span> MoneyTrack</div>
      <div class="intro-content">
        <h1>{{ t('app.tagline') }}</h1>
        <p>{{ t('app.description') }}</p>
      </div>
      <small>{{ t('app.name') }}</small>
    </section>

    <section class="col-12 col-sm-6 auth-panel flex flex-center">
      <q-form class="auth-form q-gutter-y-md" novalidate @submit="submit">
        <div>
          <h1>{{ register ? t('auth.create') : t('auth.welcome') }}</h1>
          <p class="muted q-mt-sm">{{ register ? t('auth.registerHint') : t('auth.hint') }}</p>
        </div>
        <q-banner v-if="error" rounded class="bg-red-1 text-negative" role="alert">{{ error }}</q-banner>
        <q-input v-model="email" outlined :label="t('auth.email')" :aria-label="t('auth.email')" name="email" type="email"
          maxlength="254" autocomplete="email" lazy-rules hide-bottom-space :rules="emailRules"
          :error="!!fieldErrors.email?.length" :error-message="fieldErrors.email?.join('\n')" @update:model-value="delete fieldErrors.email" />
        <PasswordField :key="register ? 'register' : 'login'" v-model="password" :label="t('auth.password')" name="password"
          :autocomplete="register ? 'new-password' : 'current-password'" :policy="policy" :enforce-policy="register"
          :server-errors="fieldErrors.password" @update:model-value="delete fieldErrors.password" />
        <q-banner v-if="register && policyError" rounded class="bg-red-1 text-negative" role="alert">
          {{t('auth.passwordPolicyUnavailable')}} {{policyError}}
          <template #action><q-btn flat round :icon="matRefresh" :aria-label="t('connection.retry')" @click="loadPolicy"><q-tooltip>{{t('connection.retry')}}</q-tooltip></q-btn></template>
        </q-banner>
        <q-btn color="primary" unelevated class="full-width" type="submit" :loading="busy"
          :disable="register && (policyLoading || !policy)"
          :icon="register ? matPersonAdd : matLogin" :aria-label="register ? t('auth.registerLogin') : t('auth.login')" />
        <p class="muted">
          {{ register ? t('auth.haveAccount') : t('auth.noAccount') }}
          <router-link :to="{ name: register ? 'login' : 'register' }">{{ register ? t('auth.login') : t('auth.register') }}</router-link>
        </p>
        <q-btn flat color="primary" :icon="matPersonOutline" :aria-label="t('auth.continueGuest')" :to="{name:'ledger'}" />
      </q-form>
    </section>
  </main>
</template>
