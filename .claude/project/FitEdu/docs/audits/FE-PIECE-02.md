# FE-PIECE-02 audit: account pages and email flows

- Piece files: `piece-files.json` key `FE-PIECE-02` (21 files at the audit, plus the new files listed below).
- Audited on EduFit master `04bd0eb` (Opus, read-only, all 21 files plus their call sites, and FE-EMAIL-01 tasks 3-9). Fixed in `04bd0eb..7893a4f (38 commits)`.
- Result: 5 Medium, 17 Low, 2 Info found, plus folded SEC-7, COMP-6, CLOUD-7 and R7. The review of batch A passed with 5 Low (A1-A5); the review of batch B passed with 6 Low (L1-L6). All are fixed.
- Gate: `tools/check.ps1` passed after batch A (Application 660, Infrastructure 347, Domain 210, Web 1163) and after batch B with A1-A5 (Application 661, Domain 210, Infrastructure 347, Web 1209), and after L1-L6 (Application 661, Domain 210, Infrastructure 348, Web 1211).
- Browser check (`a0c77c3` build, dev server): `/`, `/login`, `/register`, `/forgot-password`, `/confirm-email`, `/reset-password`, `/sitemap.xml`, `/health/live`, `/health/ready`, plus a full sign-in and sign-out, at 390, 768 and 1280 px in English and Greek (60 visits). No overflow, no Blazor error, every auth link at least 44 px high, no dev buttons, the birth date starts empty, the alert and status regions are present, the reset page shows the password rules. Only expected noise: the script's own signed-out `/api/auth/me` probe (401) and the `/favicon.ico` 404 on `/sitemap.xml` (routed to FE-PIECE-46 by FE-PIECE-01).

## Lead decisions (owner away; agent decisions)

