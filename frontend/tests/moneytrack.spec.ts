import { expect, test, request as apiRequest } from '@playwright/test'
import { randomUUID } from 'node:crypto'

test('register, login, categories, ledger, refresh, filter and logout', async ({ page }) => {
  const email = `phase04-${randomUUID()}@example.invalid`
  const password = 'Phase04-Test!1234'
  await page.goto('/ledger')
  await expect(page).toHaveURL(/\/ledger$/)
  await page.getByRole('tab',{name:'帳戶'}).click()
  await page.getByRole('link',{name:'註冊',exact:true}).click()
  await expect(page.getByText('至少 8 字元，包含大小寫英文、數字及特殊符號。', { exact: true })).toBeVisible()
  await expect(page.getByText('密碼至少需要一個大寫英文字母（A-Z）。', { exact: true })).toHaveCount(0)
  await page.getByLabel('電子郵件').fill(email)
  await page.getByLabel('密碼', {exact:true}).fill(password)
  await page.getByRole('button',{name:'註冊並登入'}).click()
  await expect(page).toHaveURL(/\/ledger$/)
  await expect(page.getByRole('heading',{name:'收支記帳'})).toBeVisible()
  await expect(page.getByRole('button',{name:'新增記帳'})).toBeEnabled()

  await page.getByRole('tab',{name:'分類管理'}).click()
  await page.getByRole('button',{name:'新增分類'}).click()
  await page.getByLabel('分類名稱').fill('測試餐飲')
  await page.getByTestId('categoryType').click()
  await page.getByRole('option',{name:'支出',exact:true}).click()
  await page.getByRole('button',{name:'儲存'}).click()
  await expect(page.getByText('測試餐飲',{exact:true})).toBeVisible()
  await page.getByTestId('category-row').filter({hasText:'測試餐飲'}).getByRole('button',{name:'編輯'}).click()
  await page.getByLabel('分類名稱').fill('測試午餐')
  await page.getByRole('button',{name:'儲存'}).click()
  await expect(page.getByText('測試午餐',{exact:true})).toBeVisible()
  await page.getByRole('button',{name:'新增分類'}).click()
  await page.getByLabel('分類名稱').fill('測試薪資')
  await page.getByTestId('categoryType').click()
  await page.getByRole('option',{name:'收入',exact:true}).click()
  await page.getByRole('button',{name:'儲存'}).click()
  await expect(page.getByText('測試薪資',{exact:true})).toBeVisible()

  await page.getByRole('tab',{name:'收支記帳'}).click()
  await page.getByRole('button',{name:'新增記帳'}).click()
  await page.getByTestId('categoryId').click()
  await page.getByRole('option',{name:'測試午餐（支出）',exact:true}).click()
  await page.getByLabel('金額').fill('125.50')
  await page.locator('input[name=date]').fill('2020-12-29')
  await page.getByLabel('備註').fill('前端端到端測試')
  await page.getByRole('button',{name:'儲存'}).click()
  await expect(page.getByText('前端端到端測試')).toBeVisible()
  await expect(page.getByTestId('expense')).toHaveText('125.50')
  await page.getByRole('button',{name:'新增記帳'}).click()
  await page.getByTestId('categoryId').click()
  await page.getByRole('option',{name:'測試薪資（收入）',exact:true}).click()
  await page.getByLabel('金額').fill('1000')
  await page.locator('input[name=date]').fill('2020-12-29')
  await page.getByLabel('備註').fill('收入測試')
  await page.getByRole('button',{name:'儲存'}).click()
  await expect(page.getByTestId('balance')).toHaveText('874.50')

  await page.getByTestId('transaction-row').filter({hasText:'前端端到端測試'}).click()
  await page.getByLabel('金額').fill('150')
  await page.getByRole('button',{name:'儲存'}).click()
  await expect(page.getByTestId('balance')).toHaveText('850.00')
  await page.getByRole('button',{name:'查詢條件',exact:true}).click()
  await page.getByRole('button',{name:'日期區間'}).click()
  await page.getByRole('button',{name:'今日',exact:true}).click()
  await page.getByRole('button',{name:'查詢',exact:true}).click()
  await expect(page.getByText('目前沒有符合條件的記帳紀錄。')).toBeVisible()
  await expect(page.getByTestId('balance')).toHaveText('0.00')
  await page.getByRole('button',{name:'查詢條件',exact:true}).click()
  await page.getByRole('button',{name:'清除條件'}).click()
  await expect(page.getByTestId('balance')).toHaveText('850.00')

  await page.getByRole('button',{name:'查詢條件',exact:true}).click()
  await page.getByTestId('filterType').click()
  await page.getByRole('option',{name:'支出',exact:true}).click()
  await page.getByRole('button',{name:'查詢',exact:true}).click()
  await expect(page.getByText('收入測試')).toHaveCount(0)
  await expect(page.getByTestId('expense')).toHaveText('150.00')
  await page.getByRole('button',{name:'查詢條件',exact:true}).click()
  await page.getByRole('button',{name:'清除條件'}).click()
  await expect(page.getByText('收入測試')).toBeVisible()
  await page.getByRole('button',{name:'查詢條件',exact:true}).click()
  await page.getByTestId('filterType').click()
  await page.getByRole('option',{name:'收入',exact:true}).click()
  await page.getByTestId('filterCategory').click()
  await page.getByRole('option',{name:'測試薪資（收入）',exact:true}).click()
  await page.getByRole('button',{name:'查詢',exact:true}).click()
  await expect(page.getByText('前端端到端測試')).toHaveCount(0)
  await expect(page.getByTestId('income')).toHaveText('1,000.00')
  await page.getByRole('button',{name:'查詢條件',exact:true}).click()
  await page.getByRole('button',{name:'清除條件'}).click()
  await expect(page.getByText('前端端到端測試')).toBeVisible()
  await page.evaluate(() => window.scrollTo(0,0))
  await page.screenshot({path:'test-results/ledger-desktop.png'})
  await page.setViewportSize({width:390,height:844})
  await expect(page.getByRole('tab',{name:'帳戶'})).toBeInViewport()
  await expect(page.getByText('收入測試',{exact:true})).toBeVisible()
  await page.evaluate(() => window.scrollTo(0,0))
  await page.screenshot({path:'test-results/ledger-mobile.png'})
  await page.getByRole('tab',{name:'分類管理'}).click()
  await expect(page.getByRole('heading',{name:'分類管理'})).toBeVisible()
  await page.getByRole('tab',{name:'收支記帳'}).click()
  await expect(page.getByTestId('balance')).toHaveText('850.00')
  await page.setViewportSize({width:1280,height:900})

  // Inject a 401 on the combined ledger request. Real refresh endpoint must rotate one cookie
  // and all rejected requests retry via the generated Axios interceptor.
  let refreshes=0
  const failed=new Set<string>()
  page.on('request',r=>{if(r.url().includes('/api/auth/refresh'))refreshes++})
  await page.route('**/api/transactions**',async route=>{
    const url=route.request().url()
    if(route.request().method()==='GET'&&!failed.has(url)){failed.add(url);await route.fulfill({status:401,contentType:'application/json',body:'{}'})}
    else await route.continue()
  })
  await page.getByRole('button',{name:'查詢條件',exact:true}).click()
  await page.getByRole('button',{name:'查詢',exact:true}).click()
  await expect.poll(()=>failed.size).toBe(1)
  await expect(page.getByText('收入測試')).toBeVisible()
  await expect(page.getByTestId('balance')).toHaveText('850.00')
  expect(refreshes).toBe(1)
  await page.unrouteAll()
  // Reload restores the session from HttpOnly refresh cookie, while JWT stays in memory.
  await page.reload()
  await expect(page.getByTestId('balance')).toHaveText('850.00')
  await expect(page.getByText('收入測試')).toBeVisible()
  const cookies = await page.context().cookies()
  expect(cookies.find(c=>c.name==='moneytrack_refresh')?.httpOnly).toBe(true)
  expect(await page.evaluate(()=>Object.keys(localStorage).length)).toBe(0)

  // Cleanup only the test account's own ledger records.
  for (const note of ['前端端到端測試','收入測試']) {
    await page.getByTestId('transaction-row').filter({hasText:note}).click()
    await page.getByRole('button',{name:'刪除',exact:true}).click()
    await page.getByRole('button',{name:'確認刪除'}).click()
    await expect(page.getByText(note,{exact:true})).toHaveCount(0)
  }
  await page.getByRole('tab',{name:'分類管理'}).click()
  for(const category of ['測試午餐','測試薪資']){
    await page.getByTestId('category-row').filter({hasText:category}).getByRole('button',{name:'刪除'}).click()
    await page.getByRole('button',{name:'確認刪除'}).click()
    await expect(page.getByText(category,{exact:true})).toHaveCount(0)
  }
  await page.getByRole('tab',{name:'帳戶'}).click()
  for (const [trigger, dialogId, action] of [
    ['修改密碼', 'password-dialog', '儲存'],
    ['匯入 CSV', 'import-dialog', '匯入 CSV'],
  ]) {
    await page.getByRole('button', { name: trigger, exact: true }).click()
    const dialog = page.getByTestId(dialogId)
    const cancel = dialog.getByRole('button', { name: '取消', exact: true })
    const confirm = dialog.getByRole('button', { name: action, exact: true })
    for (const button of [cancel, confirm]) {
      await expect(button).toBeVisible()
      await expect(button.locator('.q-icon')).toBeVisible()
      await expect(button).toHaveText('')
      await expect(button).toHaveClass(/q-btn--round/)
    }
    const [cancelBounds, confirmBounds, dialogBounds] = await Promise.all([cancel.boundingBox(), confirm.boundingBox(), dialog.boundingBox()])
    expect(confirmBounds!.x).toBeGreaterThan(cancelBounds!.x)
    expect(dialogBounds!.x + dialogBounds!.width - confirmBounds!.x - confirmBounds!.width).toBeLessThanOrEqual(24)
    if (dialogId === 'password-dialog') {
      await expect(confirm).toBeEnabled()
      const currentPassword = dialog.getByLabel('目前密碼', { exact: true })
      const newPassword = dialog.getByLabel('新密碼', { exact: true })
      await currentPassword.fill('wrong-password')
      await newPassword.fill('lower123!')
      await dialog.getByRole('button', { name: '顯示密碼', exact: true }).first().click()
      await expect(currentPassword).toHaveAttribute('type', 'text')
      await expect(newPassword).toHaveAttribute('type', 'password')
      await dialog.getByRole('button', { name: '隱藏密碼', exact: true }).click()
      await expect(currentPassword).toHaveAttribute('type', 'password')
      await confirm.click()
      await expect(dialog.getByText('密碼至少需要一個大寫英文字母（A-Z）。', { exact: true })).toBeVisible()
      await newPassword.fill('Abcd12!x')
      await confirm.click()
      await expect(dialog.getByText('目前密碼不正確。', { exact: true })).toBeVisible()
    }
    await cancel.click()
    await expect(dialog).toBeHidden()
  }
  await page.getByRole('button',{name:'登出'}).click()
  await expect(page).toHaveURL(/\/ledger$/)
  await page.goto('/ledger')
  await expect(page).toHaveURL(/\/ledger$/)
  await page.getByRole('tab',{name:'帳戶'}).click()
  await page.getByRole('link',{name:'登入',exact:true}).click()
  await expect(page).toHaveURL(/\/login$/)
  await page.getByLabel('電子郵件').fill(email)
  await page.getByLabel('密碼', {exact:true}).fill('wrong-password')
  await page.getByRole('button',{name:'登入',exact:true}).click()
  await expect(page.getByRole('alert')).toBeVisible()
  await page.getByLabel('密碼', {exact:true}).fill(password)
  await page.getByRole('button',{name:'登入',exact:true}).click()
  await expect(page).toHaveURL(/\/ledger$/)
  await page.getByRole('tab',{name:'帳戶'}).click()
  await page.getByRole('button',{name:'登出'}).click()
  await expect(page).toHaveURL(/\/ledger$/)
})

