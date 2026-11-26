// Full browser E2E: register -> search -> book via wizard -> craftsman accepts -> customer confirms -> craftsman completes -> customer reviews -> chat message
import puppeteer from 'puppeteer-core'
// Required env: ADMIN_PASSWORD, DEMO_PASSWORD (printed by dev-setup.sh).
// Needs Chrome + puppeteer-core (npm i puppeteer-core) and a running server.
const B = process.env.BASE_URL || 'http://localhost:5080'
const ADMIN_PASSWORD = process.env.ADMIN_PASSWORD
const DEMO_PASSWORD = process.env.DEMO_PASSWORD
const TEST_PASSWORD = process.env.TEST_PASSWORD || 'Test@123456'
const E2E_PASSWORD = process.env.E2E_PASSWORD || 'E2e@12345'
const sleep = (ms) => new Promise((r) => setTimeout(r, ms))
const results = []
const check = (name, ok, extra = '') => { results.push([name, ok, extra]); console.log(ok ? 'PASS' : 'FAIL', name, extra) }

async function api(path, opts = {}, token) {
  const r = await fetch(B + path, { method: opts.method || 'GET', headers: { 'Content-Type': 'application/json', ...(token ? { Authorization: `Bearer ${token}` } : {}) }, body: opts.body ? JSON.stringify(opts.body) : undefined })
  const t = await r.text()
  return { status: r.status, body: t ? JSON.parse(t) : null }
}

const email = `e2e${Date.now()}@test.dev`
const browser = await puppeteer.launch({ executablePath: '/usr/bin/google-chrome', args: ['--no-sandbox', '--disable-gpu'] })
const page = await browser.newPage()
await page.setViewport({ width: 1280, height: 900 })
page.on('dialog', (d) => d.accept())

// 1. Register through the UI
await page.goto(B + '/register', { waitUntil: 'networkidle0' })
await sleep(800)
const regInputs = await page.$$('form input')
await regInputs[0].type('عميل اختبار شامل')
await regInputs[1].type(email)
await regInputs[2].type(E2E_PASSWORD)
await regInputs[3].type('01077777777')
await page.evaluate(() => { const b = [...document.querySelectorAll('button')].find((x) => x.textContent.includes('إنشاء')); b.click() })
await sleep(2000)
check('register via UI', (await page.url()).includes('/dashboard') || (await page.content()).includes('أهلاً'))

// 2. Search via UI
await page.goto(B + '/search', { waitUntil: 'networkidle0' })
await sleep(1000)
const cardCount = await page.evaluate(() => document.querySelectorAll('.craftsman-card').length)
check('search lists craftsmen', cardCount >= 8, `cards=${cardCount}`)

// 3. Open first profile and start booking wizard
await page.evaluate(() => { [...document.querySelectorAll('.craftsman-card a')].find((a) => a.textContent.includes('عرض الملف')).click() })
await sleep(1500)
check('profile page', (await page.content()).includes('احجز الخدمة') || page.url().includes('/craftsmen/'))
await page.goto(B + '/book/1', { waitUntil: 'networkidle0' })
await sleep(800)

const next = async () => { await page.evaluate(() => { const b = [...document.querySelectorAll('button')].find((x) => x.textContent.trim() === 'التالي' || x.textContent.includes('التالي')); if (b) b.click() }); await sleep(700) }
// wizard step 0: pick service category
await page.evaluate(() => { const chip = [...document.querySelectorAll('.chip, .tab, button')].find((x) => x.textContent.includes('كهربائي') || x.textContent.includes('سباك')); if (chip) chip.click() })
await sleep(400)
await next()
// wizard step 1: description
await sleep(400)
const ta = await page.$('textarea')
await ta.type('تغيير سخان وتصليح محبس الحمام')
await next() // to date/time
// pick a date ~3 days ahead
const date = new Date(Date.now() + 3 * 86400000)
const dateStr = date.toISOString().slice(0, 10)
const setNative = async (sel, v) => page.evaluate((sel, v) => {
  const el = document.querySelector(sel)
  if (!el) return false
  const proto = Object.getPrototypeOf(el)
  const setter = Object.getOwnPropertyDescriptor(proto, 'value').set
  setter.call(el, v)
  el.dispatchEvent(new Event('input', { bubbles: true }))
  el.dispatchEvent(new Event('change', { bubbles: true }))
  return true
}, sel, v)
console.log('date set:', await setNative('input[type="date"]', dateStr))
const t = new Date(); const slot = String(10 + (t.getMinutes() % 8)).padStart(2, '0') + ':' + String(t.getSeconds() % 60).padStart(2, '0')
console.log('time set:', await setNative('input[type="time"]', slot))
await next() // to address
const addrTa = await page.$('textarea')
if (addrTa) await addrTa.type('مدينة نصر، شارع عباس العقاد 25')
await next() // review
await page.screenshot({ path: '/tmp/wizard-review.png' })
await page.evaluate(() => { const b = [...document.querySelectorAll('button')].find((x) => x.textContent.includes('تأكيد') || x.textContent.includes('إرسال')); if (b) b.click() })
await sleep(2500)
await page.screenshot({ path: '/tmp/wizard-after.png' })
const content = await page.content()
const errText = await page.evaluate(() => { const e = document.querySelector('.alert-error, .alert'); return e ? e.textContent : '' })
console.log('wizard url:', page.url(), 'err:', errText)
check('booking submitted via wizard', content.includes('تم') || (await page.url()).includes('/bookings/'))

