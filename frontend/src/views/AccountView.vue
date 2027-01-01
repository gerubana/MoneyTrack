<script setup lang="ts">
import { ref } from 'vue'
import { matAccountCircle, matLock, matDownload, matUpload, matClose, matSave, matLogout, matLogin, matPersonAdd } from '@quasar/extras/material-icons'
import { authChangePassword, ledgerDataExport, ledgerDataImport } from '../api/generated/sdk.gen'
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
  <section class="account-screen">
    <header class="page-heading"><h1>{{locale.t('nav.profile')}}</h1></header>

    <q-card flat bordered class="panel account-card account-profile">
      <q-card-section class="account-card-body">
        <div class="account-profile-heading">
          <div>
            <h2 data-testid="account-profile-heading">{{ auth.isGuest ? locale.t('auth.guest') : auth.user?.email }}</h2>
            <p class="muted">{{ auth.isGuest ? locale.t('auth.registerHint') : locale.t('auth.hint') }}</p>
          </div>
          <span class="account-profile-icon" aria-hidden="true"><q-icon :name="matAccountCircle" size="25px"/></span>
        </div>
        <div v-if="auth.isGuest" class="account-actions">
          <q-btn unelevated color="primary" :icon="matLogin" :label="locale.t('auth.login')" :to="{name:'login'}" no-caps/>
          <q-btn outline color="primary" :icon="matPersonAdd" :label="locale.t('auth.register')" :to="{name:'register'}" no-caps/>
        </div>
        <div v-else class="account-actions">
          <q-btn outline color="primary" :icon="matLogout" :label="locale.t('auth.signout')" :loading="busy" @click="logout" no-caps/>
        </div>
      </q-card-section>
    </q-card>

    <q-card flat bordered class="panel account-card">
      <q-card-section class="account-card-body">
        <div class="account-actions">
          <q-btn v-if="!auth.isGuest" unelevated color="primary" :icon="matLock" :label="locale.t('account.changePassword')" no-caps @click="error='';passwordDialog=true"/>
          <q-btn unelevated color="primary" :icon="matDownload" :label="locale.t('account.export')" :loading="busy" no-caps @click="exportData"/>
          <q-btn outline color="primary" :icon="matUpload" :label="locale.t('account.import')" no-caps @click="error='';csv='';importDialog=true"/>
        </div>
        <q-banner v-if="notice" rounded class="account-notice bg-green-1 text-positive">{{notice}}</q-banner>
      </q-card-section>
    </q-card>

    <q-card flat bordered class="panel account-card">
      <q-card-section class="account-card-body">
        <q-select class="account-language" :model-value="locale.locale" :options="locale.languages" option-label="name" option-value="code"
          :label="locale.t('nav.language')" outlined emit-value map-options :loading="busy" :disable="busy"
          data-testid="language-select" @update:model-value="selectLanguage"/>
        <q-banner v-if="error" rounded class="bg-red-1 text-negative q-mt-md" role="alert">{{error}}</q-banner>
        <div class="account-version muted" data-testid="app-versions">
          <div>Frontend v{{ frontendVersion }}</div>
          <div v-if="connection.backendVersion">Backend v{{ connection.backendVersion }}</div>
        </div>
      </q-card-section>
    </q-card>
  </section>
  <q-dialog v-model="passwordDialog"><q-card class="dialog"><q-card-section><h2>{{locale.t('account.changePassword')}}</h2><q-form class="q-gutter-md" @submit="changePassword">
    <q-input v-model="password.currentPassword" outlined type="password" :label="locale.t('account.currentPassword')" :rules="[v=>!!v]"/>
    <q-input v-model="password.newPassword" outlined type="password" :label="locale.t('account.newPassword')" :rules="[v=>v.length>=8]"/>
    <q-banner v-if="error" class="bg-red-1 text-negative">{{error}}</q-banner><q-btn flat :icon="matClose" :label="locale.t('common.cancel')" @click="passwordDialog=false"/><q-btn color="primary" :icon="matSave" :label="locale.t('common.save')" type="submit" :loading="busy"/>
  </q-form></q-card-section></q-card></q-dialog>
  <q-dialog v-model="importDialog"><q-card class="dialog"><q-card-section><h2>{{locale.t('account.import')}}</h2><p class="q-my-md">{{locale.t('account.importHint')}}</p><code>Date,Type,Category,Amount,Note,Time,Icon</code><input class="q-my-md full-width" type="file" accept=".csv,text/csv" @change="selectFile"/><q-banner v-if="error" class="bg-red-1 text-negative">{{error}}</q-banner><q-btn flat :icon="matClose" :label="locale.t('common.cancel')" @click="importDialog=false"/><q-btn color="primary" :icon="matUpload" :label="locale.t('account.import')" :disable="!csv" :loading="busy" @click="importData"/></q-card-section></q-card></q-dialog>
</template>

<style scoped lang="scss">
.account-screen {
  --account-inset: 20px;
  display: grid;
  gap: 14px;
  min-width: 0;
}

.account-card-body {
  padding: var(--account-inset);
}

.account-profile {
  background: linear-gradient(120deg, #fff 55%, #eef0ff);
}

.account-profile-heading {
  display: flex;
  align-items: flex-start;
  justify-content: space-between;
  gap: 14px;

  > div { min-width: 0; overflow-wrap: anywhere; }
  p { margin-top: 8px; }
}

.account-profile-icon {
  display: grid;
  place-items: center;
  flex: 0 0 46px;
  height: 46px;
  color: #5260ce;
  background: #e5e9ff;
  border-radius: 14px;
}

.account-actions {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  align-items: stretch;
  gap: 10px;
  max-width: 480px;

  :deep(.q-btn) {
    margin: 0;
    min-width: 0;
    min-height: 44px;
    border-radius: 10px;
    padding: 8px 10px;
    white-space: normal;
  }
}

.account-profile-heading + .account-actions {
  margin-top: 20px;
}

.account-notice {
  margin-top: 16px;
}

.account-version {
  display: grid;
  gap: 3px;
  margin-top: 20px;
  font-size: 12px;
  letter-spacing: .01em;
}

@media (max-width: 599px) {
  .account-screen { --account-inset: 16px; }
}
</style>