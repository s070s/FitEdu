---
name: fitedu-fitness-transformation-state
description: FitEdu (ex ResetYourFuture) status as of 2026-10-15 — transformation finished, public on GitHub, nothing pending
metadata:
  type: project
---

FitEdu = the old ResetYourFuture career LMS turned into a mobile-first, bilingual (EN/EL) fitness-courses app
(.NET 10 Blazor Server + loopback API, EF Core/SQL Server LocalDB `FitEduDb`). Repo folder:
`C:\Users\GS\Desktop\Dev\ResetYourFuture-clean`.

State on 2026-10-15: all work merged into `master` (tip c55fb77) and pushed to the new **public** repo
https://github.com/s070s/FitEdu (remote `origin`, branch `master` only, local == origin). GitHub Actions "tests"
passed on c55fb77. No worktrees, no other branches, no stashes, no open items.

Owner decisions (2026-10-14, all implemented): Greek seed titles in sentence case (kettlebell lowercase, capital kept
after a colon); each member's language stored in `ApplicationUser.PreferredLanguage`, set at sign-up, every sign-in
and on Profile — NOT on forgot-password and NOT by the language-switch link `/culture/set` (owner: a GET link
changing stored state "looks bad"); "plank tile"/"maker logos" notes dropped.

**Why:** the owner resumes in a new session/account and needs to know nothing is half-done.
**How to apply:** start any new FitEdu request from master c55fb77 (verify with `git log -1`); see
[[fitedu-dev-setup]] to run/test it, [[fitedu-asset-policy]] before adding images, [[fitedu-owner-preferences]] for
how to work and report.
