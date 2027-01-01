// Contrast scan: every visible text element's colour against its real (blended) background, on every page at each
// width. WCAG 2.x level AA: 4.5:1 for normal text, 3:1 for large text (≥24px, or ≥18.66px bold). Optional house
// rule, off unless asked: 7:1 (--light-target) for Light text (weight ≤ --light-weight), because thin strokes read
// fainter; it is reported separately, since it is the project's target, not WCAG. Problems are grouped by colour pair.
// Of a form field its value or placeholder is measured, of a drop-down the chosen entry; controls that are switched off
// are left out (WCAG exempts them).
// Text on a photo or gradient is counted as "not judged", and so is hidden or zero-size text. Opacity below 1 (the
// element's and its ancestors') fades the measured colours. Each page is scrolled once first, so text that fades in
// when it comes into view is measured, after the fade (1.5 s at most). Any CSS colour works (oklch, color-mix: see colour.mjs).
// Usage: node contrast-scan.mjs --base <url> [--sitemap <url|file>] [--prefixes /el,/en] [--paths /a,/b]
//        [--widths 390,1280] [--light-weight 300 [--light-target 7]] [--color-scheme light|dark] [--json <file>]
//        [--allow-hosts cdn.example.com]
// Loads pages GET-only from their own host and the --allow-hosts, with no trackers. Exit 0 = every page was scanned (problems
// or not); 1 = no page list, a page did not load (listed), or CSS of another host is missing (MISSING CSS names it).
import { writeFileSync } from "node:fs";
import { allowedHosts, guardContext, launchBrowser, pagePaths, readArguments, reportBlocked, visit } from "./browser.mjs";
import { colourTools } from "./colour.mjs";

const options = readArguments(process.argv.slice(2), "base sitemap prefixes paths widths light-weight light-target color-scheme json allow-hosts");
if (!options.base) { console.error("missing --base"); process.exit(2); }
const base = String(options.base).replace(/\/$/, "");
const paths = await pagePaths(options, base);
const widths = String(options.widths ?? "390,1280").split(",").map(Number);
const lightWeight = Number(options["light-weight"] ?? 0); // 0 = house rule off
const lightTarget = Number(options["light-target"] ?? 7);
const MIN_SCROLL_STEP = 400; // px; a step is one viewport less 100 px, so text that fades in when it comes into view is reached
const SCROLL_WAIT_MS = 120;
const MAX_SCROLL_STEPS = 100; // an endless feed must not keep the scan scrolling
const MAX_FADE_MS = 1500; // a longer or endless fade is measured as it is then
const FADE_CHECK_MS = 100;

// Scrolls the whole page once (then back to the top) so reveal-on-scroll text is shown before it is measured.
async function revealByScrolling(page) {
  const height = await page.evaluate(() => document.documentElement.scrollHeight);
  const scrollStep = await page.evaluate((minimum) => Math.max(minimum, window.innerHeight - 100), MIN_SCROLL_STEP);
  for (let step = 0, top = 0; top < height && step < MAX_SCROLL_STEPS; step++, top += scrollStep) {
    await page.evaluate((y) => window.scrollTo(0, y), top);
    await page.waitForTimeout(SCROLL_WAIT_MS);
  }
  await page.evaluate(() => window.scrollTo(0, 0));
  await page.evaluate(fadesEnded, { limit: MAX_FADE_MS, pause: FADE_CHECK_MS });
}

// Runs inside the page: waits until no CSS transition or finite animation runs and, for a fade that a script draws with
// inline styles, until every opacity is the same at two checks.
async function fadesEnded({ limit, pause }) {
  const opacities = () => [...document.querySelectorAll("body, body *")].map((element) => getComputedStyle(element).opacity).join();
  const running = () => document.getAnimations().some((animation) => animation.playState === "running" && Number.isFinite(animation.effect?.getComputedTiming().endTime));
  const end = performance.now() + limit;
  let before = opacities();
  while (performance.now() < end) {
    await new Promise((resolve) => setTimeout(resolve, pause));
    const now = opacities();
    if (now === before && !running()) return;
    before = now;
  }
}

