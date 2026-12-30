<script setup lang="ts">
import { ref } from 'vue'
import { useRouter } from 'vue-router'
import { useAuthStore } from '../stores/auth'
import { useLocaleStore } from '../stores/locale'
import { errorMessage } from '../api/errors'
const auth = useAuthStore()
const locale = useLocaleStore()
const router = useRouter()
const busy = ref(false)
const error = ref('')
async function selectLanguage(value: string) {
  busy.value = true
  error.value = ''
  try { await locale.select(value) } catch (e) { error.value = errorMessage(e) }
  finally { busy.value = false }
}
async function logout() {
  busy.value = true
  error.value = ''
  try {
    await auth.logout()
    await auth.ensureGuest()
    await router.replace({ name: 'ledger' })
  } catch (e) { error.value = errorMessage(e) }
  finally { busy.value = false }
}
</script>
<template>
  <h1 class="q-mb-lg">{{locale.t('nav.profile')}}</h1>
  <q-card flat bordered class="panel q-mb-md">
    <q-card-section>
      <div class="text-h6">{{ auth.isGuest ? locale.t('auth.guest') : auth.user?.email }}</div>
      <p class="muted q-mt-sm">{{ auth.isGuest ? locale.t('auth.registerHint') : locale.t('auth.hint') }}</p>
    </q-card-section>
    <q-card-actions v-if="auth.isGuest">
      <q-btn unelevated color="primary" :label="locale.t('auth.login')" :to="{name:'login'}"/>
      <q-btn outline color="primary" :label="locale.t('auth.register')" :to="{name:'register'}"/>
    </q-card-actions>
    <q-card-actions v-else>
      <q-btn outline color="primary" :label="locale.t('auth.signout')" :loading="busy" @click="logout"/>
    </q-card-actions>
  </q-card>
  <q-card flat bordered class="panel">
    <q-card-section>
      <q-select :model-value="locale.locale" :options="locale.languages" option-label="name" option-value="code"
        :label="locale.t('nav.language')" outlined emit-value map-options :loading="busy" :disable="busy"
        data-testid="language-select" @update:model-value="selectLanguage"/>
      <q-banner v-if="error" rounded class="bg-red-1 text-negative q-mt-md" role="alert">{{error}}</q-banner>
    </q-card-section>
  </q-card>
</template>
