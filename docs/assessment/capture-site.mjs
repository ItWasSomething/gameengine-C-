// Seeds a throwaway MyEngine Games server with demo content and screenshots
// the pages the design reviewers commented on. Used for the before/after
// evidence of the feedback refinement (docs/assessment, Unit 25 B.M2/C.M3).
//
// Usage (server must already run in Development with an EMPTY data folder):
//   node docs/assessment/capture-site.mjs <baseUrl> <outDir> <prefix>
// e.g. node docs/assessment/capture-site.mjs http://127.0.0.1:5090 docs/assessment/figures/feedback before
//
// Everything is seeded through the public API with the Development-only
// dev-login, so the screenshots show what a visitor would see. Covers are
// drawn on a canvas inside headless Chrome; builds are tiny stored ZIPs.

import { spawn } from 'node:child_process'
import { mkdir, writeFile, rm } from 'node:fs/promises'
import { resolve } from 'node:path'
import { tmpdir } from 'node:os'

const [base = 'http://127.0.0.1:5090', outArg = 'docs/assessment/figures/feedback', prefix = 'shot'] = process.argv.slice(2)
const out = resolve(outArg)
await mkdir(out, { recursive: true })
const profile = resolve(tmpdir(), 'myengine-capture-' + Date.now())

const chrome = spawn('C:/Program Files/Google/Chrome/Application/chrome.exe', [
  '--headless=new', '--no-first-run', '--no-default-browser-check', '--hide-scrollbars',
  '--remote-debugging-port=9225', `--user-data-dir=${profile}`,
  '--use-angle=swiftshader', '--enable-unsafe-swiftshader', 'about:blank',
], { windowsHide: true, stdio: 'ignore' })

