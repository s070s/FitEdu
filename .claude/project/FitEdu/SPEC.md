# FitEdu specification and manual

## 1. Purpose and status
FitEdu is a mobile-first, bilingual (English/Greek) fitness-courses web app. Members follow training programmes whose workouts are built from a public-domain library of 873 exercises with start and end photos, track workouts, streak and progress, and earn a certificate when they finish a course. Around that sit learning paths, self-assessments, course reviews, scheduled live classes, real-time chat, video calls, in-app notifications, subscriptions, a blog, testimonials, site search and a local AI coach. Every page is laid out for a phone first (bottom tab bar below 768 px) and widens to desktop.

It was forked from the ResetYourFuture career LMS and renamed 2026-10-12; the repo folder is still `EduFit`.

Status (checked 2026-11-05): `master` = `origin/master` = `3fce98e` (2026-10-30), clean, no branches, stashes or worktrees. GitHub Actions are stripped; checks run locally (`tools/check.ps1`). Nothing is in progress. The repo is **public** at https://github.com/s070s/FitEdu. The only remaining work is the on-hold Azure demo + LinkedIn post, optional Plan 13 polish, and 111 open Low/Info audit findings. See `TASKS.md`; the resume point is `FE-OWN-NEXT`.

## 2. Stack and versions
- .NET 10, Blazor Server SSR with a Web API loopback (the app calls its own REST API over an in-process `HttpClient`, `SelfBaseUrl`).
- EF Core on SQL Server (LocalDB `FitEduDb` locally); migrations and seeding at startup.
- SignalR (chat, calls), QuestPDF (certificates; Community licence, bundled Lato 2.015 covers Greek), MailKit for email.
- Local AI coach: Ollama 0.40.5 with `qwen3:8b` (chat) and `bge-m3` (embeddings); GPU RTX 2060 SUPER 8 GB holds qwen3:8b fully.
- Localisation: resx EN/EL.
- Tests: xUnit, bUnit, Shouldly, NSubstitute; Playwright e2e (1.64.1) in `tests/e2e`.
- SDK: lock entry refreshed with `10.0.405` (ASP.NET Core 10.0.16), pinned by `$PinnedSdkVersion` in `tools/check.ps1`. Repo `global.json` says `10.0.100`, `rollForward: latestFeature`. Packages are pinned centrally in `Directory.Packages.props` with committed `packages.lock.json` files and a `--locked-mode` restore in `tools/check.ps1`; packages at 10.0.16 plus transitive Crypto pins.

## 3. Repository layout and key files
Repo `C:\Users\GS\Desktop\Dev\EduFit`:
- `src/FitEdu.Domain`, `src/FitEdu.Application`, `src/FitEdu.Infrastructure`, `src/FitEdu.Shared` (resx resources + seed JSON), `src/FitEdu.Web` (Blazor pages, API controllers, startup).
- `tests/FitEdu.Domain.Tests`, `FitEdu.Application.Tests`, `FitEdu.Infrastructure.Tests`, `FitEdu.Web.Tests`, `FitEdu.TestSupport`, `tests/e2e` (Playwright).
- `tools/azure-demo` (deploy script + README), `tools/assets` (asset re-run tools), `tools/responsive-check`, `tools/shared`, `tools/showcase-screenshots` (local-only, gitignored).
- `docs/`: `LANGUAGE-GLOSSARY.md` (binding EN/EL rules), `DEPLOYMENT.md`, `runbook.md`, `ADDING-A-FIELD.md`, `assets/` (asset manifest, exercise slugs, screenshots), `plans/` (open audit backlog: `00-INDEX.md` plus audit reports `21`-`45`).
- `tools/check.ps1` (local checks), `.env.template`, `README.md`, `CLAUDE.md` (docs-currency rules; to become a one-line pointer).
- Git-excluded / local: `.env`, `.claude/launch.json` (dev passwords), `linkedin-media/` (screenshots + LinkedIn texts), `tools/showcase-screenshots/`.
- Key files: `src/FitEdu.Web/packages.lock.json` (SDK-supplied entry), `src/FitEdu.Web/Shared/Components/Data/SkeletonBlock.razor`, `src/FitEdu.Web/wwwroot/css/app.css`, `src/FitEdu.Application/DTOs/Blog/BlogSeedData.cs`, `docs/assets/asset-manifest.json`.

