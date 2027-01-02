import axios from 'axios'
import { useLocaleStore } from '../stores/locale'

type Translate = (key: string) => string
export type FieldErrors = Record<string, string[]>
export type ApiErrorDetails = { messages: string[]; fields: FieldErrors }

const identityKeys: Record<string, string> = {
  PasswordTooShort: 'auth.passwordMin',
  PasswordRequiresUpper: 'auth.passwordUpper',
  PasswordRequiresLower: 'auth.passwordLower',
  PasswordRequiresDigit: 'auth.passwordDigit',
  PasswordRequiresNonAlphanumeric: 'auth.passwordSymbol',
  PasswordRequiresUniqueChars: 'auth.passwordUnique',
  PasswordMismatch: 'auth.currentPasswordWrong',
  InvalidEmail: 'auth.emailInvalid',
  InvalidUserName: 'auth.emailInvalid',
  DuplicateEmail: 'auth.emailDuplicate',
  DuplicateUserName: 'auth.emailDuplicate',
}

const messageKeys: Record<string, [string, string?]> = {
  'Forbidden': ['error.forbidden'],
  'Unauthorized': ['error.unauthorized'],
  'Too Many Requests': ['error.rateLimit'],
  'Required request header is missing.': ['error.csrf'],
  'Invalid credentials.': ['auth.invalidCredentials', 'password'],
  'Email is already registered.': ['auth.emailDuplicate', 'email'],
  'Enter a valid email address.': ['auth.emailInvalid', 'email'],
  'Category name must not be blank.': ['category.nameRequired', 'name'],
  'A category with the same name and type already exists.': ['error.categoryDuplicate', 'name'],
  'Category already exists.': ['error.categoryDuplicate', 'name'],
  'Category type is immutable. Create a category of the other type.': ['error.categoryTypeImmutable', 'type'],
  'Category type is immutable.': ['error.categoryTypeImmutable', 'type'],
  'The category is used by transactions.': ['error.categoryInUse'],
  'Category does not exist.': ['error.categoryMissing', 'categoryId'],
  'Amount must have at most two decimal places.': ['error.amountPrecision', 'amount'],
  'Date must be between 1000-01-01 and 9999-12-31.': ['error.dateRange', 'date'],
  'Dates must be at least 1000-01-01.': ['error.dateRange'],
  'From must be on or before To.': ['error.dateOrder'],
  'Expected CSV columns Date,Type,Category,Amount,Note[,Time,Icon].': ['error.csvHeader'],
  'Invalid CSV row or more than 5000 rows.': ['error.csvRows'],
  'Invalid time.': ['error.csvTime'],
  'Invalid CSV quoting.': ['error.csvQuoting'],
  'Import could not be saved. No records were imported.': ['error.csvConflict'],
  'Unsupported language.': ['error.unsupportedLanguage'],
}

const fieldLabels: Record<string, string> = {
  email: 'auth.email', password: 'auth.password', currentPassword: 'account.currentPassword',
  newPassword: 'account.newPassword', name: 'category.name', type: 'ledger.type',
  categoryId: 'category.label', icon: 'category.icon', amount: 'ledger.amount',
  date: 'ledger.date', from: 'ledger.from', to: 'ledger.to', time: 'ledger.time',
  note: 'ledger.note', locale: 'nav.language', csv: 'account.import',
}

function plainMessage(value: unknown): string | undefined {
  if (typeof value !== 'string') return undefined
  const message = value.trim()
  return message && message.length <= 500 && !message.startsWith('<') ? message : undefined
}

function fieldName(value: string): string {
  const name = value.split('.').at(-1) ?? ''
  return name ? name[0].toLowerCase() + name.slice(1) : ''
}

