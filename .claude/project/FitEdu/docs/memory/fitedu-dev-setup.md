---
name: fitedu-dev-setup
description: How to run, test and safely edit FitEdu on this PC (gates, secrets location, CRLF, resx)
metadata:
  type: reference
---

- Run: preview tool with `.claude/launch.json` config `fitedu-main` (port 5090; first start builds ~1-3 min, wait for
  `/health/live` 200). Never start it from a shell. `.claude/` is gitignored (launch.json holds test passwords).
- Secrets (never print them): repo-root `.env` (gitignored, made 2026-10-15 from `.env.template` with a random
  Jwt__Key; its passwords match launch.json) + .NET user secrets on this PC (id 44814c73-..., keys Jwt:Key,
  AdminUser:Password, SeedData:StudentPassword). Process env (launch.json) wins over `.env`. A fresh clone elsewhere
  needs `.env` (Jwt:Key has no default). Test logins: admin@fitedu.local, alice.johnson@fitedu.local.
- DB: LocalDB FitEduDb, created by migrations + seed-once seeders on start; drop it to reseed (owner did 2026-10-14).
- Gates: `dotnet format style FitEdu.sln --verify-no-changes --severity warn`, `dotnet build FitEdu.sln` (no NEW
  warnings: compare the unique warning set with master's; ~188 old analyzer warnings exist), `dotnet test FitEdu.sln`
  (2026-10-15: Domain 208, Application 552, Infrastructure 266, Web 1011). CI = `.github/workflows/tests.yml`.
- Files are CRLF in the working tree: edit with the Edit tool or a node script that keeps CRLF, never `sed -i`;
  Greek text via UTF-8 files. resx `*.Designer.cs` are hand-edited (3 edits per key: .resx, .el.resx, Designer).
- Asset re-run tools: `tools/assets/*.mjs` (Playwright Chromium from tests/e2e/node_modules).

**How to apply:** read before building, testing or editing FitEdu; see [[fitedu-fitness-transformation-state]].
