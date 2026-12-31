// FE-P13-04: paint/layout and frame-time trace of FitEdu's micro-interactions on the Release build.
// For each interaction window it counts Layout and Paint trace events and measures rAF frame gaps.
// Usage: node fe-paint-trace.js <baseUrl> <outDir> <cpuThrottle>
const { createRequire } = require("module");
const path = require("path");
const fs = require("fs");
const requireFromCache = createRequire(
  path.join(process.env.LOCALAPPDATA, "npm-cache/_npx/e41f203b7505f1fb/node_modules/package.json"),
);
const { chromium } = requireFromCache("playwright-core");

const [baseUrl, outDir, throttleText] = process.argv.slice(2);
const cpuThrottle = Number(throttleText || "1");
const CHROME = "C:/Program Files/Google/Chrome/Application/chrome.exe";
const SETTLE_MS = 400;

// Records rAF gaps in the page until stopFrames() is called.
const FRAME_PROBE = `
  window.__gaps = []; window.__run = true; let last = performance.now();
  const tick = (now) => { window.__gaps.push(now - last); last = now; if (window.__run) requestAnimationFrame(tick); };
  requestAnimationFrame(tick);
`;

function summariseGaps(gaps) {
  const sorted = [...gaps].sort((a, b) => a - b);
  const p95 = sorted[Math.floor(sorted.length * 0.95)] ?? 0;
  const long = gaps.filter((gap) => gap > 50).length;
  return { frames: gaps.length, p95Ms: Math.round(p95 * 10) / 10, over50ms: long };
}

function countEvents(traceFile) {
  const trace = JSON.parse(fs.readFileSync(traceFile, "utf8"));
  const events = trace.traceEvents ?? trace;
  const counts = { Layout: 0, Paint: 0, UpdateLayoutTree: 0 };
  for (const event of events) {
    if (event.ph !== "X" && event.ph !== "B") continue;
    if (event.name in counts) counts[event.name] += 1;
  }
  return counts;
}

async function measure(browser, page, label, action) {
  const traceFile = path.join(outDir, `${label}.trace.json`);
  await page.waitForTimeout(SETTLE_MS);
  await browser.startTracing(page, { path: traceFile, categories: ["devtools.timeline", "disabled-by-default-devtools.timeline"] });
  await page.evaluate(FRAME_PROBE);
  await action();
  await page.waitForTimeout(SETTLE_MS);
  const gaps = await page.evaluate("window.__run = false; window.__gaps");
  await browser.stopTracing();
  return { label, ...countEvents(traceFile), ...summariseGaps(gaps.slice(1)) };
}

async function hoverEach(page, selector, limit) {
  const items = await page.locator(selector).all();
  for (const item of items.slice(0, limit)) {
    if (!(await item.isVisible())) continue;
    await item.hover();
    await page.waitForTimeout(300);
  }
  await page.mouse.move(5, 5);
}

async function main() {
  fs.mkdirSync(outDir, { recursive: true });
  const browser = await chromium.launch({ executablePath: CHROME, headless: true });
  const results = [];
  try {
    const context = await browser.newContext({ viewport: { width: 1280, height: 800 } });
    const page = await context.newPage();
    const cdp = await context.newCDPSession(page);
    await cdp.send("Emulation.setCPUThrottlingRate", { rate: cpuThrottle });

    await page.goto(baseUrl + "/", { waitUntil: "networkidle" });
    results.push(await measure(browser, page, "idle-home", () => page.waitForTimeout(1500)));
    results.push(await measure(browser, page, "nav-underline-hover", () => hoverEach(page, ".site-link:not(.site-link--cta)", 6)));
    results.push(await measure(browser, page, "button-hover", () => hoverEach(page, "main .btn", 6)));
    results.push(await measure(browser, page, "home-scroll-reveal", async () => {
      for (let step = 0; step < 12; step += 1) { await page.mouse.wheel(0, 400); await page.waitForTimeout(150); }
    }));

    await page.goto(baseUrl + "/courses", { waitUntil: "networkidle" });
    results.push(await measure(browser, page, "course-card-hover", () => hoverEach(page, "a.card-surface, .card-surface--interactive", 6)));
    results.push(await measure(browser, page, "courses-scroll", async () => {
      for (let step = 0; step < 10; step += 1) { await page.mouse.wheel(0, 400); await page.waitForTimeout(150); }
    }));
    await context.close();
  } finally {
    await browser.close();
  }
  for (const row of results) console.log(JSON.stringify(row));
}

main().catch((error) => { console.error(error); process.exit(1); });
