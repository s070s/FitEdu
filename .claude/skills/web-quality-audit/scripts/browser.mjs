// Finds playwright-core and a system Chrome/Edge without installing anything, and launches it headless.
// Order: env PLAYWRIGHT_CORE (folder) → `playwright-core` resolvable from the working directory → the newest copy
// that `npx playwright` left in the npm cache. Browser: env CHROME_PATH → usual Chrome/Edge install paths.
// Also: the read-only request guard and the page loader every script uses.
// (Identical copy in the web-quality-audit and visual-safe-deploy skills, so each skill works on its own:
// after editing one copy, copy it over the other and check that `diff` prints nothing.)
import { spawnSync } from "node:child_process";
import { createRequire } from "node:module";
import { existsSync, mkdirSync, readdirSync, readFileSync } from "node:fs";
import { homedir, tmpdir } from "node:os";
import { dirname, join } from "node:path";

// Windows install roots come from the environment (Windows may sit on D:); the C: literals are only the fallback.
export function chromeCandidates(env = process.env) {
  const roots = [env.ProgramFiles, env["ProgramFiles(x86)"], "C:/Program Files", "C:/Program Files (x86)"].filter(Boolean);
  const candidates = roots.map((root) => join(root, "Google/Chrome/Application/chrome.exe"));
  candidates.push(join(env.LOCALAPPDATA ?? "", "Google/Chrome/Application/chrome.exe"));
  candidates.push(...roots.map((root) => join(root, "Microsoft/Edge/Application/msedge.exe")));
  candidates.push(
    "/Applications/Google Chrome.app/Contents/MacOS/Google Chrome",
    "/usr/bin/google-chrome", "/usr/bin/google-chrome-stable", "/usr/bin/chromium", "/usr/bin/chromium-browser",
  );
  return [...new Set(candidates)];
}

const versionOf = (folder) => { try { return JSON.parse(readFileSync(join(folder, "package.json"), "utf8")).version.split(/[.-]/).map((part) => Number(part) || 0); } catch { return [0]; } };
const newerFirst = (a, b) => { const x = versionOf(a); const y = versionOf(b); for (let i = 0; i < Math.max(x.length, y.length); i++) if ((y[i] ?? 0) !== (x[i] ?? 0)) return (y[i] ?? 0) - (x[i] ?? 0); return 0; };

// A moved npm cache (npm_config_cache, or `npm config set cache`) holds the same _npx folder.
function npmCacheCopies(extraCacheRoots = []) {
  const customRoots = [process.env.npm_config_cache, process.env.NPM_CONFIG_CACHE, ...extraCacheRoots].filter(Boolean);
  const caches = [...customRoots.map((root) => join(root, "_npx")), join(process.env.LOCALAPPDATA ?? "", "npm-cache/_npx"), join(homedir(), ".npm/_npx")];
  const found = [];
  for (const cache of caches) {
    if (!existsSync(cache)) continue;
    for (const entry of readdirSync(cache)) {
      const folder = join(cache, entry, "node_modules/playwright-core");
      if (existsSync(folder)) found.push(folder);
    }
  }
  return found.sort(newerFirst); // an old cached copy may not know the installed Chrome
}

// Asked only when nothing else was found: `npm config get cache` costs a process start.
function npmConfiguredCache() {
  const result = spawnSync("npm config get cache", { encoding: "utf8", timeout: 15000, shell: process.platform === "win32" });
  return result.status === 0 ? result.stdout.trim() : "";
}

export function loadPlaywright() {
  const require = createRequire(join(process.cwd(), "noop.js"));
  if (process.env.PLAYWRIGHT_CORE) return require(process.env.PLAYWRIGHT_CORE);
  try { return require("playwright-core"); } catch { /* not installed here; try the npm cache */ }
  const cached = npmCacheCopies()[0];
  if (cached) return require(cached);
  const configured = npmConfiguredCache();
  const configuredCopy = configured ? npmCacheCopies([configured])[0] : null;
  if (configuredCopy) return require(configuredCopy);
  throw new Error("playwright-core not found: set PLAYWRIGHT_CORE to its folder (run `npx playwright --version` once to cache it)");
}

