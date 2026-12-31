<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { matAdd, matFilterList, matArrowUpward, matClose, matSave, matDelete, matSearch, matRestartAlt, matCalendarToday } from '@quasar/extras/material-icons'
import { categoriesGetAll, transactionsCreate, transactionsDelete, transactionsPage, transactionsSummary, transactionsUpdate } from '../api/generated/sdk.gen'
import type { CategoryResponse, SummaryResponse, TransactionResponse, TransactionsPageData, TransactionType } from '../api/generated/types.gen'
import { categoryIcon } from '../categoryIcons'
import { errorMessage } from '../api/errors'
import { useLocaleStore } from '../stores/locale'
const locale = useLocaleStore()
const t = locale.t
const categories = ref<CategoryResponse[]>([])
const rows = ref<TransactionResponse[]>([])
const summary = ref<SummaryResponse | null>(null)
const loading = ref(true), busy = ref(false), dialog = ref(false), filterOpen = ref(false), picker = ref(false)
const error = ref(''), formError = ref('')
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
const filterCategoryOptions = computed(() => [{ label: t('ledger.allCategories'), value: '' }, ...categories.value.filter(category => category.type === filters.value.type).map(category => ({ label: `${category.name}（${typeName(category.type)}）`, value: String(category.id), icon: category.icon }))])
const filterTypeOptions = computed(() => [{ label: t('ledger.all'), value: '' }, { label: t('ledger.income'), value: 'Income' }, { label: t('ledger.expense'), value: 'Expense' }])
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
    const [a, b, c] = await Promise.all([categoriesGetAll({ throwOnError: true }), transactionsPage({ query: { ...query(), size: pageSize, offset: 0 }, throwOnError: true }), transactionsSummary({ query: query(), throwOnError: true })])
    if (id !== sequence) return
    categories.value = a.data; rows.value = b.data.items; hasMore.value = b.data.hasMore; summary.value = c.data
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
  formError.value = ''; editId.value = row?.id ?? null
  form.value = row ? {categoryId: String(row.categoryId), amount: String(row.amount), date: row.date, time: row.time?.slice(0,5) ?? '', note: row.note ?? ''} : {categoryId: '', amount: '', date: dateToday(), time: new Date().toTimeString().slice(0,5), note: ''}
  dialog.value = true
}
async function save() {
  formError.value = ''; busy.value = true
  const body = { categoryId: Number(form.value.categoryId), amount: Number(form.value.amount), date: form.value.date, time: form.value.time ? `${form.value.time}:00` : null, note: form.value.note || null }
  try { if (editId.value === null) await transactionsCreate({body, throwOnError: true}); else await transactionsUpdate({path: {id: Number(editId.value)},body,throwOnError:true}); dialog.value = false; await load() }
  catch(e) { formError.value = errorMessage(e) } finally { busy.value = false }
}
function askDelete() { deleting.value = rows.value.find(row => row.id === editId.value) ?? null; dialog.value = false; formError.value = '' }
async function remove() { if (!deleting.value) return; busy.value = true; try { await transactionsDelete({path:{id:Number(deleting.value.id)},throwOnError:true}); deleting.value = null; await load() } catch(e) {formError.value = errorMessage(e)} finally {busy.value = false} }
onMounted(load)
</script>

