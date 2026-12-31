# FE-PIECE-03 audit: HTTP security pipeline and service composition

- Piece files: `piece-files.json` key `FE-PIECE-03` (9 files at the audit, plus the new files listed below).
- Audited on EduFit master `a0c77c3` (Opus, read-only, the 9 files plus Program.cs, the other Startup files, App.razor, the hubs and the registered services). Fixed in `7893a4f..7b88673 (28 commits)`.
- Result: 1 High, 2 Medium, 8 Low, 1 Info found, plus 6 folded findings (ARCH-8, MAINT-10, SEC-5, PERF-12, CLOUD-3, DEP-5). Reviews of the fixes found 1 more Medium and 22 more Low (R1-R9, four re-review Lows, B1-B7, plus an e2e spec); all are fixed.
- Gate: `tools/check.ps1` passed after batch A (Web 1272), after its fix round (Web 1281), on the combined batches `cb546d1` (Application 661, Infrastructure 348, Domain 210, Web 1305) and on the final head 5213bac (Web 1306).
- Browser check (`cb546d1` build, dev server): the repo's page sweep (`tools/responsive-check`, run from a copy set to 390, 768 and 1280 px) over every page as guest, student and admin in English and Greek, 390 visits. No content-security-policy violation, no console error, no failed request; the admin editors load Quill from the path-restricted CDN with the integrity hashes. Two overflows on `/admin/users` at 768 px, an English call-ended line on the Greek chat page, and two pages missing from the sweep's list were routed (below). The local development admin and student passwords were reset to the e2e test password (`tests/e2e/helpers.mjs`) for the sweep. The new e2e spec `admin-editor.spec.mjs` passed both tests against the dev server.

## Lead decisions (owner away; agent decisions)

