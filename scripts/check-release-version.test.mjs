import { test } from 'node:test'
import assert from 'node:assert/strict'
import { compareVersions, hasVersionAdvance } from './check-release-version.mjs'

const previous = { frontend: '0.1.2', backend: '0.2.0' }

test('same or lower versions on both sides are rejected', () => {
  assert.equal(hasVersionAdvance(previous, previous), false)
  assert.equal(hasVersionAdvance({ frontend: '0.1.1', backend: '0.2.0' }, previous), false)
  assert.equal(hasVersionAdvance({ frontend: '0.1.2', backend: '0.1.9' }, previous), false)
})

test('either version advancing permits a complete build', () => {
  assert.equal(hasVersionAdvance({ frontend: '0.1.3', backend: '0.2.0' }, previous), true)
  assert.equal(hasVersionAdvance({ frontend: '0.1.2', backend: '0.2.1' }, previous), true)
  assert.equal(hasVersionAdvance({ frontend: '0.2.0', backend: '0.1.9' }, previous), true)
})

test('numeric version comparison and invalid versions', () => {
  assert.equal(compareVersions('0.10.0', '0.9.9'), 1)
  assert.equal(compareVersions('1.0.0', '1.0.0'), 0)
  assert.equal(compareVersions('1.0.0', '2.0.0'), -1)
  assert.throws(() => compareVersions('1.0', '1.0.0'))
  assert.throws(() => compareVersions('01.0.0', '1.0.0'))
})