export function chromePath() {
  if (process.env.CHROME_PATH) return process.env.CHROME_PATH;
  const found = chromeCandidates().find((path) => path && existsSync(path));
  if (!found) throw new Error("no Chrome/Edge found: set CHROME_PATH");
  return found;
}

// The browser's own TEMP and TMP point at one shared folder, so its profile folders are easy to find and sweep.
// Playwright makes the profile folder in this process's temp folder, so launchBrowser points this process's TEMP/TMP
// there too while it launches, then puts them back. Callers close the browser in a finally block.
export function browserProfilesFolder() { return join(tmpdir(), "claude", "browser-profiles"); }

export function browserLaunchOptions(baseEnv = process.env) {
  const profiles = browserProfilesFolder();
  mkdirSync(profiles, { recursive: true });
  return { executablePath: chromePath(), env: { ...baseEnv, TEMP: profiles, TMP: profiles } };
}

// Runs action with this process's TEMP and TMP set to the profiles folder, and restores them afterwards (also on error).
export async function withBrowserTemp(action) {
  const options = browserLaunchOptions();
  const saved = { TEMP: process.env.TEMP, TMP: process.env.TMP };
  process.env.TEMP = options.env.TEMP;
  process.env.TMP = options.env.TMP;
  try {
    return await action(options);
  } finally {
    for (const [name, value] of Object.entries(saved)) {
      if (value === undefined) delete process.env[name]; else process.env[name] = value;
    }
  }
}

export async function launchBrowser() {
  const { chromium } = loadPlaywright();
  return withBrowserTemp((options) => chromium.launch(options));
}

// Analytics, tag managers and tracking pixels: never loaded, even when other hosts are allowed, so an audit or a
// compare does not count as a visit in the client's statistics.
const TRACKERS = /(^|\.)(google-analytics\.com|googletagmanager\.com|doubleclick\.net|plausible\.io|facebook\.(com|net)|hotjar\.com|clarity\.ms|segment\.(io|com)|matomo\.cloud|cloudflareinsights\.com|stats\.wp\.com)$/;

// What decides how a page looks; other blocked files (pictures, frames) are not reported.
const REPORTED_TYPES = ["stylesheet", "font", "script"];
// Their stylesheets only load fonts: without them a page keeps its colours, sizes and layout rules.
const FONT_STYLESHEET_HOSTS = ["fonts.googleapis.com"];

const inMainFrame = (request) => { try { return !request.frame().parentFrame(); } catch { return false; } }; // a new window has no frame yet

// www.example.com and example.com are one site: mostly one of the two redirects to the other.
export const siteOf = (host) => host.replace(/^www\./, "");

// Read-only guard for a browser context: GET only (no form posts, beacons or pings), no trackers, and hosts limited
// to the page's own, the one its address redirects to (example.com → www.example.com) and those allowHosts lists
// ("*" = any host; GET and the tracker block still apply). refusedHosts (host with port, with or without "www.") are never
// loaded, whatever allowHosts or a redirect says. Returns what the host limit blocked, for reportBlocked(): address → type,
// filled while pages load.
export async function guardContext(context, pageUrl, allowHosts = [], refusedHosts = []) {
  const hosts = new Set([new URL(pageUrl).hostname, ...allowHosts.map((host) => String(host).trim()).filter(Boolean)]);
  const refusedSites = new Set(refusedHosts.map(siteOf));
  refusedSites.delete(siteOf(new URL(pageUrl).host));
  const listed = (hostname) => hosts.has("*") || hosts.has(hostname);
  const blockedFiles = new Map();
  let redirectHost = ""; // of the page shown now; a redirect does not pass through route()
  context.on("request", (request) => {
    if (!request.isNavigationRequest() || !inMainFrame(request)) return;
    const { hostname } = new URL(request.url());
    if (request.redirectedFrom()) redirectHost = hostname;
    else if (listed(hostname)) redirectHost = "";
  });
  await context.route("**/*", (route) => {
    const request = route.request(); const url = new URL(request.url());
    if (url.protocol === "data:" || url.protocol === "blob:") return route.continue();
    if (request.method() !== "GET" || ["beacon", "ping"].includes(request.resourceType()) || TRACKERS.test(url.hostname)) return route.abort();
    if (!refusedSites.has(siteOf(url.host)) && (listed(url.hostname) || url.hostname === redirectHost)) return route.continue();
    if (REPORTED_TYPES.includes(request.resourceType())) blockedFiles.set(url.href, request.resourceType());
    return route.abort();
  });
  return blockedFiles;
}

