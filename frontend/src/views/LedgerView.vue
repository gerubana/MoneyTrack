<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { useQuasar, type QTableColumn } from 'quasar'
import { categoriesGetAll, transactionsCreate, transactionsDelete, transactionsGetAll, transactionsSummary, transactionsUpdate } from '../api/generated/sdk.gen'
import type { CategoryResponse, SummaryResponse, TransactionResponse, TransactionsGetAllData, TransactionType } from '../api/generated/types.gen'
import { errorMessage } from '../api/errors'
import { useLocaleStore } from '../stores/locale'
const locale = useLocaleStore()
const $q = useQuasar()
const t = locale.t

const categories = ref<CategoryResponse[]>([])
const rows = ref<TransactionResponse[]>([])
const summary = ref<SummaryResponse>({ income: 0, expense: 0, balance: 0 })
const loading = ref(false)
const busy = ref(false)
const error = ref('')
const formError = ref('')
const dialog = ref(false)
const deleting = ref<TransactionResponse | null>(null)
const editId = ref<number | string | null>(null)
const filters = ref({ from: '', to: '', categoryId: '', type: '' })

const dateToday = () => {
  const date = new Date()
  return [date.getFullYear(), String(date.getMonth() + 1).padStart(2, '0'), String(date.getDate()).padStart(2, '0')].join('-')
}
const form = ref({ categoryId: '', amount: '', date: dateToday(), note: '' })
const currency = computed(() => new Intl.NumberFormat(locale.locale, { minimumFractionDigits: 2, maximumFractionDigits: 2 }))
const money = (value: number | string) => currency.value.format(Number(value))
const typeName = (type: TransactionType) => type === 'Income' ? t('ledger.income') : t('ledger.expense')
const categoryOptions = computed(() => categories.value.map(category => ({
  label: `${category.name}（${typeName(category.type)}）`, value: String(category.id),
})))
const filterCategoryOptions = computed(() => [{ label: t('ledger.allCategories'), value: '' }, ...categoryOptions.value])
const filterTypeOptions = computed(() => [
  { label: t('ledger.all'), value: '' }, { label: t('ledger.income'), value: 'Income' }, { label: t('ledger.expense'), value: 'Expense' },
])
const metrics = computed(() => [
  { key: 'balance', label: t('ledger.balance'), value: summary.value.balance },
  { key: 'income', label: t('ledger.income'), value: summary.value.income },
  { key: 'expense', label: t('ledger.expense'), value: summary.value.expense },
])
const columns = computed<QTableColumn<TransactionResponse>[]>(() => [
  { name: 'date', label: t('ledger.date'), field: 'date', align: 'left' },
  { name: 'categoryName', label: t('category.label'), field: 'categoryName', align: 'left' },
  { name: 'type', label: t('category.type'), field: 'type', align: 'left' },
  { name: 'amount', label: t('ledger.amount'), field: 'amount', align: 'left' },
  { name: 'note', label: t('ledger.note'), field: 'note', align: 'left', format: value => value || '—' },
  { name: 'actions', label: t('common.actions'), field: 'id', align: 'right' },
])
let loadSequence = 0

async function load() {
  const sequence = ++loadSequence
  error.value = ''
  loading.value = true
  try {
    const query: TransactionsGetAllData['query'] = {
      From: filters.value.from || undefined,
      To: filters.value.to || undefined,
      CategoryId: filters.value.categoryId ? Number(filters.value.categoryId) : undefined,
      Type: filters.value.type ? filters.value.type as TransactionType : undefined,
    }
    const [a, b, c] = await Promise.all([
      categoriesGetAll({ throwOnError: true }),
      transactionsGetAll({ query, throwOnError: true }),
      transactionsSummary({ query, throwOnError: true }),
    ])
    if (sequence !== loadSequence) return
    categories.value = a.data
    rows.value = b.data
    summary.value = c.data
  } catch (e) {
    if (sequence === loadSequence) error.value = errorMessage(e)
  } finally {
    if (sequence === loadSequence) loading.value = false
  }
}

function reset() {
  filters.value = { from: '', to: '', categoryId: '', type: '' }
  void load()
}

function open(row?: TransactionResponse) {
  formError.value = ''
  editId.value = row?.id ?? null
  form.value = row
    ? { categoryId: String(row.categoryId), amount: String(row.amount), date: row.date, note: row.note ?? '' }
    : { categoryId: '', amount: '', date: dateToday(), note: '' }
  dialog.value = true
}

