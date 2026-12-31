# FE-PIECE-01 audit: authentication, sessions and sign-in endpoints

- Piece files: `piece-files.json` key `FE-PIECE-01` (38 files at the audit, plus the new files listed below).
- Audited on EduFit master `dd53e10` (Opus, read-only, all 38 files plus their call sites). Fixed in `dd53e10..04bd0eb (40 commits)`.
- Result: 3 Medium, 15 Low, 1 Info found, plus 10 folded findings from FE-AUD-21..45 (9 still held, REL-9 already fixed). Reviews of the fixes found 3 more Medium and 18 more Low (R1-R8, B1-B10); all are fixed or recorded below. **Open Critical/High/Medium: 0.**
- Gate: `tools/check.ps1 -Migrations` passed after batch A, `tools/check.ps1` after batch B and the review fixes (counts in the task note).
- Browser check (`dd53e10..4c511ca` build, dev server): `/`, `/login`, `/register`, `/forgot-password`, `/confirm-email`, `/reset-password`, `/sitemap.xml`, `/health/live`, `/health/ready`, plus a full sign-in and sign-out, at 390, 768 and 1280 px in English and Greek (60 visits). No sideways scrolling, no Blazor error, sign-in leaves `/login`, `/api/auth/me` is 200 signed in and 401 after sign-out, and the confirm-email button shows the expired-link state. One routed finding: the browser asks for `/favicon.ico` on `/sitemap.xml` and gets a 404 (FE-PIECE-46 owns the static icons).

## Lead decisions (owner away; agent decisions)