## 4. Architecture and data
- Layered: Domain, Application (services, DTOs, `IApplicationDbContext`), Infrastructure (EF Core, seeders), Web. Pages talk only to consumer classes that call the loopback API (convention, not enforced: ARCH-9).
- `SelfBaseUrl` must be set to the real bound address outside Development (startup fails fast otherwise). The loopback HTTPS cert must be trusted by the in-process client, otherwise pages render empty silently (`ApiClientBase` swallows non-success).
- DataProtection keys persist to the SQL database; DPAPI encryption at rest is Windows-only (CLOUD-3).
- Email: `SmtpEmailService` when `Email:Smtp:Host` is set; Development falls back to a logging stub, other environments fail fast.
- Seeding: each seeder fills its table only when empty. Dev seeds 873 exercises, 19 courses (51 modules, 131 lessons, 382 exercise prescriptions), 19 assessments, 4 learning paths, 6 testimonials, 6 live classes, 10 named students plus bulk students. Subscription plans (Free, Plus, Pro) and blog articles are seeded from code in every environment. Outside Development, seeding needs `SeedData:Enabled=true` and `SeedData:AllowOutsideDevelopment=true` (public demo only).
- Required secrets: `Jwt:Key` (>= 32 bytes), `AdminUser:Password`, `ConnectionStrings:DefaultConnection`, SMTP host outside Development, `SeedData:StudentPassword` when sample content is seeded.
- Member language is stored in `ApplicationUser.PreferredLanguage` (set at sign-up, every sign-in and on Profile; not on forgot-password and not by the `/culture/set` link).
- Payments: real checkout is inert (BIZ-3 accepted); mock checkout in Development only.
- Details: `docs/DEPLOYMENT.md`, `docs/runbook.md` (backup/restore, update/migration, incident scenarios), README.

## 5. Features: done and planned
Done: everything listed in section 1; EN/EL language audit and glossary; AI coach live-tested with short deterministic answers (3 context chunks of 400 chars, temperature 0.1, presence penalty 1.5, history = question + 2 exchanges, New chat button, keep_alive 1h, launcher hidden when disabled); warning-free build with `-warnaserror`; free Azure demo script (not run).

