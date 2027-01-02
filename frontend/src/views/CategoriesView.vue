<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { matAdd, matEdit, matDelete, matClose, matSave, matRefresh } from '@quasar/extras/material-icons'
import { categoryIcons, categoryIcon, categoryTone } from '../categoryIcons'
import { categoriesCreate, categoriesDelete, categoriesGetAll, categoriesUpdate } from '../api/generated/sdk.gen'
import type { CategoryResponse, TransactionType } from '../api/generated/types.gen'
import { apiErrorDetails, errorMessage, remainingErrorMessage, type FieldErrors } from '../api/errors'
import { useLocaleStore } from '../stores/locale'
const { t } = useLocaleStore()

const categories = ref<CategoryResponse[]>([])
const error = ref('')
const formError = ref('')
const fieldErrors = ref<FieldErrors>({})
const loading = ref(true)
const busy = ref(false)
const dialog = ref(false)
const editId = ref<number | string | null>(null)
const deleting = ref<CategoryResponse | null>(null)
const form = ref<{ name: string; type: TransactionType; icon: string }>({ name: '', type: 'Expense', icon: 'category' })

const typeOptions = computed(() => [
  { label: t('ledger.income'), value: 'Income' },
  { label: t('ledger.expense'), value: 'Expense' },
] as const)

const groups = computed(() => typeOptions.value.map(option => ({
  ...option, categories: categories.value.filter(category => category.type === option.value),
})))

async function load() {
  loading.value = true
  error.value = ''
  categories.value = []
  try {
    categories.value = (await categoriesGetAll({ throwOnError: true })).data
  } catch (e) {
    error.value = errorMessage(e)
  } finally {
    loading.value = false
  }
}

function open(category?: CategoryResponse) {
  formError.value = ''
  fieldErrors.value = {}
  editId.value = category?.id ?? null
  form.value = category ? { name: category.name, type: category.type, icon: category.icon } : { name: '', type: 'Expense', icon: 'category' }
  dialog.value = true
}

async function save() {
  busy.value = true
  formError.value = ''
  fieldErrors.value = {}
  const body = { ...form.value, name: form.value.name.trim() }
  try {
    if (editId.value === null) await categoriesCreate({ body, throwOnError: true })
    else await categoriesUpdate({ path: { id: Number(editId.value) }, body, throwOnError: true })
    dialog.value = false
    await load()
  } catch (e) {
    const details = apiErrorDetails(e)
    fieldErrors.value = details.fields
    formError.value = remainingErrorMessage(details, ['name', 'type', 'icon'])
  } finally {
    busy.value = false
  }
}

async function remove() {
  if (!deleting.value) return
  busy.value = true
  formError.value = ''
  try {
    await categoriesDelete({ path: { id: Number(deleting.value.id) }, throwOnError: true })
    deleting.value = null
    await load()
  } catch (e) {
    formError.value = errorMessage(e)
  } finally {
    busy.value = false
  }
}

onMounted(load)
</script>