function modelMessage(field: string, message: string, t: Translate): string {
  const known = Object.hasOwn(messageKeys, message) ? messageKeys[message] : undefined
  if (known) return t(known[0])
  if (field === 'email') return t(/required/i.test(message) ? 'auth.emailRequired' : 'auth.emailInvalid')
  if (field === 'amount') return t('error.amountRange')
  if (field === 'categoryId') return t('error.categoryMissing')
  const label = Object.hasOwn(fieldLabels, field) ? t(fieldLabels[field]) : field
  if (/required/i.test(message)) return t('error.fieldRequired').replace('{field}', label)
  const min = message.match(/minimum length of (\d+)/i)?.[1]
  const max = message.match(/maximum length of (\d+)/i)?.[1]
  if (field === 'password' || field === 'newPassword' || field === 'currentPassword') {
    if (min && max) return `${t('auth.passwordMin').replace('{count}', min)}\n${t('auth.passwordMax').replace('{count}', max)}`
    if (max) return t('auth.passwordMax').replace('{count}', max)
  }
  if (max) return t('error.fieldMax').replace('{field}', label).replace('{count}', max)
  return label ? t('error.fieldInvalid').replace('{field}', label) : message
}

function fallbackMessage(status: number | undefined, t: Translate): string {
  if (status === 401) return t('error.unauthorized')
  if (status === 403) return t('error.forbidden')
  if (status === 404) return t('error.notFound')
  if (status === 409) return t('error.conflict')
  if (status === 429) return t('error.rateLimit')
  if (status === 400 || status === 422) return t('error.invalid')
  if (status === undefined) return t('error.network')
  return t('error.generic')
}

export function apiErrorDetails(error: unknown, passwordField = 'password'): ApiErrorDetails {
  const { t } = useLocaleStore()
  const result: ApiErrorDetails = { messages: [], fields: Object.create(null) }
  const add = (message: string, field?: string) => {
    const target = field ? (result.fields[field] ??= []) : result.messages
    if (!target.includes(message)) target.push(message)
  }
  const addMessage = (message: string) => {
    const known = Object.hasOwn(messageKeys, message) ? messageKeys[message] : undefined
    const csvRow = message.match(/^Invalid CSV data on row (\d+)\.$/)
    if (known) add(t(known[0]), known[1])
    else if (csvRow) add(t('error.csvRow').replace('{count}', csvRow[1]))
    else add(message)
  }

  if (!axios.isAxiosError(error)) {
    add(t('error.generic'))
    return result
  }
  const status = error.response?.status
  // Only expose application validation and other client errors, never server exception details.
  if (status !== undefined && status >= 400 && status < 500) {
    const data: unknown = error.response?.data
    if (typeof data === 'string') {
      const message = plainMessage(data)
      if (message) addMessage(message)
    } else if (data && typeof data === 'object') {
      const body = data as { errors?: unknown; detail?: unknown; message?: unknown }
      if (Array.isArray(body.errors)) {
        for (const item of body.errors) {
          if (!item || typeof item !== 'object') continue
          const entry = item as { code?: unknown; description?: unknown }
          const code = typeof entry.code === 'string' ? entry.code : undefined
          const description = plainMessage(entry.description)
          const key = code && Object.hasOwn(identityKeys, code) ? identityKeys[code] : undefined
          if (key && code) {
            const field = code === 'PasswordMismatch' ? 'currentPassword' : code.startsWith('Password') ? passwordField : 'email'
            const count = description?.match(/\d+/)?.[0]
            const message = t(key)
            const translated = count ? message.replace('{count}', count) : message
            add(translated.includes('{count}') ? (description ?? t('auth.passwordHint')) : translated, field)
          } else {
            if (description) addMessage(description)
          }
        }
      } else if (body.errors && typeof body.errors === 'object') {
        for (const [key, values] of Object.entries(body.errors)) {
          const field = fieldName(key)
          if (!Array.isArray(values)) continue
          for (const value of values) {
            const message = plainMessage(value)
            if (message) add(modelMessage(field, message, t), field || undefined)
          }
        }
      } else {
        const message = plainMessage(body.message) ?? plainMessage(body.detail)
        if (message) addMessage(message)
      }
    }
  }
  if (!result.messages.length && !Object.keys(result.fields).length) add(fallbackMessage(status, t))
  return result
}

export function errorMessage(error: unknown): string {
  return remainingErrorMessage(apiErrorDetails(error), [])
}

export function remainingErrorMessage(details: ApiErrorDetails, inlineFields: string[]): string {
  return [...details.messages, ...Object.entries(details.fields)
    .filter(([field]) => !inlineFields.includes(field)).flatMap(([, messages]) => messages)].join('\n')
}
