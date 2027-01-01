// Plays the browser version in a hidden Edge and Firefox, on a big screen and as a phone, and checks the page around it.
//   node web/check.js <built folder> [folder for pictures]            ends with DOTBURG WEB CHECK PASS or FAIL
//   node web/check.js <built folder> --sound                          only the sound part
//   node web/check.js <built folder> [folder for pictures] --speed    frame times of a grown town, one browser at a time
// The desktop game's own save (%APPDATA%\Dotburg) is copied in as the "old town", when there is one. It is only read.
"use strict";
const { open } = require("../../birb-engine/web/browser.js"), fs = require("fs"), path = require("path");
const [folder, out = require("os").tmpdir()] = process.argv.slice(2).filter(a => !a.startsWith("--"));
const KEEP = "birb-engine/dotburg/", OLD = path.join(process.env.APPDATA || "", "Dotburg");
const state = p => p.run("birbEngine.state()"), name = s => s.match(/^town (.+?), tick/)[1];
const hidden = (p, id) => p.run(`document.getElementById("${id}").hidden`);
const press = (p, id) => p.run(`(document.getElementById("${id}").click(), 1)`);
const store = (p, files) => p.run(`(localStorage.clear(), Object.entries(${JSON.stringify(files)}).forEach(([k, v]) => localStorage.setItem("${KEEP}" + k, v)), 1)`);

// Runs one part, and turns a crash in it into a failed line with a picture.
async function part(title, browser, options, play) {
  const lines = [], ok = (what, good, saw = "") => lines.push([!!good, `${title}: ${what}${saw === "" ? "" : ` (${saw})`}`]);
  const p = await open(browser, folder, options), shot = n => p.picture(path.join(out, `dotburg-${title}-${n}.png`.replace(/ /g, "-")));
  try {
    await play(p, ok, shot);
    const bad = [...p.log.filter(l => l.startsWith("error")), ...p.server.sent.missing];
    ok("no errors, nothing missing", !bad.length, bad.join("; ").slice(0, 500));
  } catch (e) { ok("runs", false, e.message.slice(0, 1200)); await shot("fail").catch(() => { }); }
  await p.close();
  return lines;
}

// A big screen: the town, the save, the taskbar and the menus.
const big = browser => part(browser, browser, { width: 1500, height: 900 }, async (p, ok, shot) => {
  const ms = await p.start(); await p.sleep(6000);
  let s = await state(p); const town = name(s);
  ok("starts with its windows", /, windows,/.test(s), `${ms} ms, ${((p.server.sent.bytes - p.server.sent.later) / 1e6).toFixed(1)} MB before it starts`);
  ok("letters are there", /letters True/.test(s));
  ok("the taskbar names the town", (await p.run("document.getElementById('name').textContent")).startsWith(town + ", 1 dot-man"), town);
  ok("the clock shows the time", await p.run("(() => { const t = d => d.toLocaleTimeString([], { hour: 'numeric', minute: '2-digit' }), n = Date.now(); return [t(new Date(n)), t(new Date(n - 2000))].includes(document.getElementById('clock').textContent); })()"));
  await shot("1-town");
  const tick = t => +t.match(/tick (\d+)/)[1]; await p.sleep(1500); const later = await state(p); ok("the town moves", tick(later) > tick(s));
  await press(p, "start"); ok("the start menu opens", !(await hidden(p, "menu"))); await p.sleep(200); await shot("2-menu");
  await press(p, "menu-how"); ok("How to watch opens", !(await hidden(p, "how")) && await hidden(p, "menu")); await shot("3-how"); await press(p, "how-close");
  const speaker = () => p.run("['waves', 'cross'].filter(c => getComputedStyle(document.querySelector('#sound .' + c)).display !== 'none').join()");
  ok("the speaker shows waves while sounds are on", /sounds on/.test(await state(p)) && await speaker() === "waves");
  await press(p, "sound"); await p.sleep(200); ok("the speaker turns sounds off and shows a cross", /muted/.test(await state(p)) && await speaker() === "cross"); await shot("3b-muted");
  const at = await p.run("(() => { const b = document.getElementById('canvas').getBoundingClientRect(); return [b.width, b.height]; })()");
  ok("the picture is sharp", (await state(p)).includes(`screen ${at[0]}x${at[1]},`), at.join("x"));
  // A longer press than a quick click: with several browsers open at once a frame can take over 80 ms
  await p.move(705, 51); await p.sleep(150); await p.down(); await p.sleep(250); await p.up(); await p.sleep(400); await shot("4-file-menu"); ok("the File menu opens", /modal True/.test(await state(p))); await p.key("Escape"); await p.sleep(300);
  await p.leave(); await p.sleep(400);
  ok("saved on leaving", await p.run(`(localStorage.getItem("${KEEP}town.json") || "").length > 500`));
  await p.start(); await p.sleep(800); s = await state(p);
  ok("the same town after coming back", name(s) === town); ok("sounds stay off", /muted/.test(s));
});

// An old town from the desktop game: it loads, still fits in the browser, and starting over works.
const old = browser => part(browser + " old town", browser, { width: 1500, height: 900 }, async (p, ok, shot) => {
  const files = {}; for (const f of ["town.json", "chronicle.txt"]) files[f] = fs.readFileSync(path.join(OLD, f), "utf8");
  await p.leave(); await p.sleep(300); await store(p, files);
  await p.start(); await p.sleep(6000); await shot("1-town");
  ok("loads", name(await state(p)) === JSON.parse(files["town.json"]).Name, (await state(p)).split("\n")[0]);
  await p.size(1400, 860); await p.sleep(500); ok("follows a new size", /screen 1400x814,/.test(await state(p)));
  await p.leave(); await p.sleep(400);
  const size = await p.run("Object.entries(localStorage).reduce((n, [k, v]) => n + k.length + v.length, 0)");
  ok("fits in the browser's 5 million letters, with a copy for starting over", size * 2 < 4e6, `${(size / 1e6).toFixed(2)} million`);
});