test('registration and login reject malformed email before submitting in both languages', async ({ browser, baseURL }) => {
  for (const language of ['zh-TW', 'en-US']) {
    const context = await browser.newContext({ baseURL, locale: language })
    try {
      const page = await context.newPage()
      let submissions = 0
      page.on('request', request => {
        if (request.method() === 'POST' && /\/api\/auth\/(register|login)$/.test(request.url())) submissions++
      })
      const chinese = language === 'zh-TW'
      const message = chinese ? '請輸入有效的電子郵件格式（例如 name@example.com）。' : 'Enter a valid email address (for example, name@example.com).'
      for (const path of ['/register', '/login']) {
        await page.goto(path)
        const email = page.getByLabel(chinese ? '電子郵件' : 'Email', { exact: true })
        const password = page.getByLabel(chinese ? '密碼' : 'Password', { exact: true })
        const button = page.getByRole('button', { name: path === '/register' ? (chinese ? '註冊並登入' : 'Sign up and sign in') : (chinese ? '登入' : 'Sign in'), exact: true })
        await password.fill('Abcd12!x')
        for (const invalid of ['test@gmai', 'person..name@example.com']) {
          await email.fill(invalid)
          await button.click()
          await expect(page.getByText(message, { exact: true })).toBeVisible()
          expect(submissions).toBe(0)
          await expect(page).toHaveURL(new RegExp(path + '$'))
        }
      }
    } finally {
      await context.close()
    }
  }
})

