import { expect, test } from '@playwright/test'

test('startup shows loading while the backend is waking, without showing ledger data', async ({ page }) => {
  let release!: () => void
  const blocked = new Promise<void>(resolve => { release = resolve })
  await page.route('**/api/status', async route => {
    await blocked
    await route.continue()
  })

  await page.goto('/ledger')
  await expect(page.getByTestId('connection-loading')).toBeVisible()
  await expect(page.getByTestId('balance')).toHaveCount(0)
  await expect(page.getByTestId('transaction-row')).toHaveCount(0)
  release()
  await expect(page.getByRole('heading', { name: '收支記帳' })).toBeVisible()
  await expect(page.getByTestId('balance')).toHaveText('0.00')
})

test('unavailable backend shows an English error, bounded retries and reconnects', async ({ browser, baseURL }) => {
  const context = await browser.newContext({ locale: 'en-US', baseURL })
  const page = await context.newPage()
  let attempts = 0
  try {
    await page.route('**/api/status', async route => {
      attempts++
      await route.fulfill({ status: 503, body: 'Unavailable' })
    })
    await page.goto('/ledger')
    await expect(page.getByText('Unable to connect to the server')).toBeVisible()
    expect(attempts).toBe(3)
    await expect(page.getByTestId('balance')).toHaveCount(0)
    await expect(page.getByText('No matching transactions.')).toHaveCount(0)
    await page.unroute('**/api/status')
    await page.getByRole('button', { name: 'Reconnect' }).click()
    await expect(page.getByRole('heading', { name: 'Transactions', exact: true }).first()).toBeVisible()
    await expect(page.getByTestId('balance')).toHaveText('0.00')
  } finally {
    await context.close()
  }
})

test('failed session initialization does not create a guest or render an empty ledger', async ({ page }) => {
  let guestRequests = 0
  page.on('request', request => { if (request.url().endsWith('/api/auth/guest')) guestRequests++ })
  await page.route('**/api/auth/session', route => route.abort('failed'))
  await page.goto('/ledger')
  await expect(page.getByText('無法連線至伺服器')).toBeVisible()
  expect(guestRequests).toBe(0)
  await expect(page.getByTestId('balance')).toHaveCount(0)
})

test('a connection failure during ledger reload removes every metric and record', async ({ page }) => {
  await page.goto('/ledger')
  await expect(page.getByTestId('balance')).toHaveText('0.00')
  await page.route('**/api/transactions/dashboard**', route => route.fulfill({ status: 502 }))
  await page.getByRole('button', { name: '查詢條件', exact: true }).click()
  await page.getByRole('button', { name: '查詢', exact: true }).click()
  await expect(page.getByTestId('connection-error')).toBeVisible()
  await expect(page.getByTestId('balance')).toHaveCount(0)
  await expect(page.getByTestId('income')).toHaveCount(0)
  await expect(page.getByTestId('expense')).toHaveCount(0)
  await expect(page.getByTestId('transaction-row')).toHaveCount(0)
  await expect(page.getByText('目前沒有符合條件的記帳紀錄。')).toHaveCount(0)
  await page.unroute('**/api/transactions/dashboard**')
  await page.getByRole('button', { name: '重新連線' }).click()
  await expect(page.getByTestId('balance')).toHaveText('0.00')
})

test('account actions have visible icon labels and no reset action on mobile', async ({ page }) => {
  await page.setViewportSize({ width: 390, height: 844 })
  await page.goto('/account')
  for (const name of ['登入', '註冊', '匯出 CSV', '匯入 CSV']) {
    const button = page.getByRole(name === '登入' || name === '註冊' ? 'link' : 'button', { name, exact: true })
    await expect(button).toBeVisible()
    await expect(button).toContainText(name)
  }
  await expect(page.getByRole('button', { name: '清空訪客帳本' })).toHaveCount(0)
})

test('new guest uses the server-confirmed initial ledger and returning guest reads current data', async ({ page }) => {
  let dashboards = 0
  page.on('request', request => { if (request.url().includes('/api/transactions/dashboard')) dashboards++ })
  await page.goto('/ledger')
  await expect(page.getByTestId('balance')).toHaveText('0.00')
  expect(dashboards).toBe(0)
  await page.reload()
  await expect(page.getByTestId('balance')).toHaveText('0.00')
  expect(dashboards).toBe(1)
})
