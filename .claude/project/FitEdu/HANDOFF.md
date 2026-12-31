# EduFit (FitEdu) handoff - 2026-11-05

Open new sessions in the project's own repo and work on the repo path `C:\Users\GS\Desktop\Dev\EduFit`; say "resume FitEdu".

## State
- FitEdu: mobile-first bilingual (EN/EL) fitness-courses app, forked from ResetYourFuture and renamed 2026-10-12. .NET 10 Blazor Server SSR + loopback Web API, EF Core on LocalDB `FitEduDb`, SignalR, QuestPDF, local Ollama coach (qwen3:8b + bge-m3); xUnit/bUnit/Shouldly/NSubstitute + local Playwright e2e.
- Remote `https://github.com/s070s/FitEdu.git` (**public**). `master` at `3d65ea1` (2026-12-27, SDK pin 10.0.405 with its lock entry; no workflows, Actions disabled in the repo settings, every check in `tools/check.ps1`), equal to origin, clean. No stashes, branches or worktrees. `linkedin-media/` is excluded via `.git/info/exclude`.
- Nothing in progress. Done: fitness transformation (public 2026-10-15), EN/EL language audit (merge `09049de`, 2026-10-18), coach live-test fixes, warning-free build with `-warnaserror` (local `tools/check.ps1`), Azure demo script (`352935d`), SDK/lock pin.
- Audit backlog: only Low/Info (111 open); `BIZ-3` (real payments) accepted.

## Where things are
- `SPEC.md`: full specification and manual (context, commands, conventions, gotchas).
- `TASKS.md` (and `tasks/`): the order and the resume point. Resume task: `FE-OWN-NEXT` (the owner picks the next work). Run `node .claude\project\tools\tasks.mjs check FitEdu` after changes.
- `docs/memory/`: copies of the older still-valid memory notes (`fitedu-asset-policy.md`, `fitedu-dev-setup.md`, `fitedu-owner-preferences.md`; their state facts such as `c55fb77` and old test counts are stale).
- `archive/`: the finished language-audit plan (do not resume it).
- Repo docs to read as needed: `README.md` (Quickstart + build-issue notes, lines 1-80), `docs\LANGUAGE-GLOSSARY.md`, `docs\DEPLOYMENT.md`, `docs\runbook.md`, `tools\azure-demo\README.md`, `docs\plans\00-INDEX.md`.
- First step of any session: `git log -1` in the repo; confirm HEAD is still `3fce98e`.

## Owner rules (verbatim where quoted)
- No GitHub Actions (owner 2026-11-06): stripped (task FE-STRIP-GHA); never add workflows or CI again. All checks run locally with `pwsh tools/check.ps1` (`-Migrations` adds the LocalDB migration chain check).
- "work continuously; ... push only what is definitely 100% working". The 60% weekly-usage stop was dropped by the owner on 2026-11-16 ("you drop the 60% threshold, you have all usage available"): the run's general stop line applies (stop at a clean boundary before 95%).
- Ask before every push (each OK covers one push). Ask before any download, in one batched table. Ask before changing `Assistant:ChatModel`.
- Reports plain, short; judgement calls as numbered yes/no questions.
- Assets: CC0, public domain or own work only; every wwwroot image needs a row in `docs/assets/asset-manifest.json` (`AssetManifestTests`).
- **SDK pin and lock file move together**: `src/FitEdu.Web/packages.lock.json` holds an SDK-supplied entry; the lock was refreshed with SDK 10.0.405, named by `$PinnedSdkVersion` in `tools/check.ps1`, which stops before the restore when `dotnet --version` differs (`global.json` itself says `10.0.100`, `latestFeature`; 10.0.404 is no longer installed on this PC). A different local SDK rewrites the lock: never commit that alone; bump SDK + lock in one commit, or ask the owner to undo it (hooks block `git restore` and lockfile edits).
- CRLF files: Edit tool or CRLF-safe node scripts, never `sed -i`. Each resx key = `.resx` + `.el.resx` + `Designer.cs`. All copy follows the glossary. Keep the build warning-free.
- Never print passwords (`.claude/launch.json` and `.env` hold dev ones). No AI attribution in commits.
- The repo is public: its `CLAUDE.md` is only a one-line pointer to this folder.

## How to build/test
- Run via the preview tool, config `fitedu-main` in `.claude/launch.json` (port 5090), never from a shell; first start 1-3 min, wait for `/health/live` 200.
- AI assistant model (2026-11-15): the chat model qwen3:8b (about 5 GB) is pulled on this PC with the owner's OK. On start the app pulls any missing assistant model from Ollama unless `Assistant__AutoPullModels=false` is set; on a PC without the models, ask the owner before starting the app.
- Gate: `pwsh -NoProfile -File tools/check.ps1 [-Migrations]` (about 3.5 min; restore locked, build warning-free, format style, tests; 2026-11-15 counts: Domain 208, Application 563, Infrastructure 274, Web 1048).
- Coach smoke: `FITEDU_OLLAMA_LIVE=1 dotnet test tests/FitEdu.Web.Tests --filter AssistantLiveSmoke`. Ollama does not auto-start: start `%LOCALAPPDATA%\Programs\Ollama\ollama app.exe`, stop it by PID afterwards if it was off.
- e2e (`tests/e2e/global-setup.mjs`) resets seeded students' passwords: sign-in tools must call `/api/auth/dev/reset-password` first (`tools/responsive-check` does not yet).

## Open for the owner
- `FE-OWN-NEXT`: pick the next work. The three Azure decisions (`FE-AZ-01`: OK to install Azure CLI, own Azure account, own `az login`); whether to do Plan 13 polish (`FE-P13-*`).

## Stale or conflicting (settled)
- `fitedu-project-state.md` front-matter says `0586708`; body and git say `3fce98e` (use git). Settled: `3fce98e`.
- The old plan `pasted-content-id-9144-...md` is complete and archived in `archive/`: do not resume it.
- Repo `global.json` says SDK `10.0.100` with `rollForward: latestFeature`; no CI exists any more.
