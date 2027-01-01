import assert from 'node:assert/strict'
import { test } from 'node:test'
import { findReleasedComponents, planComponents } from './release-plan.mjs'

const current = { frontend: '0.1.1', backend: '0.1.1' }

test('each version independently selects its own build', () => {
  assert.deepEqual(planComponents(current, { frontend: '0.1.0', backend: '0.1.1' }), { frontend: true, backend: false })
  assert.deepEqual(planComponents(current, { frontend: '0.1.1', backend: '0.1.0' }), { frontend: false, backend: true })
  assert.deepEqual(planComponents(current, { frontend: '0.1.0', backend: '0.1.0' }), { frontend: true, backend: true })
  assert.deepEqual(planComponents(current, { frontend: '0.1.1', backend: '0.1.2' }), { frontend: false, backend: false })
})

test('partial release advances only the successful component', () => {
  const runs = [{ id: 3, head_sha: 'latest' }, { id: 2, head_sha: 'older' }, { id: 1, head_sha: 'legacy' }]
  const jobs = {
    3: [{ name: 'deploy-backend', conclusion: 'success' }, { name: 'deploy-frontend', conclusion: 'failure' }],
    2: [{ name: 'deploy-frontend', conclusion: 'skipped' }],
    1: [{ name: 'deploy', conclusion: 'success' }],
  }
  assert.deepEqual(findReleasedComponents(runs, id => jobs[id]), { frontend: 'legacy', backend: 'latest' })
})

test('manual release respects selected components and their versions', () => {
  const previous = { frontend: '0.1.0', backend: '0.1.0' }
  assert.deepEqual(planComponents(current, previous, 'frontend'), { frontend: true, backend: false })
  assert.deepEqual(planComponents(current, previous, 'backend'), { frontend: false, backend: true })
  assert.deepEqual(planComponents(current, previous, 'both'), { frontend: true, backend: true })
  assert.deepEqual(planComponents(current, { frontend: '0.1.1', backend: '0.1.0' }, 'frontend'), { frontend: false, backend: false })
  assert.deepEqual(planComponents(current, { frontend: '0.1.0', backend: '0.1.2' }, 'backend'), { frontend: false, backend: false })
  assert.throws(() => planComponents(current, previous, 'unknown'), /Invalid release component selection/)
})
