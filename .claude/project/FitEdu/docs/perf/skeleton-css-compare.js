// Renders a skeleton block with two versions of SkeletonBlock.razor.css (the app's design tokens from a
// running server) and compares screenshots at the same points of the shimmer cycle.
// Usage: node skeleton-css-compare.js <baseUrl> <before.css> <after.css> <outDir>
const { createRequire } = require("module");
const path = require("path");
const fs = require("fs");
const requireFromCache = createRequire(
  path.join(process.env.LOCALAPPDATA, "npm-cache/_npx/e41f203b7505f1fb/node_modules/package.json"),
);
const { chromium } = requireFromCache("playwright-core");

const [baseUrl, beforeCss, afterCss, outDir] = process.argv.slice(2);
const CHROME = "C:/Program Files/Google/Chrome/Application/chrome.exe";
const MOMENTS_MS = [0, 200, 375, 600, 750, 1000, 1125, 1400];
const BLOCK_SIZES = [{ width: 320, height: 24 }, { width: 600, height: 160 }];

function pageHtml(componentCss) {
  const blocks = BLOCK_SIZES.map((size) =>
    `<div class="skeleton-block" style="width:${size.width}px;height:${size.height}px;margin:16px"></div>`).join("");
  return `<!doctype html><html><head><link rel="stylesheet" href="${baseUrl}/css/app.css">
    <style>${componentCss.replace(/:global\(([^)]+)\)/g, "$1")} body{background:#111;margin:0}</style></head>
    <body><div id="area" style="display:inline-block">${blocks}</div></body></html>`;
}

async function shoot(page, css, label) {
  await page.setContent(pageHtml(css), { waitUntil: "load" });
  const files = [];
  for (const moment of MOMENTS_MS) {
    await page.evaluate((time) => {
      for (const animation of document.getAnimations()) { animation.pause(); animation.currentTime = time; }
    }, moment);
    const file = path.join(outDir, `${label}-skeleton-${moment}.png`);
    await page.locator("#area").screenshot({ path: file });
    files.push(file);
  }
  return files;
}

async function main() {
  fs.mkdirSync(outDir, { recursive: true });
  const browser = await chromium.launch({ executablePath: CHROME, headless: true });
  try {
    const page = await browser.newPage({ viewport: { width: 700, height: 300 } });
    const beforeFiles = await shoot(page, fs.readFileSync(beforeCss, "utf8"), "before");
    const afterFiles = await shoot(page, fs.readFileSync(afterCss, "utf8"), "after");
    // Pixel compare inside the browser: share of pixels whose colour differs by more than 2 per channel.
    for (let index = 0; index < MOMENTS_MS.length; index += 1) {
      const [left, right] = [beforeFiles[index], afterFiles[index]].map((file) => fs.readFileSync(file).toString("base64"));
      const result = await page.evaluate(async ({ leftData, rightData }) => {
        const load = async (data) => { const image = new Image(); image.src = "data:image/png;base64," + data; await image.decode(); return image; };
        const [a, b] = await Promise.all([load(leftData), load(rightData)]);
        const read = (image) => { const canvas = new OffscreenCanvas(image.width, image.height); const context = canvas.getContext("2d"); context.drawImage(image, 0, 0); return context.getImageData(0, 0, image.width, image.height).data; };
        const [pixelsA, pixelsB] = [read(a), read(b)];
        let differing = 0; let maxDelta = 0;
        for (let offset = 0; offset < pixelsA.length; offset += 4) {
          const delta = Math.max(Math.abs(pixelsA[offset] - pixelsB[offset]), Math.abs(pixelsA[offset + 1] - pixelsB[offset + 1]), Math.abs(pixelsA[offset + 2] - pixelsB[offset + 2]));
          maxDelta = Math.max(maxDelta, delta);
          if (delta > 2) differing += 1;
        }
        return { sameSize: a.width === b.width && a.height === b.height, differingShare: differing / (pixelsA.length / 4), maxDelta };
      }, { leftData: left, rightData: right });
      console.log(JSON.stringify({ momentMs: MOMENTS_MS[index], ...result }));
    }
  } finally {
    await browser.close();
  }
}

main().catch((error) => { console.error(error); process.exit(1); });
