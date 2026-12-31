# FE-PIECE-07 audit: assessments (services, API, schema mapping, seed content)

- Piece files: `piece-files.json` key `FE-PIECE-07` (the files at the audit, plus the new files listed in PIECES.md §7).
- Audited on EduFit master `73e6cad` (Opus, read-only ahead audit, lines unchanged at `00ff8d8`); fixed in `229b852..311f28b` on master (14 commits).
- Result: 4 Medium, 15 Low, 3 Info; folds BIZ-5 and P06-8 (FE-PIECE-06). All fixed, or recorded with the reason.
- 2026-12-08: the uncommitted P07-7 work left by the 2026-11-16 session held two leftover lines that bypassed the new answer check (`AssessmentAnswerCheck.Matches` started with a one-line shortcut; `IsObjectOrNull` had `|| true`); 18 of 33 service tests failed. Both lines were removed before the commit `13f4dd1`.
- Checks (owner 2026-12-08: "do not run a full gate but a scoped one"): no `tools/check.ps1` run. Scoped runs per batch with `-warnaserror` (0 warnings): Application tests 878 passed (whole project); Domain `AssessmentSubmission*` 25; Web `Assessment|ConcurrencyConflict|DeleteCascade|Consumer|Resource|Localiz` 180; Infrastructure `Seed*` 183 and `SeedContentIntegrityTests` 108; `dotnet format style --verify-no-changes` clean. After the review fixes (311f28b): Application `AssessmentServiceTests|AssessmentAnswerRowsTests` 77, Web `Assessment|Css|Resource|Localiz|AdminCourseEdit` 157, format clean. The migration chain test against LocalDB (`-Migrations`) was not run (scoped only); the migration adds one nullable column.
- Browser check: not run (scoped checks only); the pages are covered by bUnit tests.

## Lead decisions (owner away; agent decisions)

- **D1 (P07-4, P07-3, P07-11, P07-10 history, P07-19):** a submission stores `SchemaSnapshotJson` (nullable, not encrypted: no personal data) = the definition's schema at submit time. The server turns answers into rows (question label, value) in the reader's language, from the snapshot, else the current schema (rows saved before snapshots), with no publish or tier gate. The history page, the admin submissions page and the data export show these rows; no page reads schemas any more.
- **D2 (P07-10 storage):** a choice or multi-select answer given as Greek option text is stored as the English option at the same index; the rows translate it back for a Greek reader.
- **D3 (P07-10 titles):** `/api/assessments/mine` and the admin submissions list take `lang`; titles, categories and the title/category sorts follow it; the student list sorts by the localized title.
- **D4 (P07-5, BIZ-5):** as courses: the card shows the plan badge, opening (and submitting) a self-check above the member's plan answers 403 with the plan text; admins set the plan in the editor; seeds may set `RequiredTier` (default Free).
- **D5 (P07-16):** search text is trimmed, cut to 100 characters and its LIKE wildcards are escaped (`LikeSearch`). The same unescaped pattern in five other services is routed to their pieces.
- **D6 (P07-12):** `GET /api/assessments/mine/completed` gives the member's completed ids; the catalogue marks use it.
- **D7 (P07-6):** the admin editor and the student form show the API's refusal reason in the page language; the conflict texts are resources.
- **D8 (P07-14):** a key taken between the check and the save answers 409; the editor sends back the RowVersion it loaded, so a stale save answers 409.
- **D9 (P07-13):** deleting a self-check removes its submissions as id-only stubs (no answer is read or decrypted) in the same save; the dialog states the submission count. No audit row: the admin audit log records actions on a person's account, and content deletes (courses, blog) write none.
- **D10 (P07-16):** admin submission times are shown in site time; the "user" sort orders by the shown name.
- **D11 (P07-17, P07-15):** the remaining empty catches log; wrong comments corrected.

## Findings

