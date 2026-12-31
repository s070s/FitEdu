# Audit: Database

| | |
|---|---|
| Finding prefix | DB |
| Created | 2026-07-11 |
| Scope | Schema design, EF Core entity configurations, migrations, indexes, data types, cascade/delete behavior, and EF usage patterns (tracking, mapping-level Include strategy) across `src/FitEdu.Domain/Domain/Entities/`, `src/FitEdu.Infrastructure/Data/`, and the services/controllers that exercise them |
| Delegated | Query performance / N+1 → 34 (PERF). Injection & access-control vulnerabilities → 25 (SEC). Business-rule validation, seed & orphan data integrity → 28 (DQ). Multi-instance startup-migration races → 35 (SCALE) / 42 (OPS). REST/status-code/OpenAPI issues → 31 (API). |

## 1. Methodology

Examined in full: `src/FitEdu.Infrastructure/Data/ApplicationDbContext.cs`; all 21 configuration classes in `src/FitEdu.Infrastructure/Data/Configurations/`; all 22 entity classes in `src/FitEdu.Domain/Domain/Entities/` plus `src/FitEdu.Domain/Identity/ApplicationUser.cs`; `DesignTimeDbContextFactory.cs`; the `AddActiveSubscriptionUniqueIndex` migration and the current `ApplicationDbContextModelSnapshot.cs` (column types, indexes, FK behaviors); startup migration/seeding (`src/FitEdu.Web/Startup/DatabaseSeedingExtensions.cs`, `AuthenticationSetupExtensions.cs`); and EF usage in `src/FitEdu.Application/ApiServices/` (AdminCategoryService, AdminCourseService, AdminUserService, AuthApiService, SubscriptionService, ChatQueryService, BlogArticleService, TestimonialService) and the DbContext-using controllers (AdminModules, AdminLessons, AdminAssessments, Certificates, LessonAssets, SiteSettings). Test providers checked via `tests/FitEdu.TestSupport/DbContextFactory.cs`.

NOT examined: the full body of every migration (`InitialCreate` was inspected via the model snapshot, which supersedes it); runtime query plans (no live database was queried — index-usage claims are reasoned from the model, not measured).

## 2. Summary Scorecard

| Severity | Count |
|----------|-------|
| Critical | 0 |
| High | 0 |
| Medium | 0 |
| Low | 0 |
| Info | 1 |

The schema is well above student-project average: every entity has an explicit `IEntityTypeConfiguration`, string lengths are capped (including, now, Category names via a filtered unique index — former DB-5, fixed), uniqueness that matters (assessment key, blog slug, enrollment pair, certificate pair, one-active-subscription, category name) is enforced with real DB indexes — including correctly filtered unique indexes — and list-query indexes are deliberate and commented with their intended query shape. Migrations are clean, pinned to a tooling version, and applied consistently. `DateTimeOffset` columns are native `datetimeoffset` (DB-2, fixed) and the `DateTime` group now materializes with `Kind=Utc` enforced (former DB-6, fixed). All six original Medium findings are now fixed or substantially addressed: the audit-stamping bug is fixed (DB-3, fixed), unbounded JSON/string columns are capped (former DB-8, fixed), every admin-edited aggregate has a DB-generated concurrency token with one aggregate (Lesson, in `AdminCourseService.UpdateLessonAsync`) demonstrating the full stale-write-rejection pattern end to end (DB-7, mechanism complete and proven, per-controller rollout mechanical — downgraded to Low), and course soft-delete now cascades to its modules/lessons (DB-4, the concrete bug fixed; the broader entity-interface refactor remains a design decision — downgraded to Low).

## 3. Findings

