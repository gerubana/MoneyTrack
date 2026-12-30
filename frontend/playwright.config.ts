import { defineConfig } from '@playwright/test'

export default defineConfig({
  testDir: './tests',
  timeout: 60000,
  workers: 1,
  use: {
    baseURL: process.env.MONEYTRACK_WEB_URL || 'http://127.0.0.1:9000',
    channel: process.env.MONEYTRACK_BROWSER || 'chrome',
    headless: true,
    locale: 'zh-TW',
    viewport: { width: 1280, height: 900 },
  },
  reporter: 'list',
})

