<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { matAdd, matFilterList, matArrowUpward, matClose, matSave, matDelete, matSearch, matRestartAlt, matCalendarToday, matReceiptLong, matArrowDropDown, matCheck } from '@quasar/extras/material-icons'
import { transactionsDashboard, transactionsCreate, transactionsDelete, transactionsPage, transactionsUpdate } from '../api/generated/sdk.gen'
import type { CategoryResponse, SummaryResponse, TransactionResponse, TransactionsPageData, TransactionType } from '../api/generated/types.gen'
import { categoryIcon, categoryTone } from '../categoryIcons'
import { apiErrorDetails, errorMessage, remainingErrorMessage, type FieldErrors } from '../api/errors'
import { useLocaleStore } from '../stores/locale'
import { useAuthStore } from '../stores/auth'
const locale = useLocaleStore()
const auth = useAuthStore()
const t = locale.t
const categories = ref<CategoryResponse[]>([])
const rows = ref<TransactionResponse[]>([])
const summary = ref<SummaryResponse | null>(null)
const loading = ref(true), busy = ref(false), dialog = ref(false), filterOpen = ref(false), picker = ref(false)
const pickerMode = ref<'record' | 'filter'>('record')
const error = ref(''), formError = ref('')
const fieldErrors = ref<FieldErrors>({})
const deleting = ref<TransactionResponse | null>(null)
const editId = ref<number | string | null>(null)
const scrollArea = ref<HTMLElement | null>(null)
const scrollTop = ref(0), hasMore = ref(false), pageSize = 20
const filters = ref({ from: '', to: '', categoryId: '', type: '' })
const applied = ref({ ...filters.value })
const dateRange = ref<{ from: string; to: string } | string | null>(null)
const dateToday = (days = 0) => {
  const date = new Date(); date.setDate(date.getDate() - days)
  return [date.getFullYear(), String(date.getMonth() + 1).padStart(2, '0'), String(date.getDate()).padStart(2, '0')].join('-')
}
const form = ref({ categoryId: '', amount: '', date: dateToday(), time: '', note: '' })
const currency = computed(() => new Intl.NumberFormat(locale.locale, { minimumFractionDigits: 2, maximumFractionDigits: 2 }))
const money = (value: number | string) => currency.value.format(Number(value))
const typeName = (type: TransactionType) => type === 'Income' ? t('ledger.income') : t('ledger.expense')
const selected = computed(() => categories.value.find(category => String(category.id) === form.value.categoryId))
const filterCategoryLabel = computed(() => categories.value.find(category => String(category.id) === filters.value.categoryId)?.name ?? t('ledger.allCategories'))
const pickerOptions = computed(() => {
  const options = categories.value
    .filter(category => pickerMode.value === 'record' || category.type === filters.value.type)
    .map(category => ({ label: `${category.name}（${typeName(category.type)}）`, value: String(category.id), icon: category.icon }))
  return pickerMode.value === 'filter'
    ? [{ label: t('ledger.allCategories'), value: '', icon: 'category' }, ...options]
    : options
})
const pickerValue = computed(() => pickerMode.value === 'filter' ? filters.value.categoryId : form.value.categoryId)
function openPicker(mode: 'record' | 'filter') {
  pickerMode.value = mode
  picker.value = true
}
function selectCategory(value: string) {
  if (pickerMode.value === 'filter') filters.value.categoryId = value
  else { form.value.categoryId = value; delete fieldErrors.value.categoryId }
  picker.value = false
}
const filterTypeOptions = computed(() => [{ label: t('ledger.all'), value: '' }, { label: t('ledger.income'), value: 'Income' }, { label: t('ledger.expense'), value: 'Expense' }])
const hasActivity = computed(() => Number(summary.value?.income ?? 0) + Number(summary.value?.expense ?? 0) > 0)
const incomeShare = computed(() => { const total = Number(summary.value?.income) + Number(summary.value?.expense); return total ? Number(summary.value?.income) / total * 100 : 0 })
const metrics = computed(() => summary.value ? [
  { key: 'balance', label: t('ledger.balance'), value: summary.value.balance, share: incomeShare.value },
  { key: 'income', label: t('ledger.income'), value: summary.value.income, share: incomeShare.value },
  { key: 'expense', label: t('ledger.expense'), value: summary.value.expense, share: Number(summary.value.income) + Number(summary.value.expense) ? 100 - incomeShare.value : 0 },
] : [])
const groups = computed(() => { const result: { date: string; rows: TransactionResponse[] }[] = []; for (const row of rows.value) { const last = result.at(-1); if (last?.date === row.date) last.rows.push(row); else result.push({ date: row.date, rows: [row] }) } return result })
const dateLabel = computed(() => filters.value.from ? `${filters.value.from} – ${filters.value.to || filters.value.from}` : t('ledger.range'))
const generation = ref(0)
let sequence = 0
function query(): TransactionsPageData['query'] { const f = applied.value; return { From: f.from || undefined, To: f.to || undefined, CategoryId: f.categoryId ? Number(f.categoryId) : undefined, Type: f.type ? f.type as TransactionType : undefined } }
function setRange(value: string | { from: string; to: string } | null) { dateRange.value = value; filters.value.from = typeof value === 'string' ? value : value?.from ?? ''; filters.value.to = typeof value === 'string' ? value : value?.to ?? '' }
function quick(days: number) { setRange({ from: dateToday(days - 1), to: dateToday() }) }
function top() { scrollArea.value?.scrollTo({ top: 0, behavior: 'smooth' }) }
function scroll() { scrollTop.value = scrollArea.value?.scrollTop ?? 0; if (scrollTop.value > 0) filterOpen.value = false }
async function load() {
  const id = ++sequence; generation.value = id; error.value = ''; loading.value = true; hasMore.value = false; rows.value = []; categories.value = []; summary.value = null; scrollArea.value?.scrollTo(0, 0)
  try {
    const data = auth.takeInitialLedger() ?? (await transactionsDashboard({ query: { ...query(), size: pageSize }, throwOnError: true })).data
    if (id !== sequence) return
    categories.value = data.categories; rows.value = data.page.items; hasMore.value = data.page.hasMore; summary.value = data.summary
  } catch (e) { if (id === sequence) error.value = errorMessage(e) }
  finally { if (id === sequence) loading.value = false }
}
async function more(_index: number, done: (stop?: boolean) => void) {
  if (!hasMore.value || loading.value) { done(!hasMore.value); return }
  const id = sequence
  try { const {data} = await transactionsPage({ query: { ...query(), size: pageSize, offset: rows.value.length }, throwOnError: true }); if (id !== sequence) { done(true); return }; rows.value.push(...data.items); hasMore.value = data.hasMore; done(!hasMore.value) }
  catch (e) { if (id === sequence) { error.value = errorMessage(e); rows.value = []; categories.value = []; summary.value = null; hasMore.value = false }; done(true) }
}
function search() { applied.value = { ...filters.value }; filterOpen.value = false; void load() }
function reset() { filters.value = { from: '', to: '', categoryId: '', type: '' }; dateRange.value = null; search() }
function open(row?: TransactionResponse) {
  formError.value = ''; fieldErrors.value = {}; editId.value = row?.id ?? null
  form.value = row ? {categoryId: String(row.categoryId), amount: String(row.amount), date: row.date, time: row.time?.slice(0,5) ?? '', note: row.note ?? ''} : {categoryId: '', amount: '', date: dateToday(), time: new Date().toTimeString().slice(0,5), note: ''}
  dialog.value = true
}
async function save() {
  formError.value = ''; fieldErrors.value = {}; busy.value = true
  const body = { categoryId: Number(form.value.categoryId), amount: Number(form.value.amount), date: form.value.date, time: form.value.time ? `${form.value.time}:00` : null, note: form.value.note || null }
  try { if (editId.value === null) await transactionsCreate({body, throwOnError: true}); else await transactionsUpdate({path: {id: Number(editId.value)},body,throwOnError:true}); dialog.value = false; await load() }
  catch(e) {
    const details = apiErrorDetails(e)
    fieldErrors.value = details.fields
    formError.value = remainingErrorMessage(details, ['categoryId', 'amount', 'date', 'time', 'note'])
  } finally { busy.value = false }
}
function askDelete() { deleting.value = rows.value.find(row => row.id === editId.value) ?? null; dialog.value = false; formError.value = '' }
async function remove() { if (!deleting.value) return; busy.value = true; try { await transactionsDelete({path:{id:Number(deleting.value.id)},throwOnError:true}); deleting.value = null; await load() } catch(e) {formError.value = errorMessage(e)} finally {busy.value = false} }
onMounted(load)
</script>

