import { test } from 'node:test'
import assert from 'node:assert/strict'
import { onRequest } from './functions/api/[[path]].js'

const env = { API_ORIGIN: 'https://api.example.invalid', API_ORIGIN_KEY: 'test-origin-key' }

test('proxy rejects missing origin settings', async () => {
  const response = await onRequest({ request: new Request('https://moneytrack.example.invalid/api/status'), env: {} })
  assert.equal(response.status, 503)
})

test('proxy rejects cross-origin writes', async () => {
  const request = new Request('https://moneytrack.example.invalid/api/auth/login', { method: 'POST', headers: { Origin: 'https://other.example.invalid' } })
  assert.equal((await onRequest({ request, env })).status, 403)
})

test('sandbox allows server-to-server requests and never forwards application cookies', async t => {
  const fake = t.mock.method(globalThis, 'fetch', async (destination, options) => {
    assert.equal(destination.pathname, '/api/sandbox/categories')
    assert.equal(options.headers.get('Authorization'), 'Bearer sandbox_test')
    assert.equal(options.headers.get('Cookie'), null)
    return new Response('{}', { status: 201 })
  })
  const request = new Request('https://moneytrack.example.invalid/api/sandbox/categories', { method: 'POST', headers: {
    Authorization: 'Bearer sandbox_test', Cookie: 'moneytrack_refresh=existing', 'Content-Type': 'application/json'
  }, body: '{}' })
  assert.equal((await onRequest({ request, env })).status, 201)
  assert.equal(fake.mock.callCount(), 1)
  const invalid = new Request('https://moneytrack.example.invalid/api/sandbox/%2e%2e/auth/login', { method: 'POST' })
  assert.equal((await onRequest({ request: invalid, env })).status, 403)
  const crossOrigin = new Request('https://moneytrack.example.invalid/api/sandbox/session', { method: 'POST', headers: { Origin: 'https://other.example.invalid' } })
  assert.equal((await onRequest({ request: crossOrigin, env })).status, 403)
  assert.equal(fake.mock.callCount(), 1)
})

test('proxy forwards only allowed headers, trusted client address and session cookie', async (t) => {
  const fake = t.mock.method(globalThis, 'fetch', async (destination, options) => {
    assert.equal(destination.href, 'https://api.example.invalid/api/auth/refresh?x=1')
    assert.equal(options.headers.get('X-MoneyTrack-Origin'), env.API_ORIGIN_KEY)
    assert.equal(options.headers.get('X-MoneyTrack-Client-IP'), '192.0.2.4')
    assert.equal(options.headers.get('Cookie'), 'moneytrack_guest=example')
    assert.equal(options.headers.get('X-Untrusted'), null)
    assert.equal(options.redirect, 'manual')
    return new Response('{}', { headers: { 'Set-Cookie': 'moneytrack_guest=updated; Secure; HttpOnly; Path=/api/auth' } })
  })
  const request = new Request('https://moneytrack.example.invalid/api/auth/refresh?x=1', { method: 'POST', headers: {
    Origin: 'https://moneytrack.example.invalid', Cookie: 'moneytrack_guest=example', 'X-MoneyTrack-Origin': 'spoofed', 'X-MoneyTrack-Client-IP': 'spoofed', 'CF-Connecting-IP': '192.0.2.4', 'X-Untrusted': 'ignored'
  } })
  const response = await onRequest({ request, env })
  assert.equal(fake.mock.callCount(), 1)
  assert.equal(response.headers.get('Cache-Control'), 'no-store')
  assert.match(response.headers.get('Set-Cookie'), /HttpOnly/)
})

test('proxy returns an uncached service error if Railway is unreachable', async t => {
  t.mock.method(globalThis, 'fetch', async (_, options) => {
    assert.ok(options.signal instanceof AbortSignal)
    throw new Error('upstream unavailable')
  })
  const response = await onRequest({ request: new Request('https://moneytrack.example.invalid/api/status'), env })
  assert.equal(response.status, 503)
  assert.equal(response.headers.get('Cache-Control'), 'no-store')
})
