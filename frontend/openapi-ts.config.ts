import { defineConfig } from '@hey-api/openapi-ts'

export default defineConfig({
  input: process.env.MONEYTRACK_OPENAPI_URL || 'http://127.0.0.1:8080/openapi/v1.json',
  output: 'src/api/generated',
  plugins: ['@hey-api/typescript', '@hey-api/sdk', '@hey-api/client-axios'],
})
