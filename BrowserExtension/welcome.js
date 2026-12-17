const $ = id => document.getElementById(id);

async function tick() {
  const on = !!(await gameStatus());
  $("pill").textContent = on ? "Connected" : "Looking for lofilife…";
  $("pill").className = "pill " + (on ? "on" : "off");
  $("get").hidden = on;
}

const seg = document.querySelector("[data-setting=block]");
function draw(value) { for (const b of seg.children) b.setAttribute("aria-pressed", b.dataset.value === value); }
for (const b of seg.children) b.addEventListener("click", () => { chrome.storage.sync.set({ block: b.dataset.value }); draw(b.dataset.value); });
loadSettings().then(s => draw(s.block));

tick();
setInterval(tick, 3000);
