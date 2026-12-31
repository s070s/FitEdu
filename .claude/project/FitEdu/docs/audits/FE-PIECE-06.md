# FE-PIECE-06 audit: data layer (DbContext, EF configurations, value converters, migrations)

- Piece files: `piece-files.json` key `FE-PIECE-06` (the files at the audit, plus the new files listed in PIECES.md §7).
- Audited on EduFit master `73e6cad` (Opus, read-only ahead audit, removed once fixed); every cited line was re-checked on `db4ec42` before the fixes (FE-PIECE-05 and FE-ADMIN-AUDIT-01 had moved some). Fixed in `db4ec42..a9d5df3` (15 commits) on master.
- Result: 3 Medium, 6 Low, 3 Info found; the piece folds 7 report findings (ARCH-6, MAINT-7, DQ-8, DB-10, DB-13, PERF-11, FE04-BILLING-CASCADE). The Opus review of the fixes found 2 Low more; both are fixed.
- Gate: `tools/check.ps1 -Migrations` passed on 98dd590 (Domain 218, Application 795, Infrastructure 403, Web 1560; 0 skipped; LocalDB reachable, so the migration chain tests ran; the whole chain applied through the new migration) and on the final head a9d5df3; `dotnet format style --verify-no-changes` clean; 0 warnings.
- Browser check: none needed. No page, component or resource string changed; the only user-visible effect is that billing history survives an account deletion (detached, so no page shows it).

## Lead decisions (owner away; agent decisions unless marked)

- **D1 (P06-1):** the step order queries of a learning path ignore the soft-delete filter, so a step of a soft-deleted course keeps its order slot; no renumbering on soft delete.
- **D2 (P06-2):** account erasure collects every certificate PDF path (English and Greek) first and deletes the files only after the account is gone; a file that cannot be removed is logged and never fails the erasure. The FE-ADMIN-AUDIT-01 audit row is unchanged.
- **D3 (P06-3, owner decision 2026-11-16):** billing records are kept for 5 full years after the financial year (calendar year, Europe/Athens). Deleting an account detaches its records (`UserId` SET NULL) and keeps them. `BillingRetention.CutoffUtc` is 1 January (year − 5) 00:00 Athens time; `BillingRetentionPurgeService` deletes records older than the cutoff once every 24 hours, in batches of 500, and logs the count. Rolling the migration back refuses while detached records exist (runbook note). The privacy page wording is the owner's (owner step).
- **D4 (P06-4):** no CHECK constraints here; the comments say the DTO validation is the real limit (nvarchar(max) in SQL Server). The constraint question is routed to FE-PIECE-06b.
- **D5 (P06-5):** `CreatedAt`/`CreatedByUserId` are stamped on insert only when unset, and an edit can never change them; the property initializer was dropped. Six seed tests now set `CreatedAt` before their one save.
- **D6 (P06-6):** xUnit is 2.9.3 and run-time skips need v3; no new package. The migration chain tests keep their early return when LocalDB is unreachable and now print that they did not run.
- **D8 (P06-8):** only the false comment is corrected; the silent ciphertext fallback is routed to FE-PIECE-07 (P07-2/P07-15 own the converter behaviour).
- **D9, D14:** P06-9, DB-10 and the P06-4 checks go to FE-PIECE-06b (its migration); MAINT-7 goes to FE-PIECE-47 (the move touches every piece's file lists).

## Findings

| Id | Severity | Kind | Where (at 73e6cad) | Outcome |
|---|---|---|---|---|
| P06-1 | Medium | crash | ApplicationDbContext.cs:240-241; LearningPathService.cs:282-285, 315-318 | Fixed 41229da per D1 (red on SQLite for add and remove) |
| P06-2 | Medium | privacy | AdminUserService.cs:255-267, 286-288 | Fixed 17114f9 per D2 |
| P06-3 | Medium | data loss | BillingTransactionConfiguration.cs:33-36; BillingTransaction.cs:17, 22 | Fixed 6f57d4e + 251fcf2 + 98dd590 per D3 |
| P06-4 | Low | docs / limits | AssessmentSubmission-, AssessmentDefinition-, Enrollment-, LessonConfiguration.cs | Comments fixed f39a086; CHECK constraints routed (D4) |
| P06-5 | Low | data integrity | ApplicationDbContext.cs:261-264; AuditableEntity.cs:8 | Fixed 04e9c60 per D5 |
| P06-6 | Low | test health | MigrationChainTests.cs:48-52, 95-99 | Fixed a53c39d per D6 |
| P06-7 | Low | test health | EnumValueTests.cs | Fixed a4691f7: values of the 8 enums pinned |
| P06-8 | Low | docs / privacy | EncryptedStringConverter.cs:20-22, 39-44 | Comment fixed 777b1eb; fallback routed (D8) |
| P06-9 | Low | dead code | Enrollment.cs:32; EnrollmentConfiguration.cs:20-23 | Routed to FE-PIECE-06b (D9) |
| P06-10 | Info | correctness | ApplicationDbContext.cs:249-290 | Fixed 51d5c10: the acceptAllChangesOnSuccess overloads stamp too |
| P06-11 | Info | correctness | ApplicationDbContext.cs:192-197 | Fixed d89a284: a Local DateTime is stored as the same UTC moment |
| P06-12 | Info | data loss | AdminLessonsController.cs:119-128 | Already fixed by FE-PIECE-05 8121d12 (save, then delete files; AdminLessonsController.cs:129-133 at db4ec42) |

## Folded findings

| Id | Outcome |
|---|---|
| FE04-BILLING-CASCADE | Fixed with P06-3 |
| ARCH-6 | Fixed d7f9a4f: IApplicationDbContext's summary says it exists for test swap and injection, not provider independence; the role table comment names every reader |
| PERF-11 | Fixed a0f909c: the chat message page and the enrol course check read without tracking; the LessonAssetsController part was fixed by FE-PIECE-05 |
| DQ-8 | By design: SetNull keeps call history when its conversation is deleted, and chat messages when their call session goes |
| DB-13 | Recorded, no change: the design-time fallback connection string (DesignTimeDbContextFactory.cs:23-24) is LocalDB with Windows sign-in (no secret); MigrateAsync on every start (DatabaseSeedingExtensions.cs:91) relies on the EF 9+ migration lock |
| DB-10 | Routed to FE-PIECE-06b |
| MAINT-7 | Routed to FE-PIECE-47 |

## Review findings

| Id | Severity | Outcome |
|---|---|---|
| R1 | Low | Fixed a9d5df3: the two SaveChanges overload tests are named for the `acceptAllChangesOnSuccess: false` case they run |
| R2 | Low | Fixed a9d5df3: the account erasure comment says billing records are kept and detached, not deleted |

## Routed

- P06-8 silent ciphertext fallback [Low] → FE-PIECE-07 (with P07-2/P07-15).
- P06-9 unused Enrollment.ProgressJson, DB-10 redundant client cascades, P06-4 CHECK constraints [Low] → FE-PIECE-06b (its migration, generated on top of 20261116070636).
- MAINT-7 Domain/Domain folder stutter [Low] → FE-PIECE-47.
- The four new billing retention files are audited with FE-PIECE-09 (billing).

## Open notes

- The P06-11 test builds its Local value from a fixed UTC moment, so it passes in any machine time zone, but it can only fail on a machine whose zone is not UTC (.NET cannot set the process time zone from a test).

## Owner decisions queued

- Privacy page text for billing retention: records are kept 5 full years after the end of the financial year (calendar year, Athens time), an account deletion detaches them from the person, and a daily job deletes them after that period. The README section "Billing records and data retention" says the same.
