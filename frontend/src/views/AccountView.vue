<script setup lang="ts">
import { ref } from 'vue'
import { matLock, matDownload, matUpload, matClose, matSave, matLogout, matLogin, matPersonAdd, matRestartAlt } from '@quasar/extras/material-icons'
import { authChangePassword, ledgerDataExport, ledgerDataImport, demoReset } from '../api/generated/sdk.gen'
import { csrfHeaders } from '../api/http'
import { useRouter } from 'vue-router'
import { useAuthStore } from '../stores/auth'
import { useLocaleStore } from '../stores/locale'
import { useConnectionStore } from '../stores/connection'
import { errorMessage } from '../api/errors'
const auth = useAuthStore()
const locale = useLocaleStore()
const connection = useConnectionStore()
const frontendVersion = __MONEYTRACK_FRONTEND_VERSION__
const router = useRouter()
const busy = ref(false)
const error = ref('')
const notice = ref('')
const resetDialog = ref(false)
async function resetDemo() {
  busy.value = true; error.value = ''; notice.value = ''
  try { await demoReset({throwOnError:true}); resetDialog.value = false; notice.value = locale.t('demo.resetDone') } catch(e) {error.value = errorMessage(e)} finally {busy.value=false}
}
const passwordDialog=ref(false), importDialog=ref(false)
const password=ref({currentPassword:'',newPassword:''})
const csv=ref('')
async function changePassword() {
  busy.value=true; error.value=''; notice.value=''
  try { await authChangePassword({body:password.value,headers:csrfHeaders,throwOnError:true}); passwordDialog.value=false; password.value={currentPassword:'',newPassword:''}; notice.value=locale.t('account.passwordChanged') }
  catch(e){error.value=errorMessage(e)} finally {busy.value=false}
}
async function exportData() {
  busy.value=true; error.value=''
  try { const {data}=await ledgerDataExport({throwOnError:true}); const link=document.createElement('a'); const url=URL.createObjectURL(new Blob(['\uFEFF',data.csv],{type:'text/csv;charset=utf-8'})); link.href=url; link.download='moneytrack.csv'; link.click(); URL.revokeObjectURL(url) }
  catch(e){error.value=errorMessage(e)} finally {busy.value=false}
}
async function selectFile(event: Event) { const file=(event.target as HTMLInputElement).files?.[0]; csv.value=file&&file.size<=2000000?await file.text():''; if(file&&!csv.value)error.value=locale.t('error.invalid') }
async function importData() {
  busy.value=true; error.value=''; notice.value=''
  try { const {data}=await ledgerDataImport({body:{csv:csv.value},throwOnError:true}); notice.value=`${locale.t('account.imported')} (${data.imported})`; importDialog.value=false; csv.value='' }
  catch(e){error.value=errorMessage(e)} finally{busy.value=false}
}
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
      <q-btn unelevated color="primary" :icon="matLogin" round :aria-label="locale.t('auth.login')" :to="{name:'login'}"/>
      <q-btn outline color="primary" :icon="matPersonAdd" round :aria-label="locale.t('auth.register')" :to="{name:'register'}"/>
    </q-card-actions>
    <q-card-actions v-else>
      <q-btn outline color="primary" :icon="matLogout" round :aria-label="locale.t('auth.signout')" :loading="busy" @click="logout"/>
    </q-card-actions>
  </q-card>
  <q-card flat bordered class="panel q-mb-md"><q-card-section class="row q-gutter-md">
    <q-btn v-if="!auth.isGuest" round color="primary" :icon="matLock" :aria-label="locale.t('account.changePassword')" @click="error='';passwordDialog=true"><q-tooltip>{{locale.t('account.changePassword')}}</q-tooltip></q-btn>
    <q-btn round color="primary" :icon="matDownload" :aria-label="locale.t('account.export')" :loading="busy" @click="exportData"><q-tooltip>{{locale.t('account.export')}}</q-tooltip></q-btn>
    <q-btn round color="primary" :icon="matUpload" :aria-label="locale.t('account.import')" @click="error='';csv='';importDialog=true"><q-tooltip>{{locale.t('account.import')}}</q-tooltip></q-btn>
    <q-btn v-if="auth.isGuest" round color="negative" outline :icon="matRestartAlt" :aria-label="locale.t('demo.reset')" @click="resetDialog=true"><q-tooltip>{{locale.t('demo.reset')}}</q-tooltip></q-btn><q-banner v-if="notice" class="bg-green-1 text-positive">{{notice}}</q-banner>
  </q-card-section></q-card>
    <q-dialog v-model="resetDialog" :persistent="busy"><q-card class="dialog"><q-card-section><h2>{{locale.t('demo.reset')}}</h2><p class="q-mt-md">{{locale.t('demo.confirm')}}</p><q-banner v-if="error" class="bg-red-1 text-negative">{{error}}</q-banner></q-card-section><q-card-actions align="right"><q-btn round flat :icon="matClose" :aria-label="locale.t('common.cancel')" :disable="busy" @click="resetDialog=false"/><q-btn round color="negative" :icon="matRestartAlt" :aria-label="locale.t('demo.reset')" :loading="busy" @click="resetDemo"/></q-card-actions></q-card></q-dialog>
  <q-dialog v-model="passwordDialog"><q-card class="dialog"><q-card-section><h2>{{locale.t('account.changePassword')}}</h2><q-form class="q-gutter-md" @submit="changePassword">
    <q-input v-model="password.currentPassword" outlined type="password" :label="locale.t('account.currentPassword')" :rules="[v=>!!v]"/>
    <q-input v-model="password.newPassword" outlined type="password" :label="locale.t('account.newPassword')" :rules="[v=>v.length>=8]"/>
    <q-banner v-if="error" class="bg-red-1 text-negative">{{error}}</q-banner><q-btn round flat :icon="matClose" :aria-label="locale.t('common.cancel')" @click="passwordDialog=false"/><q-btn round color="primary" :icon="matSave" :aria-label="locale.t('common.save')" type="submit" :loading="busy"/>
  </q-form></q-card-section></q-card></q-dialog>
  <q-dialog v-model="importDialog"><q-card class="dialog"><q-card-section><h2>{{locale.t('account.import')}}</h2><p class="q-my-md">{{locale.t('account.importHint')}}</p><code>Date,Type,Category,Amount,Note,Time,Icon</code><input class="q-my-md full-width" type="file" accept=".csv,text/csv" @change="selectFile"/><q-banner v-if="error" class="bg-red-1 text-negative">{{error}}</q-banner><q-btn round flat :icon="matClose" :aria-label="locale.t('common.cancel')" @click="importDialog=false"/><q-btn round color="primary" :icon="matUpload" :aria-label="locale.t('account.import')" :disable="!csv" :loading="busy" @click="importData"/></q-card-section></q-card></q-dialog>
  <q-card flat bordered class="panel">
    <q-card-section>
      <q-select :model-value="locale.locale" :options="locale.languages" option-label="name" option-value="code"
        :label="locale.t('nav.language')" outlined emit-value map-options :loading="busy" :disable="busy"
        data-testid="language-select" @update:model-value="selectLanguage"/>
      <q-banner v-if="error" rounded class="bg-red-1 text-negative q-mt-md" role="alert">{{error}}</q-banner>
      <div class="muted text-caption q-mt-md" data-testid="app-versions">
        <div>Frontend v{{ frontendVersion }}</div>
        <div v-if="connection.backendVersion">Backend v{{ connection.backendVersion }}</div>
      </div>
    </q-card-section>
  </q-card>
</template>