Planned / optional (tasks in `TASKS.md`):
- Azure demo + LinkedIn chain `FE-AZ-01..03` (needs the owner's choices first).
- Plan 13 polish `FE-P13-01..04`: design tokens in ~28 `.razor.css`, nav-link underline scale-in, `SkeletonBlock` on remaining list pages, Lighthouse run.
- One task per audit document `FE-AUD-21..45` for the open Low/Info findings.

Known coach limits (8B model; report, do not chase): occasional Greek accent/spelling slips, straight quotes instead of «», loosely related sources under an answer.

## 6. Owner rules and decisions
- Pacing: "work continuously; ... push only what is definitely 100% working". The 60% weekly-usage stop was dropped by the owner on 2026-11-16: all usage is available, the run stops at a clean boundary before 95%. Wants fully agentic work, fastest finish, a firm finish time when asked.
- Ask before every push (one OK = one push), before any download (one batched table), and before changing `Assistant:ChatModel`. Never sign in anywhere for the owner.
- Reports: plain, short; judgement calls as numbered yes/no questions the owner answers by number.
- Assets: CC0, public domain or own work only (Free Exercise DB, Unlicense; hero from Wikimedia Commons CC0). Excluded: Pexels/Unsplash/Pixabay, wger, Everkinetic (CC-BY-SA), exrx.net media. Raw downloads (`C:\Users\GS\Desktop\Dev\_asset-staging`) were deleted 2026-10-15; to regenerate, re-download into a fresh staging folder outside the repo.
- Language decisions of 2026-10-18 (binding in `docs/LANGUAGE-GLOSSARY.md`): Self-assessments / «Αξιολογήσεις»; «Live προπονήσεις»; English gym move names uninflected in Greek text; gender-neutral Greek without slashes; «Αποκατάσταση» kept, cool-down «Αποθεραπεία»; paths «Κατευθύνσεις», «Ιστορίες μελών», tiers «Δωρεάν»/Plus/Pro; Join/Joined; imperative member calls to action, noun admin actions; EN UI in sentence case.
- Decisions of 2026-10-14: Greek seed titles in sentence case; stored language not changed by `/culture/set`.
- `tools/showcase-screenshots` stays local-only (owner, 2026-10-30).
- `BIZ-3`, `MAINT-2`, `MAINT-3` and the Redis/architecture cluster (ARCH-1, PERF-1, SCALE-1/2/3, AVAIL-4) are consciously accepted. Full log of audit decisions: `.claude/project/FitEdu/docs/plans/00-INDEX.md` and git history.
- Azure demo owner statement 2026-10-18: "il leave the azure for now".
- Repo is public: nothing but a one-line `CLAUDE.md` pointer goes in the repo for agents.

## 7. How to set up, build, test, run and release
Set up (README Quickstart): `git clone https://github.com/s070s/FitEdu.git`, `dotnet dev-certs https --trust`, `cp .env.template .env` and set `AdminUser__Password`, `SeedData__StudentPassword`, `Jwt__Key` (>= 32 chars), `dotnet restore`, `dotnet build`, `dotnet run --project src/FitEdu.Web`. LocalDB default needs no connection-string change. Optional: `winget install Ollama.Ollama`. Test logins: `admin@fitedu.local`, `alice.johnson@fitedu.local`.

On this PC: run only through the preview tool, config `fitedu-main` in `.claude/launch.json` (port 5090), first start 1-3 min, wait for `/health/live` 200. Process env (launch.json) wins over `.env`.

Gates (before every commit):
1. `dotnet format style FitEdu.sln --verify-no-changes --severity warn`
2. `dotnet build FitEdu.sln` (0 warnings)
3. `dotnet test FitEdu.sln` (2026-10-18 counts: Domain 208, Application 563, Infrastructure 274, Web 1046)

Other: coach smoke `FITEDU_OLLAMA_LIVE=1 dotnet test tests/FitEdu.Web.Tests --filter AssistantLiveSmoke` (start `%LOCALAPPDATA%\Programs\Ollama\ollama app.exe` first; stop it by PID if it was off; empty exercise search is expected, the test DB has no exercise library). Reseed: stop the app, drop `FitEduDb` (`sqlcmd -S "(localdb)\MSSQLLocalDB" -Q "ALTER DATABASE [FitEduDb] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [FitEduDb]"`), start again. Dev only.

Release / deploy: Checks are local: `pwsh tools/check.ps1` (`-Migrations` adds the LocalDB migration chain). No release process (BUILD-3). Demo on Azure: `./tools/azure-demo/Deploy-AzureDemo.ps1 -AppName <unique>` (first time), `-DeployOnly` (code updates); remove with `az group delete --name fitedu-demo-rg`. Needs Azure CLI, `az login`, PowerShell 7.4+, .NET 10 SDK. Not yet run.

Azure demo parts: App Service F1 Linux .NET 10 (WebSockets on, system identity); Azure SQL server with Entra sign-in only (web app identity as admin, no DB password); free-offer serverless DB (AutoPause, 0.5-1 vCore, pause after 15 min). Script asks for the admin password (private) and the demo member password (public). Generates `Jwt__Key`; sets `Email__Smtp__Host=smtp.invalid`. Demo limits: coach off, sign-up emails fail, app sleeps after 20 idle minutes (first visit up to ~1 min), 60 CPU min/day and 5 WebSockets, free DB ~100k vCore-seconds/month then pauses, visitors can change a demo member's password. Free account needs a card (not charged); after 30 days upgrade to pay-as-you-go or Azure disables it; F1 and the SQL free offer stay free; optional budget alert in Cost Management.

Screenshots retake (local tool): start `fitedu-main`, set `PLAYWRIGHT_CORE` to a cached `playwright-core` under `%LOCALAPPDATA%/npm-cache/_npx/*/node_modules/`, set `FITEDU_STUDENT_PASSWORD` from launch.json env `SeedData__StudentPassword` with jq (never print), run `node tools/showcase-screenshots/take-screenshots.mjs http://127.0.0.1:5090 <folder>`; `FITEDU_SHOTS=coach` retakes one shot (needs Ollama).

## 8. Conventions
- Match existing code; CRLF files: Edit tool or CRLF-safe node scripts, never `sed -i`.
- Each resx key = `.resx` + `.el.resx` + hand-edited `*.Designer.cs`. All EN/EL copy (resx, seed JSON, blog seed, emails, PDFs, coach prompt) follows `docs/LANGUAGE-GLOSSARY.md`; add missing terms there first. Guard tests (`SeedContentIntegrityTests`, `RealSeedJsonSeedingTests`, `AssetManifestTests`) enforce many of these rules.
- Glossary highlights: British English; Greek informal singular, gender-neutral, no slashes, «» quotes, ";" question mark, Greek list letters; "…" never "..."; error style "Couldn't … Please try again."; counts via `ResourceFormat.Count` singular/plural keys; programme/πρόγραμμα, enrolment only in admin stats, κατεύθυνση for training path.
- Keep the build warning-free. Never silence a check.
- Audit docs in `docs/plans` are snapshots of commit `b2dd9bd`: remove fixed findings and update `00-INDEX.md` counts in the same change. Docs/README updated when structure, setup or security posture changes (repo `CLAUDE.md`).
- Commits: small, atomic, repo style (e.g. `fix(ci): ...`, `feat: ...`, `chore: ...`), no AI attribution.

## 9. Gotchas
- Local SDK different from the pin rewrites `src/FitEdu.Web/packages.lock.json` (SDK-supplied `Microsoft.AspNetCore.App.Internal.Assets`, now 10.0.15). Never commit it alone; bump the SDK and the lock together (recover with `dotnet restore FitEdu.sln --force-evaluate`), or ask the owner to undo it (hooks block `git restore` and lockfile edits). Upstream: dotnet/aspnetcore#64897.
- `Microsoft.OpenApi` pin conflict on some restore paths: recover with `git checkout Directory.Packages.props`.
- e2e `global-setup.mjs` resets the seeded students' passwords; any sign-in tool must call `/api/auth/dev/reset-password` first (`tools/responsive-check` does not yet).
- Edited seed JSON does not reach an already-seeded DB; drop and reseed.
- Ollama does not auto-start. Do not change `Assistant:ChatModel` without asking.
- Never start the app from a shell; `.claude/` is gitignored.
- Other stale items: `fitedu-project-state.md` front-matter `0586708` is wrong; `c55fb77` and 2026-10-15 test counts in older notes are stale.

## 10. Open owner items
- `FE-OWN-NEXT`: choose the next work.
- `FE-AZ-01`: OK to `winget install Microsoft.AzureCLI`; create/sign in to own Azure account; run `az login`.
- Whether to do Plan 13 polish and which audit groups.
- Repo-side: replace repo `CLAUDE.md` with a one-line pointer.

## 11. Glossary
- Programme = course (πρόγραμμα); workout = lesson with exercises (προπόνηση); training path = learning path (κατεύθυνση); self-assessment = assessment (αξιολόγηση); live class (live προπόνηση); plan = subscription tier (πλάνο); streak (σερί); FitEdu Coach (Προπονητής FitEdu). Full table: `docs/LANGUAGE-GLOSSARY.md`.
- Finding prefixes: ARCH, CQ, MAINT, TEST, SEC, REL, BIZ, DQ, COMP, DB, API, UI, UX, PERF, SCALE, AVAIL, LOG, OBS, CFG, BUILD, CLOUD, OPS, DEP, DOC, GOV (reports 21-45).
- Plan 13 = the deferred cosmetic-polish note in `.claude/project/FitEdu/docs/plans/00-INDEX.md`.

## 12. Sources
- Memory (`~/.claude/projects/C--Users-GS-Desktop-Dev-EduFit/memory/`): `fitedu-project-state`, `fitedu-azure-demo-linkedin`, `fitedu-ai-coach-live-test`, `fitedu-language-audit-state`.
- Older folder `...-ResetYourFuture-clean/memory/`: `fitedu-asset-policy`, `fitedu-dev-setup`, `fitedu-owner-preferences`, `fitedu-fitness-transformation-state` (copies of the first three in `docs/memory/`).
- Plan `pasted-content-id-9144-...md` (archived).
- Repo: `CLAUDE.md`, `README.md` (1-80), `docs/LANGUAGE-GLOSSARY.md`, `docs/DEPLOYMENT.md`, `docs/runbook.md`, `tools/azure-demo/README.md`, `.claude/project/FitEdu/docs/plans/00-INDEX.md`, audit docs 21-45; git log (commits and dates).
- Original `HANDOFF.md` of 2026-11-04.