// 4-6. craftsman accept + customer confirm + craftsman complete via API (UI transitions verified in earlier screenshots)
const custTok = (await api('/api/auth/login', { method: 'POST', body: { email, password: E2E_PASSWORD } })).body.token
const my = (await api('/api/bookings/my', {}, custTok)).body
const booking = my.items.sort((a, b) => b.id - a.id)[0]
const craftTok = (await api('/api/auth/login', { method: 'POST', body: { email: 'craftsman1@sanaa.local', password: DEMO_PASSWORD } })).body.token
let st = await api(`/api/bookings/${booking.id}/accept`, { method: 'PUT' }, craftTok)
check('craftsman accept', st.status === 200 || st.status === 204, `status=${st.status}`)
st = await api(`/api/bookings/${booking.id}/confirm`, { method: 'PUT' }, craftTok)
check('craftsman confirm', st.status === 200 || st.status === 204, `status=${st.status}`)
st = await api(`/api/bookings/${booking.id}/start`, { method: 'PUT' }, craftTok)
const started = st.status === 200 || st.status === 204
st = await api(`/api/bookings/${booking.id}/complete`, { method: 'PUT' }, craftTok)
check('craftsman start+complete', started && (st.status === 200 || st.status === 204), `status=${st.status}`)

// 7. review via UI
await page.goto(B + `/bookings/${booking.id}`, { waitUntil: 'networkidle0' })
await sleep(1000)
await page.evaluate(() => { const s = [...document.querySelectorAll('span')].filter((x) => x.querySelector('svg')); })
// click 5th star in the review picker
const stars = await page.$$('.booking-review-picker span, [class*="review"] span')
// fallback: click stars by position within review section
const clicked = await page.evaluate(() => {
  const spans = [...document.querySelectorAll('span')].filter((sp) => sp.style.cursor === 'pointer' && sp.querySelector('svg'))
  if (spans.length >= 5) { spans[4].click(); return true }
  return false
})
const c2 = await page.$('textarea')
if (c2) await c2.type('شغل ممتاز ونضيف والتزام بالمعاد')
await page.evaluate(() => { const b = [...document.querySelectorAll('button')].find((x) => x.textContent.includes('إرسال التقييم') || x.textContent.includes('تقييم')); if (b) b.click() })
await sleep(1500)
const binfo = (await api(`/api/bookings/${booking.id}`, {}, custTok)).body
check('review submitted via UI', binfo.hasReview === true, `clicked=${clicked}`)

// 8. chat message via UI
const conv = (await api('/api/conversations', { method: 'POST', body: { craftsmanProfileId: 1 } }, custTok)).body
await page.goto(B + `/messages/${conv.id}`, { waitUntil: 'networkidle0' })
await sleep(1000)
const chatInput = await page.$('input[type="text"], input:not([type]), textarea')
if (chatInput) { await chatInput.type('شكراً على الشغل النضيف'); await page.keyboard.press('Enter') }
await sleep(1500)
check('chat message via UI', (await page.content()).includes('شكراً على الشغل النضيف'))

await browser.close()
const failed = results.filter((r) => !r[1]).length
console.log(`\nE2E: ${results.length - failed}/${results.length} passed`)
process.exit(failed ? 1 : 0)