<template>
  <header class="page-head row items-center justify-between q-col-gutter-sm q-mb-lg">
    <div>
      <h1>{{t('nav.categories')}}</h1>
      <p>{{t('category.subtitle')}}</p>
    </div>
    <div><q-btn unelevated color="primary" :icon="matAdd" round :aria-label="t('category.add')" :disable="loading || !!error" @click="open()" /></div>
  </header>

  <q-banner v-if="error" rounded class="bg-red-1 text-negative q-mb-md" role="alert">{{ error }}<template #action><q-btn flat round :icon="matRefresh" :aria-label="t('connection.retry')" @click="load"/></template></q-banner>
  <div v-if="loading" class="text-center q-pa-xl"><q-spinner size="24px" /> {{t('common.loading')}}</div>
  <div v-else-if="!error" class="row q-col-gutter-md">
    <div v-for="group in groups" :key="group.value" class="col-12 col-md-6">
      <q-card flat bordered class="panel category-panel" :class="group.value === 'Income' ? 'category-income' : 'category-expense'">
        <q-card-section class="category-panel-heading row items-center justify-between">
          <h2>{{t(group.value==='Income'?'category.income':'category.expense')}}</h2>
          <q-badge rounded :color="group.value === 'Income' ? 'green-1' : 'red-1'"
            :text-color="group.value === 'Income' ? 'primary' : 'negative'" :label="group.categories.length + ' ' + t('category.count')" />
        </q-card-section>
        <q-card-section v-if="!group.categories.length" class="text-center muted q-py-xl">{{t('category.empty')}}</q-card-section>
        <q-list v-else separator class="q-px-md">
          <q-item v-for="category in group.categories" :key="category.id" data-testid="category-row" class="category-row">
            <q-item-section avatar><span class="category-symbol" :class="categoryTone(category.icon)"><q-icon :name="categoryIcon(category.icon)" size="22px"/></span></q-item-section><q-item-section><q-item-label>{{ category.name }}</q-item-label></q-item-section>
            <q-item-section side>
              <div class="row q-gutter-xs">
                <q-btn outline size="sm" color="primary" :icon="matEdit" round :aria-label="t('common.edit')" @click="open(category)" />
                <q-btn flat size="sm" color="negative" :icon="matDelete" round :aria-label="t('common.delete')" @click="formError = ''; deleting = category" />
              </div>
            </q-item-section>
          </q-item>
        </q-list>
      </q-card>
    </div>
  </div>

  <q-dialog v-model="dialog" :persistent="busy">
    <q-card class="dialog">
      <q-card-section><h2>{{ editId === null ? t('category.add') : t('category.edit') }}</h2></q-card-section>
      <q-card-section>
        <q-form class="q-gutter-y-md" @submit="save">
          <q-banner v-if="formError" rounded role="alert" class="bg-red-1 text-negative">{{ formError }}</q-banner>
          <q-input v-model="form.name" outlined :label="t('category.name')" :aria-label="t('category.name')" name="categoryName"
            maxlength="80" lazy-rules hide-bottom-space :rules="[v => !!v?.trim() || t('category.nameRequired')]"
            :error="!!fieldErrors.name?.length" :error-message="fieldErrors.name?.join('\n')" @update:model-value="delete fieldErrors.name" />
          <q-select v-model="form.type" outlined behavior="menu" :label="t('category.type')" :options="typeOptions" emit-value map-options
            :disable="editId !== null" data-testid="categoryType" hide-bottom-space :error="!!fieldErrors.type?.length"
            :error-message="fieldErrors.type?.join('\n')" @update:model-value="delete fieldErrors.type" />
          <div class="text-caption">{{t('category.icon')}}</div><div class="category-icon-grid"><q-btn v-for="(icon,key) in categoryIcons" :key="key" round unelevated :class="[categoryTone(key), { 'icon-selected': form.icon === key }]" :aria-pressed="form.icon===key" :icon="icon" :aria-label="key" @click="form.icon=key;delete fieldErrors.icon"><q-tooltip>{{key}}</q-tooltip></q-btn></div>
          <p v-if="fieldErrors.icon?.length" class="text-negative field-error-text" role="alert">{{fieldErrors.icon.join('\n')}}</p>
          <div class="row justify-end q-gutter-sm">
            <q-btn flat :icon="matClose" round :aria-label="t('common.cancel')" :disable="busy" @click="dialog = false" />
            <q-btn unelevated color="primary" :icon="matSave" round :aria-label="t('common.save')" type="submit" :loading="busy" />
          </div>
        </q-form>
      </q-card-section>
    </q-card>
  </q-dialog>

  <q-dialog :model-value="!!deleting" :persistent="busy" @update:model-value="value => { if (!value && !busy) deleting = null }">
    <q-card class="dialog">
      <q-card-section>
        <h2>{{t('category.delete')}}</h2>
        <p class="q-mt-md">{{t('common.confirm')}} {{ deleting?.name }}</p>
        <q-banner v-if="formError" rounded role="alert" class="bg-red-1 text-negative q-mt-md">{{ formError }}</q-banner>
      </q-card-section>
      <q-card-actions align="right">
        <q-btn flat :icon="matClose" round :aria-label="t('common.cancel')" :disable="busy" @click="deleting = null" />
        <q-btn unelevated color="negative" :icon="matDelete" round :aria-label="t('common.confirmDelete')" :loading="busy" @click="remove" />
      </q-card-actions>
    </q-card>
  </q-dialog>
</template>
