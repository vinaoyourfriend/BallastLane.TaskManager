import { randomUUID } from 'node:crypto'
import { test, expect } from '@playwright/test'
import type { Page } from '@playwright/test'

const password = 'Password123!'
const issues = new WeakMap<Page, string[]>()

test.beforeEach(async ({ page }, info) => {
  const messages: string[] = []
  issues.set(page, messages)
  page.on('pageerror', (error) => messages.push(error.message))
  page.on('console', (message) => {
    if (!['warning', 'error'].includes(message.type())) return
    // Expected negative HTTP responses remain visible in DevTools. Do not suppress application warnings/errors.
    const expected = message
      .text()
      .match(/^Failed to load resource: the server responded with a status of (\d+)/)
    const allowed = [
      ...(info.tags.includes('@negative-400') ? ['400'] : []),
      ...(info.tags.includes('@negative-401') ? ['401'] : []),
      ...(info.tags.includes('@negative-503') ? ['503'] : []),
    ]
    if (message.type() === 'error' && expected && allowed.includes(expected[1])) return
    messages.push(message.type() + ': ' + message.text())
  })
})
test.afterEach(async ({ page }) => {
  expect(issues.get(page) ?? []).toEqual([])
})

async function signIn(page: Page, email: string, secret = password) {
  await page.getByLabel('Email', { exact: true }).fill(email)
  await page.getByLabel('Password', { exact: true }).fill(secret)
  await page.getByRole('button', { name: 'Sign in', exact: true }).click()
  await expect(page.getByRole('heading', { name: 'Your tasks.' })).toBeVisible()
}
async function register(page: Page) {
  const email = 'browser-' + randomUUID() + '@example.test'
  await page.goto('/')
  await page.getByRole('button', { name: 'Create an account' }).click()
  await page.getByLabel('Email', { exact: true }).fill(email)
  await page.getByLabel('Password', { exact: true }).fill(password)
  await page.getByRole('button', { name: 'Create account', exact: true }).click()
  await expect(page.getByText('Account created. Sign in to open your workspace.')).toBeVisible()
  await signIn(page, email)
  return email
}
async function createTask(page: Page, title: string) {
  await page.getByRole('button', { name: 'New task', exact: true }).click()
  await page.getByLabel('Title', { exact: true }).fill(title)
  await page.getByLabel('Description', { exact: true }).fill('A browser-verified task.')
  await page.getByLabel('Due date', { exact: true }).fill('2020-01-01')
  await page.getByRole('button', { name: 'Create task', exact: true }).click()
  await expect(page.getByRole('article', { name: title, exact: true })).toBeVisible()
}

test('happy path: opens anonymously, registers, signs in, completes CRUD and signs out with a clean console', async ({
  page,
}, info) => {
  await page.goto('/')
  await expect(page.getByRole('heading', { name: 'Welcome back.' })).toBeVisible()
  await page.screenshot({ path: info.outputPath('sign-in.png'), fullPage: true })
  await page.getByRole('button', { name: 'Create an account' }).click()
  const email = 'browser-' + randomUUID() + '@example.test'
  await page.getByLabel('Email', { exact: true }).fill(email)
  await page.getByLabel('Password', { exact: true }).fill(password)
  await page.getByRole('button', { name: 'Create account', exact: true }).click()
  await expect(page.getByText('Account created. Sign in to open your workspace.')).toBeVisible()
  await signIn(page, email)
  await expect(page.getByText('A little space to get started.')).toBeVisible()
  await page.getByRole('button', { name: 'New task', exact: true }).click()
  await page.getByRole('button', { name: 'Create task', exact: true }).click()
  await expect(page.getByLabel('Title', { exact: true })).toBeFocused()
  await expect(page.getByText('Title is required.')).toBeVisible()
  await page.getByLabel('Title', { exact: true }).fill('Review the browser flow')
  await page.getByLabel('Due date', { exact: true }).fill('2020-01-01')
  await page.getByRole('button', { name: 'Create task', exact: true }).click()
  const row = page.getByRole('article', { name: 'Review the browser flow', exact: true })
  await expect(row.getByText('Overdue')).toBeVisible()
  await row.getByRole('button', { name: 'Edit task: Review the browser flow', exact: true }).click()
  await page.getByLabel('Status', { exact: true }).selectOption('Done')
  await page.getByRole('button', { name: 'Save changes', exact: true }).click()
  await expect(row.getByText('Done', { exact: true })).toBeVisible()
  await expect(row.getByText('Overdue')).toHaveCount(0)
  await page.reload()
  await expect(row.getByText('Done', { exact: true })).toBeVisible()
  await row
    .getByRole('button', { name: 'Delete task: Review the browser flow', exact: true })
    .click()
  await page.getByRole('button', { name: 'Keep task', exact: true }).click()
  await expect(row).toBeVisible()
  await row
    .getByRole('button', { name: 'Delete task: Review the browser flow', exact: true })
    .click()
  await page.getByRole('button', { name: 'Delete task', exact: true }).click()
  await expect(row).toHaveCount(0)
  await page.getByRole('button', { name: 'Sign out', exact: true }).click()
  await expect(page.getByRole('heading', { name: 'Welcome back.' })).toBeVisible()
  await signIn(page, email)
  await expect(page.getByText('A little space to get started.')).toBeVisible()
})

