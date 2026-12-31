# FE-PIECE-05 audit: file storage, uploads and media serving

- Piece files: `piece-files.json` key `FE-PIECE-05` (the files at the audit, plus the new files listed in PIECES.md §7).
- Audited on EduFit master `53c68d4` (Opus, read-only). Fixed in `53c68d4..4b80350` (39 commits): batch A (server) on master, batch B (pages) on a worktree branch rebased onto it, then one combined fix round.
- Result: 4 High, 8 Medium, 9 Low, 1 Info found. The piece folds no report findings. Reviews of the fixes found 2 Medium and 14 Low more (batch B review B1-B8, batch A review A1-A6, re-review F1-F3); all are fixed except F3, which is P08-15 and stays in FE-PIECE-08.
- Gate: `tools/check.ps1` passed after batch A (Application 748, Infrastructure 390, Domain 210, Web 1465), after batch B (Web 1435 on its branch), on the combined head 3d60a29 (Web 1500), after the fix round d9842e5 (Application 749, Web 1524) and on the final head 4b80350 (Application 749, Infrastructure 390, Domain 210, Web 1526).
- Browser check (dev server): the repo's page sweep (`tools/responsive-check`, run from a copy set to 390, 768, 1024 and 1280 px) covered `/lessons/{id}`, `/profile`, `/blog`, `/blog/{slug}`, `/admin/blog`, `/admin/blog/new`, `/admin/blog/{id}`, `/admin/testimonials` (+ new, edit) and `/admin/lessons/{moduleId}` as guest, student and admin in English and Greek: 112 visits, no overflow, console error or failed request. Every home page image loads through the new media serving.

## Lead decisions (owner away; agent decisions)

- **F1 (P05-1):** lesson PDFs may be framed by the site only (`SAMEORIGIN`, `frame-ancestors 'self'` on the served PDF); every other response keeps DENY and `frame-ancestors 'none'`.
- **F2 (P05-2, P05-7):** new uploads are stored as `{guid}.{ext}`, the extension from the validated content type; the client's file name never reaches the path or the logs. Stored files keep their names (no data migration needed; paths come from the database).
- **F3 (P05-4):** lesson uploads use their own named HttpClient without the 30-second timeout, bounded by 30 minutes per call.
- **F4 (P05-10):** blog covers must be site files; the outside-URL box is gone. An old article with an outside cover is asked to remove it on save. Existing data is not rewritten.
- **F5 (P05-13, P05-15):** one validator checks type, size and first bytes for every accepted type; SVG and AVIF are no longer accepted or advertised.
- **F6 (P05-14):** `UploadLimits` is the one source of limits (images 5 MB, covers and background 8 MB, PDF 20 MB, video 500 MB); every upload endpoint caps its request at the limit plus 1 MB.
- **F7 (P05-22):** the lesson upload duplication between AdminLessonEdit and LessonEditorModal is routed to FE-PIECE-38 (course authoring UI owns both files).
- **F8 (P05-23):** the Greek file button reads «Επιλογή αρχείου» (glossary noun form). The 10-minute asset-ticket replay and access after a dropped enrolment stay as they are (owner decision, unchanged).

## Findings