function scanPage({ lightWeight, lightTarget }) {
  const { ratio: contrast, hex, toRgb, paintOf, opacityOf } = window.__colour;
  const NO_TEXT_INPUTS = ["checkbox", "radio", "range", "color", "file", "hidden", "image"];
  const DATE_INPUTS = ["date", "datetime-local", "month", "week", "time"]; // show "mm/dd/yyyy" while empty
  const isDropDown = (select) => !select.multiple && select.size <= 1;
  // The text an element paints itself, "" for none. The text of a form control is not a text node of it.
  const ownText = (element) => {
    if (element.matches(":placeholder-shown")) return element.placeholder;
    if (element.tagName === "TEXTAREA") return element.value;
    if (element.tagName === "INPUT") {
      if (NO_TEXT_INPUTS.includes(element.type)) return "";
      if (element.type === "password") return element.value && "(password)";
      if (DATE_INPUTS.includes(element.type)) return element.value || `(empty ${element.type})`;
      if (element.hasAttribute("value")) return element.value; // value="" shows no text: an icon-only button
      return { submit: "Submit", reset: "Reset" }[element.type] ?? element.value; // Chrome's own button labels
    }
    if (element.tagName === "SELECT") return isDropDown(element) ? element.selectedOptions[0]?.textContent ?? "" : "";
    if (element.tagName === "OPTION" && element.closest("select") && isDropDown(element.closest("select"))) return "";
    return [...element.childNodes].some((node) => node.nodeType === 3 && node.textContent.trim()) ? element.textContent : "";
  };
  const problems = []; let checked = 0; let notJudged = 0; let hidden = 0;
  for (const element of document.querySelectorAll("body *")) {
    if (["SCRIPT", "STYLE", "NOSCRIPT", "TEMPLATE"].includes(element.tagName)) continue; // code, never painted text
    if (element.closest(":is(button, input, select, textarea):disabled")) continue;
    const text = ownText(element).trim();
    if (!text) continue;
    const placeholder = element.matches(":placeholder-shown") ? getComputedStyle(element, "::placeholder") : null;
    const rect = element.getBoundingClientRect(); const style = getComputedStyle(element);
    if (element.closest("[aria-hidden='true'], .sr-only, [hidden], iframe")) continue;
    if (!rect.width || !rect.height || style.visibility === "hidden" || Number(style.opacity) === 0) { hidden++; continue; }
    if (opacityOf(element) < 0.01) { hidden++; continue; } // inside a faded-out ancestor (inactive slide, closed menu)
    if (placeholder && toRgb(placeholder.color)?.a * Number(placeholder.opacity) < 0.01) { hidden++; continue; } // clear until the field has the focus (floating label)
    const paint = paintOf(element, placeholder); // text and background as painted: opacity of the element and its ancestors folded in
    if (!paint || !paint.background) { notJudged++; continue; }
    const { text: fg, background: bg } = paint; const font = placeholder ?? style;
    const ratio = contrast(fg, bg);
    const size = parseFloat(font.fontSize); const weight = Number(font.fontWeight);
    const large = size >= 24 || (size >= 18.66 && weight >= 700);
    const wcag = large ? 3 : 4.5;
    const house = lightWeight && weight <= lightWeight ? Math.max(lightTarget, wcag) : 0;
    checked++;
    const rule = ratio < wcag ? `WCAG AA ${wcag}:1${large ? " (large text)" : ""}` : house && ratio < house ? `house rule ${house}:1 for Light ≤${lightWeight} (passes WCAG AA ${wcag}:1)` : "";
    if (rule) problems.push({ pair: `${hex(fg)} on ${hex(bg)}`, ratio: Number(ratio.toFixed(2)), need: ratio < wcag ? wcag : house, rule, wcagFail: ratio < wcag, weight, size, css: font.color, text: text.slice(0, 40) });
  }
  return { checked, notJudged, hidden, problems };
}

const browser = await launchBrowser();
// Closed in finally, so a failed page never leaves the browser (and its profile folder) behind.
try {
  const blockedFiles = new Map(); const groups = new Map(); let checked = 0; let notJudged = 0; let hidden = 0; const failed = [];
  for (const width of widths) {
    const context = await browser.newContext({ viewport: { width, height: 900 }, reducedMotion: "reduce", colorScheme: options["color-scheme"] ?? "light", serviceWorkers: "block" });
    const blocked = await guardContext(context, base, allowedHosts(options));
    await context.addInitScript(colourTools);
    const page = await context.newPage();
    for (const path of paths) {
      const answer = await visit(page, base + path);
      if (!answer.ok) { failed.push(`${path}@${width}: ${answer.status || answer.error}`); continue; }
      await revealByScrolling(page);
      const result = await page.evaluate(scanPage, { lightWeight, lightTarget });
      checked += result.checked; notJudged += result.notJudged; hidden += result.hidden;
      for (const problem of result.problems) {
        const key = `${problem.pair} ${problem.ratio}<${problem.need}`;
        const group = groups.get(key) ?? { ...problem, places: [] };
        group.places.push(`${path}@${width}`);
        groups.set(key, group);
      }
    }
    await context.close();
    for (const [url, type] of blocked) blockedFiles.set(url, type);
  }
  const sorted = [...groups.values()].sort((a, b) => b.wcagFail - a.wcagFail || b.places.length - a.places.length);
  const wcagGroups = sorted.filter((group) => group.wcagFail).length;
  for (const group of sorted.slice(0, 40)) console.log(`${group.pair}  ${group.ratio}:1 < ${group.rule}  w${group.weight} ${group.size}px  css ${group.css}  "${group.text}"  — ${group.places.length} places, e.g. ${group.places[0]}`);
  if (failed.length) console.log(`NOT LOADED (not scanned, ${failed.length}): ${failed.join("; ")}`);
  if (options.json) writeFileSync(String(options.json), JSON.stringify({ failed, groups: sorted }, null, 1));
  const missingCss = reportBlocked(blockedFiles, allowedHosts(options));
  // Last, because heavy.mjs prints only the end of the output.
  console.log(`pages ${paths.length} × widths ${widths.join(",")}; text elements checked ${checked}; on photos/gradients (not judged) ${notJudged}; hidden or zero-size text (not judged) ${hidden}; colour pairs failing WCAG AA ${wcagGroups}${lightWeight ? `; failing only the house rule (${lightTarget}:1 for Light ≤${lightWeight}) ${sorted.length - wcagGroups}` : ""}`);
  process.exitCode = failed.length || missingCss ? 1 : 0;
} finally {
  await browser.close();
}