test('registration consumes backend password policy and renders API errors under the correct field', async ({ page }) => {
  await page.setViewportSize({ width: 390, height: 844 })
  await page.route('**/api/auth/password-policy', route => route.fulfill({ json: {
    minimumLength: 12, maximumLength: 128, requireUppercase: true, requireLowercase: true,
    requireDigit: true, requireNonAlphanumeric: true, requiredUniqueChars: 1,
  } }))
  let submissions = 0
  await page.route('**/api/auth/register', async route => {
    submissions++
    await route.fulfill({ status: 400, json: { errors: [
      { code: 'PasswordRequiresUpper', description: 'Passwords must have at least one uppercase (\'A\'-\'Z\').' },
      { code: 'PasswordRequiresDigit', description: 'Passwords must have at least one digit (\'0\'-\'9\').' },
    ] } })
  })
  await page.goto('/register')
  await page.getByLabel('電子郵件').fill('policy-test@example.invalid')
  const password = page.getByLabel('密碼', { exact: true })
  const field = page.locator('.q-field').filter({ has: page.locator('input[name="password"]') })
  const submit = page.getByRole('button', { name: '註冊並登入' })
  await expect(field.locator('.q-field__messages')).toHaveText('密碼至少需要 12 個字元。')
  await password.fill('lower123!')
  await page.getByRole('button', { name: '顯示密碼', exact: true }).click()
  await expect(password).toHaveAttribute('type', 'text')
  await page.getByRole('button', { name: '隱藏密碼', exact: true }).click()
  await expect(password).toHaveAttribute('type', 'password')
  await submit.click()
  await expect(field.locator('.q-field__messages')).toContainText('密碼至少需要 12 個字元。')
  await expect(field.locator('.q-field__messages')).toContainText('密碼至少需要一個大寫英文字母（A-Z）。')
  const [messageBounds, submitBounds] = await Promise.all([field.locator('.q-field__messages').boundingBox(), submit.boundingBox()])
  expect(submitBounds!.y).toBeGreaterThanOrEqual(messageBounds!.y + messageBounds!.height - 1)
  expect(submissions).toBe(0)

  await password.fill('Abcdefghi12!')
  await submit.click()
  await expect.poll(() => submissions).toBe(1)
  await expect(field.locator('.q-field__messages')).toContainText('密碼至少需要一個大寫英文字母（A-Z）。')
  await expect(field.locator('.q-field__messages')).toContainText('密碼至少需要一個數字（0-9）。')
  await expect(page.getByText('請確認輸入資料是否正確。', { exact: true })).toHaveCount(0)

  await page.unroute('**/api/auth/register')
  await page.route('**/api/auth/register', route => route.fulfill({ status: 409, json: 'Email is already registered.' }))
  await password.fill('Abcdefghi123!')
  await submit.click()
  const emailField = page.locator('.q-field').filter({ has: page.locator('input[name="email"]') })
  await expect(emailField.locator('.q-field__messages')).toContainText('此電子郵件已註冊。')
})