- **E1:** the birth date starts empty and is required. Sign-up refuses a future date or an age under 15 (Greece's digital-consent age, Law 4624/2019 art. 21). The unused `ParentalConsentGiven` column stays (no migration, no data loss).
- **E2:** the `UseStartTls` config key keeps its name. Port 465 uses TLS from the first byte. Startup refuses an SMTP username without TLS outside Development.
- **E3:** every page dev button and `dev/confirm-email` are removed. `dev/reset-password` stays as the e2e sign-in fixture.
- **E4:** FE-EMAIL-01 tasks 3-6 were already done; 7-8 are built here as P02-3; task 9 is covered by `check.ps1` and the browser check (no mail catcher installed). Emails carry no returnUrl. The plan and spec under `docs/superpowers/` are removed.
- **E5:** P02-I1 and P02-I2 are recorded only (Info).
- Accepted implementer choices: emails are queued in memory and a send that fails is lost with a log line (the resend button is the recovery; a restart loses queued mail; both documented). The dispatcher logs the error type and SMTP status code, never an address.

## Findings

| Id | Severity | Kind | Where (at 04bd0eb) | Outcome |
|---|---|---|---|---|
| P02-1 | Medium | privacy | SmtpEmailService.cs:52,69-70 | Fixed ab67524: logs name the subject, never the recipient |
| P02-2 | Medium | reliability | SmtpEmailService.cs:37-49; AuthApiService.cs:104-111,396-403 | Fixed d0353c6 (15 s SMTP timeout) + c0a1596 (EmailOutbox queue + EmailDispatcher background sender) |
| P02-3 | Medium | flow blocker | AuthApiService.cs:104-111,379; Login.razor:12-23; ConfirmEmail.razor:14-17 | Fixed 181c5f0 (resend API + service; forgot-password sends the confirmation link to an unconfirmed account) + 118784e (Login resend button, ConfirmEmail way forward) |
| P02-4 | Medium | correctness | Login.razor.cs:56; Register.razor.cs:116-117 | Fixed 7aabbe9: passwords sent exactly as typed |
| P02-5 | Medium | accessibility | Login.razor:9,14,27; ForgotPassword.razor:10,27 | Fixed bfaf8ce: always-present alert and status regions |
| P02-6 | Low | security / dead code | AuthController.cs:117-148; three pages | Fixed 81047e0 (endpoint) + 42cca2d (page buttons, 7 dead keys) per E3 |
| P02-7 | Low | error handling | Register.razor.cs:107-163 | Fixed 5b4a7b8 |
| P02-8 | Low | correctness | Register.razor.cs:141-147 | Fixed 2fb6c13 |
| P02-9 | Low | compliance | Register.razor.cs:29-30,128-131; AuthApiService.cs:73-79 | Fixed 1a89fb8 + 5eab35a per E1 (= COMP-6) |
| P02-10 | Low | abuse | forgot / resend | Fixed 181c5f0: one email per account and kind every 2 minutes (+ A1 28d1f8e at sign-up) |
| P02-11 | Low | security | SmtpEmailService.cs:40-43 | Fixed 630262b per E2 |
| P02-12 | Low | error handling | SmtpEmailService.cs:46-50 | Fixed 82f55da |
| P02-13 | Low | correctness | AuthService.cs:178-181,248-254 | Fixed 4852970 |
| P02-14 | Low | accessibility | ResetPassword.razor:32-45; Login.razor:33 | Fixed e63838e |
| P02-15 | Low | accessibility | ConfirmEmail.razor:9-17; ResetPassword.razor:8-17 | Fixed 24c10ff: focus moves to the result after the click or submit |
| P02-16 | Low | mobile | AuthCard.razor.css:113-121 | Fixed bd90c15: 44 px link targets (browser check at 390 px) |
| P02-17 | Low | email | EmailTemplates.cs:39-89 | Fixed 5e807fd: lifetime and ignore lines, EN/EL, `<html lang>`; token lifetime from the same constant |
| P02-18 | Low | maintainability | Login.razor.cs:79; ResetPassword.razor.cs:60 | Fixed 848262e (AuthFailure) + 16cbc27 (pages switch on it) |
| P02-19 | Low | dead code | Login.razor.cs:88-91; Register.razor:15-25 | Fixed 7795b36 + 42cca2d |
| P02-20 | Low | docs drift | several | Fixed a0c77c3 (+ batch A commit messages) |
| P02-21 | Low | test health | Login, ForgotPassword, SmtpEmailService | Fixed 118784e, 1e87009, ab67524 |
| P02-22 | Low | localization | ForgotPassword.razor:32-36 | Fixed 1e87009: translated validation |
| P02-I1 | Info | security | confirm / reset not counted by the attempt limiter | Recorded (tokens are unguessable) |
| P02-I2 | Info | privacy | the reset link carries the email | Recorded |
| SEC-7 | Low | security | Blazor login unconfirmed answer | Fixed 835c026 (FE-PIECE-01); resend path 181c5f0. Removed from report 25 |
| COMP-6 | Low | compliance | under-18 sign-up | Fixed as P02-9. Removed from report 29 |
| CLOUD-7 | Info | deployment | SMTP egress | Done baae9f9 (DEPLOYMENT + runbook). Removed from report 41 |
| R7 | — | reliability | inline SMTP send | Fixed as P02-2 |

## Review findings

| Id | Severity | Outcome |
|---|---|---|
| A1 | Low | Fixed 28d1f8e: sign-up starts the confirmation-email cooldown |
| A2 | Low | Fixed d5a4a62: a failed send logs the SMTP status and error code |
| A3 | Low | Fixed bbee3a9: the token-lifetime test checks the registration |
| A4 | Low | Fixed 8ae22db: the cooldown test covers the kind of email |
| A5 | Low | Fixed 1662d3b + 61311d6: Greek label, queue wording |
| L1 | Low | Fixed 608d5e7: Greek hint capitalises after the colon |
| L2 | Low | Fixed 103ac22: test proves an error mentioning the username is shown (P02-8 guard) |
| L3 | Low | Fixed 2f9db1e: the lifetime test runs the configured options on a zeroed probe (fails without the setting) |
| L4 | Low | Fixed 185ec81: test of the general send-failure log branch |
| L5 | Low | Fixed 37abbc8: the loopback HttpClient comment |
| L6 | Low | Fixed 7893a4f: forgotten-password success moves focus to the result |