| Id | Severity | Kind | Where (at 73e6cad) | Outcome |
|---|---|---|---|---|
| P07-1 | Medium | correctness / data loss | AssessmentService.cs:155-165; AdminAssessmentsController.cs:168-211 | Fixed 69a4040: every admin change evicts both cached languages |
| P07-2 | Medium | encryption | EncryptedStringConverter.cs:33-45 | Fixed 53bb0f2: unreadable ciphertext reads as a fixed marker and logs a warning (no value) |
| P07-3 | Medium | correctness | AdminAssessmentSubmissions.razor.cs:100-117, 145-148 | Fixed c97b32c + cd4fc89 per D1 |
| P07-4 | Medium | data integrity | AssessmentHistory.razor.cs:97-123; AssessmentSubmission.cs | Fixed 1178546 + c97b32c + cd4fc89 per D1 |
| P07-5 | Low | business logic | AssessmentService.cs:24-93; AssessmentDtos.cs; AssessmentSeeder.cs | Fixed 9083261 per D4 (BIZ-5) |
| P07-6 | Low | error handling | ApiClientBase.cs:75-78; AssessmentForm.razor.cs; AdminAssessmentEdit.razor.cs; AdminAssessmentsController.cs | Fixed 9083261 (form load 403) + f477c7e per D7 |
| P07-7 | Low | validation | AssessmentService.cs:348-403; AssessmentDtos.cs:78-81 | Fixed 13f4dd1 |
| P07-8 | Low | hang | AdminAssessmentsController.cs:213-227 | Fixed a4bba71 + fc4956b: one schema validator |
| P07-9 | Low | seeder | AssessmentSeeder.cs:53-66 | Fixed a4bba71 |
| P07-10 | Low | EN/EL | AssessmentMappings.cs; AssessmentService.cs:53,131 | Fixed c97b32c + cd4fc89 + 9083261 per D2/D3; the submit answer's title stays English (the form never shows it) |
| P07-11 | Low | performance | AssessmentHistory.razor.cs:47-50, 119-122 | Fixed cd4fc89 per D1 (no per-assessment calls) |
| P07-12 | Low | correctness | Assessments.razor.cs:81-91 | Fixed 9083261 per D6 |
| P07-13 | Low | performance / privacy | AdminAssessmentsController.cs:293-310 | Fixed f477c7e per D9 |
| P07-14 | Low | concurrency | AdminAssessmentsController.cs:120-152, 178-205 | Fixed f477c7e per D8 |
| P07-15 | Low | docs | EncryptedStringConverter.cs:9-12, 20-22; AssessmentDefinition.cs:66-69 | Fixed 53bb0f2 + 9083261 + f477c7e |
| P07-16 | Low | input / time / sort | AssessmentService.cs:46; AdminAssessmentsController.cs:64; AdminAssessmentSubmissions.razor:45; AssessmentSubmissionSearchExtensions.cs:57-58 | Fixed 9083261 (D5) + cd4fc89 (site time) + f477c7e (sort) |
| P07-17 | Low | dead code | AdminAssessmentsController.cs:32,38; AssessmentMappings.cs:50; empty catches | Fixed 0c98cc1 + cd4fc89 + f477c7e |
| P07-18 | Low | test health | AssessmentsIntegrationTests.cs | Fixed: tests in every fix commit plus 55b95f7 (/mine isolation, 403 without access, seed lint) |
| P07-19 | Low | privacy | ProfileService.cs:132-138 | Fixed cd4fc89: the export carries labels and the title in the member's language |
| P07-20 | Info | content | 19 seeds | Confirmed; now enforced by the seed lint test (55b95f7) |
| P07-21 | Info | licensing | seed wording | Confirmed: original wording, own work |
| P07-22 | Info | authz / privacy | controllers, account delete | Confirmed; retention beyond account deletion stays an owner call (no change) |

## Folded findings

| Id | Outcome |
|---|---|
| BIZ-5 | Fixed with P07-5 (9083261) |
| P06-8 (FR-013) | Fixed with P07-2 (53bb0f2): no silent ciphertext fallback; legacy plaintext JSON still reads and becomes ciphertext on its next write |

## Review findings

Opus review of `229b852..f477c7e` (plus the test commit 55b95f7): PASS, six Low; all fixed in 311f28b.

| Id | Severity | Outcome |
|---|---|---|
| R1 | Low | Fixed: an unreadable submission shows "These answers can no longer be read." (`AssessmentRes.AnswersUnreadable`) on the history and admin pages instead of the raw marker; a marker summary is hidden |
| R2 | Low | Fixed: the answer rows join ticked options with `MultiSelectAnswer.DisplaySeparator`; the second separator constant is gone |
| R3 | Low | Fixed: the resolved-schema cache key carries a fingerprint of the schema JSON, so an entry written by a read that raced an admin save is never served for the changed schema; eviction still removes every key of the assessment |
| R4 | Low | Fixed: the plan picker rules live once in shared-components.css (both scoped copies removed) |
| R5 | Low | Fixed: the unused student `GetAssessmentAsync` consumer call is removed |
| R6 | Low | Fixed: a multi-select answer sent as one plain Greek option is stored as the English option too |

## Routed

- P07-16 unescaped LIKE search [Low] → FE-PIECE-16 (CourseService), FE-PIECE-21 (ExerciseService), FE-PIECE-22 (SiteSearchService), FE-PIECE-35 (BlogArticleService), FE-PIECE-37 (AdminCourseService): a new FR in each task names `LikeSearch`.

## Files of other pieces touched

- FE-PIECE-06: AssessmentSubmissionConfiguration.cs, the migration snapshot, EncryptedStringConverter.cs, ApplicationDbContext.cs.
- FE-PIECE-08: ProfileService.cs, ProfileDtos.cs (export).
- FE-PIECE-23: ApiClientBase.cs, ApiLookup.cs, ApiActionResult.cs (lookups read a 403 reason; `ApiSaveResult<T>`).
- FE-PIECE-32: AssessmentHistory, AssessmentForm, Assessments pages, AssessmentCard.
- FE-PIECE-39: AdminAssessmentEdit, AdminAssessments, AdminAssessmentSubmissions pages.
- Shared resources: ErrorMessagesRes (`AssessmentKeyExistsFormat`), AdminRes (`ConfirmDeleteAssessmentWithSubmissionsOne`, `...Format`).
