import assert from 'node:assert/strict'
import { randomUUID } from 'node:crypto'

const base = new URL(process.env.DEMO_URL)
const backend = process.env.API_ORIGIN ? new URL(process.env.API_ORIGIN) : null
const headers = { Origin: base.origin, 'X-MoneyTrack-CSRF': '1' }

async function call(path, { method = 'GET', session, body, origin = base.origin, expected = 200 } = {}) {
  const response = await fetch(new URL(path, base), {
    method,
    headers: {
      ...headers,
      Origin: origin,
      ...(session?.token ? { Authorization: `Bearer ${session.token}` } : {}),
      ...(session?.cookie ? { Cookie: session.cookie } : {}),
      ...(body ? { 'Content-Type': 'application/json' } : {}),
    },
    body: body ? JSON.stringify(body) : undefined,
    signal: AbortSignal.timeout(30_000),
  })
  assert.equal(response.status, expected, `${method} ${path}`)
  return response
}

function pass(message) { console.log(`PASS: ${message}`) }

async function sessionFrom(response) {
  const cookie = response.headers.getSetCookie().find(value => /HttpOnly/i.test(value) && /Secure/i.test(value) && !/Max-Age=0/i.test(value))
  assert.ok(cookie, 'Secure HttpOnly cookie')
  const { accessToken } = await response.json()
  assert.ok(accessToken, 'Access token')
  return { token: accessToken, cookie: cookie.split(';')[0] }
}

if (backend) {
  assert.equal((await fetch(new URL('/health', backend))).status, 200)
  assert.equal((await fetch(new URL('/api/status', backend))).status, 403)
  assert.equal((await fetch(new URL('/swagger/index.html', backend))).status, 404)
  pass('Backend database healthy, direct API protected, production Swagger disabled')
}

assert.match(await (await call('/')).text(), /MoneyTrack/)
assert.equal((await (await call('/api/status')).json()).status, 'ready')
pass('Public frontend and Pages API proxy')
await call('/api/auth/guest', { method: 'POST', origin: 'https://example.invalid', expected: 403 })
pass('Cross-origin write rejected')

const guest = async () => sessionFrom(await call('/api/auth/session', { method: 'POST' }))
const rows = async session => (await call('/api/transactions', { session })).json()
const a = await guest()
const b = await guest()
const first = await rows(a)
const second = await rows(b)
assert.equal(first.length, 0)
assert.equal(second.length, 0)
const categories = async session => (await call('/api/categories', { session })).json()
assert.equal((await categories(a)).length, 15)
assert.equal((await categories(b)).length, 15)
pass('New guests start with empty ledgers')

async function addGuestRecord(session, name) {
  const category = await (await call('/api/categories', { method: 'POST', session, body: { name, type: 'Expense', icon: 'restaurant' }, expected: 201 })).json()
  return (await call('/api/transactions', { method: 'POST', session, body: { categoryId: category.id, amount: 10, date: '2026-01-01' }, expected: 201 })).json()
}
const own = await addGuestRecord(a, 'Public check A')
const other = await addGuestRecord(b, 'Public check B')
await call(`/api/transactions/${other.id}`, { session: a, expected: 404 })
const dashboard = await (await call('/api/transactions/dashboard', { session: a })).json()
assert.equal(dashboard.page.items[0].id, own.id)
assert.equal(Number(dashboard.summary.expense), 10)
assert.equal(dashboard.categories.length, 16)
await call('/api/demo/reset', { method: 'POST', session: a, expected: 404 })
await call(`/api/transactions/${own.id}`, { method: 'DELETE', session: a, expected: 204 })
await call(`/api/categories/${own.categoryId}`, { method: 'DELETE', session: a, expected: 204 })
assert.equal((await rows(b))[0].id, other.id)
await call(`/api/transactions/${other.id}`, { method: 'DELETE', session: b, expected: 204 })
await call(`/api/categories/${other.categoryId}`, { method: 'DELETE', session: b, expected: 204 })
pass('Dashboard preserves visitor isolation; reset endpoint removed')
const account = { email: `public-check-${randomUUID()}@example.invalid`, password: `Check!aA1-${randomUUID()}` }
await call('/api/auth/register', { method: 'POST', body: account, expected: 201 })
let member = await sessionFrom(await call('/api/auth/login', { method: 'POST', body: account }))
try {
  const me = await (await call('/api/auth/me', { session: member })).json()
  assert.equal(me.isGuest, false)
  assert.equal(me.email, account.email)
  await call('/api/demo/reset', { method: 'POST', session: member, expected: 404 })
  pass('Member registration, login and reset endpoint removal')

  const category = await (await call('/api/categories', { method: 'POST', session: member, body: { name: 'Public check', type: 'Expense', icon: 'restaurant' }, expected: 201 })).json()
  const data = { categoryId: category.id, amount: 125.5, date: '2026-01-01', note: 'Synthetic public check' }
  const record = await (await call('/api/transactions', { method: 'POST', session: member, body: data, expected: 201 })).json()
  try {
    assert.equal(Number((await (await call('/api/transactions/summary', { session: member })).json()).expense), 125.5)
    const page = await (await call('/api/transactions/page?size=10&offset=0', { session: member })).json()
    assert.equal(page.items.length, 1)
    await call(`/api/transactions/${record.id}`, { method: 'PUT', session: member, body: { ...data, amount: 150 } })
    assert.equal(Number((await (await call(`/api/transactions/${record.id}`, { session: member })).json()).amount), 150)
    pass('Member category, transaction CRUD, summary and pagination')
  } finally {
    await call(`/api/transactions/${record.id}`, { method: 'DELETE', session: member, expected: 204 })
    await call(`/api/categories/${category.id}`, { method: 'DELETE', session: member, expected: 204 })
  }

  const old = member
  member = await sessionFrom(await call('/api/auth/refresh', { method: 'POST', session: old }))
  assert.notEqual(member.cookie, old.cookie)
  await call('/api/auth/me', { session: member })
  pass('Refresh token rotation and renewed authorization')
} finally {
  await call('/api/auth/logout', { method: 'POST', session: member, expected: 204 })
  await call('/api/auth/me', { session: member, expected: 401 })
  pass('Member logout revokes its session')
}
