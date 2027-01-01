---
name: web-quality-audit
description: Check how readable or well-built a website is (contrast, fonts, headings, WCAG), also before handover. Not for client content or Lighthouse.
---

# Web quality audit

Measure, don't eyeball: each script reads what Chrome really renders (computed colours blended over the real
background, the platform fonts that drew the glyphs).

## 0. Read the project profile first
Read `.claude/project-profile.md` (walk up from the working directory). You need: browser paths (`PLAYWRIGHT_CORE`,
`CHROME_PATH`), the site's local build/serve command and live URL, compare widths, contrast targets (e.g. 7:1 for
Light text), sitemap prefixes, client rules (never change brand colours without asking). If missing, ask the user once
for: the site URL (live or local); whether its colours/fonts may be changed or only reported; the language prefixes
of its pages (or none). Propose the profile text and write it at the workspace root only after the user's OK. The
scripts find Chrome and playwright-core themselves when the env vars are unset.

## Scripts (Node, no packages; settings by arguments)
Run every browser script below through `node "$HOME/.claude/scripts/heavy.mjs" -- node "$S/<script>.mjs" …`; the scripts set their own `TEMP`/`TMP` for the browser.
heavy.mjs prints the log path and only the last 10 lines (20 when it fails); the worst colour pairs and the best fonts
are listed first, so read the whole log whenever the output is longer.
`S="$HOME/.claude/tailor-agents/skills/web-quality-audit/scripts"` (in PowerShell: `$S = "$HOME/.claude/tailor-agents/skills/web-quality-audit/scripts"`)
| need | command |
|---|---|
| contrast of all text | `node "$S/contrast-scan.mjs" --base <url> [--prefixes /el,/en] [--widths 390,1280] [--light-weight 300] [--color-scheme dark] [--allow-hosts <cdn host>] [--json f]` |
| heading outline | `node "$S/heading-outline.mjs" --base <url> [--prefixes …] [--show-all] [--allow-hosts <cdn host>]` |
| fonts really drawn | `node "$S/fonts-drawn.mjs" --url <url> [--url <url2>] [--shot <folder>]` |

Font match (the closest free font to a lettering image), preview of a CSS change, side-by-side sheet, only when asked, or for the preview of step 6
-> `references/font-match-and-preview.md`.

Pages come from `<base>/sitemap.xml` (or `--sitemap <file>`, or `--paths /a,/b`); only the path of each `<loc>` is
used, so a local build whose sitemap names the live host still scans the local build (a sitemap index is followed to its child sitemaps). No sitemap or no pages → exit 1
("nothing was checked"), never an empty pass. A page that does not load is listed as `NOT LOADED` and the scan goes on
(exit 1): rerun those pages before reporting. Problems found are a normal result (exit 0).
The contrast and heading scans load files only from the page's own host (and the one it redirects to); the last lines
name the other hosts whose CSS, fonts or scripts were blocked. `MISSING CSS` (exit 1) = the page was judged without a
stylesheet a visitor gets: rerun with the `--allow-hosts` it prints, never report that run.
For "check the client's site", audit a **local build served statically** (visual-safe-deploy's `serve-static.mjs`)
when one exists, and the live site only for what is live now; dev servers add overlays and differ from production.
Every script loads pages GET-only and blocks analytics and trackers; never submit a site's forms yourself.
Third-party sites ("compare with X") get the same read-only treatment.

## Steps
1. Pick the checks the request needs. A full or "quick" audit = contrast + headings + fonts drawn on every page in the
   sitemap at the profile widths ("quick" shortens the report, not the coverage).
   Add a `--color-scheme dark` contrast run when the site has a dark theme or the profile's colour rules cover dark.
   Page scans of a big site take long: use the shell tool's own background mode (`run_in_background: true` on the Bash or PowerShell tool) and wait for its completion notice. A request that mixes an in-scope check with out-of-scope work
   (performance, SEO, Lighthouse, changing the colours) runs the in-scope check in full (every page, the profile
   widths, dark when required) under the same report rules (step 5); name the out-of-scope part and the skill or tool
   that covers it, in one line.
2. **Contrast:** each output line is one colour pair with its ratio, the rule it fails and how many places use it.
   WCAG AA: 4.5:1 normal text, 3:1 large text (≥ 24 px or ≥ 18.66 px bold). 7:1 for Light text is the profile's house
   rule, not WCAG: pass `--light-weight 300` only when the profile or the user sets it, and report those lines as
   "passes WCAG, misses our 7:1 target". Any CSS colour is measured (oklch, color-mix); opacity below 1 fades the
   measured colours, and each page is scrolled once first so text that fades in on scroll is measured, after its fade.
   Text of form fields, placeholders included, is measured; controls that are switched off are left out (WCAG exempts
   them). Text on photos or gradients, and hidden or zero-size text, is counted as not judged (both numbers are in the
   summary), and hero text over a positioned photo is judged against the colour behind it: check those by eye.
3. **Headings:** one visible h1 per page, no skipped levels, no empty headings, a title and `lang` on every page.
4. **Fonts:** `drawn=` shows the real fonts and glyph counts. A system font listed next to the web font means missing
   glyphs (often Greek) or a font that did not load. A variable web font reports its file's default name (e.g.
   "Commissioner Thin" while drawing weight 700): trust the css weight for those.
5. **Report** a short list, most important first. **Every finding type uses this template** (contrast, headings,
   fonts, font match alike):
   `[WCAG fail | house rule only] <problem> — <where, how many places> — <recommended fix> — <effect>`
   The tag keeps WCAG failures apart from house-rule misses (e.g. the 7:1 Light-text target; non-contrast findings
   are WCAG/best practice). The effect is measured for contrast (`<old> → <new>:1`) and stated for the rest:
   `[WCAG fail] Light grey body text on white — /el and /en, 12 places — #777 → #595959 — 4.48 → 7.0:1`
   `[best practice] Greek letters drawn in Arial — /el (all pages) — load the web font's Greek subset — one font in both languages`
   Every number is copied from this run's output (none written before the run). Every finding has one recommended fix;
   when it has options (two colours, three fonts), the recommended one comes first with why, as in owner-report.
6. **Fix proposals:** for a colour, keep the hue and darken/lighten only until the target passes (state old → new and
   the new ratio on each background it sits on). For a client site, brand colours and fonts are the client's: propose,
   preview (client-content-guard skill: inject CSS in the browser), and change only after an OK.
   Adopting a font (or any third-party asset): record its license with licensed-asset-sourcing.

**Sending files** (comparison sheet, screenshots, saved where the profile says): as the owner-report skill says (no
sending tool: list each full absolute path; never write "attached" or "sent" for a file that was not sent). Never shoot
admin, inbox, booking or form-submission screens (personal data).

`scripts/browser.mjs` is the same file in visual-safe-deploy: after editing one copy, copy it over the other and check
that `diff` prints nothing.

## Hard rules
- Never read secrets or tokens. Never contact a real client: GET page loads only; no form submits, bookings, calls.
- Free tools and free fonts only (Google Fonts, system Chrome). No new packages.
- Don't change a client's colours, fonts or content without an explicit OK (see the profile's client rules).
- Keep the repo's line endings when you do edit files.
