// Shared by the background worker and the pages. The game listens on the first free port of these
// (same list as ChromeWebEx.Ports). Not 8080: dev servers and other apps often hold it, but game
// builds from before 1.4 still listen there, so it is tried last.
const PORTS = [47615, 47616, 47617, 8080];
let GAME = `http://localhost:${PORTS[0]}/`; // the port the game answered on last

// Ready-made block lists the player switches on in the popup. "custom" is their own list.
const PRESETS = {
  social: { name: "Social media", emoji: "📱", sites: ["instagram.com", "tiktok.com", "x.com", "twitter.com", "facebook.com", "reddit.com", "snapchat.com", "pinterest.com", "threads.net", "bsky.app"] },
  video: { name: "Video and streaming", emoji: "▶️", sites: ["youtube.com", "netflix.com", "twitch.tv", "disneyplus.com", "hulu.com", "primevideo.com", "max.com"] },
  news: { name: "News", emoji: "📰", sites: ["news.ycombinator.com", "bbc.com", "bbc.co.uk", "cnn.com", "nytimes.com", "theguardian.com", "foxnews.com"] },
  shopping: { name: "Shopping", emoji: "🛍️", sites: ["amazon.com", "amazon.co.uk", "ebay.com", "etsy.com", "aliexpress.com", "temu.com", "shein.com"] },
  games: { name: "Games", emoji: "🎮", sites: ["store.steampowered.com", "roblox.com", "chess.com", "poki.com", "crazygames.com", "miniclip.com"] },
};

const DEFAULTS = {
  lists: { social: true, video: true, news: false, shopping: false, games: false, custom: true },
  custom: [],
  study: ["docs.google.com", "notion.so", "wikipedia.org", "khanacademy.org", "quizlet.com", "scholar.google.com"], // earn XP; the only sites open in allow-only mode
  allowOnly: false,
  block: "always", // when sessions block: "off" | "strict" (only strict-focus sessions) | "always" (every study session)
  strictness: "block", // "remind" (a nudge page you can click through) | "block" | "lock" (also no settings changes mid-session)
  schedule: { on: false, days: [1, 2, 3, 4, 5], from: "09:00", to: "17:00" }, // blocks even with the game closed; days 0 = Sunday
};

async function loadSettings() {
  const saved = await chrome.storage.sync.get(null);
  const s = { ...DEFAULTS, ...saved, lists: { ...DEFAULTS.lists, ...saved.lists }, schedule: { ...DEFAULTS.schedule, ...saved.schedule } };
  // 1.2 kept one "distracting" list: anything in it that no preset covers becomes the player's own list.
  if (saved.distracting && !saved.custom) {
    const preset = Object.values(PRESETS).flatMap(p => p.sites);
    s.custom = saved.distracting.filter(d => !preset.includes(d));
  }
  return s;
}

function blockList(s) {
  return [...Object.keys(PRESETS).filter(k => s.lists[k]).flatMap(k => PRESETS[k].sites), ...(s.lists.custom ? s.custom : [])];
}

// Should this host count as a distraction under these settings? Allow-only treats every other website as one.
function isDistracting(host, s) {
  if (!host || host === "localhost" || host === "127.0.0.1") return false;
  if (s.allowOnly) return !matches(host, s.study);
  return matches(host, blockList(s));
}

function inSchedule(sch, now = new Date()) {
  if (!sch.on) return false;
  const mins = now.getHours() * 60 + now.getMinutes(), at = t => { const [h, m] = t.split(":").map(Number); return h * 60 + m; };
  const from = at(sch.from), to = at(sch.to), day = now.getDay();
  if (from <= to) return sch.days.includes(day) && mins >= from && mins < to;
  // Runs past midnight: the hours after midnight belong to the day it started on.
  return (sch.days.includes(day) && mins >= from) || (sch.days.includes((day + 6) % 7) && mins < to);
}

// Is blocking switched on right now: during a study session the settings cover, or inside the schedule.
function blockingNow(status, s) {
  const studying = status && status.running && status.studying;
  return (studying && (s.block === "always" || (s.block === "strict" && status.strict))) || inSchedule(s.schedule);
}

// "www.youtube.com" matches "youtube.com"; "notyoutube.com" doesn't.
function matches(host, list) {
  host = (host || "").toLowerCase();
  return list.some(d => host === d || host.endsWith("." + d));
}

// A "remind me" pass for this host. Matches either way round, so a pass for youtube.com also covers the
// www.youtube.com it redirects to.
function hasPass(host, passes, now = Date.now()) {
  return Object.keys(passes).some(k => passes[k] > now && (matches(host, [k]) || matches(k, [host])));
}

function hostOf(url) {
  try { return new URL(url).hostname; } catch { return ""; }
}

async function send(action, extra = {}) {
  const res = await fetch(GAME, { method: "POST", body: JSON.stringify({ action, ...extra }), signal: AbortSignal.timeout(2000) });
  return res.text();
}

// {running, studying, secondsLeft, mode, strict, distracted}, or null when the game isn't running.
// Tries the last good port first, then the others, and remembers which one answered.
async function gameStatus() {
  const urls = [GAME, ...PORTS.map(p => `http://localhost:${p}/`).filter(u => u !== GAME)];
  for (const url of urls) {
    try {
      // A short timeout so a stuck port reads as offline instead of "Connecting" forever.
      const res = await fetch(url, { cache: "no-store", signal: AbortSignal.timeout(2000) });
      const status = await res.json();
      if (status && typeof status.secondsLeft === "number") { GAME = url; return status; } // anything else on the port isn't the game
    } catch {}
  }
  return null;
}

// Toolbar badge: minutes left while connected (lavender = studying, green = break, grey = paused), blank otherwise.
function showBadge(status) {
  chrome.action.setBadgeText({ text: status ? String(Math.ceil(Math.max(0, status.secondsLeft) / 60)) : "" });
  if (status) chrome.action.setBadgeBackgroundColor({ color: !status.running ? "#7d7894" : status.studying ? "#8b7fd1" : "#6fa77c" });
}