| Id | Severity | Kind | Where (at 53c68d4) | Outcome |
|---|---|---|---|---|
| P05-1 | High | correctness / security | LessonViewer.razor:109; SecurityHeadersMiddlewareExtensions.cs:52,66 | Fixed 9e0154a per F1 |
| P05-2 | High | crash | MediaController.cs:68,79-80 | Fixed 4372268 + a78156c: GUID names, no Content-Disposition, stream result disposed |
| P05-3 | High | crash / data loss | AdminBlogEditor.razor.cs:90-112; AdminTestimonialEditor.razor.cs:71-93 | Fixed 8b6d200: size checked first, unreadable file caught |
| P05-4 | High | correctness | ServiceRegistrationExtensions.cs:455; AdminLessonConsumer.cs:38-50 | Fixed 8b98409 per F3 (+ B6 token test) |
| P05-5 | Medium | security | LocalFileStorage.cs path checks | Fixed 38f0a9a + 63cd166: one helper keeps every path inside uploads; VideoUrl http(s), empty or the lesson's own stored path |
| P05-6 | Medium | data loss | six upload endpoints; DeleteLesson | Fixed 73e6cad + 8121d12: save new, update the database, then delete the old (+ A3, A4) |
| P05-7 | Medium | security / logging | LocalFileStorage.cs:72-74 | Fixed 4372268 + 5e91570 per F2 |
| P05-8 | Medium | correctness | LessonViewer.razor:99, .cs:105 | Fixed bb4d4b2 (+ B7: one renewal per successful load) |
| P05-9 | Medium | correctness | AdminBlogEditor.razor:89, .cs:104,120,180 | Fixed 21666f0 |
| P05-10 | Medium | security / UX | AdminRes.resx:954; MediaUrlsTests | Fixed 63cd166 + 8880f67 per F4 (+ B8, A1, A2, F2) |
| P05-11 | Medium | correctness | FilePicker.razor:38-48 | Fixed e9e5e58 + 3d60a29 (+ B1: the input is kept so the focus stays) |
| P05-12 | Medium | accessibility | upload errors, avatar input, status | Fixed 38bc5c6 + ee9fe96 (+ B2, B3, B4, F1) |
| P05-13 | Low | security | blog cover, background, content types | Fixed 00ff8d8 per F5 |
| P05-14 | Low | consistency | limit drift | Fixed 4372268 + c53b6ea per F6 (+ B5, A5) |
| P05-15 | Low | docs / security | MediaController.cs:14,30; README:385 | Fixed 00ff8d8 |
| P05-16 | Low | access | LessonAssetsController.cs:80-99 | Fixed 1fc1e45: an unpublished course's asset is 404 |
| P05-17 | Low | localization | controller details; Profile.razor.cs:232 | Fixed 00ff8d8 + 1fc1e45 + 5b70cc8 (+ A6) |
| P05-18 | Low | performance | caching, storage lifetime | Fixed a78156c + 1fc1e45: ETag, ranges, 1-year immutable media, 5-minute background, private no-cache lesson assets, singleton storage |
| P05-19 | Low | logging / race | LessonAssetsController.cs:115-131,150-153 | Fixed 1fc1e45 |
| P05-20 | Low | test health | MediaAndAnalyticsIntegrationTests.cs:199-221; LessonAssetsIntegrationTests.cs:122-123 | Fixed 1fc1e45 + the batch tests (FilePicker tests in batch B) |
| P05-21 | Low | docs drift | IFileStorage.cs:15; LocalFileStorage.cs:8; README:385 | Fixed 2581d5d |
| P05-22 | Low | duplication | upload lists; lesson upload dialogs | Constants fixed per F6; dialog merge routed (F7) |
| P05-23 | Info | localization | Greek file button | Fixed d9b1c08 per F8 |

## Review findings

| Id | Severity | Outcome |
|---|---|---|
| B1 | Medium | Fixed e75dec8: the picker keeps its input when cleared (Blazor already empties it on click), so keyboard focus stays |
| B2 | Medium | Fixed a89f2c4: lesson page and modal size errors are announced and linked to the pickers |
| B3-B8 | Low | Fixed 8c35ecb, 938e7ed, 06d507a, c83a7d1, 1b073fc, 888bddf |
| A1-A6 | Low | Fixed 4c97cd1, 667ac40, f7f957b, 51d7245, ed108a3, d9842e5 |
| F1, F2 | Low | Fixed 1bcbae3 (avatar picker linked only to an avatar error), 4b80350 (one shared cover pattern) |
| F3 | Low | Same as P08-15 (exception text on the profile page); stays in FE-PIECE-08 |

## Routed

- P05-22 lesson upload dialog duplication [Low] → FE-PIECE-38: AdminLessonEdit and LessonEditorModal repeat the lesson upload flow.

## Owner decisions queued

- None new. The 10-minute asset-ticket replay and lesson access after a dropped enrolment stay as they are (already queued as owner decisions).
