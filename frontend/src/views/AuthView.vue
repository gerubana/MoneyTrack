<script setup lang="ts">
import { matLogin, matPersonAdd, matPersonOutline } from '@quasar/extras/material-icons'
import { computed, ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { useAuthStore } from '../stores/auth'
import { useLocaleStore } from '../stores/locale'
import { errorMessage } from '../api/errors'

const auth = useAuthStore()
const locale = useLocaleStore()
const t = locale.t
const route = useRoute()
const router = useRouter()
const register = computed(() => route.name === 'register')
const email = ref('')
const password = ref('')
const error = ref('')
const busy = ref(false)

async function submit() {
  error.value = ''
  busy.value = true
  try {
    if (register.value) await auth.register(email.value, password.value)
    await auth.login(email.value, password.value)
    await router.replace({ name: 'ledger' })
  } catch (e) {
    error.value = errorMessage(e)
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
      <q-form class="auth-form q-gutter-y-md" @submit="submit">
        <div>
          <h1>{{ register ? t('auth.create') : t('auth.welcome') }}</h1>
          <p class="muted q-mt-sm">{{ register ? t('auth.registerHint') : t('auth.hint') }}</p>
        </div>
        <q-banner v-if="error" rounded class="bg-red-1 text-negative" role="alert">{{ error }}</q-banner>
        <q-input v-model="email" outlined :label="t('auth.email')" :aria-label="t('auth.email')" name="email" type="email"
          maxlength="254" autocomplete="email" lazy-rules :rules="[v => !!v || t('auth.emailRequired')]" />
        <q-input v-model="password" outlined :label="t('auth.password')" :aria-label="t('auth.password')" name="password" type="password"
          maxlength="128" :autocomplete="register ? 'new-password' : 'current-password'" lazy-rules
          :rules="[v => !!v || t('auth.passwordRequired'), v => !register || v.length >= 8 || t('auth.passwordHint')]" />
        <p v-if="register" class="muted">{{ t('auth.passwordHint') }}</p>
        <q-btn color="primary" unelevated class="full-width" type="submit" :loading="busy"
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