- **D1:** the sign-up page still says when an email is already taken (the owner's existing behaviour). The API keeps hiding duplicates. Both share one account core.
- **D2:** the minimum password length stays 8. Very common passwords (a list of about 220 written for the project) are refused with a translated message.
- **D3:** REL-7, SEC-6 and the sign-out GET are accepted (reasons below). REL-9 was already fixed.
- **D4:** the 7-day sign-in cookie is renewed on activity. The docs now say so; the behaviour is unchanged.
- **D5:** fixes edit other pieces' files where the root cause is there. Those files are named in the commit messages.

## Findings

| Id | Severity | Kind | Where (at dd53e10) | Outcome |
|---|---|---|---|---|
| P01-1 | Medium | privacy | AuthService.cs:119-344, AuthApiService.cs:43,116 | Fixed 51a6beb: logs carry user ids and Identity error codes, never emails |
| P01-2 | Medium | security | ServiceRegistrationExtensions.cs:291-297 | Fixed 3c170e4: the "auth" limiter counts each caller IP |
| P01-3 | Low | security | AuthService.cs:107-147 | Fixed fa50780, then B2 (per email, per client address, flood cap) |
| P01-4 | Medium | security / duplication | AuthService.cs vs AuthApiService.cs | Fixed 51a6beb (D1): one account core; reset answers the same for known and unknown accounts |
| P01-5 | Low | security | AuthService.cs:199-252, InfrastructureEndpointsExtensions.cs:114-163 | Fixed 3227788: /auth/exit-impersonation checks claim + cookie + admin; Admin-only start on an enabled Student; session-only cookie and session |
| P01-6 | Low | crash | InfrastructureEndpointsExtensions.cs:36-213 | Fixed d7956ca, then B1 (Linux path parse) |
| P01-7 | Low | security | AuthService.cs:373 | Fixed f56064f: each sign-in link opens once. An unopened link can still be forwarded within its 5 minutes (accepted Low; docs say so, B3) |
| P01-8 | Low | correctness | AuthApiService.cs:151-153,231 | Fixed 51a6beb: rotation keeps the issued lifetime |
| P01-9 | Low | correctness | AuthController.cs:83 | Fixed e282558: every link value escaped |
| P01-10 | Low | error handling | AuthApiService.cs:298 | Fixed e282558: a failed reset email no longer 500s |
| P01-11 | Low | security | AuthApiService.cs:113-130, AuthService.cs:126-130 | Fixed 51a6beb + 835c026: password first; unknown users burn a hash |
| P01-12 | Low | correctness | AuthenticationSetupExtensions.cs:36-44 | Fixed 667a499 |
| P01-13 | Low | localization | AuthService.cs:207,211; LocalizedIdentityErrorDescriber.cs | Fixed 4586865. The dev-only English replies (Info) go with the DEBUG endpoints in FE-PIECE-02 (SEC-6) |
| P01-14 | Low | reliability | AuthApiService.cs:40-59 | Fixed 51a6beb: a failed step deletes the half-made account |
| P01-15 | Low | security | AuthenticationSetupExtensions.cs:166-168 | Fixed 4768e70 |
| P01-16 | Low | dead code | several | Fixed 6838d64: one JwtOptions + JwtTokenSigner; unread claims, X-User-Disabled and unused methods removed |
| P01-17 | Low | docs drift | several | Fixed b6ee97d (+ B3-B5, B10) |
| P01-18 | Low | test health | several | Fixed af0ff28, 4c511ca (+ B6) |
| P01-19 | Info | edge case | ApplicationUser.cs:33; RegistrationMappings.cs:18-20 | Age fixed 14ede41. The API date-of-birth offset shift needs a DTO type change (DateOnly/DateTimeOffset); routed to FE-PIECE-23 (API plumbing) |
| CQ-4 | Low | duplication | TokenService.cs:43-95 | Fixed 4cd7b6e + 6838d64 |
| CQ-5 | Low | duplication | InfrastructureEndpointsExtensions.cs:41-213 | Fixed d7956ca (one ToLocalRedirect) |
| TEST-6 | Low | test health | SsrApiHandler | Fixed 6838d64 (SsrApiHandlerTests). EnvFileLoader and FileLogger moved to FE-PIECE-15, which owns them |
| SEC-6 | Low | security | AuthController.cs:122-148 | Accepted (D3): DEBUG + Development guards; Production 404 regression test af0ff28. FE-PIECE-02 removes the endpoints once the email flows work |
| SEC-8 | Low | security | AuthenticationSetupExtensions.cs:38-41 | Fixed 0a2213f (D2) |
| SEC-9 | Low | security | InfrastructureEndpointsExtensions.cs:156 | Fixed 0c1870b |
| REL-7 | Low | performance | AuthenticationSetupExtensions.cs:119-184 | Accepted (D3): the per-request stamp check is what disables and revokes at once; every signed-in page already reads the database |
| REL-8 | Low | reliability | AuthApiService.cs:182-239 | Fixed 00e7220 (+ R2 708a488); migration RefreshTokenRevokedAtConcurrencyToken |
| REL-9 | Low | reliability | InfrastructureEndpointsExtensions.cs:225 | Already fixed: StartupConfigValidation refuses to start without Sitemap:BaseUrl (7ab2de9, 5790535) |
| API-13 | Low | API design | AuthController.cs:36-50 | Fixed e282558, 9348758; /confirm-email page 81c8027 |

## Findings from the reviews of the fixes

| Id | Severity | Outcome |
|---|---|---|
| R1 | Medium | /reset-password page added, 81c8027 |
| R2 | Low | One revoke that survives a concurrent rotation, 708a488 |
| R3 | Low | Unconfirmed accounts take the password check first, 835c026 (+ B7 lockout) |
| R4 | Low | README password rules; reset shows which password rule failed, 708a488 |
| R5 | Low | Unused resx key removed, c005d1b |
| R6 | Low | App:BaseUrl with a query or fragment stops the start, 5cee124 |
| R7 | Low | Accepted: forgot-password waits for the email send only for real accounts (a timing difference). Moving the send to a background queue belongs to FE-PIECE-02's email work |
| R8 | Low | Azure demo prompt, 73355d2 |
| B1 | Medium | ToLocalRedirect sent every local path home on Linux (file: URI parse), 567a47a |
| B2 | Medium | Page attempt limiter: per email 10, per client address 20 (read once per circuit), flood cap 1000 a minute, e5ae3d0 |
| B3-B10 | Low | Ticket wording 4b6cf87; README 401 c108a9e and five endpoints 02508ec; sign-out tests 92a3964; unconfirmed wrong passwords count toward lockout 797d506; confirm page in-process 8205be4; Greek reset title b4a95ad; DTO comments eb000b4 |
| L1 | Low | Form patterns require a lowercase letter like Identity, 065d83d |
| L2-L5 | Low | Digits 0-9 only and the lowercase hint 263c7df; a right password resets the unconfirmed failed count fd08685; README notes the lockout tells an account exists (accepted, as with any Identity lockout) 04bd0eb |
| (browser) | Low | /favicon.ico 404 on XML pages: routed to FE-PIECE-46 |

## New files

- FE-PIECE-01:
  - src/FitEdu.Application/Common/AppOptions.cs, AuthLinks.cs, CommonPasswordValidator.cs, CommonPasswords.cs, PasswordRules.cs, RefreshTokenRevocation.cs, UnknownUserPasswordCheck.cs
  - src/FitEdu.Application/ApiInterfaces/IAuthAttemptLimiter.cs
  - src/FitEdu.Infrastructure/ApiServices/JwtOptions.cs, JwtTokenSigner.cs
  - src/FitEdu.Infrastructure/Services/AuthAttemptLimiter.cs
  - src/FitEdu.Web/Startup/AuthRateLimit.cs
  - tests: CommonPasswordTests, AuthRateLimitTests, JwtValidationTests, SsrApiHandlerTests, AuthAttemptLimiterTests
- FE-PIECE-02: src/FitEdu.Web/Pages/ConfirmEmail.razor(.cs), ResetPassword.razor(.cs), tests/FitEdu.Web.Tests/EmailLinkPagesTests.cs
- FE-PIECE-06: migration 20261115210806_RefreshTokenRevokedAtConcurrencyToken (+ Designer)
