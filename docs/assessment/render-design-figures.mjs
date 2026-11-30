// Renders every <figure data-figure="name"> in figures/src/design-v3.html to
// figures/<name>.png with headless Chrome (no npm packages needed).
//   node docs/assessment/render-design-figures.mjs
import { spawn } from 'node:child_process'
import { writeFile, rm } from 'node:fs/promises'
import { resolve, dirname } from 'node:path'
import { fileURLToPath, pathToFileURL } from 'node:url'
import { tmpdir } from 'node:os'

const here = dirname(fileURLToPath(import.meta.url))
const page = pathToFileURL(resolve(here, 'figures/src/design-v3.html')).href
const profile = resolve(tmpdir(), 'myengine-figures-' + Date.now())
const chrome = spawn('C:/Program Files/Google/Chrome/Application/chrome.exe', [
  '--headless=new', '--no-first-run', '--hide-scrollbars', '--remote-debugging-port=9226', `--user-data-dir=${profile}`, 'about:blank',
], { windowsHide: true, stdio: 'ignore' })
const wait = ms => new Promise(r => setTimeout(r, ms))
let socket
try {
  let endpoint
  for (let i = 0; i < 75 && !endpoint; i++) {
    try { endpoint = (await (await fetch('http://127.0.0.1:9226/json')).json()).find(t => t.type === 'page')?.webSocketDebuggerUrl } catch {}
    if (!endpoint) await wait(200)
  }
  socket = new WebSocket(endpoint)
  await new Promise((res, rej) => { socket.onopen = res; socket.onerror = rej })
  let seq = 0
  const pending = new Map()
  socket.onmessage = ({ data }) => { const m = JSON.parse(data); const p = pending.get(m.id); if (p) { pending.delete(m.id); m.error ? p.rej(new Error(m.error.message)) : p.res(m.result) } }
  const send = (method, params = {}) => new Promise((res, rej) => { const id = ++seq; pending.set(id, { res, rej }); socket.send(JSON.stringify({ id, method, params })) })
  await send('Page.enable')
  await send('Emulation.setDeviceMetricsOverride', { width: 1800, height: 1200, deviceScaleFactor: 1, mobile: false })
  await send('Page.navigate', { url: page })
  await wait(1500)
  const { result } = await send('Runtime.evaluate', { returnByValue: true, expression: `[...document.querySelectorAll('figure[data-figure]')].map(f => { const r = f.getBoundingClientRect(); return { name: f.dataset.figure, x: r.left + scrollX, y: r.top + scrollY, w: r.width, h: r.height } })` })
  for (const f of result.value) {
    const { data } = await send('Page.captureScreenshot', { format: 'png', captureBeyondViewport: true, clip: { x: f.x, y: f.y, width: f.w, height: f.h, scale: 1 } })
    await writeFile(resolve(here, 'figures', f.name + '.png'), Buffer.from(data, 'base64'))
    console.log('saved figures/' + f.name + '.png', Math.round(f.w) + 'x' + Math.round(f.h))
  }
} finally {
  try { socket?.close() } catch {}
  chrome.kill()
  await wait(400)
  await rm(profile, { recursive: true, force: true }).catch(() => {})
}
