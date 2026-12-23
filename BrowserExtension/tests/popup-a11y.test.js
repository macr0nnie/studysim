// Keyboard focus and labels on the Blocking tab. Run: node BrowserExtension/tests/popup-a11y.test.js (needs Playwright + Chromium)
const { chromium } = require('playwright'); const assert = require('assert');
const stub = `window.chrome={storage:{sync:{get:async()=>({custom:["a.io","b.io","c.io"]}),set:async()=>{}},local:{get:async()=>({}),set:async()=>{}},session:{get:async()=>({}),set:async()=>{}}},action:{setBadgeText(){},setBadgeBackgroundColor(){}},tabs:{create(){}},runtime:{getURL:x=>x}};`;
(async () => {
  const b = await chromium.launch(), p = await b.newPage({ viewport: { width: 340, height: 600 } });
  await p.addInitScript(stub);
  await p.goto('file://' + require('path').join(__dirname, '../popup.html'));
  await p.click('[data-view=block]'); await p.waitForTimeout(300);
  const key = () => p.evaluate(() => document.activeElement.dataset.key || document.activeElement.tagName);
  await p.focus('[data-key=sw-news]'); await p.keyboard.press('Space');
  assert.strictEqual(await key(), 'sw-news'); assert(await p.isChecked('[data-key=sw-news]'));
  await p.focus('[data-key=open-custom]'); await p.keyboard.press('Enter');
  assert.strictEqual(await key(), 'open-custom');
  assert.strictEqual(await p.getAttribute('[data-key=open-custom]', 'aria-expanded'), 'true');
  await p.focus('[data-key="x-custom-b.io"]'); await p.keyboard.press('Enter');
  assert.strictEqual(await key(), 'x-custom-c.io');
  await p.keyboard.press('Enter'); assert.strictEqual(await key(), 'x-custom-a.io');
  await p.keyboard.press('Enter'); assert.strictEqual(await key(), 'add-custom');
  await p.click('[data-pane=schedule]');
  await p.focus('[data-key=day-6]'); await p.keyboard.press('Space');
  assert.strictEqual(await key(), 'day-6');
  assert.strictEqual(await p.getAttribute('[data-key=day-6]', 'aria-label'), 'Saturday');
  await p.click('[data-pane=lists]'); await p.click('[data-key=open-custom]');
  console.log('a11y checks pass'); await b.close();
})().catch(e => { console.error(e); process.exit(1); });
