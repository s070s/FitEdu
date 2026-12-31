# FE-PIECE-04 audit: admin user management, impersonation and analytics

- Piece files: `piece-files.json` key `FE-PIECE-04` (26 files at the audit, plus the new files listed in PIECES.md §7).
- Audited on EduFit master `7b88673` (Opus, read-only). Fixed in `7b88673..53c68d4` (55 commits).
- Result: 2 High, 2 Medium, 14 Low, 1 Info found, plus the routed FE03-ADMINUSERS-768. The piece folds no report findings. Reviews of the fixes found 1 Critical (the lead's browser check), 1 High, 3 Medium and 27 Low more; all are fixed.
- Gate: `tools/check.ps1 -Migrations` passed after batch A (Web 1318) and batch B (Web 1351), after the first fix round (Application 694, Infrastructure 355, Domain 210, Web 1385), after the second (A702, W1398), and on the final head 53c68d4 (Application 702, Infrastructure 355, Domain 210, Web 1400; the migration chain applied to a fresh database).
- Browser check (dev server):
  - The repo's page sweep (`tools/responsive-check`, run from a copy set to 390, 768, 1024 and 1280 px) covered `/admin/users`, `/admin/analytics`, `/chat` and the live-class pages, as admin and student, in English and Greek: 32 visits, no overflow, console error or failed request.
  - A live script checked that a member's open chat-hub connection is closed by the server when an admin disables them, and that the old token cannot reconnect. After enable and a new sign-in, it connects again.
  - The same script checked that below 1200 px the user list has a sort select that reorders the list, and that the select is hidden at 1280 px.
  - The local `bob.smith@fitedu.local` password was reset to the e2e test password for that script (admin and alice were already reset in FE-PIECE-03).

## Lead decisions (owner away; agent decisions)

- **H1 (P04-1):** a data migration sets `IsEnabled` to false for members the old Disable only locked out until 9999. Their lock-out date is kept.
- **H2:** billing records cascade on user delete (`BillingTransactionConfiguration.cs:33-36`). This is a schema and retention decision in FE-PIECE-06's file, so it is routed there as FE04-BILLING-CASCADE.
- **H3 (P04-7):** the API impersonation endpoint stays (no public API removal), guarded like the page flow: an enabled Student only, the auth rate limit, ids only in the log.
- **H4:** a member whose password an admin sets gets a notice email in their stored language, with no password and no link. An admin-action audit table is the owner's option (queued).
- **G1 (review):** live connections are closed on purpose, not by token expiry. Disable, a role change and set-password close the member's open chat, call and notification connections through a registry. The expiry close would have dropped every call participant every 15 minutes (the token lifetime).

## Findings

| Id | Severity | Kind | Where (at 7b88673) | Outcome |
|---|---|---|---|---|
| P04-1 | High | security | AdminUserService.cs:295-315; AdminUsers.razor:73,94-101; README:774 | Fixed 1aa965d + 958dec3 (H1) + f6b29d9: disable sets IsEnabled, rotates the stamp, revokes refresh tokens, refuses an admin or the acting admin; enable reverses it in one update |
| P04-2 | High | security | AdminUserService.cs:131,148 | Fixed a213308 + ac4294d: a role change ends sessions and closes live connections |
| P04-3 | Medium | security | AdminUserService.cs:139-154 | Fixed 4bf38a9 + e853a7d: own Admin role and the last enabled admin are protected, one request at a time |
| P04-4 | Medium | correctness | AdminAnalytics.razor:50,98 | Fixed 0766769: rows keyed by ids |
| P04-5 | Low | a11y / UX | set-password dialog | Fixed 6bf1aa8 + 6e7a19e |
| P04-6 | Low | validation | AdminSetPasswordDto.cs:8 | Fixed bafec47 |
| P04-7 | Low | security | AdminController.cs:157-163 | Fixed 7690a48 per H3 |
| P04-8 | Low | dead code | AdminUserConsumer.cs | Fixed 5430e2d (+ ApiActionResult) |
| P04-9 | Low | UX | delete dialog, 409, last page | Fixed 2a75e80 + a4e0130 |
| P04-10 | Low | logging / data | ProfileController.cs:111; avatar file | Fixed f80ab3e + ad082dd + 2e501b5 |
| P04-11 | Low | a11y | row buttons | Fixed 9b60941 |
| P04-12 | Low | correctness | stale search, double load | Fixed 8827874 + 2442548 + 5a5c9d3 |
| P04-13 | Low | analytics | AdminAnalyticsController.cs:38-61 | Fixed ceb1e75 + 3701ab2 + 93bb252 |
| P04-14 | Low | layout | AdminAnalytics.razor.css:62 | Fixed cd5bfcb |
| P04-15 | Low | test health | AdminUsersIntegrationTests.cs | Fixed 4232bba + a0651de |
| P04-16 | Low | dead code | AdminUsers.razor.css:1-30 | Fixed 5940aad |
| P04-17 | Low | i18n | ErrorMessagesRes.resx:352 | Fixed 394767a |
| P04-18 | Low | docs drift | README, AdminController.cs:95 | Fixed 3e11cac + c4479cd |
| P04-19 | Info | maintainability | role and claim strings | Fixed a68f5d7, 7a9bf9f, acdf3e0, 3e07f7e, a46a9c5 (`[Authorize(Roles = …)]` attributes keep their strings) |
| FE03-ADMINUSERS-768 | Low | layout | /admin/users at 768 px | Fixed 3d7ac9f + 9d32eca + 75766f4 + 32d5fd0: stacked cards below 1200 px (opt-in `StackBelow="xl"`), sort select, touch sizes |

## Review findings

| Id | Severity | Outcome |
|---|---|---|
| Batch A review: A1 | Medium | Open hub connections outlived disable, role change and set-password. Fixed b47e7b0, then reworked: 3d4906d (filter per hub) and ac4294d (registry, no expiry close) |
| A2-A7 | Low | Fixed f6b29d9, e853a7d, ad082dd, 2e501b5, acdf3e0 (A6 tests in f6b29d9) |
| A8 | Low | Four commits did not build on their own; folded by an autosquash on the unpushed range |
| Batch B review: B1, B2 | Medium | Fixed 9d32eca (sort select below 1200 px) and 57a4205 (dialog focus return) |
| B3-B12 | Low | Fixed 5a5c9d3, c6aeaeb, a83a097, 75766f4, 3e07f7e, a4e0130, 3701ab2, 93bb252, 6e7a19e, c97087d |
| Browser check | Critical | The first fix added the account re-check as a global hub filter, so it also refused every Blazor circuit: no interactive page, login included, started. Fixed 3d4906d (+ test) |
| Re-review 1: R1 | High | Closing on token expiry dropped call participants every 15 minutes. Fixed ac4294d (LiveConnectionRegistry closes connections on purpose) |
| R2-R8 | Low | Fixed c4479cd, 27ae61d (RoleChangedSessionsNotEnded), e8be7ae, 32d5fd0, ec8647a, a46a9c5, 9654484 |
| Re-review 2 | Low (3) | PASS; fixed abdb1ef (no empty entry per past user), 172ead9 (register last), 53c68d4 (comment) |

## Routed

- FE04-BILLING-CASCADE [High] → FE-PIECE-06: billing transactions are deleted with their user (`BillingTransactionConfiguration.cs:33-36`). Decide retention and change the delete behaviour there.
- FE04-HUB-QUERY-TOKEN [Low] → FE-PIECE-11: the `access_token` query string for `/hubs/chat` and `/hubs/call`, which the OpenAPI hub text tells clients to use, never works. The MultiAuth selector (`AuthenticationSetupExtensions.cs:90-96`) picks the bearer scheme only from the Authorization header. The app's own .NET hub clients send the header, so the app works.

## Owner decisions queued

- An audit table of admin actions (who disabled, re-roled or reset whom, and when). Approved by the owner 2026-11-16: task FE-ADMIN-AUDIT-01.
- Billing retention (H2): the owner asked for the correct period; the recommendation (5 full years after the financial year, records kept detached and stripped of name and email when an account is deleted) is in FE-PIECE-06's row.
