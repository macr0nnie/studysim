// Checks the blocking rules in shared.js. Run: node BrowserExtension/tests/shared.test.js
const fs = require('fs'), assert = require('assert');
eval(fs.readFileSync(require('path').join(__dirname, '../shared.js'), 'utf8').replace(/^(const|let) /gm, 'var '));
const s = { ...DEFAULTS, lists: { ...DEFAULTS.lists }, schedule: { ...DEFAULTS.schedule } };
assert(isDistracting('www.youtube.com', s));
assert(!isDistracting('notyoutube.com', s));
assert(!isDistracting('amazon.com', s));
s.lists.shopping = true; assert(isDistracting('amazon.com', s));
s.lists.custom = true; s.custom = ['foo.io']; assert(isDistracting('a.foo.io', s));
s.allowOnly = true; assert(isDistracting('example.com', s)); assert(!isDistracting('en.wikipedia.org', s)); assert(!isDistracting('localhost', s));
const sch = { on: true, days: [2], from: '09:00', to: '17:00' };
assert(inSchedule(sch, new Date(2026, 9, 13, 10, 0)));   // Tuesday 10:00
assert(!inSchedule(sch, new Date(2026, 9, 13, 17, 0)));
assert(!inSchedule(sch, new Date(2026, 9, 14, 10, 0)));  // Wednesday
assert(inSchedule({ on: true, days: [2], from: '22:00', to: '02:00' }, new Date(2026, 9, 13, 23, 0)));
assert(!inSchedule({ ...sch, on: false }, new Date(2026, 9, 13, 10, 0)));
assert(blockingNow({ running: true, studying: true, strict: true }, { ...s, block: 'strict', schedule: { on: false } }));
assert(!blockingNow({ running: true, studying: true, strict: false }, { ...s, block: 'strict', schedule: { on: false } }));
assert(!blockingNow(null, { ...s, schedule: { on: false } }));
// past midnight: Tuesday 22:00-02:00 still blocks at 01:00 on Wednesday, not at 01:00 on Tuesday
const night = { on: true, days: [2], from: '22:00', to: '02:00' };
assert(inSchedule(night, new Date(2026, 9, 14, 1, 0)));
assert(!inSchedule(night, new Date(2026, 9, 13, 1, 0)));
assert(!inSchedule(night, new Date(2026, 9, 14, 23, 0)));
// a pass for youtube.com covers the www. redirect, and expires
assert(hasPass('www.youtube.com', { 'youtube.com': 2000 }, 1000));
assert(hasPass('youtube.com', { 'www.youtube.com': 2000 }, 1000));
assert(!hasPass('www.youtube.com', { 'youtube.com': 500 }, 1000));
assert(!hasPass('reddit.com', { 'youtube.com': 2000 }, 1000));
// gameStatus skips a busy or foreign port, remembers the one the game answered on, and gives null when none does
(async () => {
  global.fetch = async url => url.includes(':47616/') ? { json: async () => ({ secondsLeft: 60 }) }
    : url.includes(':47615/') ? { json: async () => ({ hello: 'other app' }) } : Promise.reject(new Error('refused'));
  assert.strictEqual((await gameStatus()).secondsLeft, 60);
  assert.strictEqual(GAME, 'http://localhost:47616/');
  // a game build from before 1.4 still listens on 8080
  global.fetch = async url => url.includes(':8080/') ? { json: async () => ({ secondsLeft: 5 }) } : Promise.reject(new Error('refused'));
  assert.strictEqual((await gameStatus()).secondsLeft, 5);
  assert.strictEqual(GAME, 'http://localhost:8080/');
  global.fetch = async () => { throw new Error('refused'); };
  assert.strictEqual(await gameStatus(), null);
  console.log('shared.js checks pass');
})();