// The hosts of --allow-hosts a.example,b.example (may be repeated).
export function allowedHosts(options) {
  return [].concat(options["allow-hosts"] ?? []).filter((list) => list !== true).flatMap((list) => list.split(",")).map((host) => host.trim()).filter(Boolean);
}

// "cdn.example.com 1 stylesheet, 2 scripts; …": the blocked files (address → type) counted per host.
export function countByHost(blockedFiles) {
  const byHost = new Map();
  for (const [url, type] of blockedFiles) {
    const { hostname } = new URL(url); const counts = byHost.get(hostname) ?? {};
    counts[type] = (counts[type] ?? 0) + 1;
    byHost.set(hostname, counts);
  }
  const files = (counts) => REPORTED_TYPES.filter((type) => counts[type]).map((type) => `${counts[type]} ${type}${counts[type] === 1 ? "" : "s"}`).join(", ");
  return [...byHost].map(([host, counts]) => `${host} ${files(counts)}`).join("; ");
}

// Prints which hosts were blocked, with the number of files. True when CSS is missing that may change how a page looks:
// what was measured is then not what a visitor sees, so the caller must not exit 0. allowHosts: the hosts this run allowed
// already; the printed option names them too, so a rerun with it keeps them.
export function reportBlocked(blockedFiles, allowHosts = []) {
  if (!blockedFiles.size) return false;
  console.log(`blocked, other hosts: ${countByHost(blockedFiles)}`);
  const missingCss = [...blockedFiles].filter(([, type]) => type === "stylesheet").map(([url]) => new URL(url).hostname).filter((host) => !FONT_STYLESHEET_HOSTS.includes(host));
  if (missingCss.length) console.log(`MISSING CSS (not a pass): the pages were read without it, so not as a visitor sees them. Rerun with --allow-hosts ${[...new Set([...allowHosts, ...missingCss])].join(",")}`);
  return missingCss.length > 0;
}

// Loads one page without throwing: waits for "load", then up to idleMs for the network to go quiet (a map embed or a
// long poll never goes quiet, which must not abort a whole multi-page run). ok = an HTTP 2xx/3xx answer.
export async function visit(page, url, { timeout = 60000, idleMs = 10000 } = {}) {
  try {
    const response = await page.goto(url, { waitUntil: "load", timeout });
    await page.waitForLoadState("networkidle", { timeout: idleMs }).catch(() => { /* busy page: carry on */ });
    const status = response ? response.status() : 0;
    return { ok: status >= 200 && status < 400, status, error: status ? "" : "no response" };
  } catch (error) {
    return { ok: false, status: 0, error: error.message.split("\n")[0] };
  }
}

async function readSitemapText(source) {
  if (/^https?:/.test(source)) {
    const response = await fetch(source, { signal: AbortSignal.timeout(30000) });
    const text = await response.text();
    if (!response.ok) throw new Error(`sitemap ${source}: HTTP ${response.status}`);
    return text;
  }
  if (!existsSync(source)) throw new Error(`sitemap ${source}: file not found`);
  return readFileSync(source, "utf8");
}

const MAX_SITEMAP_INDEX_DEPTH = 3;