test(
  'negative: isolates users and clears an expired session (expected HTTP 401)',
  { tag: '@negative-401' },
  async ({ page, browser, baseURL }) => {
    await register(page)
    const response = page.waitForResponse(
      (response) => response.url().endsWith('/api/tasks') && response.request().method() === 'POST',
    )
    await createTask(page, 'Private task')
    const task = await (await response).json()
    const other = await browser.newContext({ baseURL })
    try {
      const second = await other.newPage()
      await register(second)
      await expect(second.getByRole('article', { name: 'Private task', exact: true })).toHaveCount(
        0,
      )
      const forbidden = await other.request.get('/api/tasks/' + task.id)
      expect(forbidden.status()).toBe(404)
    } finally {
      await other.close()
    }
    const token = await (await page.request.get('/api/auth/csrf')).json()
    const logout = await page.request.post('/api/auth/logout', {
      headers: { 'X-CSRF-TOKEN': token.requestToken },
    })
    expect(logout.status()).toBe(204)
    await page.getByRole('button', { name: 'Refresh tasks', exact: true }).click()
    await expect(page.getByRole('heading', { name: 'Welcome back.' })).toBeVisible()
    await expect(page.getByRole('status')).toHaveText('Your session has expired. Sign in again.')
    await expect(page.getByRole('article')).toHaveCount(0)
  },
)

test(
  'negative: recovers from task loading failure (expected HTTP 503)',
  { tag: '@negative-503' },
  async ({ page }) => {
    let allowRecovery = false
    await page.route('**/api/tasks', async (route) => {
      if (!allowRecovery && route.request().method() === 'GET') {
        await route.fulfill({
          status: 503,
          contentType: 'text/plain',
          body: 'Temporarily unavailable',
        })
      } else await route.continue()
    })
    await register(page)
    await expect(page.getByRole('alert')).toContainText('try again')
    allowRecovery = true
    await page.getByRole('button', { name: 'Try again', exact: true }).click()
    await expect(page.getByText('A little space to get started.')).toBeVisible()
    await expect(page.getByRole('heading', { name: 'Your tasks.' })).toBeVisible()
  },
)

test('renders the demo workspace and keyboard-accessible dialog without horizontal overflow', async ({
  page,
}, info) => {
  await page.goto('/')
  await signIn(page, 'demo@ballastlane.test', 'DemoPassword123!')
  await createTask(page, 'Send the project walkthrough')
  await expect(page.getByText('Overdue', { exact: true })).toBeVisible()
  await page.screenshot({ path: info.outputPath('workspace.png'), fullPage: true })
  await page.getByLabel('Search tasks', { exact: true }).fill('Review authorization')
  await expect(page.getByRole('article')).toHaveCount(1)
  await page.getByLabel('Search tasks', { exact: true }).fill('')
  const opener = page.getByRole('button', { name: 'New task', exact: true })
  await opener.click()
  await expect(page.getByLabel('Title', { exact: true })).toBeFocused()
  for (let i = 0; i < 15; i++) {
    await page.keyboard.press('Tab')
    expect(
      await page.evaluate(() => document.querySelector('dialog')?.contains(document.activeElement)),
    ).toBe(true)
  }
  await page.screenshot({ path: info.outputPath('task-dialog.png'), fullPage: false })
  await page.keyboard.press('Escape')
  await expect(page.getByRole('dialog')).toHaveCount(0)
  await expect(opener).toBeFocused()
  const width = info.project.name === 'mobile' ? 320 : 1024
  await page.setViewportSize({ width, height: 900 })
  expect(await page.evaluate(() => document.documentElement.scrollWidth <= window.innerWidth)).toBe(
    true,
  )
  await opener.click()
  expect(
    await page
      .getByRole('dialog')
      .evaluate((element) => element.scrollWidth <= element.clientWidth),
  ).toBe(true)
  await page.screenshot({ path: info.outputPath('narrow-dialog.png'), fullPage: false })
  await page.keyboard.press('Escape')
  await page
    .getByRole('button', { name: 'Delete task: Send the project walkthrough', exact: true })
    .click()
  await page.getByRole('button', { name: 'Delete task', exact: true }).click()
  await expect(
    page.getByRole('article', { name: 'Send the project walkthrough', exact: true }),
  ).toHaveCount(0)
})

test(
  'negative: wrong password feedback then successful login (expected HTTP 401)',
  { tag: '@negative-401' },
  async ({ page }) => {
    await page.goto('/')
    await page.getByLabel('Email', { exact: true }).fill('demo@ballastlane.test')
    await page.getByLabel('Password', { exact: true }).fill('WrongPassword123!')
    await page.getByRole('button', { name: 'Sign in', exact: true }).click()
    await expect(page.getByRole('alert')).toContainText('email or password is incorrect')
    await signIn(page, 'demo@ballastlane.test', 'DemoPassword123!')
  },
)

test(
  'negative: registration password policy feedback (expected HTTP 400)',
  { tag: '@negative-400' },
  async ({ page }) => {
    await page.goto('/')
    await page.getByRole('button', { name: 'Create an account' }).click()
    await page
      .getByLabel('Email', { exact: true })
      .fill('browser-' + randomUUID() + '@example.test')
    await page.getByLabel('Password', { exact: true }).fill('alllowercasepassword')
    await page.getByRole('button', { name: 'Create account', exact: true }).click()
    await expect(page.getByLabel('Password', { exact: true })).toHaveAttribute(
      'aria-invalid',
      'true',
    )
    await expect(page.getByRole('alert')).toBeVisible()
    await page.getByLabel('Password', { exact: true }).fill(password)
    await page.getByRole('button', { name: 'Create account', exact: true }).click()
    await expect(page.getByText('Account created. Sign in to open your workspace.')).toBeVisible()
  },
)
