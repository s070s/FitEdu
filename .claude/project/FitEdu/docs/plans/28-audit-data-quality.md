# Audit: Data Quality

| | |
|---|---|
| Finding prefix | DQ |
| Created | 2026-07-11 |
| Scope | Data integrity: constraint gaps, validation holes, DTO/column mismatches, orphan and cascade risk, nullable misuse on domain data, seed-data integrity, and JSON-payload validation. |
| Delegated | Schema/migration/index *design* & EF usage → DB (30). GDPR retention/erasure/special-category classification → COMP (29). Technical vulnerabilities → SEC (25). Unhandled-exception behaviour → REL (26). Domain-rule correctness → BIZ (27). |

## 1. Methodology

Reviewed every domain entity (`Domain/Entities/*`, `Identity/ApplicationUser.cs`) against its EF configuration (`Infrastructure/Data/Configurations/*`) and against the DTOs that feed it (`Application/DTOs/**`), looking for (a) DTO validation weaker or stronger than the persisted column, (b) FK `OnDelete` behaviours that orphan or block, (c) unvalidated JSON blobs, (d) nullable domain fields that should be required, and (e) seed idempotency. Read the audit/soft-delete infrastructure in `ApplicationDbContext.cs` (global `IsDeleted` query filter, `ApplyAuditFields`) and the seeders (`SubscriptionPlanSeeder`, `BlogArticleSeeder`, `CourseSeeder`, `StudentSeeder`, `BulkStudentSeeder`).

NOT examined: index selection/coverage and column types for performance → DB (30).

## 2. Summary Scorecard

| Severity | Count |
|----------|-------|
| Critical | 0 |
| High | 0 |
| Medium | 0 |
| Low | 0 |
| Info | 0 |

Overall data integrity is well tended: unique constraints back every natural key that matters (one certificate per user-course, one enrollment per user-course, ordered-pair chat uniqueness, one active subscription via filtered index, one call-participant per session), a global soft-delete query filter plus matching dependent filters prevent the classic "principal filtered out" surprise, `AuditableEntity` stamps created/updated automatically, and both certificate and enrollment insert paths handle the duplicate-key race. All three Medium findings are now fixed: assessment answers are validated against the referenced schema on submit (DQ-2), a sweep for the same DTO/column length-mismatch pattern found and fixed it in three places, not just testimonials (DQ-3), and both the assessment-schema write path and the plan-features/schema-resolution error logs now carry enough context to catch and diagnose corrupt JSON (DQ-4). DQ-7 is now fixed too: the Certificate/CourseReview→Course relationship was actually required (INNER JOIN, silently dropping rows on soft-delete) despite documentation claiming otherwise — it's now genuinely optional.

## 3. Findings

### DQ-8: Chat/call `Restrict` FKs mean deleting a conversation leaves call sessions dangling by design  [Info — Accepted] [Effort: S]
- **Evidence:** `CallSessionConfiguration.cs:24-28` nulls `ConversationId` on conversation delete (`SetNull`); `ChatMessage.CallSessionId` is `SetNull` (`ChatMessageConfiguration.cs:31-35`). Call history intentionally survives conversation/message deletion.
- **Impact:** Intentional and consistent (call history outlives chat), noted so it is not mistaken for an orphan bug. Note: *user* deletion (former DQ-1, fixed) does remove the user's call history; this finding is about *conversation* deletion only.
- **Recommendation:** No action; retention intent recorded here.
- **Accepted (FE-PIECE-06, 2026-11-16):** by design; SetNull keeps call history when its conversation is deleted, and chat messages when their call session goes.

## 4. Prioritized Action List

| ID | Severity | Effort | Action |
|----|----------|--------|--------|
| DQ-8 | Info — Accepted | S | Record the call-history retention intent |

## 5. Related Findings Elsewhere

- **COMP (29):** PII in chat/assessment rows; COMP owns the regulatory obligation and special-category classification of assessment answers. GDPR erasure itself is unblocked (former DQ-1/REL-1, fixed).
- **BIZ (27):** DQ-6 backs the one-active-subscription rule.
- **DB (30):** Index/column type design, migration history, and provider-specific schema differences.
- **SEC (25):** Input validation on rich-text/JSON write paths overlaps with sanitizer coverage.