test('ledger and category API errors appear on their associated form fields', async ({ page }) => {
  await page.goto('/categories')
  await expect(page.getByRole('heading', { name: '分類管理' })).toBeVisible()
  await page.getByRole('button', { name: '新增分類' }).click()
  await page.getByLabel('分類名稱').fill('餐飲')
  await page.getByRole('button', { name: '儲存' }).click()
  const categoryField = page.locator('.q-field').filter({ has: page.locator('input[name="categoryName"]') })
  await expect(categoryField.locator('.q-field__messages')).toContainText('相同類型已存在此分類名稱。')
  await page.getByRole('button', { name: '取消' }).click()

  await page.getByRole('tab', { name: '收支記帳' }).click()
  await expect(page.getByTestId('balance')).toHaveText('0.00')
  await page.route('**/api/transactions', route => route.request().method() === 'POST'
    ? route.fulfill({ status: 400, json: { errors: { Amount: ['Amount must have at most two decimal places.'] } } })
    : route.continue())
  await page.getByRole('button', { name: '新增記帳', exact: true }).click()
  await page.getByTestId('categoryId').click()
  await page.getByRole('option', { name: '餐飲（支出）', exact: true }).click()
  await page.getByLabel('金額').fill('1.25')
  await page.getByRole('button', { name: '儲存', exact: true }).click()
  const amountField = page.locator('.q-field').filter({ has: page.locator('input[name="amount"]') })
  await expect(amountField.locator('.q-field__messages')).toContainText('金額最多只能有兩位小數。')
})