// Page paths of one sitemap. A sitemap index (<sitemapindex>) lists child sitemaps, not pages: each child is read the
// same way (path only, from the index's own host or folder, like the pages) and its pages are merged; an unreadable
// child throws.
async function sitemapLocPaths(source, depth = 0) {
  const text = await readSitemapText(source);
  const locs = [...text.matchAll(/<loc>\s*([^<\s]+)\s*<\/loc>/g)].map((match) => new URL(match[1], "http://x").pathname);
  if (!/<sitemapindex[\s>]/.test(text)) return locs;
  if (depth >= MAX_SITEMAP_INDEX_DEPTH) throw new Error(`sitemap ${source}: sitemap indexes nested more than ${MAX_SITEMAP_INDEX_DEPTH} deep`);
  const pages = [];
  for (const childPath of locs) {
    const child = /^https?:/.test(source) ? new URL(childPath, source).href : join(dirname(source), ...childPath.split("/").filter(Boolean));
    pages.push(...await sitemapLocPaths(child, depth + 1));
  }
  return pages;
}

// Reads every page path from a sitemap (URL or file); keeps only paths under the optional prefixes (e.g. "/el,/en";
// a slash at the end makes no difference, "/" is every page).
// Only the path of each <loc> is kept, so a local build whose sitemap names the live host still scans the local copy.
// Throws when the sitemap cannot be read or lists no pages: "0 pages checked" must never look like a pass.
export async function sitemapPaths(source, prefixes) {
  const paths = await sitemapLocPaths(source);
  const wanted = prefixes ? String(prefixes).split(",").map((prefix) => prefix.trim()).filter(Boolean).map((prefix) => "/" + prefix.replace(/^\/+|\/+$/g, "")) : null;
  const result = [...new Set(paths)].filter((path) => !wanted || wanted.some((prefix) => prefix === "/" || path === prefix || path.startsWith(prefix + "/")));
  if (!result.length) throw new Error(`sitemap ${source}: no <loc> pages${wanted ? " under " + wanted.join(",") : ""}`);
  return result;
}

// Page list for a scan: --paths, else the sitemap. On failure prints why and exits 1 (nothing was checked).
export async function pagePaths(options, base) {
  if (options.paths) return String(options.paths).split(",");
  try { return await sitemapPaths(String(options.sitemap ?? base + "/sitemap.xml"), options.prefixes); } catch (error) {
    console.error(`FAIL: ${error.message} (nothing was checked; pass --sitemap <file> or --paths /a,/b)`);
    process.exit(1);
  }
}

// Git Bash rewrites arguments that start with "/" into Windows paths ("/el" → "C:/Program Files/Git/el"); undo it
// for a machine-wide or a per-user Git install. Safer still: run with MSYS_NO_PATHCONV=1 in Git Bash.
const MSYS_CONVERTED = /^[A-Za-z]:[\\/](?:Program Files|Users[\\/][^\\/]+[\\/]AppData[\\/]Local[\\/]Programs)[\\/]Git(?=[\\/])/;

// Small shared argument reader: --key value pairs, repeated keys become arrays, bare --flag becomes true. names: the
// options the script has, with a space between them; anything else ends the script with exit 2, because a misspelled
// option would else leave the default in place without a word.
export function readArguments(argv, names) {
  const known = names.split(" ").map((name) => `--${name}`);
  const options = {};
  for (let index = 0; index < argv.length; index++) {
    if (!known.includes(argv[index])) {
      console.error(`unknown option ${argv[index]} (this script has ${known.join(", ")}; write them as --name value)`);
      process.exit(2);
    }
    const key = argv[index].slice(2);
    const next = argv[index + 1];
    const value = next === undefined || next.startsWith("--") ? true : (index++, next.replace(MSYS_CONVERTED, ""));
    if (options[key] === undefined) options[key] = value;
    else options[key] = [].concat(options[key], value);
  }
  return options;
}