// A phone: the town alone, a finger, and nothing wider than the screen.
const phone = (browser, width, height) => part(`${browser} phone ${width}x${height}`, browser, { width, height, scale: 3, phone: true }, async (p, ok, shot) => {
  await p.start(); await p.sleep(3500); await shot("1-town");
  const s = await state(p); ok("the town alone", /town alone/.test(s) && /panels False/.test(s), s.split("\n")[1]);
  ok("the town's name fits", await p.run("(() => { const n = document.getElementById('name'); return n.scrollWidth <= n.clientWidth; })()"), name(s));
  ok("nothing sticks out", await p.run("document.documentElement.scrollWidth <= innerWidth && document.querySelector('.tray').getBoundingClientRect().right <= innerWidth + 1"));
  const house = await p.run("(() => { const b = document.getElementById('canvas').getBoundingClientRect(); return [b.width / 2, b.height / 2]; })()");
  await p.tap(Math.round(house[0]), Math.round(house[1])); await p.sleep(500); await shot("2-tap");
  await press(p, "start"); await p.sleep(200); await shot("3-menu"); await press(p, "menu-how"); ok("How to watch is the short one", !(await hidden(p, "how-small")) && await hidden(p, "how-big")); await shot("4-how");
  await press(p, "how-close"); await p.leave(); await p.sleep(300); const town = name(s); await p.start(); await p.sleep(500); ok("the same town after coming back", name(await state(p)) === town);
});

// Counts the sound outputs the page opens, how much sound they ask the game for, and how loud it gets.
const EAR = `window.ear = { outs: 0, asked: 0, loud: 0 }; { const make = BaseAudioContext.prototype.createScriptProcessor, real = Object.getOwnPropertyDescriptor(ScriptProcessorNode.prototype, "onaudioprocess");
  BaseAudioContext.prototype.createScriptProcessor = function (...a) { const node = make.apply(this, a); ear.outs++; ear.clock = this;
    Object.defineProperty(node, "onaudioprocess", { set(f) { real.set.call(node, e => { f(e); ear.asked += e.outputBuffer.duration; for (const v of e.outputBuffer.getChannelData(0)) ear.loud = Math.max(ear.loud, Math.abs(v)); }); } }); return node; }; }`;

// The sound: two outputs at once share one sound between them, so it comes out chopped and at double speed (0.101.2).
const sound = browser => part(browser + " sound", browser, { width: 1500, height: 900, before: EAR }, async (p, ok) => {
  await p.start(); await p.click(700, 400); await p.sleep(1000);
  const now = () => p.run("[ear.asked, ear.clock.currentTime]"), from = await now(); await p.sleep(4000); const to = await now();
  const outs = await p.run("ear.outs"), loud = await p.run("ear.loud"), pace = (to[0] - from[0]) / (to[1] - from[1]);
  ok("one sound output", outs === 1, outs); ok("sounds play at normal speed", Math.abs(pace - 1) < 0.1, pace.toFixed(2) + " times"); ok("the start-up sound is heard", loud > 0.05, loud.toFixed(2));
});

// Frame times over 15 seconds.
async function speed(browser, software) {
  const p = await open(browser, folder, { width: 1500, height: 900, software });
  await p.leave(); await p.sleep(300); await store(p, { test: "400" }); await p.start(); await p.sleep(4000);
  const f = await p.run("new Promise(ok => { const g = []; let last = performance.now(); const end = last + 15000; const f = () => { const n = performance.now(); g.push(n - last); last = n; n < end ? requestAnimationFrame(f) : ok(g.slice(1)); }; requestAnimationFrame(f); })");
  f.sort((a, b) => a - b); const at = x => f[Math.min(f.length - 1, Math.floor(f.length * x))].toFixed(1);
  console.log(`${browser}${software ? " without graphics card" : ""}: ${(f.length / 15).toFixed(1)} frames a second, half under ${at(.5)} ms, 99% under ${at(.99)}, worst ${at(1)}; ${(await state(p)).split("\n")[0]}`);
  await p.close();
}

(async () => {
  if (process.argv.includes("--speed")) { await speed("edge"); await speed("firefox", true); process.exit(0); }
  const have = fs.existsSync(path.join(OLD, "town.json"));
  // Two at a time, so the PC is not flooded with browsers
  const all = [], sounds = [() => sound("edge"), () => sound("firefox")];
  for (const pair of process.argv.includes("--sound") ? [sounds] : [sounds, [() => big("edge"), () => big("firefox")], [() => phone("edge", 390, 780), () => phone("firefox", 360, 640)], [() => phone("edge", 844, 390), ...(have ? [() => old("firefox")] : [])]])
    all.push(...(await Promise.all(pair.map(f => f()))).flat());
  for (const [good, line] of all) console.log((good ? "ok    " : "FAIL  ") + line);
  if (!have) console.log("skipped: an old town (no desktop save on this PC)");
  const pass = all.every(r => r[0]);
  console.log(pass ? "DOTBURG WEB CHECK PASS" : "DOTBURG WEB CHECK FAIL"); process.exit(pass ? 0 : 1);
})();