test('OpenAPI and Swagger UI', async ({ request, page }) => {
  const base = process.env.MONEYTRACK_API_URL || 'http://127.0.0.1:8080'
  const response = await request.get(base+'/openapi/v1.json')
  expect(response.ok()).toBeTruthy()
  const doc = await response.json()
  expect(doc.components.schemas.TransactionType.enum).toEqual(['Income','Expense'])
  expect(doc.paths['/api/transactions'].post.security).toEqual([{Bearer:[]}])
  expect(doc.paths['/api/auth/login'].post.parameters).toEqual(expect.arrayContaining([expect.objectContaining({name:'X-MoneyTrack-CSRF',required:true})]))
  await page.goto(base+'/swagger/index.html')
  await expect(page.getByRole('heading',{name:'MoneyTrack API'})).toBeVisible()
  await expect(page.getByRole('button',{name:'Authorize',exact:true}).first()).toBeVisible()
  // The production documentation uses the same /api proxy as the application.
  await page.goto('/api/swagger/index.html')
  await expect(page.getByRole('heading',{name:'MoneyTrack API Sandbox'})).toBeVisible()
  const publicDocument = await (await request.get('/api/openapi/public.json')).json()
  expect(publicDocument.servers).toEqual([{url:'/'}])
  expect(Object.keys(publicDocument.paths).every(path => path.startsWith('/api/sandbox/'))).toBeTruthy()
  const guest = page.locator('#operations-Sandbox-Sandbox_Session')
  await guest.locator('.opblock-summary').click()
  await guest.getByRole('button', { name: 'Try it out' }).click()
  const guestResponse = page.waitForResponse(response => response.url().endsWith('/api/sandbox/session') && response.request().method() === 'POST', { timeout: 10000 })
  await guest.getByRole('button', { name: 'Execute', exact: true }).click()
  const sessionResponse = await guestResponse
  expect(sessionResponse.status()).toBe(200)
  const { accessToken } = await sessionResponse.json()
  expect(accessToken).toBeTruthy()
  await page.getByRole('button', { name: 'Authorize', exact: true }).first().click()
  const authorization = page.locator('.auth-container')
  await authorization.locator('input').fill(accessToken)
  await page.getByRole('button', { name: 'Apply credentials', exact: true }).click()
  await page.getByRole('button', { name: 'Close', exact: true }).click()
  const categories = page.locator('#operations-Sandbox-Sandbox_Categories')
  await categories.locator('.opblock-summary').click()
  await categories.getByRole('button', { name: 'Try it out' }).click()
  const categoriesResponse = page.waitForResponse(response => response.url().endsWith('/api/sandbox/categories') && response.request().method() === 'GET', { timeout: 10000 })
  await categories.getByRole('button', { name: 'Execute', exact: true }).click()
  const protectedResponse = await categoriesResponse
  expect(protectedResponse.status()).toBe(200)
  expect(await protectedResponse.json()).toHaveLength(15)
})






