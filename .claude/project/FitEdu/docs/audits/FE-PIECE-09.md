# FE-PIECE-09 audit: subscriptions and billing backend

- Findings: `pending/FE-PIECE-09-audit.md` (read-only audit at `8121d12`), re-checked against `311f28b`.
- Fixed in `feab9a7` and `62a8c73` (the review fixes), both on master (2026-12-26). Result: 7 Medium, 12 Low, 3 Info, BIZ-8, DQ-5. All settled.
- Independent review of `feab9a7`: PASS, 0 High, 0 Medium, 5 Low; all five fixed in `62a8c73`, which had no second review; its tests, the full test run and the browser check passed.

## Checks (Linux cloud container, SDK 10.0.404, NuGet audit on)

- Locked restore, Release build with `-warnaserror`: 0 warnings. `dotnet format style`: clean.
- Tests: Application 903, Domain 226, Infrastructure 439, Web 1672: 3,240 passed, 0 failed.
- Fixes undone in a throwaway copy: 28 test cases failed for `feab9a7` and 4 for `62a8c73`, as they should.
- Browser (Chromium, SQLite test host): /pricing and /billing at 390, 768, 1280 px in EN and EL, before buying, after buying and after cancelling: no overflow, no console errors; buy (mock) and cancel work, focus moves to the cancel message. One browser at a time: the test host shares one in-memory SQLite connection, so parallel browsers get SQLite "error 5" 500s that are not app faults.
- Not run: `tools/check.ps1` itself (no PowerShell; its steps were run one by one) and the LocalDB migration chain (no LocalDB). The model snapshot was edited by hand for one concurrency token, which changes no table.

## Findings

| Id | Severity | Outcome |
|---|---|---|
| P09-1 | Medium | Fixed: checkout and cancel give the API's reason to the page; /billing and /pricing say when loading failed, /billing has a retry |
| P09-2 | Medium | Fixed: secret, then signature header, then size (256 KB, 413 beyond it), then the body |
| P09-3 | Medium | Fixed: 403 on checkout and cancel while an admin is logged in as the member; the pages hide the buttons |
| P09-4 | Medium | Fixed: the status carries `CancelledAt`; a second cancel answers 409; the pages show "access until" and no cancel button |
| P09-5 | Medium | Fixed: messages in EN and EL with the date in the members' time zone |
| P09-6 | Medium | Kept as it is (owner 2026-12-26, "go with your recommendations"; the agent chose no change): lessons of a joined programme stay open after the plan ends |
| P09-7 | Medium | Fixed: `StripeWebhookTests` (signature, several signatures, age, malformed header, size) |
| P09-8 | Low | Fixed: one rule, `UserSubscriptionExtensions.IsCurrentAt`, in the service, the admin list and its sort, and the AI coach |
| P09-9 | Low | Fixed: `TimeProvider` in the service, the sweeper and the webhook |
| P09-10 | Low | Fixed: a failed notification no longer turns a completed purchase into an error |
| P09-11 | Low | Fixed: a lost race answers 409 (unique index; `IsActive` is a concurrency token, so a cancel notices too); the sweeper saves one member at a time |
| P09-12 | Low | Fixed: the Free plan cannot be bought |
| P09-13, P09-14, P09-15 | Low | Fixed: rate limit on cancel; no double logs; one currency constant and one cache key |
| P09-16 | Low | Fixed: `AssignPlanAsync` left the interface (internal; tests use it) |
| P09-17 | Low | Fixed: comments and README |
| P09-18 | Low | Fixed: no reflection; failure of one member, cache, notification and loop are tested |
| P09-19 | Low | Fixed: status is never cached past the end of the plan |
| P09-20, P09-21 | Info | Fixed: escaped query values; async scope |
| P09-22 | Info | Recorded: billing rows are detached from a deleted account and purged after 5 full years (FE-PIECE-06); plans are never deleted (Restrict) |
| BIZ-8 | Low | Renewing the same plan early now adds a period to the running one. Proration: blocked by BIZ-3 (no real payments), accepted |
| DQ-5 | Low | Fixed: fixed ids; the seeder adds a missing plan and updates texts, price, period and features in place. A plan switched off stays off. A price edited by hand in the database is overwritten at the next start |

## For later pieces

- FE-PIECE-10 (pages): no page lets a member undo a cancellation or renew early, although the API can do it.

## Files of other pieces touched

AdminUserService.cs and UserSearchExtensions.cs (04), AssistantTools.cs, ApiClientBase.cs (23), Pricing and Billing pages (10), ErrorMessagesRes (24), NotWhileImpersonatingAttribute.cs (08), README.md (47b), the model snapshot (06).
