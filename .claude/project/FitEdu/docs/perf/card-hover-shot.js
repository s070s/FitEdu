// Screenshots of the first course card at rest and on hover (and the nav), to compare a CSS change
// before and after. Usage: node card-hover-shot.js <baseUrl> <outDir> <label>
const { createRequire } = require("module");
const path = require("path");
const fs = require("fs");
const requireFromCache = createRequire(
  path.join(process.env.LOCALAPPDATA, "npm-cache/_npx/e41f203b7505f1fb/node_modules/package.json"),
);
const { chromium } = requireFromCache("playwright-core");

const [baseUrl, outDir, label] = process.argv.slice(2);
const CHROME = "C:/Program Files/Google/Chrome/Application/chrome.exe";
const TRANSITION_SETTLE_MS = 600;

async function main() {
  fs.mkdirSync(outDir, { recursive: true });
  const browser = await chromium.launch({ executablePath: CHROME, headless: true });
  try {
    const page = await browser.newPage({ viewport: { width: 1280, height: 900 } });
    await page.goto(baseUrl + "/courses", { waitUntil: "networkidle" });
    const card = page.locator(".courses-grid .course-card").first();
    await card.scrollIntoViewIfNeeded();
    await page.mouse.move(5, 890);
    await page.waitForTimeout(TRANSITION_SETTLE_MS);
    const box = await card.boundingBox();
    // A margin around the card so the lifted border and its shadow are inside the shot.
    const clip = { x: box.x - 8, y: box.y - 8, width: box.width + 16, height: box.height + 16 };
    await page.screenshot({ path: path.join(outDir, `${label}-card-rest.png`), clip });
    await card.hover();
    await page.waitForTimeout(TRANSITION_SETTLE_MS);
    await page.screenshot({ path: path.join(outDir, `${label}-card-hover.png`), clip });
    console.log("saved", label);
  } finally {
    await browser.close();
  }
}

main().catch((error) => { console.error(error); process.exit(1); });