### DB-12: Redundant and low-value indexes  [Low — Accepted] [Effort: S]
- **Evidence:** `LessonCompletionConfiguration.cs` declares `HasIndex(lc => lc.UserId)` even though the unique composite `(UserId, LessonId)` directly above it already serves UserId-prefix seeks. Several single-column bool/enum indexes have low selectivity and rarely satisfy the real predicates alone: `CourseConfiguration` `IsPublished` (catalog queries also filter `IsDeleted` via the query filter and sort), `UserSubscriptionConfiguration` `IsActive`, `EnrollmentConfiguration` `Status`, `CertificateConfiguration` `Status`.
- **Impact:** Extra write cost and a schema that suggests these were added speculatively rather than for measured query shapes; contrast with the well-targeted composites elsewhere (`(IsPublished, PublishedAt)` on BlogArticles, `(ConversationId, SentAt)` on ChatMessages).
- **Recommendation:** Drop the redundant `LessonCompletion.UserId` index; review the single-column bool indexes once real query plans exist (PERF's measurement, DB's schema change). Not urgent — cheap to leave, cheap to fix.
- **Accepted (FE-PIECE-06b, 2026-11-16):** the redundant `LessonCompletion.UserId` index is dropped (migration 20261116074511); the single-column bool/enum indexes stay until real query plans exist.

### DB-13: Startup auto-migrate + seed, and a hardcoded fallback connection string in the design-time factory  [Info — Accepted] [Effort: S]
- **Evidence:** `src/FitEdu.Web/Startup/DatabaseSeedingExtensions.cs:46-47` runs `MigrateAsync()` on every boot (guarded for non-relational test providers); `DesignTimeDbContextFactory.cs:23-24` falls back to a hardcoded LocalDB connection string when configuration is absent.
- **Impact:** Correct and convenient for a single-instance university project (per 00-INDEX severity calibration). The multi-instance migration race and prod-vs-dev separation concerns are delegated to SCALE (35) / OPS (42) / CFG (39).
- **Recommendation:** None required now; if deployment ever matters, move migrations to a deploy step (`dotnet ef database update` or migration bundles).
- **Accepted (FE-PIECE-06, 2026-11-16):** the fallback is LocalDB with Windows sign-in (no secret), and EF 9+ takes a migration lock, which narrows the startup race; kept as is for a single-instance project.

### DB-14: AssistantContentChunk storage design is sound for its scale  [Info] [Effort: S]
- **Evidence:** `AssistantContentChunkConfiguration.cs` — embeddings as `varbinary(max)` (raw float[] bytes), `Text` capped at 2000, composite index `(SourceType, SourceId, Language)` matching the re-index diff query and a `ContentHash` index for the re-embedding short-circuit; the entity is deliberately hard-delete/derived data (documented in `AssistantContentChunk.cs`).
- **Impact:** Retrieval is a full-table scan with in-process cosine similarity — appropriate while chunk counts are small; there is no SQL Server vector index. Growth behavior is PERF-34's territory.
- **Recommendation:** Nothing now. If content volume grows, revisit with SQL Server 2025 `vector` type or an external index.

## 4. Prioritized Action List

| ID | Severity | Effort | Action |
|----|----------|--------|--------|
| DB-12 | Low — Accepted | S | Drop redundant LessonCompletion.UserId index; review single-column bool indexes when plans exist |
| DB-13 | Info — Accepted | S | (No action) Startup migrate/seed acceptable at this scale |
| DB-14 | Info | S | (No action) Assistant chunk storage appropriate; revisit if volume grows |

## 5. Related Findings Elsewhere

- **31 (API):** all nine Medium findings fixed, including the single ProblemDetails envelope shape/content-type and 409-for-conflicts semantics, which now pair with DB-7's concurrency-conflict mapping (fixed for Lesson, mechanical rollout remaining across the other six controllers).
- **25 (SEC):** ownership/authorization checks on data access (e.g. lesson-asset enrollment checks) and injection posture are SEC's; DB only asserts schema shape here.
- **28 (DQ):** validation of the JSON payload *contents* (AnswersJson/SchemaJson well-formedness, business rules — DQ-2/DQ-4, fixed), seed-data integrity, and any existing duplicate-category cleanup (DB-5's index is now the DB-level backstop).
- **34 (PERF):** query performance, N+1, and measurement of the index observations in DB-12/DB-14.
- **35 (SCALE) / 42 (OPS):** startup auto-migration races across multiple instances (DB-13).
- **29 (COMP):** former DB-11 (refresh-token accumulation) is fixed by COMP-5's `RefreshTokenPurgeService`, built for COMP-5's own "quick win" retention slice; user deletion is a hard delete with history cleanup (former DB-1, fixed).
- **22 (CQ):** stale/contradictory comments noted in DB-5/DB-9 are part of the broader comment-accuracy theme (DB-5's stale comment is now fixed along with the finding itself).