<template>
  <section class="ledger-screen">
    <header class="row items-center justify-between q-mb-sm"><h1>{{t('nav.ledger')}}</h1></header>
    <div v-if="summary !== null && !error" class="row q-col-gutter-sm q-mb-sm" aria-label="收支統計">
      <div v-for="metric in metrics" :key="metric.key" class="col-4"><q-card flat bordered class="metric" :class="metric.key"><q-card-section>
        <small>{{metric.label}}</small><strong :data-testid="metric.key">{{money(metric.value)}}</strong>
        <div class="row items-center q-gutter-xs q-mt-xs"><span class="ratio-pie" :style="{'--ratio': `${metric.share}%`, '--pie-a': metric.key==='expense'?'#d98980':'#50b28b', '--pie-b': metric.key==='expense'?'#50b28b':'#d98980'}"/><small>{{Math.round(metric.share)}}%</small></div>
      </q-card-section></q-card></div>
    </div>
    <q-banner v-if="error" class="bg-red-1 text-negative" role="alert">{{error}}<template #action><q-btn flat round :icon="matRestartAlt" :aria-label="t('connection.retry')" @click="load"/></template></q-banner>
    <div class="row items-center justify-between q-mb-sm"><h2>{{t('ledger.records')}}<template v-if="!loading && !error"> · {{rows.length}}</template></h2><div class="row q-gutter-sm">
      <q-btn round :color="filterOpen?'primary':'grey-7'" :flat="!filterOpen" :icon="matFilterList" :aria-label="t('ledger.filter')" :aria-expanded="filterOpen" @click="filterOpen=!filterOpen"><q-tooltip>{{t('ledger.filter')}}</q-tooltip></q-btn>
      <q-btn round unelevated color="primary" :icon="matAdd" :aria-label="t('ledger.add')" :disable="loading || !categories.length" @click="open()"><q-tooltip>{{t('ledger.add')}}</q-tooltip></q-btn>
    </div></div>
    <q-slide-transition><q-card v-show="filterOpen" flat bordered class="panel q-mb-sm"><q-card-section>
      <q-form @submit="search" class="q-gutter-sm">
        <q-btn outline color="primary" :icon="matCalendarToday" :label="dateLabel"><q-popup-proxy><div class="q-pa-sm bg-white"><q-date :model-value="dateRange" range mask="YYYY-MM-DD" @update:model-value="setRange"/><div class="row justify-around q-mt-sm"><q-btn v-for="days in [1,7,30,180]" :key="days" dense flat :label="t(days===1?'ledger.today':`ledger.days${days}`)" @click="quick(days)" v-close-popup/></div></div></q-popup-proxy></q-btn>
        <div class="row q-col-gutter-sm"><div class="col-6"><q-select v-model="filters.type" outlined dense :label="t('ledger.type')" :options="filterTypeOptions" emit-value map-options data-testid="filterType" @update:model-value="filters.categoryId=''"/></div>
        <div class="col-6"><q-select v-model="filters.categoryId" outlined dense :label="t('category.label')" :options="filterCategoryOptions" behavior="dialog" :disable="!filters.type" emit-value map-options data-testid="filterCategory"><template #option="scope"><q-item v-bind="scope.itemProps"><q-item-section avatar><q-icon :name="categoryIcon(scope.opt.icon ?? 'category')"/></q-item-section><q-item-section>{{scope.opt.label}}</q-item-section></q-item></template></q-select></div></div>
        <div class="row justify-end q-gutter-sm"><q-btn round flat :icon="matRestartAlt" :aria-label="t('ledger.clear')" @click="reset"><q-tooltip>{{t('ledger.clear')}}</q-tooltip></q-btn><q-btn round color="primary" :icon="matSearch" :aria-label="t('ledger.query')" type="submit"><q-tooltip>{{t('ledger.query')}}</q-tooltip></q-btn></div>
      </q-form>
    </q-card-section></q-card></q-slide-transition>
    <div class="records-wrap"><div ref="scrollArea" class="records-scroll" data-testid="records-scroll" @scroll="scroll">
      <div v-if="loading" class="text-center q-pa-md" role="status"><q-spinner/> {{t('common.loading')}}</div>
      <div v-else-if="!error && !rows.length" class="text-center muted q-pa-md"><p>{{t('ledger.empty')}}</p><q-btn v-if="!categories.length" :icon="matAdd" :aria-label="t('category.create')" :to="{name:'categories'}" round flat color="primary"><q-tooltip>{{t('category.create')}}</q-tooltip></q-btn></div>
      <q-infinite-scroll v-else-if="!error" :key="generation" :scroll-target="scrollArea || undefined" :disable="!hasMore" :offset="120" @load="more">
        <div v-for="group in groups" :key="group.date"><div class="date-group">{{group.date}}</div><q-list separator>
          <q-item v-for="row in group.rows" :key="row.id" clickable dense class="ledger-record" data-testid="transaction-row" @click="open(row)">
            <q-item-section avatar><q-icon :name="categoryIcon(row.categoryIcon)" size="24px"/></q-item-section>
            <q-item-section><q-item-label lines="1">{{row.categoryName}}</q-item-label><q-item-label v-if="row.note" caption lines="1">{{row.note}}</q-item-label></q-item-section>
            <q-item-section side :class="row.type==='Income'?'income':'expense'"><strong>{{row.type==='Income'?'+':'−'}}{{money(row.amount)}}</strong></q-item-section>
          </q-item>
        </q-list></div><template #loading><div class="text-center q-pa-sm"><q-spinner/></div></template>
      </q-infinite-scroll>
    </div><q-btn v-if="scrollTop>100" round color="primary" class="records-top" :icon="matArrowUpward" :aria-label="t('ledger.top')" @click="top"><q-tooltip>{{t('ledger.top')}}</q-tooltip></q-btn></div>
  </section>
  <q-dialog v-model="dialog" :persistent="busy"><q-card class="dialog"><q-card-section><h2>{{editId===null?t('ledger.add'):t('ledger.edit')}}</h2></q-card-section><q-card-section>
    <q-form class="q-gutter-y-md" @submit="save"><q-banner v-if="formError" class="bg-red-1 text-negative" role="alert">{{formError}}</q-banner>
      <q-btn outline class="full-width" :icon="categoryIcon(selected?.icon ?? 'category')" :label="selected?.name ?? t('category.label')" data-testid="categoryId" @click="picker=true"/>
      <q-input v-model="form.amount" outlined :label="t('ledger.amount')" name="amount" type="number" min="0.01" max="999999999999.99" step="0.01" :rules="[v=>Number(v)>=0.01||t('common.amountRequired')]"/>
      <div class="row q-col-gutter-sm"><q-input class="col-7" v-model="form.date" outlined :label="t('ledger.date')" name="date" type="date" stack-label :rules="[v=>!!v||t('common.dateRequired')]"/><q-input class="col-5" v-model="form.time" outlined :label="t('ledger.time')" type="time" stack-label/></div>
      <q-input v-model="form.note" outlined :label="t('ledger.note')" name="note" type="textarea" maxlength="500"/>
      <div class="row justify-end q-gutter-sm"><q-btn v-if="editId!==null" round flat color="negative" :icon="matDelete" :aria-label="t('common.delete')" @click="askDelete"/><q-btn round flat :icon="matClose" :aria-label="t('common.cancel')" @click="dialog=false"/><q-btn round color="primary" type="submit" :icon="matSave" :aria-label="t('common.save')" :disable="!selected" :loading="busy"/></div>
    </q-form></q-card-section></q-card></q-dialog>
  <q-dialog v-model="picker"><q-card class="dialog"><q-card-section><h2>{{t('category.label')}}</h2></q-card-section><q-list separator><q-item v-for="category in categories" :key="category.id" clickable role="option" :aria-label="`${category.name}（${typeName(category.type)}）`" @click="form.categoryId=String(category.id);picker=false"><q-item-section avatar><q-icon :name="categoryIcon(category.icon)"/></q-item-section><q-item-section>{{category.name}}（{{typeName(category.type)}}）</q-item-section></q-item></q-list></q-card></q-dialog>
  <q-dialog :model-value="!!deleting" :persistent="busy" @update:model-value="value=>{if(!value&&!busy)deleting=null}"><q-card class="dialog"><q-card-section><h2>{{t('ledger.delete')}}</h2><p>{{t('common.confirm')}} {{deleting?.categoryName}}</p><q-banner v-if="formError" class="bg-red-1 text-negative">{{formError}}</q-banner></q-card-section><q-card-actions align="right"><q-btn round flat :icon="matClose" :aria-label="t('common.cancel')" @click="deleting=null"/><q-btn round color="negative" :icon="matDelete" :aria-label="t('common.confirmDelete')" :loading="busy" @click="remove"/></q-card-actions></q-card></q-dialog>
</template>
