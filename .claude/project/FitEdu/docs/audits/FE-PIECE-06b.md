# FE-PIECE-06b audit: schema changes (DB-4, DB-7, DB-9, DB-12, DQ-6) as one migration

- Piece files: none of its own (`piece-files.json` has no FE-PIECE-06b key); it edits the data layer (FE-PIECE-06) and the admin pieces' controllers and services. New files are listed in PIECES.md §7.
- Findings: the five report findings of the row, plus three routed from FE-PIECE-06 (P06-9, DB-10, the P06-4 CHECK question). Every cited line was re-checked on `a9d5df3` first. Fixed in `a9d5df3..229b852` on master.
- Migration: `20261116074511_TrimUnusedColumnsAndIndexesAddTestimonialRowVersion` (one migration for every schema change). Its Up first checks, per dropped column, that no row holds a value (`IsPublished = 1` / `PublishedAt` set on Modules, Lessons, Categories; `IsDeleted = 1` / `DeletedAt` set on Exercises, BlogArticles, AssessmentDefinitions; a non-empty `Enrollments.ProgressJson`) and stops with a message naming the table and column; then it drops the 13 columns and `IX_LessonCompletions_UserId` and adds `Testimonials.RowVersion`. Down re-adds them with their defaults. The guard is tested on LocalDB (a theory over the cases, plus a default-row Up/Down test); the runbook says how to clear the meaningless publish flags if a database trips it. A read-only query on the dev database found no row that would trip it.
- Gate: `tools/check.ps1 -Migrations` passed on 9b69d86 (Domain 218, Application 796, Infrastructure 425, Web 1567; LocalDB reachable; the whole chain applied) and on the final head 229b852 (Web 1569). FR-014: the edited files belong to FE-PIECE-06, 07, 35, 37, 40 and others; all four test projects ran in every gate. Commits aa784af..673b6f1 change the model before the migration exists, so `Model_HasNoPendingChanges_AgainstSqlServer` fails on them alone; they were pushed together with 9b69d86.
- Browser check: none run; the only page change is the blog editor's error text on a refused save (bUnit test).

## Lead decisions (owner away; agent decisions)

- **D1 (DB-4):** `IsPublished`/`PublishedAt` moved to `IPublishable` (AssessmentDefinition, BlogArticle, Course, LearningPath, Exercise) and `IsDeleted`/`DeletedAt` to `ISoftDeletable` (Course, Module, Lesson, Category, LearningPath), each opted into only where code reads or writes it. The soft-delete query filter loop follows `ISoftDeletable`; the AssessmentSubmission filter and the Exercise half of the LessonExercise filter are gone (those principals are hard-deleted, and nothing ever set the dropped flags, so no row is newly hidden or shown). BlogArticle and AssessmentDefinition keep hard delete.
- **D2 (DB-7):** the update paths of Course, Module, AssessmentDefinition, BlogArticle, Testimonial and Category answer 409 with the shared `ErrorMessagesRes.ModifiedConcurrently` text (EN/EL) when the row changed meanwhile, like the lesson. Testimonial was not an AuditableEntity and had no RowVersion, so it got one; its other saves (toggle, move, avatar, delete) take milliseconds in one request and a clash there gives the page's generic error, as for every other admin entity since July.
- **D3 (DB-9):** the plain `HasIndex(us => us.UserId)` that EF had merged into the filtered unique index is removed and both comments corrected; no unfiltered index added (every query filters IsActive).
- **D4 (DB-12):** the redundant `LessonCompletion.UserId` index is dropped; the single-column bool/enum indexes stay until real query plans exist (accepted).
- **D5 (DQ-6):** a SQLite test proves the filtered unique index refuses a second active subscription; the comment saying it exists only on SQL Server is corrected.
- **D6 (P06-9):** `Enrollment.ProgressJson` removed (entity, configuration, column, guarded drop).
- **D7 (DB-10):** the hand-written LessonCompletion deletes in AdminLessonsController and AdminModulesController are gone (the database cascades them; new SQLite tests prove the children go); the module delete still loads its lessons so providers without foreign keys cascade through EF. AdminAssessmentsController keeps its tracked submission delete with a why-comment (that foreign key is Restrict).
- **D8 (P06-4):** no CHECK constraints (they could refuse existing rows); the DTO validation stays the only length limit.

## Findings

| Id | Severity | Outcome |
|---|---|---|
| DB-4 | Low | Fixed 6cfec6b + 9b69d86 per D1 |
| DB-7 | Low | Fixed aa784af + 9b69d86 per D2 (red: 4 controller tests; Course and Category as service tests) |
| DB-9 | Low | Fixed 2f7d4db per D3 (model test pins the one filtered unique index) |
| DB-12 | Low | Redundant index dropped 44e79b5 + 9b69d86; the rest accepted (D4) |
| DQ-6 | Low | Fixed 4ccb67f per D5 |
| P06-9 (routed) | Low | Fixed 8d4e806 + 9b69d86 per D6 |
| DB-10 (routed) | Low | Fixed 673b6f1 per D7 |
| P06-4 checks (routed) | Low | Decided D8; no change |

One test was removed: `UpdateLesson_RowOfASoftDeletedExercise_IsReplacedToo` (Exercise can no longer be soft-deleted, so the case cannot occur; the `IgnoreQueryFilters` in `ReplaceExerciseRowsAsync` stays with a reworded comment).

## Review findings

| Id | Severity | Outcome |
|---|---|---|
| R1 | Low | Fixed 229b852: the blog editor shows the server's refusal (another admin's edit) instead of always saying the slug is in use |
| R2 | Low | Fixed 3104839: runbook paragraph for the migration that refuses to apply |
| R3 | Low | Fixed a78af1d: the course and category update actions declare their 409 |

## Owner decisions queued

- None.
