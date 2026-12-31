# FE-PIECE-08 audit: profile, privacy and legal pages

- Status 2026-12-26: all code findings fixed in `6347db5`, `107f080`, `ca28436`, on master (2026-12-26). The owner decided COMP-5 and COMP-7 the same day (see Folded). Built in `8062c61` and `e4f51e3` (on master, 2026-12-26; one migration, `AddHealthDataConsentDate`). Independent review of `8062c61`: PASS, 5 Low; four fixed in `e4f51e3`, which had no second review. The fifth (older answers stay without the new consent) is stated on the privacy page. Open: P08-10, the controller name and contact address, which only the owner can give. The owner chose on 2026-12-26 to leave it for later.
- Independent reviews: the first (`6347db5`) FAIL with 2 Medium, 8 Low; the second (`107f080`) FAIL with 3 Medium, 4 Low. Everything Medium was fixed in `107f080` and `ca28436`; `ca28436` itself had no third review, its tests and a browser check passed. Left open on purpose, all Low: see "Accepted" below.
- Findings come from `pending/FE-PIECE-08-audit.md` (read-only audit at `00ff8d8`), re-checked against `311f28b`.

## Checks (Linux cloud container, SDK 10.0.404)

- Restore (locked) and Release build with `-warnaserror`: 0 warnings, with the NuGet audit on. The four advisories that failed the restore are gone since the owner-approved package update 10.0.13 to 10.0.16 (`233be62`; Microsoft.OpenApi 2.13.0). The SDK pin is still 10.0.404.
- `dotnet format style`: clean. Tests at `ca28436`: Domain 226, Application 888, Infrastructure 436, Web 1648, all passed (baseline 226/880/436/1622).
- Fixes undone in a copy (P08-2 token revoke, 6, 7, 17, 18, 19): 7 of the new tests failed, as they should.
- Browser (Chromium, SQLite test host): /privacy, /terms, /profile at 390, 768, 1280 px in EN and EL: no overflow, no console errors. Save, under-age refusal, export download, password change, account deletion: work. The impersonated profile page: component test only.
- Not run: `tools/check.ps1` itself (no PowerShell; its steps were run one by one), the LocalDB migration check (no migration in this change; the LocalDB test counts as passed without running on Linux).

## Findings

| Id | Severity | Outcome |
|---|---|---|
| P08-1 | High | Already fixed before this task (FE-PIECE-06, P06-2): certificate PDFs go with the account |
| P08-2 | Medium | Fixed: refresh tokens revoked, live connections closed, the page signs in again by itself (log-in page when refused). A "remember me" session becomes a browser session |
| P08-3 | Medium | Fixed: export adds photo, last seen, completed lessons, reviews, live classes, subscriptions, calls, notifications, also for programmes an admin has deleted; titles in the member's language |
| P08-4 | Medium | Already fixed (P07-19, cd4fc89) |
| P08-5 | Medium | Fixed for first name, last name, date of birth. Email change stays a request (owner decision with P08-10) |
| P08-6 | Medium | Fixed: one age rule (`SignUpAge`) for sign-up and profile; a null date keeps the stored one |
| P08-7 | Medium | Fixed: 403 on export, password change and deletion while impersonating; the page hides them |
| P08-8 | Medium | Fixed: deletion asks for the current password (API and dialog) |
| P08-9 | Medium | Fixed: the page shows the real reason of a refusal |
| P08-10 | Medium | OPEN, owner: controller name and contact for the privacy page |
| P08-11 | Medium | Fixed: billing retention text EN/EL (privacy page, delete text) |
| P08-12 | Low | Fixed with COMP-7 |
| P08-13 | Low | Fixed: last seen, notifications, AI coach data, form-protection cookie, logs that keep the account number, email service, Google call server, YouTube videos. Owner may review the wording |
| P08-14 | Low | Fixed: terms say at least 15 |
| P08-15, P08-16 | Low | Fixed: fixed localized messages; exceptions are logged |
| P08-17 | Low | Fixed: error codes in the log, no email |
| P08-18 | Low | Fixed: deletion closes live connections |
| P08-19 | Low | Fixed: unknown training level refused |
| P08-20 | Low | Fixed: joined programmes counted by the server |
| P08-21, P08-22 | Low | Fixed: errors announced beside their form; list role on the legal sections |
| P08-23, P08-24 | Low | Fixed: wording per glossary; shared button styles |
| P08-25, P08-26 | Low | Fixed: dead CSS, unused texts and includes removed; comments corrected |
| P08-27 | Low | Fixed: 24 more tests (password, deletion, impersonation, export, age) |
| P08-28 | Info | Fixed: export file date in site time |

## Folded

| Id | Outcome |
|---|---|
| COMP-5 | Fixed (owner 2026-12-26: 12 months): `HistoryRetentionPurgeService` deletes chat messages, chat notifications, calls and self-assessments after 12 months; the empty conversation stays |
| COMP-7 | Fixed (owner 2026-12-26: yes): `ApplicationUser.HealthDataConsentDate`, asked before the first self-assessment, needed to submit, withdrawn on /profile, which deletes the answers. Existing members are asked at their next self-assessment; their older answers stay until they delete them or they turn 12 months old |
| COMP-8 | Recorded below |

## Added by the reviews

- Deleting an account also removes the "new message" notifications with the member's name from other inboxes.
- A wrong current password (deletion, password change) counts towards the log-in lockout.
- A corrected name reaches the signed-in session at the next full page load.
- YouTube lesson videos use `youtube-nocookie.com`.

## Accepted (Low)

- A corrected name shows in the open tab only after a reload.
- A chat notification from before 2026-12-26 that carries a name the member has since corrected stays in the other inbox.

## Personal-data inventory (COMP-8)

| Data | Kept |
|---|---|
| Account: name, email, display name, date of birth, level, goal, language, photo, consent date, last seen | Until deletion |
| Joined programmes, completed lessons, reviews, live-class sign-ups, certificates and their PDFs, subscriptions | Until deletion |
| Self-assessment answers (health-related, encrypted) | 12 months, or until the consent is withdrawn or the account deleted |
| Chat messages, chat notifications, call history | 12 months, or until deletion |
| Other notifications | Until deletion |
| Refresh tokens | Until expiry, then purged |
| Billing records | 5 full years after the financial year, detached from a deleted account |
| Admin audit entries (account ids only) | Not purged |
| Application logs (user ids) | No limit set (LOG-5, FE-PIECE-15) |

## Files of other pieces touched

ApiClientBase.cs (23), AuthApiService.cs (01), AdminUserService.cs, ILiveConnectionCloser.cs and AdminUserServiceTests.cs (04), ErrorMessagesRes (24), README.md (47b).
