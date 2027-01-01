// Small helpers the three layouts share.
const $ = id => document.getElementById(id);
const town = () => $('game')?.contentWindow;
// Presses a key in the game, for the page's own buttons.
function press(key, code) { const w = town(); if (!w) return; for (const t of ['keydown', 'keyup']) setTimeout(() => w.dispatchEvent(new w.KeyboardEvent(t, { key: key.toLowerCase(), code: 'Key' + key, keyCode: code, which: code, bubbles: true })), t === 'keyup' ? 90 : 0); w.document.getElementById('canvas')?.focus(); }
function full(el) { document.fullscreenElement ? document.exitFullscreen() : (el || document.documentElement).requestFullscreen?.(); }
// The town's name and how many live there, from the running game.
function watch(show) { setInterval(() => { try { const m = town().birbEngine.state().match(/^town (.+?), tick \d+, (\d+) dot-men/); if (m) show(m[1], +m[2]); } catch { } }, 1000); }
// A few dot-men strolling along the top of a bar.
function walkers(bar) { ['#2f62d0', '#d84030', '#e8c040', '#3c9a3c', '#8a4fc0'].forEach((c, i) => { const s = document.createElement('i'); s.className = 'walk'; s.style.cssText = `--c:${c};--t:${70 + i * 17}s;--n:${220 + i * 30};--d:-${i * 23 + 5}s;--still:${12 + i * 17}%`; bar.append(s); }); }
// Hills and flowers out of big square pixels, in the town's greens.
function meadow(canvas, horizon = .55, clouds = true) {
  const w = canvas.width = 240, h = canvas.height = 135, g = canvas.getContext('2d'); let seed = 7; const r = () => (seed = seed * 16807 % 2147483647) / 2147483647;
  const sky = ['#6fa8ec', '#7db3f0', '#8dbff3', '#a2cdf6', '#b9dcf8', '#d0e9fa'];
  for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const s = Math.min(5, y / (h * horizon) * 6 + (r() < .12 ? 1 : 0)); g.fillStyle = sky[s | 0]; g.fillRect(x, y, 1, 1); }
  g.fillStyle = '#fff'; for (const [cx, cy, n] of clouds ? [[38, 20, 15], [196, 26, 18]] : []) for (let i = 0; i < n * 5; i++) { const a = (r() - .5) * 2, b = r() * (1 - a * a); g.fillRect(cx + a * n | 0, cy - b * n * .4 | 0, 2, 1); }
  for (const [base, amp, len, cols] of [[horizon, 9, 46, ['#7fb886', '#78b07f', '#86bf8d']], [horizon + .09, 11, 71, ['#5f9a5c', '#588f4c', '#67a364']], [horizon + .24, 7, 58, ['#4f8a45', '#588f4c', '#4a8040']]])
    for (let x = 0; x < w; x++) { const top = h * base + Math.sin(x / len * 3 + len) * amp + Math.sin(x / len * 7.3) * amp * .25 | 0; for (let y = top; y < h; y++) { g.fillStyle = cols[r() < .75 ? 0 : r() < .5 ? 1 : 2]; g.fillRect(x, y, 1, 1); } }
  for (let i = 0; i < 70; i++) { g.fillStyle = ['#f4b6c8', '#f2d15c', '#ffffff'][i % 3]; g.fillRect(r() * w | 0, h * (horizon + .3) + r() * h * .4 | 0, 1, 1); }
}
