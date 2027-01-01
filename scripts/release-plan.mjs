import { execFileSync } from 'node:child_process'
import { appendFileSync, readFileSync } from 'node:fs'
import { pathToFileURL } from 'node:url'
import { compareVersions, readVersions } from './check-release-version.mjs'

export function findReleasedComponents(runs, jobsForRun) {
  const released = { frontend: null, backend: null }
  for (const run of runs) {
    const jobs = jobsForRun(run.id)
    const succeeded = name => jobs.some(job => job.name === name && job.conclusion === 'success')
    for (const component of ['frontend', 'backend']) {
      if (!released[component] && (succeeded(`deploy-${component}`) || succeeded('deploy'))) {
        released[component] = run.display_title?.match(/^Release ([0-9a-f]{40})$/)?.[1] ?? run.head_sha
      }
    }
    if (released.frontend && released.backend) break
  }
  return released
}

export function planComponents(current, previous, selection = 'both') {
  if (!['both', 'frontend', 'backend'].includes(selection)) throw new Error('Invalid release component selection')
  return {
    frontend: selection !== 'backend' && compareVersions(current.frontend, previous.frontend) > 0,
    backend: selection !== 'frontend' && compareVersions(current.backend, previous.backend) > 0,
  }
}

function ghApi(path, ...flags) {
  return JSON.parse(execFileSync('gh', ['api', path, ...flags], { encoding: 'utf8' }))
}

function versionAt(sha) {
  execFileSync('git', ['fetch', '--no-tags', 'origin', sha], { stdio: 'inherit' })
  return readVersions(path => execFileSync('git', ['show', `${sha}:${path}`], { encoding: 'utf8' }), true)
}

function run() {
  const repo = process.env.GITHUB_REPOSITORY
  const current = readVersions(path => readFileSync(path, 'utf8'))
  const runs = ghApi(`repos/${repo}/actions/workflows/cd.yml/runs?status=completed&per_page=100`, '--paginate', '--slurp').flatMap(page => page.workflow_runs)
  const released = findReleasedComponents(runs, id => ghApi(`repos/${repo}/actions/runs/${id}/jobs?per_page=100`).jobs)
  if (!released.frontend || !released.backend) throw new Error('Cannot identify previous successful component releases')
  const previous = {
    frontend: versionAt(released.frontend).frontend,
    backend: versionAt(released.backend).backend,
  }
  const selection = process.env.MONEYTRACK_RELEASE_COMPONENT || 'both'
  const plan = planComponents(current, previous, selection)
  for (const component of ['frontend', 'backend']) {
    console.log(`${component}: ${previous[component]} -> ${current[component]} (${plan[component] ? 'build' : 'skip'})`)
  }
  if (process.env.GITHUB_OUTPUT) {
    const outputs = { ...plan, frontend_sha: released.frontend, backend_sha: released.backend, frontend_version: current.frontend, backend_version: current.backend }
    appendFileSync(process.env.GITHUB_OUTPUT, Object.entries(outputs).map(([key, value]) => `${key}=${value}\n`).join(''))
  }
  if (!plan.frontend && !plan.backend && process.env.MONEYTRACK_REQUIRE_ADVANCE === 'true') {
    console.error('::error::選擇的元件版本一致或低於上次發布版本，未重新 Build 或部署。')
    process.exitCode = 1
  }
}

if (process.argv[1] && import.meta.url === pathToFileURL(process.argv[1]).href) run()
