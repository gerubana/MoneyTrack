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

test('a removed category chunk reloads the requested route and recovers', async ({ page }) => {
  await page.goto('/ledger')
  await expect(page.getByTestId('balance')).toHaveText('0.00')
  let requests = 0
  await page.route(/\/(?:assets\/CategoriesView-[^/]+\.js|src\/views\/CategoriesView\.vue)(?:\?.*)?$/, async route => {
    requests++
    if (requests === 1) await route.fulfill({ status: 200, contentType: 'text/html', body: '<html>Old chunk is unavailable</html>' })
    else await route.continue()
  })
  await page.getByRole('tab', { name: '分類管理' }).click()
  await expect(page).toHaveURL(/\/categories$/)
  await expect(page.getByRole('heading', { name: '分類管理' })).toBeVisible()
  expect(requests).toBeGreaterThanOrEqual(2)
  await expect(page.getByTestId('category-row')).toHaveCount(15)
})

test('a persistently missing category chunk shows reconnect instead of reloading forever', async ({ page }) => {
  await page.goto('/ledger')
  await expect(page.getByTestId('balance')).toHaveText('0.00')
  let requests = 0
  await page.route(/\/(?:assets\/CategoriesView-[^/]+\.js|src\/views\/CategoriesView\.vue)(?:\?.*)?$/, async route => {
    requests++
    await route.fulfill({ status: 404, contentType: 'text/html', body: 'Asset unavailable' })
  })
  await page.getByRole('tab', { name: '分類管理' }).click()
  await expect(page.getByTestId('connection-error')).toBeVisible()
  expect(requests).toBe(2)
})

test('a built site returns an HTTP 404 for a missing JavaScript asset', async ({ request }) => {
  const version = await request.get('/version.json')
  test.skip(!version.headers()['content-type']?.includes('application/json'), 'Vite development server has no built manifest')
  const missing = await request.get('/assets/moneytrack-missing-chunk.js')
  expect(missing.status()).toBe(404)
  const page = await request.get('/categories')
  expect(page.ok()).toBeTruthy()
  expect(page.headers()['content-type']).toContain('text/html')
})

test('account actions have visible icon labels and align with each card at mobile and desktop widths', async ({ page }) => {
  await page.goto('/account')
  for (const width of [390, 590, 1280]) {
    await page.setViewportSize({ width, height: 844 })
    const login = page.getByRole('link', { name: '登入', exact: true })
    const register = page.getByRole('link', { name: '註冊', exact: true })
    const exportButton = page.getByRole('button', { name: '匯出 CSV', exact: true })
    const importButton = page.getByRole('button', { name: '匯入 CSV', exact: true })
    for (const button of [login, register, exportButton, importButton]) {
      await expect(button).toBeVisible()
      await expect(button.locator('.q-icon')).toBeVisible()
    }
    await expect(login).toContainText('登入')
    await expect(register).toContainText('註冊')
    await expect(exportButton).toContainText('匯出 CSV')
    await expect(importButton).toContainText('匯入 CSV')
    const aligned = await Promise.all([
      page.getByTestId('account-profile-heading').boundingBox(),
      login.boundingBox(),
      exportButton.boundingBox(),
      page.locator('.account-language').boundingBox(),
      page.getByTestId('app-versions').boundingBox(),
    ])
    const left = aligned[0]!.x
    expect(aligned.every(box => box !== null && Math.abs(box.x - left) <= 1)).toBe(true)
    expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBeLessThanOrEqual(width)
    await expect(page.getByRole('button', { name: '清空訪客帳本' })).toHaveCount(0)
  }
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

test('new guest can record using defaults and filter fields align', async ({ page }) => {
  await page.goto('/ledger')
  await expect(page.getByTestId('balance')).toHaveText('0.00')
  await page.getByRole('button', { name: '新增記帳', exact: true }).click()
  await page.getByTestId('categoryId').click()
  await expect(page.getByRole('option', { name: '餐飲（支出）' })).toBeVisible()
  await expect(page.getByRole('option', { name: '薪資（收入）' })).toBeVisible()
  await page.getByRole('option', { name: '餐飲（支出）' }).click()
  await expect(page.getByTestId('category-picker')).toBeHidden()
  await page.getByRole('button', { name: '取消', exact: true }).click()
  for (const width of [390, 1280]) {
    await page.setViewportSize({ width, height: 844 })
    await page.getByRole('button', { name: '查詢條件', exact: true }).click()
    const date = page.locator('.filter-date')
    await expect(date).toBeVisible()
    const left = await date.boundingBox()
    const fields = await page.locator('.filter-fields').boundingBox()
    expect(Math.abs(left!.x - fields!.x)).toBeLessThanOrEqual(1)
    await page.getByTestId('filterType').click()
    await page.getByRole('option', { name: '收入', exact: true }).click()
    await page.getByTestId('filterCategory').click()
    const picker = page.getByTestId('category-picker')
    await expect(picker).toBeVisible()
    const bounds = await picker.boundingBox()
    expect(bounds!.width).toBeLessThanOrEqual(Math.min(490, width - 24) + 1)
    await expect(picker.getByRole('option', { name: '薪資（收入）' })).toBeVisible()
    await expect(picker.getByRole('option', { name: '餐飲（支出）' })).toHaveCount(0)
    await expect(picker.getByRole('option', { name: '所有分類' })).toBeVisible()
    await picker.getByRole('option', { name: '薪資（收入）' }).click()
    await expect(picker).toBeHidden()
    await expect(page.getByTestId('filterCategory')).toContainText('薪資')
    await page.getByTestId('filterCategory').click()
    await expect(picker.getByRole('option', { name: '薪資（收入）' })).toHaveAttribute('aria-selected', 'true')
    await picker.getByRole('button', { name: '取消' }).click()
    await expect(picker).toBeHidden()
    await page.getByRole('button', { name: '查詢條件', exact: true }).click()
    await expect(date).toBeHidden()
  }
})

test('income and expense type uses an anchored menu on touch phones and desktop', async ({ browser, baseURL }) => {
  for (const isMobile of [true, false]) {
    const context = await browser.newContext({
      baseURL, locale: 'zh-TW', isMobile, hasTouch: isMobile,
      viewport: { width: isMobile ? 390 : 1280, height: 844 },
      userAgent: isMobile ? 'Mozilla/5.0 (Linux; Android 14; Pixel 7) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Mobile Safari/537.36' : undefined,
    })
    try {
      const page = await context.newPage()
      await page.goto('/ledger')
      await expect(page.getByTestId('balance')).toHaveText('0.00')
      await page.getByRole('button', { name: '查詢條件', exact: true }).click()
      const select = page.getByTestId('filterType')
      await select.click()
      const menu = page.locator('.q-menu.filter-type-popup')
      await expect(menu).toBeVisible()
      await expect(page.locator('.q-select__dialog.filter-type-popup')).toHaveCount(0)
      await expect(menu.getByRole('option', { name: '全部', exact: true })).toBeVisible()
      await menu.getByRole('option', { name: '收入', exact: true }).click()
      await expect(menu).toBeHidden()
      await expect(page.getByTestId('filterCategory')).toBeEnabled()
      await select.click()
      await menu.getByRole('option', { name: '全部', exact: true }).click()
      await expect(page.getByTestId('filterCategory')).toBeDisabled()
    } finally {
      await context.close()
    }
  }
})