- **G1 (P03-2):** the Data Protection keys can be encrypted with a certificate from configuration on every OS. Without one, Windows keeps DPAPI and a start outside Development logs the risk. Startup is not refused, so the owner's demo deployment keeps working; refusing it is the owner's call (queued). Assessment answers already written are not re-encrypted.
- **G2 (SEC-5, DEP-5):** no download. Quill stays on jsDelivr, limited to the `quill@2.0.3/` path, with integrity hashes, loaded only when an editor opens. Vendoring Quill is the owner's download decision (queued). `style-src 'unsafe-inline'` stays: Blazor 10.0.15's reconnect dialog creates a `<style>` element.
- **G3 (P03-7):** HSTS lasts 365 days, without includeSubDomains or preload (owner's call).
- **G4 (PERF-12):** no response compression for HTML or JSON (BREACH: antiforgery tokens and reflected input). Static files are already compressed. DEPLOYMENT says a proxy may compress. Accepted.
- **G5 (P03-5):** media files, lesson assets, the site background image, the signed payment webhook, health probes and the sign-in family stay unlimited on purpose; README lists them.

## Findings

| Id | Severity | Kind | Where (at a0c77c3) | Outcome |
|---|---|---|---|---|
| P03-1 | High | security / correctness | PublicRateLimit.cs:25,41-51; AuthRateLimit.cs:24; ServiceRegistrationExtensions.cs:406-418 | Fixed dc0563b: the app's own calls carry a secret header to its own address only, and both limiters skip them; a Production host test proves 121 own calls pass while an outside caller gets 429 |
| P03-2 | Medium | data at rest / recovery | ServiceRegistrationExtensions.cs:354-363; DEPLOYMENT.md:42-43; runbook.md | Fixed cdfe1f7 + R1-R5 per G1 (certificate option, startup warning, docs on what a restore loses). Refusing startup without a certificate: owner decision |
| P03-3 | Medium | test health | AdminCrudAuthMatrixTests.cs; CrossCuttingTests.cs | Fixed b8e3dda: every admin endpoint must carry AdminOnly and every anonymous API endpoint must be on a listed allowlist (endpoint metadata) + B4 |
| P03-4 | Low | security | PublicRateLimit.cs:46-50 | Fixed 8b0236e: an IPv6 caller counts as its /64 |
| P03-5 | Low | security / docs | four anonymous endpoints | Fixed 30a093b per G5 |
| P03-6 | Low | security / docs | ServiceRegistrationExtensions.cs:253-259; README | Fixed b6c884f: one warning when a loopback request has no X-Forwarded-For; proxy docs |
| P03-7 | Low | docs drift / security | Program.cs:98-99 | Fixed 9b0b01c per G3 (+ B2: a 500 keeps HSTS) |
| P03-8 | Low | security | Program.cs:53-77; SecurityHeadersMiddlewareExtensions.cs:11-43 | Fixed 4cd991b + 9b6f42f (+ B3: the HTTPS redirect carries them too) |
| P03-9 | Low | test health | CrossCuttingTests.cs:47-57; StaticFileCachingTests.cs:186-188 | Fixed 9b6f42f: exact header values, parsed CSP, Development and Production (+ B6 media CSP) |
| P03-10 | Low | security | SecurityHeadersMiddlewareExtensions.cs:33-39; App.razor:41,59 | Fixed 9b6f42f + e8f76cb per G2: path-restricted CDN, SRI, no jsDelivr in connect-src, frame-ancestors 'none', one CSP header per page |
| P03-11 | Low | performance | App.razor:41-42,59 | Fixed e8f76cb: Quill loads with the first editor; a failed load leaves a plain text box (+ B1: a hanging CDN gives up after 15 s) |
| P03-12 | Info | docs drift | README Security rows | Fixed ac125db |
| ARCH-8 | Low | maintainability | ServiceRegistrationExtensions.cs:149-153,486 | Fixed ad0e750: the lifetimes are pinned by a test and ChatService says why it is transient |
| MAINT-10 | Info | maintainability | registration comments | Fixed ad0e750 (lifetime test) |
| SEC-5 | Low | security | CSP | Narrowed per G2 (script-src clean, CDN path-limited); `style-src 'unsafe-inline'` kept for Blazor's reconnect dialog: accepted with that evidence |
| PERF-12 | Low | performance | no response compression | Accepted per G4 (cf1c91b docs) |
| CLOUD-3 | Low | security | Linux keys unencrypted | Fixed as P03-2 (certificate option + warning) |
| DEP-5 | Low | dependency | Quill on the CDN | Narrowed per G2 (SRI, path, lazy, fallback); vendoring is the owner's download decision |

## Review findings

| Id | Severity | Outcome |
|---|---|---|
| R1 | Medium | Fixed 9a370eb: DEPLOYMENT and runbook say the current key keeps protecting new data until it is replaced; nothing is re-encrypted |
| R2-R5 | Low | Fixed ce1e6ab: the RSA private key must open; unreturned store certificates disposed; DPAPI keys still decrypt after a certificate is set (test); the thumbprint path tested |
| R6 | Low | Fixed 1a95452 + 080467b: the self-call secret must be printable ASCII without spaces |
| R7 | Low | Fixed 44bf1c9 |
| R8 | Low | Fixed 677f6ad: README /64 note and unlimited list; AuthRateLimit comment |
| R9 | Low | Fixed 2599d41 |
| Re-review Lows (4) | Low | Fixed 080467b: secret message, README key rotation, DEPLOYMENT RSA check and wording |
| B1 | Low | Fixed 4556b31: a hanging CDN gives up after 15 s, so the circuit never hits Blazor's one-minute call timeout |
| B2 | Low | Fixed 7f7d071: the exception-handler pipeline sends HSTS too |
| B3 | Low | Fixed df7066e: the security headers run right after the forwarded headers, so the HTTPS redirect carries them |
| B4, B5 | Low | Fixed 39c448b: the authz test also catches routes with a leading `/` and actions without a verb; README lesson-asset auth |
| B6 | Low | Fixed d8317a8: the media CSP test checks the single exact header |
| B7 | Low | Fixed 1673d11: dead lazy-css.js removed |
| B8 | Low | Fixed 5213bac + 7b88673: e2e `admin-editor.spec.mjs` (Quill loads with no CSP violation; plain text box when the CDN is blocked) |

## Routed

- FE03-ADMINUSERS-768 [Low] → FE-PIECE-04: `/admin/users` is 830 px (English) and 1038 px (Greek) wide at 768 px.
- FE03-CALL-ENDED-EL [Low] → FE-PIECE-29: the Greek chat page shows "Video call ended · 0:01" in English.
- FE03-SWEEP-ROUTES [Low] → FE-PIECE-47: the page sweep does not list `/confirm-email` and `/reset-password`.

## Owner decisions queued

- Download Quill 2.0.3 (npm, BSD-3-Clause, about 230 KB) to vendor it, removing the last CDN dependency. Approved by the owner 2026-11-16: task FE-QUILL-01.
- Refuse startup outside Development when the Data Protection keys have no certificate (this would stop the demo deployment until a certificate is configured). Owner 2026-11-16: keep the warning while FitEdu is a demo; require the certificate if it becomes a production app.