test('guest books stay separate from existing members and new registration transfers guest records', async () => {
  const baseURL = process.env.MONEYTRACK_API_URL || 'http://127.0.0.1:8080'
  const a = await apiRequest.newContext({ baseURL, extraHTTPHeaders: { 'X-MoneyTrack-CSRF': '1' } })
  const b = await apiRequest.newContext({ baseURL, extraHTTPHeaders: { 'X-MoneyTrack-CSRF': '1' } })
  const device2 = await apiRequest.newContext({ baseURL, extraHTTPHeaders: { 'X-MoneyTrack-CSRF': '1' } })
  const password = 'Abcd12!x'
  const email = `member-${randomUUID()}@example.invalid`
  const newEmail = `guest-${randomUUID()}@example.invalid`
  const headers = (token: string) => ({Authorization: `Bearer ${token}`})
  const token = async (context: typeof a, path: string, data?: object) => {
    const response = await context.post(path, {data})
    expect(response.ok()).toBeTruthy()
    return (await response.json()).accessToken as string
  }
  try {
    let guest = await token(a, '/api/auth/guest')
    let otherGuest = await token(b, '/api/auth/guest')
    const category = await a.post('/api/categories',{headers:headers(guest),data:{name:'Guest category',type:'Expense'}})
    expect(category.status()).toBe(201)
    const categoryId=(await category.json()).id
    const entry=await a.post('/api/transactions',{headers:headers(guest),data:{categoryId,amount:50,date:'2026-12-30',note:'Guest-only'}})
    expect(entry.status()).toBe(201)
    const entryId=(await entry.json()).id
    expect(await (await b.get('/api/transactions',{headers:headers(otherGuest)})).json()).toEqual([])
    expect((await a.put('/api/localization/preference',{headers:headers(guest),data:{locale:'en-US'}})).status()).toBe(204)
    expect((await a.get('/api/localization?locale=ja-JP')).ok()).toBeTruthy()
    expect((await (await a.get('/api/localization?locale=ja-JP')).json()).locale).toBe('zh-TW')
    expect((await (await a.get('/api/localization?locale=en-US')).json()).messages['nav.ledger']).toBe('Transactions')
    const memberRegister=await device2.post('/api/auth/register',{data:{email,password}})
    expect(memberRegister.status()).toBe(201)
    const memberDevice2=await token(device2,'/api/auth/login',{email,password})
    expect((await device2.put('/api/localization/preference',{headers:headers(memberDevice2),data:{locale:'zh-TW'}})).status()).toBe(204)
    const member=await token(a,'/api/auth/login',{email,password})
    const profile=await (await a.get('/api/auth/me',{headers:headers(member)})).json()
    expect(profile.isGuest).toBe(false)
    expect(profile.locale).toBe('zh-TW')
    expect(await (await a.get('/api/transactions',{headers:headers(member)})).json()).toEqual([])
    expect((await a.get(`/api/transactions/${entryId}`,{headers:headers(member)})).status()).toBe(404)
    expect((await a.post('/api/auth/logout')).status()).toBe(204)
    guest=await token(a,'/api/auth/guest')
    const guestProfile=await (await a.get('/api/auth/me',{headers:headers(guest)})).json()
    expect(guestProfile.isGuest).toBe(true)
    expect(guestProfile.locale).toBe('en-US')
    expect((await a.get(`/api/transactions/${entryId}`,{headers:headers(guest)})).status()).toBe(200)

    // New registration transfers the visitor's existing records and persisted locale.
    expect((await a.post('/api/auth/register',{data:{email:newEmail,password}})).status()).toBe(201)
    const registered=await token(a,'/api/auth/login',{email:newEmail,password})
    expect((await (await a.get('/api/auth/me',{headers:headers(registered)})).json()).locale).toBe('en-US')
    expect((await a.get(`/api/transactions/${entryId}`,{headers:headers(registered)})).status()).toBe(200)
    expect((await a.get('/api/auth/me',{headers:headers(guest)})).status()).toBe(401)
    const registeredOnOtherDevice = await token(b, '/api/auth/login',{email:newEmail,password})
    expect((await (await b.get('/api/auth/me',{headers:headers(registeredOnOtherDevice)})).json()).locale).toBe('en-US')
    expect((await b.get(`/api/transactions/${entryId}`,{headers:headers(registeredOnOtherDevice)})).status()).toBe(200)
    await b.post('/api/auth/logout')
    expect((await a.delete(`/api/transactions/${entryId}`,{headers:headers(registered)})).status()).toBe(204)
    expect((await a.delete(`/api/categories/${categoryId}`,{headers:headers(registered)})).status()).toBe(204)
    await a.post('/api/auth/logout')
    await device2.post('/api/auth/logout')
  } finally {
    await a.dispose(); await b.dispose(); await device2.dispose()
  }
})

