# Font match, CSS preview, comparison sheet

`S` and the `heavy.mjs` wrapper: as in `SKILL.md`, "Scripts".

| need | command |
|---|---|
| closest free font to a lettering image | `font-match.mjs` (command below) |
| preview a CSS change, nothing saved | `preview-css.mjs` (command below) |
| side-by-side sheet | `node "$S/compare-sheet.mjs" --item "Now=<url>" --item "Proposal=<url or png>" --out sheet.png` |

```
node "$S/font-match.mjs" --image ref.svg --lines "Line one|LINE TWO" [--fonts "A,B"] [--weights 300,400,700]
node "$S/preview-css.mjs" --url <page> (--css "…" | --find-variable) [--focus "main p"] [--color-scheme dark] --out <folder>
```

**Font match:** cut the reference lettering to an image (SVG logo from the site, or a screenshot crop) (for "the
title", check whether the title is an h1, which fonts-drawn names, or an image/logo, then match the image) and give
the exact text of each line top-to-bottom. Families missing a glyph of the text (e.g. Latin-only for Greek) are
skipped and listed; `not loaded: …` names the families that were never compared (misspelled name, offline).
Scores near 1 are close; differences under ~0.02 are a tie: show the top 3 on a comparison sheet. **Always recommend
one**, listed first with the reason, even inside a tie (tie-break: full coverage of the site's languages, e.g. Greek;
the weights the site needs; licence; then the closest look on the sheet); the user may choose another. Why: "nearly
tied, you choose" hands the decision back without the facts you just measured.
Report with the finding template of `SKILL.md`, step 5.