<template>
  <section class="ledger-screen">
    <header class="ledger-heading"><h1>{{t('nav.ledger')}}</h1></header>
    <div v-if="summary !== null && !error" class="ledger-metrics" aria-label="收支統計">
      <q-card v-for="metric in metrics" :key="metric.key" flat bordered class="metric" :class="metric.key">
        <q-card-section class="metric-body">
          <div class="metric-value">
            <small class="metric-label">{{metric.label}}</small>
            <strong :data-testid="metric.key">{{money(metric.value)}}</strong>
          </div>
          <div class="metric-chart">
            <span class="ratio-pie" :class="{ 'is-empty': !hasActivity }"
              :style="{'--ratio': `${metric.share}%`}" aria-hidden="true"/>
            <small class="metric-percent">{{Math.round(metric.share)}}%</small>
          </div>
        </q-card-section>
      </q-card>
    </div>
    <q-banner v-if="error" class="bg-red-1 text-negative" role="alert">{{error}}<template #action><q-btn flat round :icon="matRestartAlt" :aria-label="t('connection.retry')" @click="load"/></template></q-banner>
    <div class="records-heading"><h2>{{t('ledger.records')}}<template v-if="!loading && !error"> · {{rows.length}}</template></h2><div class="records-actions">
      <q-btn round :color="filterOpen?'primary':'grey-7'" :flat="!filterOpen" :icon="matFilterList" :aria-label="t('ledger.filter')" :aria-expanded="filterOpen" @click="filterOpen=!filterOpen"><q-tooltip>{{t('ledger.filter')}}</q-tooltip></q-btn>
      <q-btn round unelevated color="primary" :icon="matAdd" :aria-label="t('ledger.add')" :disable="loading || !categories.length" @click="open()"><q-tooltip>{{t('ledger.add')}}</q-tooltip></q-btn>
    </div></div>
    <q-slide-transition><q-card v-show="filterOpen" flat bordered class="panel filter-panel"><q-card-section class="filter-body">
      <q-form @submit="search" class="filter-form">
        <q-btn class="filter-date" outline color="primary" :icon="matCalendarToday" :label="dateLabel"><q-popup-proxy><div class="q-pa-sm bg-white"><q-date :model-value="dateRange" range mask="YYYY-MM-DD" @update:model-value="setRange"/><div class="row justify-around q-mt-sm"><q-btn v-for="days in [1,7,30,180]" :key="days" dense flat :label="t(days===1?'ledger.today':`ledger.days${days}`)" @click="quick(days)" v-close-popup/></div></div></q-popup-proxy></q-btn>
        <div class="filter-fields">
          <div>
            <q-select v-model="filters.type" outlined dense behavior="menu" :label="t('ledger.type')" :options="filterTypeOptions" popup-content-class="filter-type-popup" emit-value map-options data-testid="filterType" @update:model-value="filters.categoryId=''"/>
          </div>
          <button type="button" class="filter-category-field" :disabled="!filters.type" data-testid="filterCategory"
            aria-haspopup="dialog" :aria-expanded="picker && pickerMode === 'filter'" @click="openPicker('filter')">
            <span class="filter-category-text"><small>{{t('category.label')}}</small><span>{{filterCategoryLabel}}</span></span>
            <q-icon :name="matArrowDropDown" size="24px"/>
          </button></div>
        <div class="filter-actions"><q-btn round flat :icon="matRestartAlt" :aria-label="t('ledger.clear')" @click="reset"><q-tooltip>{{t('ledger.clear')}}</q-tooltip></q-btn><q-btn round color="primary" :icon="matSearch" :aria-label="t('ledger.query')" type="submit"><q-tooltip>{{t('ledger.query')}}</q-tooltip></q-btn></div>
      </q-form>
    </q-card-section></q-card></q-slide-transition>
    <div class="records-wrap"><div ref="scrollArea" class="records-scroll" data-testid="records-scroll" @scroll="scroll">
      <div v-if="loading" class="text-center q-pa-md" role="status"><q-spinner/> {{t('common.loading')}}</div>
      <div v-else-if="!error && !rows.length" class="ledger-empty"><div class="empty-symbol"><q-icon :name="matReceiptLong" size="30px"/></div><p>{{t('ledger.empty')}}</p><q-btn v-if="!categories.length" :icon="matAdd" :aria-label="t('category.create')" :to="{name:'categories'}" round flat color="primary"><q-tooltip>{{t('category.create')}}</q-tooltip></q-btn></div>
      <q-infinite-scroll v-else-if="!error" :key="generation" :scroll-target="scrollArea || undefined" :disable="!hasMore" :offset="120" @load="more">
        <div v-for="group in groups" :key="group.date"><div class="date-group"><span>{{group.date}}</span></div><q-list separator>
          <q-item v-for="row in group.rows" :key="row.id" clickable dense class="ledger-record" data-testid="transaction-row" @click="open(row)">
            <q-item-section avatar><span class="category-symbol" :class="categoryTone(row.categoryIcon)"><q-icon :name="categoryIcon(row.categoryIcon)" size="22px"/></span></q-item-section>
            <q-item-section><q-item-label lines="1">{{row.categoryName}}</q-item-label><q-item-label v-if="row.note" caption lines="1">{{row.note}}</q-item-label></q-item-section>
            <q-item-section side :class="row.type==='Income'?'income':'expense'"><strong>{{row.type==='Income'?'+':'−'}}{{money(row.amount)}}</strong></q-item-section>
          </q-item>
        </q-list></div><template #loading><div class="text-center q-pa-sm"><q-spinner/></div></template>
      </q-infinite-scroll>
    </div><q-btn v-if="scrollTop>100" round color="primary" class="records-top" :icon="matArrowUpward" :aria-label="t('ledger.top')" @click="top"><q-tooltip>{{t('ledger.top')}}</q-tooltip></q-btn></div>
  </section>
  <q-dialog v-model="dialog" :persistent="busy"><q-card class="dialog"><q-card-section><h2>{{editId===null?t('ledger.add'):t('ledger.edit')}}</h2></q-card-section><q-card-section>
    <q-form class="q-gutter-y-md" @submit="save"><q-banner v-if="formError" class="bg-red-1 text-negative" role="alert">{{formError}}</q-banner>
      <q-btn outline class="full-width" :icon="categoryIcon(selected?.icon ?? 'category')" :label="selected?.name ?? t('category.label')" data-testid="categoryId" @click="openPicker('record')"/>
      <p v-if="fieldErrors.categoryId?.length" class="text-negative field-error-text" role="alert">{{fieldErrors.categoryId.join('\n')}}</p>
      <q-input v-model="form.amount" outlined :label="t('ledger.amount')" name="amount" type="number" min="0.01" max="999999999999.99" step="0.01" :rules="[v=>Number(v)>=0.01||t('common.amountRequired')]"
        hide-bottom-space :error="!!fieldErrors.amount?.length" :error-message="fieldErrors.amount?.join('\n')" @update:model-value="delete fieldErrors.amount"/>
      <div class="row q-col-gutter-sm"><q-input class="col-7" v-model="form.date" outlined :label="t('ledger.date')" name="date" type="date" stack-label :rules="[v=>!!v||t('common.dateRequired')]"
        hide-bottom-space :error="!!fieldErrors.date?.length" :error-message="fieldErrors.date?.join('\n')" @update:model-value="delete fieldErrors.date"/><q-input class="col-5" v-model="form.time" outlined :label="t('ledger.time')" type="time" stack-label
        hide-bottom-space :error="!!fieldErrors.time?.length" :error-message="fieldErrors.time?.join('\n')" @update:model-value="delete fieldErrors.time"/></div>
      <q-input v-model="form.note" outlined :label="t('ledger.note')" name="note" type="textarea" maxlength="500"
        hide-bottom-space :error="!!fieldErrors.note?.length" :error-message="fieldErrors.note?.join('\n')" @update:model-value="delete fieldErrors.note"/>
      <div class="row justify-end q-gutter-sm"><q-btn v-if="editId!==null" round flat color="negative" :icon="matDelete" :aria-label="t('common.delete')" @click="askDelete"/><q-btn round flat :icon="matClose" :aria-label="t('common.cancel')" @click="dialog=false"/><q-btn round color="primary" type="submit" :icon="matSave" :aria-label="t('common.save')" :disable="!selected" :loading="busy"/></div>
    </q-form></q-card-section></q-card></q-dialog>
  <q-dialog v-model="picker">
    <q-card class="dialog category-picker" data-testid="category-picker">
      <q-card-section class="category-picker-heading">
        <h2>{{t('category.label')}}</h2>
        <q-btn round flat dense :icon="matClose" :aria-label="t('common.cancel')" @click="picker=false"/>
      </q-card-section>
      <q-separator/>
      <q-card-section class="category-picker-body">
        <q-list class="category-picker-list" role="listbox" :aria-label="t('category.label')">
          <q-item v-for="option in pickerOptions" :key="option.value" clickable role="option"
            :aria-label="option.label" :aria-selected="option.value === pickerValue"
            :class="{ 'category-picker-selected': option.value === pickerValue }" @click="selectCategory(option.value)">
            <q-item-section avatar>
              <span class="category-symbol" :class="categoryTone(option.icon)"><q-icon :name="categoryIcon(option.icon)" size="22px"/></span>
            </q-item-section>
            <q-item-section>{{option.label}}</q-item-section>
            <q-item-section side v-if="option.value === pickerValue"><q-icon :name="matCheck" color="primary" size="20px"/></q-item-section>
          </q-item>
        </q-list>
      </q-card-section>
    </q-card>
  </q-dialog>
  <q-dialog :model-value="!!deleting" :persistent="busy" @update:model-value="value=>{if(!value&&!busy)deleting=null}"><q-card class="dialog"><q-card-section><h2>{{t('ledger.delete')}}</h2><p>{{t('common.confirm')}} {{deleting?.categoryName}}</p><q-banner v-if="formError" class="bg-red-1 text-negative">{{formError}}</q-banner></q-card-section><q-card-actions align="right"><q-btn round flat :icon="matClose" :aria-label="t('common.cancel')" @click="deleting=null"/><q-btn round color="negative" :icon="matDelete" :aria-label="t('common.confirmDelete')" :loading="busy" @click="remove"/></q-card-actions></q-card></q-dialog>
</template>