test('language setting updates UI and survives reload', async ({ page }) => {
  await page.goto('/ledger')
  await expect(page.getByRole('heading',{name:'收支記帳'})).toBeVisible()
  await page.getByRole('tab',{name:'帳戶'}).click()
  await page.getByTestId('language-select').click()
  await page.getByRole('option',{name:'English',exact:true}).click()
  await expect(page.getByRole('heading',{name:'Account'})).toBeVisible()
  await page.reload()
  await expect(page.getByRole('heading',{name:'Account'})).toBeVisible()
  await page.getByRole('tab',{name:'Transactions'}).click()
  await expect(page.getByRole('heading',{name:'Transactions',level:1})).toBeVisible()
  await page.getByRole('tab',{name:'Account'}).click()
  await page.getByTestId('language-select').click()
  await page.getByRole('option',{name:'繁體中文',exact:true}).click()
  await expect(page.getByRole('heading',{name:'帳戶'})).toBeVisible()
})








test('ledger CSV, transaction pages and password change', async ({ request }) => {
  const base = process.env.MONEYTRACK_API_URL || 'http://127.0.0.1:8080'
  const email = `transfer-${randomUUID()}@example.invalid`
  const password = 'Abcd12!x', newPassword = 'Updated34!x'
  const csrf = { 'X-MoneyTrack-CSRF': '1' }
  expect((await request.post(base+'/api/auth/register',{headers:csrf,data:{email,password}})).status()).toBe(201)
  const login = await request.post(base+'/api/auth/login',{headers:csrf,data:{email,password}})
  const token = (await login.json()).accessToken
  const headers = {...csrf, Authorization:`Bearer ${token}`}
  const csv = 'Date,Type,Category,Amount,Note,Time,Icon\n' + Array.from({length:25},(_,i)=>`2020-01-02,Expense,CSV food,${i+1},"note, ${i+1}",12:30:00,restaurant`).join('\n')
  expect((await request.post(base+'/api/ledger-data/import',{headers,data:{csv}})).status()).toBe(200)
  const first = await (await request.get(base+'/api/transactions/page?offset=0&size=20',{headers})).json()
  const second = await (await request.get(base+'/api/transactions/page?offset=20&size=20',{headers})).json()
  expect(first.items).toHaveLength(20); expect(first.hasMore).toBe(true)
  expect(second.items).toHaveLength(5); expect(second.hasMore).toBe(false)
  expect(first.items[0].categoryIcon).toBe('restaurant'); expect(first.items[0].time).toBe('12:30:00')
  const exported = await (await request.get(base+'/api/ledger-data/export',{headers})).json()
  expect(exported.csv).toContain('"note, 25"')
  expect((await request.post(base+'/api/ledger-data/import',{headers,data:{csv:'Date,Type,Category,Amount,Note\n2020-01-01,Expense,CSV food,-1,bad'}})).status()).toBe(400)
  expect((await request.post(base+'/api/auth/change-password',{headers,data:{currentPassword:password,newPassword}})).status()).toBe(204)
  expect((await request.post(base+'/api/auth/login',{headers:csrf,data:{email,password}})).status()).toBe(401)
  const updated = await request.post(base+'/api/auth/login',{headers:csrf,data:{email,password:newPassword}})
  expect(updated.status()).toBe(200)
  const updatedHeaders = {...csrf,Authorization:`Bearer ${(await updated.json()).accessToken}`}
  for (const row of [...first.items,...second.items]) expect((await request.delete(base+`/api/transactions/${row.id}`,{headers:updatedHeaders})).status()).toBe(204)
  expect((await request.delete(base+`/api/categories/${first.items[0].categoryId}`,{headers:updatedHeaders})).status()).toBe(204)
})

