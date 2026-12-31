import assert from 'node:assert/strict'
import { execFileSync } from 'node:child_process'
import { readFileSync } from 'node:fs'
import { pathToFileURL } from 'node:url'

const frontendPath = 'frontend/package.json'
const backendPath = 'backend/MoneyTrack.Api/MoneyTrack.Api.csproj'

export function compareVersions(left, right) {
  const parse = value => {
    assert.match(value, /^(0|[1-9]\d*)\.(0|[1-9]\d*)\.(0|[1-9]\d*)$/, 'Version must be major.minor.patch')
    return value.split('.').map(part => BigInt(part))
  }
  const a = parse(left)
  const b = parse(right)
  for (let index = 0; index < a.length; index++) {
    if (a[index] > b[index]) return 1
    if (a[index] < b[index]) return -1
  }
  return 0
}

export function hasVersionAdvance(current, previous) {
  return compareVersions(current.frontend, previous.frontend) > 0
    || compareVersions(current.backend, previous.backend) > 0
}

export function readVersions(read, legacy = false) {
  const frontend = JSON.parse(read(frontendPath)).version
  const backend = read(backendPath).match(/<Version>\s*([^<]+?)\s*<\/Version>/)?.[1] ?? (legacy ? '0.0.0' : '')
  compareVersions(frontend, frontend)
  compareVersions(backend, backend)
  return { frontend, backend }
}

function run(baselineSha) {
  const current = readVersions(path => readFileSync(path, 'utf8'))
  if (!baselineSha) {
    console.log(`Initial release: frontend ${current.frontend}, backend ${current.backend}`)
    return
  }
  assert.match(baselineSha, /^[0-9a-f]{40}$/i, 'Invalid released commit SHA')
  const previous = readVersions(path => execFileSync('git', ['show', `${baselineSha}:${path}`], { encoding: 'utf8' }), true)
  console.log(`Frontend: ${previous.frontend} -> ${current.frontend}`)
  console.log(`Backend:  ${previous.backend} -> ${current.backend}`)
  if (!hasVersionAdvance(current, previous)) {
    console.error('::error::版本一致或低於上次發布版本。Frontend and backend versions must advance on at least one side. 未重新 Build 或部署。')
    process.exitCode = 1
  } else {
    console.log('At least one application version advanced; run the full build.')
  }
}

if (process.argv[1] && import.meta.url === pathToFileURL(process.argv[1]).href) run(process.argv[2])
