import puppeteer from 'puppeteer-core'
const B = process.env.BASE_URL || 'http://localhost:5080'
const ADMIN_PASSWORD = process.env.ADMIN_PASSWORD
const DEMO_PASSWORD = process.env.DEMO_PASSWORD
const TEST_PASSWORD = process.env.TEST_PASSWORD || 'Test@123456'
const E2E_PASSWORD = process.env.E2E_PASSWORD || 'E2e@12345'
const sleep = (ms) => new Promise((r) => setTimeout(r, ms))

async function api(path, opts = {}, token) {
  const r = await fetch(B + path, {
    method: opts.method || 'GET',
    headers: { 'Content-Type': 'application/json', ...(token ? { Authorization: `Bearer ${token}` } : {}) },
    body: opts.body ? JSON.stringify(opts.body) : undefined,
  })
  return r.ok ? r.json() : Promise.reject(new Error(path + ' ' + r.status))
}

const browser = await puppeteer.launch({
  executablePath: '/usr/bin/google-chrome',
  args: ['--no-sandbox', '--disable-gpu', '--font-render-hinting=none'],
})
const page = await browser.newPage()
await page.setViewport({ width: 1280, height: 900 })

async function shot(name) { await sleep(1400); await page.screenshot({ path: `/downloads/sanaa-shots/${name}.png` }); console.log('shot', name) }
async function loginAs(token) {
  await page.goto(B + '/login', { waitUntil: 'networkidle0' })
  await page.evaluate((t) => localStorage.setItem('sanaa_token', t), token)
}

// Prepare data: fresh customer with a booking + conversation
let cust
try { cust = await api('/api/auth/login', { method: 'POST', body: { email: 'demo.shots@sanaa.dev', password: TEST_PASSWORD } }) }
catch { cust = await api('/api/auth/register', { method: 'POST', body: { fullName: 'كريم مصطفى', email: 'demo.shots@sanaa.dev', password: TEST_PASSWORD, phone: '01055555555' } }) }
const CT = cust.token
const tomorrow = new Date(Date.now() + 2 * 86400000).toISOString().slice(0, 10)
let booking; try { booking = await api('/api/bookings', { method: 'POST', body: { craftsmanProfileId: 1, serviceCategoryId: 1, description: 'تركيب كشافات وإصلاح فيش المطبخ', preferredDate: tomorrow, preferredTime: '10:00', serviceAddress: 'المعادي، شارع 9، عمارة 12' } }, CT) } catch { booking = (await api('/api/bookings/my', {}, CT)).items[0] }
const conv = await api('/api/conversations', { method: 'POST', body: { craftsmanProfileId: 1 } }, CT)
await api(`/api/conversations/${conv.id}/messages`, { method: 'POST', body: { content: 'لو سمحت تأكد من المعاد، الشغل مستعجل شوية' } }, CT)

// 0. home + search
await page.goto(B + '/', { waitUntil: 'networkidle0' }); await shot('home')
await page.goto(B + '/search', { waitUntil: 'networkidle0' }); await shot('search')
// 1. login page
await page.goto(B + '/login', { waitUntil: 'networkidle0' }); await shot('login')
// 2. register page
await page.goto(B + '/register?type=craftsman', { waitUntil: 'networkidle0' }); await shot('register-craftsman')
// 3. craftsman public profile
await page.goto(B + '/craftsmen/1', { waitUntil: 'networkidle0' }); await shot('profile')
// 4. customer dashboard
await loginAs(CT)
await page.goto(B + '/dashboard', { waitUntil: 'networkidle0' }); await shot('customer-dashboard')
// 5. booking details
await page.goto(B + `/bookings/${booking.id}`, { waitUntil: 'networkidle0' }); await shot('booking-details')
// 6. booking wizard
await page.goto(B + '/book/1', { waitUntil: 'networkidle0' }); await shot('booking-wizard')
// 7. chat
await page.goto(B + `/messages/${conv.id}`, { waitUntil: 'networkidle0' }); await shot('chat')
// 8. craftsman dashboard
const craft = await api('/api/auth/login', { method: 'POST', body: { email: 'craftsman1@sanaa.local', password: DEMO_PASSWORD } })
await loginAs(craft.token)
await page.goto(B + '/dashboard/craftsman', { waitUntil: 'networkidle0' }); await shot('craftsman-dashboard')
// 9. admin dashboard
const admin = await api('/api/auth/login', { method: 'POST', body: { email: 'admin@sanaa.local', password: ADMIN_PASSWORD } })
await loginAs(admin.token)
await page.goto(B + '/admin', { waitUntil: 'networkidle0' }); await shot('admin-dashboard')
// 10. mobile home
await page.setViewport({ width: 390, height: 844 })
await page.goto(B + '/', { waitUntil: 'networkidle0' }); await shot('home-mobile')
await page.goto(B + '/search', { waitUntil: 'networkidle0' }); await shot('search-mobile')
await loginAs(CT)
await page.goto(B + '/dashboard', { waitUntil: 'networkidle0' }); await shot('customer-dashboard-mobile')

await browser.close()
console.log('DONE')