test('mobile ledger loads additional records and returns to top', async ({ page, request }) => {
  const base = process.env.MONEYTRACK_API_URL || 'http://127.0.0.1:8080'
  const email = `scroll-${randomUUID()}@example.invalid`, password = 'Abcd12!x'
  const csrf = {'X-MoneyTrack-CSRF':'1'}
  expect((await request.post(base+'/api/auth/register',{headers:csrf,data:{email,password}})).status()).toBe(201)
  const logged = await request.post(base+'/api/auth/login',{headers:csrf,data:{email,password}})
  const headers = {...csrf,Authorization:`Bearer ${(await logged.json()).accessToken}`}
  const csv = 'Date,Type,Category,Amount,Note\n' + Array.from({length:45},(_,i)=>`2020-01-02,Expense,Scroll,1,Row ${i}`).join('\n')
  expect((await request.post(base+'/api/ledger-data/import',{headers,data:{csv}})).status()).toBe(200)
  await page.setViewportSize({width:390,height:844})
  await page.goto('/login')
  await page.getByLabel('電子郵件').fill(email); await page.getByLabel('密碼', {exact:true}).fill(password)
  await page.getByRole('button',{name:'登入',exact:true}).click()
  const area = page.getByTestId('records-scroll'), records = page.getByTestId('transaction-row')
  await expect(records).toHaveCount(20)
  await page.getByRole('button',{name:'查詢條件'}).click()
  await area.evaluate(el=>el.scrollTop=el.scrollHeight)
  await expect(records).toHaveCount(40)
  await expect(page.getByRole('button',{name:'查詢條件'})).toHaveAttribute('aria-expanded','false')
  await area.evaluate(el=>el.scrollTop=el.scrollHeight)
  await expect(records).toHaveCount(45)
  await page.getByRole('button',{name:'回到頂部'}).click()
  await expect.poll(()=>area.evaluate(el=>el.scrollTop)).toBe(0)
  await expect(records).toHaveCount(45)
  const rows = await (await request.get(base+'/api/transactions',{headers})).json()
  for (const row of rows) await request.delete(base+`/api/transactions/${row.id}`,{headers})
  await request.delete(base+`/api/categories/${rows[0].categoryId}`,{headers})
})
