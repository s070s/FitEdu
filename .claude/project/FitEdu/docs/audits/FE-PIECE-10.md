# FE-PIECE-10 audit: pricing, billing and checkout pages

- Audit at `d0a1114`; fixed in `e25eea5` and `0e34cfa` (the review fixes), 2027-01-02.
- Independent review of `e25eea5`: PASS, 0 Critical, 0 High, 0 Medium, 7 Low; all fixed in `0e34cfa`, which had no second review.
- UX-16 (Info): closed as stale. The mock checkout returns the success page's URL, so a purchase is confirmed there.

## Findings

| Id | Severity | Outcome |
|---|---|---|
| P10-1 | Medium | Fixed: /billing and /subscription/success promised a renewal, but nothing renews; both now say "Access until" |
| P10-2 | Medium | Fixed: a reload that failed after a cancel lost the message and moved the focus to an element that was not there |
| P10-3 | Medium | Fixed: another paid plan, cheaper or dearer, replaced the running one at once without credit; /pricing asks first |
| P10-4 | Low | Fixed: /subscription/success confirmed a subscription to a Free member; it now leads to /pricing |
| P10-5 | Low | Fixed: sorting and paging replaced the table with the spinner and lost the keyboard focus |
| P10-6 | Low | Fixed: an older answer no longer replaces a newer one; a double click asks for the same page; one checkout at a time |
| P10-7 | Low | Fixed: a member whose plan could not be loaded was offered a purchase |
| P10-8 | Low | Fixed: the success page's error has a heading and "Try again"; /pricing has "Try again" too |
| P10-9 | Low | Fixed: "Processing…" shows on the clicked plan only; a checkout failure gets the focus |
| P10-10 | Low | Fixed: the plan buttons are described by their plan's name; the two plain column headers have a scope |
| P10-11 | Info | Fixed: no status call for visitors; "…" only on a shortened reference; three unused texts, one unused text of the success page and an unused parameter removed |
| P10-12 | Low | Fixed (owner 2027-01-02): /pricing offers "Renew plan" on a cancelled plan that has not ended; added after the review, so not reviewed by it |
| P10-13 | Info | Recorded: "Active since" shows today for a member with no subscription row (the status is the backend's, FE-PIECE-09) |
| UX-16 | Info | Closed, see above |
| R10-1 to R10-6 | Low | Fixed (review): no paging while rows load; a failed sort or page is reported by the table and the headers show the shown order; a second confirm or cancel click does nothing; focus after a refused cancel; asking before an upgrade too |
| R10-7 | Low | Fixed (review): tests for one checkout at a time and for the focus after a refused checkout |

## Checks (Linux cloud container, SDK 10.0.405)

- Locked restore, Release build with `-warnaserror`: 0 warnings. `dotnet format style`: clean. Coverage check: ok.
- Tests: Domain 226, Application 905, Infrastructure 439, Web 1707: 3,277 passed, 0 failed.
- The 14 tests of `e25eea5` fail on the old pages; 7 of the review tests failed before their fixes.
- Browser (Chromium, SQLite file database): /pricing, /billing, /subscription/success at 390, 768, 1280 px in en-GB and el-GR: no overflow, no console errors.
- Not run: `tools/check.ps1` itself (no PowerShell; its steps were run one by one). No migration was added.

## Files of other pieces touched

README.md (47b), AssistantToolsTests.cs (13: a fixed end date of 2026-12-31 had passed), check-coverage.mjs (the agent set-up and project records are left out of the inventory).