async function save() {
  formError.value = ''
  busy.value = true
  const body = {
    categoryId: Number(form.value.categoryId),
    amount: Number(form.value.amount),
    date: form.value.date,
    note: form.value.note || null,
  }
  try {
    if (editId.value === null) await transactionsCreate({ body, throwOnError: true })
    else await transactionsUpdate({ path: { id: Number(editId.value) }, body, throwOnError: true })
    dialog.value = false
    await load()
  } catch (e) {
    formError.value = errorMessage(e)
  } finally {
    busy.value = false
  }
}

async function remove() {
  if (!deleting.value) return
  busy.value = true
  formError.value = ''
  try {
    await transactionsDelete({ path: { id: Number(deleting.value.id) }, throwOnError: true })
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
    <div><h1>{{t('nav.ledger')}}</h1><p>{{t('ledger.subtitle')}}</p></div>
    <div><q-btn unelevated color="primary" :label="'＋ ' + t('ledger.add')" :disable="loading || !categories.length" @click="open()" /></div>
  </header>
  <q-banner v-if="error" rounded class="bg-red-1 text-negative q-mb-md" role="alert">{{ error }}</q-banner>

  <section class="row q-col-gutter-sm q-mb-lg" aria-label="收支統計">
    <div v-for="metric in metrics" :key="metric.key" class="col-4">
      <q-card flat bordered class="metric" :class="metric.key">
        <q-card-section>
          <small>{{ metric.label }}</small>
          <strong class="q-mt-sm" :data-testid="metric.key">{{ money(metric.value) }}</strong>
        </q-card-section>
      </q-card>
    </div>
  </section>

  <q-card flat bordered class="panel q-mb-lg">
    <q-card-section><h2>{{t('ledger.filter')}}</h2></q-card-section>
    <q-card-section>
      <q-form @submit="load">
        <div class="row q-col-gutter-md">
          <div class="col-6 col-md-3"><q-input v-model="filters.from" outlined dense type="date" :label="t('ledger.from')" :aria-label="t('ledger.from')" stack-label name="from" /></div>
          <div class="col-6 col-md-3"><q-input v-model="filters.to" outlined dense type="date" :label="t('ledger.to')" :aria-label="t('ledger.to')" stack-label name="to" /></div>
          <div class="col-6 col-md-3"><q-select v-model="filters.categoryId" outlined dense :label="t('category.label')" :options="filterCategoryOptions" emit-value map-options data-testid="filterCategory" /></div>
          <div class="col-6 col-md-3"><q-select v-model="filters.type" outlined dense :label="t('ledger.type')" :options="filterTypeOptions" emit-value map-options data-testid="filterType" /></div>
        </div>
        <div class="row q-gutter-sm q-mt-sm">
          <q-btn unelevated color="primary" :label="t('ledger.query')" type="submit" :loading="loading" />
          <q-btn outline color="primary" :label="t('ledger.clear')" :disable="loading" @click="reset" />
        </div>
      </q-form>
    </q-card-section>
  </q-card>

  <q-card flat bordered class="panel">
    <q-card-section class="row items-center justify-between">
      <h2>{{t('ledger.records')}}</h2><span class="muted">{{ rows.length }} {{t('ledger.count')}}</span>
    </q-card-section>
    <q-card-section v-if="!rows.length && !loading" class="text-center muted q-pa-xl">
      <p>{{t('ledger.empty')}}</p>
      <q-btn v-if="!categories.length" unelevated color="primary" class="q-mt-md" :label="t('category.create')" :to="{ name: 'categories' }" />
    </q-card-section>
    <q-table v-else class="ledger-table" flat :rows="rows" :columns="columns" row-key="id" :loading="loading"
      :rows-per-page-options="[0]" hide-bottom :grid="$q.screen.lt.sm">
      <template #item="props">
        <div class="col-12 q-px-sm q-pb-sm">
          <q-card flat bordered class="mobile-record">
            <q-card-section>
              <div class="row items-start justify-between q-gutter-sm">
                <div>
                  <strong>{{ props.row.categoryName }}</strong>
                  <div class="muted text-caption q-mt-xs">{{ props.row.date }}</div>
                </div>
                <div :class="props.row.type === 'Income' ? 'income' : 'expense'" class="text-weight-bold">
                  {{ props.row.type === 'Income' ? '+' : '−' }}{{ money(props.row.amount) }}
                </div>
              </div>
              <p v-if="props.row.note" class="muted q-mt-sm">{{ props.row.note }}</p>
            </q-card-section>
            <q-card-actions align="right">
              <q-btn flat size="sm" color="primary" :label="t('common.edit')" @click="open(props.row)" />
              <q-btn flat size="sm" color="negative" :label="t('common.delete')" @click="formError = ''; deleting = props.row" />
            </q-card-actions>
          </q-card>
        </div>
      </template>
      <template #body-cell-type="props">
        <q-td :props="props">
          <q-badge rounded :color="props.row.type === 'Income' ? 'green-1' : 'red-1'"
            :text-color="props.row.type === 'Income' ? 'primary' : 'negative'" :label="typeName(props.row.type)" />
        </q-td>
      </template>
      <template #body-cell-amount="props">
        <q-td :props="props" :class="props.row.type === 'Income' ? 'income' : 'expense'">
          {{ props.row.type === 'Income' ? '+' : '−' }}{{ money(props.row.amount) }}
        </q-td>
      </template>
      <template #body-cell-note="props"><q-td :props="props" class="note">{{ props.value }}</q-td></template>
      <template #body-cell-actions="props">
        <q-td :props="props">
          <div class="row justify-end q-gutter-xs no-wrap">
            <q-btn outline size="sm" color="primary" :label="t('common.edit')" @click="open(props.row)" />
            <q-btn flat size="sm" color="negative" :label="t('common.delete')" @click="formError = ''; deleting = props.row" />
          </div>
        </q-td>
      </template>
    </q-table>
  </q-card>

  <q-dialog v-model="dialog" :persistent="busy">
    <q-card class="dialog">
      <q-card-section><h2>{{ editId === null ? t('ledger.add') : t('ledger.edit') }}</h2></q-card-section>
      <q-card-section>
        <q-form class="q-gutter-y-md" @submit="save">
          <q-banner v-if="formError" rounded role="alert" class="bg-red-1 text-negative">{{ formError }}</q-banner>
          <q-select v-model="form.categoryId" outlined :label="t('category.label')" :options="categoryOptions" emit-value map-options
            data-testid="categoryId" :rules="[v => !!v || t('category.required')]" />
          <q-input v-model="form.amount" outlined :label="t('ledger.amount')" :aria-label="t('ledger.amount')" name="amount" type="number"
            min="0.01" max="999999999999.99" step="0.01" lazy-rules
            :rules="[v => Number(v) >= 0.01 && Number(v) <= 999999999999.99 || t('common.amountRequired')]" />
          <q-input v-model="form.date" outlined :label="t('ledger.date')" :aria-label="t('ledger.date')" name="date" type="date" stack-label
            min="1000-01-01" max="9999-12-31" :rules="[v => !!v || t('common.dateRequired')]" />
          <q-input v-model="form.note" outlined :label="t('ledger.note')" :aria-label="t('ledger.note')" name="note" type="textarea" maxlength="500" />
          <div class="row justify-end q-gutter-sm">
            <q-btn flat :label="t('common.cancel')" :disable="busy" @click="dialog = false" />
            <q-btn unelevated color="primary" :label="t('common.save')" type="submit" :loading="busy" />
          </div>
        </q-form>
      </q-card-section>
    </q-card>
  </q-dialog>

  <q-dialog :model-value="!!deleting" :persistent="busy" @update:model-value="value => { if (!value && !busy) deleting = null }">
    <q-card class="dialog">
      <q-card-section>
        <h2>{{t('ledger.delete')}}</h2>
        <p class="q-mt-md">{{t('common.confirm')}} {{ deleting?.categoryName }} · {{ money(deleting?.amount ?? 0) }}</p>
        <q-banner v-if="formError" rounded role="alert" class="bg-red-1 text-negative q-mt-md">{{ formError }}</q-banner>
      </q-card-section>
      <q-card-actions align="right">
        <q-btn flat :label="t('common.cancel')" :disable="busy" @click="deleting = null" />
        <q-btn unelevated color="negative" :label="t('common.confirmDelete')" :loading="busy" @click="remove" />
      </q-card-actions>
    </q-card>
  </q-dialog>
</template>



