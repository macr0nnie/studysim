// Blocking summary, two-tap Reset and offline Stats. Run: node BrowserExtension/tests/popup-polish.test.js (needs Playwright + Chromium)
const { chromium } = require('playwright'), assert = require('assert'), path = require('path');
const url = 'file://' + path.join(__dirname, '../popup.html');
const chrome = cache => `window.posts=[];window.chrome={storage:{sync:{get:async()=>({}),set:async()=>{}},local:{get:async k=>k==="statsCache"?{statsCache:${JSON.stringify(cache)}}:{},set:async()=>{}},session:{get:async()=>({}),set:async()=>{}}},action:{setBadgeText(){},setBadgeBackgroundColor(){}},tabs:{create(){}},runtime:{getURL:x=>x}};`;
const game = `window.fetch=async(u,o)=>{if(o&&o.method==="POST"){posts.push(JSON.parse(o.body).action);return{text:async()=>"ok"}}
  if(String(u).endsWith("stats"))return{json:async()=>({entries:[]})};
  return{json:async()=>({running:true,studying:true,secondsLeft:600,phaseSeconds:1500,mode:"Pomodoro",strict:false,level:3,xp:10,xpNext:100,streak:2,todayMinutes:30,topSubject:"Writing"})}};`;
(async () => {
  const b = await chromium.launch();
  // Online: summary says blocking is on, Reset needs a second tap.
  let p = await b.newPage({ viewport: { width: 340, height: 600 } });
  await p.addInitScript(chrome(null) + game);
  await p.goto(url); await p.waitForTimeout(500);
  await p.click('#reset'); await p.waitForTimeout(200);
  assert.deepStrictEqual(await p.evaluate(() => posts), []);
  assert.strictEqual(await p.textContent('#reset'), 'Tap to reset');
  await p.click('#reset'); await p.waitForTimeout(200);
  assert.deepStrictEqual(await p.evaluate(() => posts), ['reset']);
  assert(await p.isVisible('#view-focus')); assert(!(await p.isVisible('#mini'))); // opens on the timer
  await p.click('[data-view=block]'); await p.waitForTimeout(1200);
  assert(await p.isVisible('#mini')); assert(!(await p.isVisible('#pill')));
  assert.strictEqual(await p.textContent('#miniTime'), '10:00');
  await p.click('#miniToggle'); await p.waitForTimeout(200);
  assert.deepStrictEqual(await p.evaluate(() => posts), ['reset', 'pause']);
  assert.strictEqual(await p.textContent('#summaryState'), 'On now');
  assert.match(await p.textContent('#summaryText'), /^Social media, video and streaming, during every focus session\.$/);
  await p.click('[data-pane=allow]'); await p.click('#allowOnly'); await p.click('[data-pane=lists]');
  assert(await p.isVisible('#listsPaused'));
  assert.match(await p.textContent('#summaryText'), /^Everything except 6 allowed sites/);
  await p.close();
  // Offline with a cache: Stats still shows, marked as last synced.
  p = await b.newPage({ viewport: { width: 340, height: 600 } });
  await p.addInitScript(chrome({ status: { level: 7, xp: 1, xpNext: 9, streak: 4, todayMinutes: 50, topSubject: 'Design' }, entries: [], at: Date.now() - 2 * 3600e3 }) + 'window.fetch=async()=>{throw new Error("refused")};');
  await p.goto(url); await p.click('[data-view=stats]'); await p.waitForTimeout(800);
  assert(await p.isVisible('#view-stats')); assert(!(await p.isVisible('#offline'))); assert(!(await p.isVisible('#allStats')));
  assert.strictEqual(await p.textContent('#skyNote'), 'Game closed · synced 2 h ago');
  assert.strictEqual(await p.textContent('#level'), 'Level 7');
  console.log('popup polish checks pass'); await b.close();
})().catch(e => { console.error(e); process.exit(1); });