const wait = ms => new Promise(r => setTimeout(r, ms))
let socket
try {
  let endpoint
  for (let i = 0; i < 75 && !endpoint; i++) {
    try { endpoint = (await (await fetch('http://127.0.0.1:9225/json')).json()).find(t => t.type === 'page')?.webSocketDebuggerUrl } catch {}
    if (!endpoint) await wait(200)
  }
  if (!endpoint) throw new Error('Headless Chrome did not start')
  socket = new WebSocket(endpoint)
  await new Promise((res, rej) => { socket.onopen = res; socket.onerror = rej })
  let seq = 0
  const pending = new Map()
  const exceptions = []
  socket.onmessage = ({ data }) => {
    const m = JSON.parse(data)
    if (m.method === 'Runtime.exceptionThrown') exceptions.push(m.params.exceptionDetails.exception?.description ?? m.params.exceptionDetails.text)
    if (pending.has(m.id)) { const p = pending.get(m.id); pending.delete(m.id); m.error ? p.rej(new Error(m.error.message)) : p.res(m.result) }
  }
  const send = (method, params = {}) => new Promise((res, rej) => { const id = ++seq; pending.set(id, { res, rej }); socket.send(JSON.stringify({ id, method, params })) })
  const evaluate = async expression => {
    const r = await send('Runtime.evaluate', { expression, returnByValue: true, awaitPromise: true })
    if (r.exceptionDetails) throw new Error(r.exceptionDetails.exception?.description ?? r.exceptionDetails.text)
    return r.result.value
  }
  await send('Runtime.enable')
  await send('Page.enable')

  const viewport = async (width, height, mobile = false) =>
    send('Emulation.setDeviceMetricsOverride', { width, height, deviceScaleFactor: 1, mobile })
  const scheme = async dark => send('Emulation.setEmulatedMedia', { features: [{ name: 'prefers-color-scheme', value: dark ? 'dark' : 'light' }, { name: 'prefers-reduced-motion', value: 'reduce' }] })
  const go = async (path, settle = 1800) => { await send('Page.navigate', { url: base + path }); await wait(settle) }
  const shot = async (name, fullPage = false) => {
    const params = { format: 'png' }
    if (fullPage) {
      const { cssContentSize } = await send('Page.getLayoutMetrics')
      params.clip = { x: 0, y: 0, width: cssContentSize.width, height: Math.min(cssContentSize.height, 4000), scale: 1 }
      params.captureBeyondViewport = true
    }
    const { data } = await send('Page.captureScreenshot', params)
    await writeFile(`${out}/${prefix}-${name}.png`, Buffer.from(data, 'base64'))
    console.log('saved', `${prefix}-${name}.png`)
  }

  // ---- Seed (only if the server is empty) -------------------------------------------------
  await viewport(1440, 1000)
  await scheme(false)
  await go('/', 1200)
  const seeded = await evaluate(`fetch('/api/games').then(r => r.json()).then(d => d.total)`)
  if (seeded === 0) {
    console.log('seeding demo content...')
    const result = await evaluate(`(async () => {
      const H = { 'X-MyEngine': '1' }
      const login = name => fetch('/auth/dev-login', { method: 'POST', headers: { ...H, 'Content-Type': 'application/json' }, body: JSON.stringify({ username: name }) })
      const logout = () => fetch('/auth/logout', { method: 'POST', headers: H })

      // Pixel-art-ish cover: sky gradient, sun, hills, blocky platforms, a hero square.
      const cover = (sky, ground, accent, seed) => new Promise(res => {
        const c = document.createElement('canvas'); c.width = 640; c.height = 360
        const g = c.getContext('2d'); g.imageSmoothingEnabled = false
        let s = seed; const rnd = () => (s = (s * 9301 + 49297) % 233280) / 233280
        const grad = g.createLinearGradient(0, 0, 0, 360); grad.addColorStop(0, sky[0]); grad.addColorStop(1, sky[1])
        g.fillStyle = grad; g.fillRect(0, 0, 640, 360)
        g.fillStyle = accent; g.fillRect(470, 50, 60, 60)
        for (let i = 0; i < 40; i++) { g.fillStyle = 'rgba(255,255,255,' + (0.2 + rnd() * 0.5) + ')'; g.fillRect(rnd() * 640, rnd() * 180, 3, 3) }
        g.fillStyle = ground[0]
        for (let x = 0; x < 640; x += 40) { const h = 60 + rnd() * 70; g.fillRect(x, 360 - h, 40, h) }
        g.fillStyle = ground[1]
        for (let i = 0; i < 4; i++) g.fillRect(60 + i * 140 + rnd() * 30, 150 + rnd() * 80, 90, 16)
        g.fillStyle = accent; g.fillRect(120, 230, 24, 24); g.fillStyle = '#000'; g.fillRect(134, 236, 4, 4)
        c.toBlob(res, 'image/png')
      })

      // Minimal "stored" ZIP with one text entry (CRC32 included) — enough
      // for the server's signature check and for the download to unzip.
      const zip = text => {
        const enc = new TextEncoder(), name = enc.encode('readme.txt'), data = enc.encode(text)
        let crc = -1; for (const b of data) { crc ^= b; for (let k = 0; k < 8; k++) crc = (crc >>> 1) ^ (0xEDB88320 & -(crc & 1)) } crc = (crc ^ -1) >>> 0
        const local = new DataView(new ArrayBuffer(30)), central = new DataView(new ArrayBuffer(46)), end = new DataView(new ArrayBuffer(22))
        local.setUint32(0, 0x04034b50, true); local.setUint16(4, 10, true); local.setUint32(14, crc, true); local.setUint32(18, data.length, true); local.setUint32(22, data.length, true); local.setUint16(26, name.length, true)
        central.setUint32(0, 0x02014b50, true); central.setUint16(4, 20, true); central.setUint16(6, 10, true); central.setUint32(16, crc, true); central.setUint32(20, data.length, true); central.setUint32(24, data.length, true); central.setUint16(28, name.length, true)
        const cdOffset = 30 + name.length + data.length
        end.setUint32(0, 0x06054b50, true); end.setUint16(8, 1, true); end.setUint16(10, 1, true); end.setUint32(12, 46 + name.length, true); end.setUint32(16, cdOffset, true)
        return new Blob([local, name, data, central, name, end], { type: 'application/zip' })
      }

      const games = [
        ['ember', 'Ember Run', 'A tiny platformer about a spark that refuses to go out.', 'platformer, pixel-art, short', ['#2b1055', '#d76d77'], ['#1a0b2e', '#ffaf7b'], '#ffd166', 3],
        ['ember', 'Wave Arena', 'Survive endless waves in a retro first-person arena.', 'fps, arcade, retro', ['#0f2027', '#2c5364'], ['#0b1418', '#7fdbda'], '#ef476f', 7],
        ['tuvshin', 'Moss & Stone', 'Push blocks, grow moss, solve 40 calm puzzles.', 'puzzle, relaxing', ['#134e5e', '#71b280'], ['#0d2b22', '#c8e6a0'], '#f4f1de', 11],
        ['tuvshin', 'Night Courier', 'Deliver parcels across rooftops before sunrise.', 'platformer, speedrun', ['#141e30', '#243b55'], ['#0a0f1a', '#8fa3bf'], '#ffbe0b', 19],
        ['ember', 'Rubber Duck Debugger', 'A joke game: talk your bugs away.', 'comedy, short', ['#ffecd2', '#fcb69f'], ['#7a4b3a', '#fff3e0'], '#ffd60a', 23],
      ]
      const slugs = []
      let who = null
      for (const [user, title, tagline, tags, sky, ground, accent, seed] of games) {
        if (who !== user) { await logout(); await login(user); who = user }
        const f = new FormData()
        f.set('title', title); f.set('tagline', tagline); f.set('tags', tags)
        f.set('description', tagline + '\\n\\nControls:\\nA/D or arrows: move\\nSpace: jump\\nJ: attack')
        f.set('version', '1.0'); f.set('changelog', 'First release')
        f.set('build', zip(title + ' demo build'), 'game.zip')
        f.set('cover', await cover(sky, ground, accent, seed), 'cover.png')
        f.append('screenshots', await cover(ground.slice().reverse(), sky, accent, seed + 1), 's1.png')
        f.append('screenshots', await cover(sky.slice().reverse(), ground, accent, seed + 2), 's2.png')
        const r = await fetch('/api/games', { method: 'POST', headers: H, body: f })
        if (!r.ok) throw new Error(title + ': ' + await r.text())
        slugs.push((await r.json()).slug)
      }
      // A second version on the first game, so the versions list has history.
      await logout(); await login('ember')
      const v = new FormData(); v.set('version', '1.1'); v.set('changelog', 'Fixed the double-jump; new level 3'); v.set('build', zip('v1.1'), 'game.zip')
      await fetch('/api/games/' + slugs[0] + '/versions', { method: 'POST', headers: H, body: v })
      // Some community activity from a third account.
      await logout(); await login('tugolduur')
      for (const s of slugs.slice(0, 3)) await fetch('/api/games/' + s + '/like', { method: 'POST', headers: H })
      // Ratings only exist after the refinement; on the old server these 404 and are ignored.
      const stars = [5, 4, 4, 3, 5]
      for (let i = 0; i < slugs.length; i++) await fetch('/api/games/' + slugs[i] + '/rating', { method: 'PUT', headers: { ...H, 'Content-Type': 'application/json' }, body: JSON.stringify({ stars: stars[i] }) })
      await logout(); await login('tuvshin2')
      for (let i = 0; i < 3; i++) await fetch('/api/games/' + slugs[i] + '/rating', { method: 'PUT', headers: { ...H, 'Content-Type': 'application/json' }, body: JSON.stringify({ stars: 5 - i }) })
      await logout(); await login('tugolduur')
      await fetch('/api/games/' + slugs[0] + '/comments', { method: 'POST', headers: { ...H, 'Content-Type': 'application/json' }, body: JSON.stringify({ body: 'Love the colours on level 2!' }) })
      await logout()
      return slugs
    })()`)
    console.log('seeded', result.join(', '))
  }

  // ---- Screenshots -------------------------------------------------------------------------
  const first = await evaluate(`fetch('/api/games?sort=new&pageSize=60').then(r => r.json()).then(d => d.items.find(g => g.title === 'Ember Run').slug)`)

  await viewport(1440, 1000); await scheme(false)
  await go('/'); await shot('home-desktop', true)
  await go(`/games/${first}`); await shot('game-desktop', true)
  await go('/login?next=/new'); await shot('login-desktop')

  await scheme(true)
  await go('/'); await shot('home-dark', true)
  await go(`/games/${first}`); await shot('game-dark')

  await scheme(false)
  await viewport(390, 844, true)
  await go('/'); await shot('home-mobile', true)
  await go(`/games/${first}`); await shot('game-mobile', true)

  // Signed-in pages.
  await viewport(1440, 1000)
  await evaluate(`fetch('/auth/dev-login', { method: 'POST', headers: { 'X-MyEngine': '1', 'Content-Type': 'application/json' }, body: JSON.stringify({ username: 'ember' }) }).then(r => r.status)`)
  await go('/new'); await shot('publish-desktop', true)
  await viewport(390, 844, true)
  await go('/new'); await shot('publish-mobile', true)

  // New screens from the refinement (skipped when the server doesn't have them).
  const hasRatings = await evaluate(`fetch('/api/games/${first}').then(r => r.json()).then(g => 'ratingCount' in g)`)
  if (hasRatings) {
    const other = await evaluate(`fetch('/api/games?pageSize=60').then(r => r.json()).then(d => d.items.find(g => g.title === 'Night Courier').slug)`)
    await viewport(1440, 1000)
    await evaluate(`fetch('/auth/logout', { method: 'POST', headers: { 'X-MyEngine': '1' } }).then(() => fetch('/auth/dev-login', { method: 'POST', headers: { 'X-MyEngine': '1', 'Content-Type': 'application/json' }, body: JSON.stringify({ username: 'tuvshin2' }) })).then(r => r.status)`)
    await go(`/games/${other}`)
    await evaluate(`[...document.querySelectorAll('button.link-btn')].find(b => b.textContent.includes('Report'))?.click()`)
    await wait(400)
    await evaluate(`(() => { const r = document.querySelector('input[name=reason][value=broken]'); r?.click(); document.querySelector('.report-note, form[aria-labelledby=report-title]')?.scrollIntoView({ block: 'center' }) })()`)
    await wait(400); await shot('report-form')
    await evaluate(`fetch('/api/games/${other}/report', { method: 'POST', headers: { 'X-MyEngine': '1', 'Content-Type': 'application/json' }, body: JSON.stringify({ reason: 'broken', details: 'Crashes on start-up on my laptop (Windows 11).' }) }).then(r => r.status)`)
    await go(`/games/${other}`)
    await evaluate(`document.querySelector('.stars-read')?.scrollIntoView({ block: 'center' })`)
    await wait(300); await shot('rating-section')
    // The admin queue needs the server started with Site__Admins=ember.
    await evaluate(`fetch('/auth/logout', { method: 'POST', headers: { 'X-MyEngine': '1' } }).then(() => fetch('/auth/dev-login', { method: 'POST', headers: { 'X-MyEngine': '1', 'Content-Type': 'application/json' }, body: JSON.stringify({ username: 'ember' }) })).then(r => r.status)`)
    await go('/admin/reports'); await shot('admin-reports')
  }

  // Facts the documents quote (tap-target sizes, caption contrast inputs).
  await viewport(390, 844, true)
  await go('/')
  const metrics = await evaluate(`(() => {
    const size = sel => [...document.querySelectorAll(sel)].map(e => { const r = e.getBoundingClientRect(); return Math.round(Math.min(r.width, r.height)) })
    const min = a => a.length ? Math.min(...a) : null
    const label = document.querySelector('.label')
    return {
      smallestTagTapPx: min(size('.tag')), smallestSortTapPx: min(size('.tabs button')),
      labelFontPx: label && getComputedStyle(label).fontSize, labelColor: label && getComputedStyle(label).color,
      bodyFontPx: getComputedStyle(document.body).fontSize,
      horizontalOverflow: document.documentElement.scrollWidth > innerWidth,
    }
  })()`)
  await writeFile(`${out}/${prefix}-metrics.json`, JSON.stringify({ capturedAt: new Date().toISOString(), base, mobileViewport: '390x844', ...metrics, uncaughtExceptions: exceptions }, null, 2))
  console.log('metrics', metrics, 'exceptions', exceptions.length)
} finally {
  try { socket?.close() } catch {}
  chrome.kill()
  await wait(500)
  await rm(profile, { recursive: true, force: true }).catch(() => {})
}
