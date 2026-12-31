import { defineConfig } from 'vite'
import vue from '@vitejs/plugin-vue'
import { version } from './package.json'

export default defineConfig({
  plugins: [vue(), {
    name: 'moneytrack-release-version',
    generateBundle() {
      this.emitFile({ type: 'asset', fileName: 'version.json', source: JSON.stringify({ version, revision: process.env.MONEYTRACK_RELEASE_SHA || 'local' }) })
    },
  }],
  define: { __MONEYTRACK_FRONTEND_VERSION__: JSON.stringify(version) },
  server: { proxy: { '/api': 'http://localhost:8080' } },
})
