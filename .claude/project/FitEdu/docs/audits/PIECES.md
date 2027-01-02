# FitEdu piece inventory (FE-INV-01)

Generated 2026-11-15 from the app repo (master) by the FE-INV-01 inventory run. Read-only audit preparation: nothing in the app repo was changed.

## 1. Summary

- 65 pieces (the units below), grouped into 50 audit tasks: FE-PIECE-01..48 plus FE-PIECE-06b (schema changes, lands as one migration after 06) and FE-PIECE-47b (docs and governance, split from 47). Execution order 338..387, risk order with API plumbing (23) and localization (24) pulled forward to just after Startup (15).
- 2,833 tracked files under src/ and tests/ are each assigned to exactly one task (piece-files.json; verified by check-coverage.mjs). Tooling-owned repo files outside src/tests (tools/, docs/, root props, .editorconfig, ...) are also listed under the tooling task. Owner-restricted folders (linkedin-media/, tools/showcase-screenshots/, docs/assets/screenshots/) and untracked .claude/ are not inventoried.
- Roles: the app has two roles, Admin and Student, plus anonymous visitors. There is no instructor or coach role (the "Coach" seen in seeding is a display name of the bootstrap admin).

Line counts

- Production lines = tokei code lines of hand-written src files (C#, CSS, JS, appsettings, csproj). tokei does not recognise `.razor`, so Razor files are counted as non-blank lines. Tooling files count tools/*.mjs, *.ps1 and root props.
- Excluded from production lines and shown separately: resource data (`*.resx`, seed JSON, images, vendored libs, docs) as "data"; scaffolded migration `.cs` as "scaffold"; `*.Designer.cs`, the model snapshot and `packages.lock.json` as "generated". Tests are counted as "test" lines and are assigned with their piece.
- Whole repo src+tests: 47,838 production, 25,126 test, 47,813 data, 2,719 scaffold, 41,100 generated lines.
- Tests that cover several pieces are assigned to the piece they mostly exercise (for example CrossCuttingTests to the security pipeline, MemberPagesTests to certificates, RemainingPagesTests to the app shell). Some of them also exercise other pieces: MemberPagesTests renders the MyCertificates, Notifications and Search pages (read-only related test for FE-PIECE-18 and FE-PIECE-22); RemainingPagesTests renders VerifyCertificate, AdminAnalytics and AdminCourseEdit (read-only related test for FE-PIECE-14, 04 and 38); MediaAndAnalyticsIntegrationTests (owned by FE-PIECE-05) also covers the analytics API (read-only for FE-PIECE-04).

## 2. Audit tasks (execution order)

| Task | Order | Title | Risk | Prod lines | Test lines | Other lines | Files | Pieces |
|---|---|---|---|---|---|---|---|---|
| FE-PIECE-01 | 338 | Authentication, sessions and sign-in endpoints | security | 1,531 | 1,425 | - | 38 | AUTH-1, AUTH-2 |
| FE-PIECE-02 | 339 | Account pages (login, registration, forgot password) and email flows | security | 1,078 | 407 | - | 16 | ACCT-1, ACCT-2 |
| FE-PIECE-03 | 340 | HTTP security pipeline (headers, CSP, rate limiting) and service composition | security | 376 | 534 | - | 9 | SEC-1, SEC-2 |
| FE-PIECE-04 | 341 | Admin user management, impersonation and analytics | security | 1,536 | 470 | - | 26 | ADMUSER-1, ADMUSER-2 |
| FE-PIECE-05 | 342 | File storage, uploads and media serving | security | 427 | 405 | - | 13 | MEDIA-1 |
| FE-PIECE-06 | 343 | Database context, EF configurations and migrations | data | 1,114 | 466 | 2,719 scaffold, 27,843 gen | 77 | DB-1, DB-2 |
| FE-PIECE-06b | 344 | Schema changes (DB-4, DB-7, DB-9, DB-12, DQ-6) as one migration | data | - | - | - | 0 (edits 06's files) | - (edits 06's DB-1, DB-2) |
| FE-PIECE-07 | 345 | Assessments: services, API, schema mapping and seed content | data/privacy | 1,381 | 695 | 247 data | 48 | ASM-1, ASM-2 |
| FE-PIECE-08 | 346 | Profile, privacy and legal pages | privacy | 1,347 | 624 | 740 data, 509 gen | 23 | PROF-1, PROF-2, LEGAL |
| FE-PIECE-09 | 347 | Subscriptions and billing backend | payments | 967 | 724 | - | 22 | BILL-1, BILL-2 |
| FE-PIECE-10 | 348 | Pricing, billing and checkout pages | payments | 1,301 | 254 | 804 data, 556 gen | 26 | BILL-3 |
| FE-PIECE-11 | 349 | Chat: services, API and hub | privacy/realtime | 918 | 690 | - | 18 | CHAT-1 |
| FE-PIECE-12 | 350 | Calls: signaling hub, live state and call persistence | privacy/realtime | 1,606 | 1,125 | - | 24 | CALL-1, CALL-2 |
| FE-PIECE-13 | 351 | AI coach (Ollama): retrieval, tools, indexing and API | security/data | 1,289 | 1,293 | - | 37 | AI-1 |
| FE-PIECE-14 | 352 | Certificates: PDF generation, verification, download and pages | data | 999 | 709 | 326 data, 217 gen | 23 | CERT-1, CERT-2 |
| FE-PIECE-15 | 353 | Startup, configuration, logging and health | ops | 705 | 127 | - | 16 | START-1, START-2 |
| FE-PIECE-23 | 354 | API plumbing: OpenAPI, ServiceResult, paging and Web-to-API consumer base | cross-cutting | 672 | 621 | - | 19 | API-1, API-2 |
| FE-PIECE-24 | 355 | Localization EN/EL infrastructure and shared resources | cross-cutting | 148 | 258 | 3,341 data, 2,518 gen | 26 | L10N-1 |
| FE-PIECE-16 | 356 | Courses: catalog, enrollment and progress (services and API) | high-traffic | 879 | 955 | - | 25 | CRS-1 |
| FE-PIECE-17 | 357 | Landing page and member dashboard | high-traffic | 1,279 | 556 | 548 data, 387 gen | 16 | LAND-1 |
| FE-PIECE-18 | 358 | Notifications: service, hub, bell and page | high-traffic | 1,022 | 457 | 320 data, 197 gen | 32 | NOTIF-1 |
| FE-PIECE-19 | 359 | Scheduled live sessions (member and admin) | high-traffic | 1,309 | 582 | 404 data, 181 gen | 29 | SESS-1 |
| FE-PIECE-20 | 360 | Learning paths: services, API and seed content | high-traffic | 721 | 499 | 66 data | 20 | PATH-1 |
| FE-PIECE-21 | 361 | Exercise library: services and API | high-traffic | 469 | 611 | - | 16 | EX-1 |
| FE-PIECE-22 | 362 | Site search (service, API, search box, page) | high-traffic | 746 | 307 | 200 data, 97 gen | 17 | SRCH-1 |
| FE-PIECE-25 | 363 | Course catalog UI (list, filters, cards) | high-traffic | 1,203 | 673 | 576 data, 442 gen | 17 | CRSUI-1 |
| FE-PIECE-26 | 364 | Course detail page | high-traffic | 1,241 | 491 | - | 6 | CRSUI-2 |
| FE-PIECE-27 | 365 | Lesson viewer and Markdown rendering | high-traffic | 1,079 | 501 | 354 data, 257 gen | 9 | LESSON-1 |
| FE-PIECE-28 | 366 | App shell: layout, navigation, routing and error pages | high-traffic | 1,254 | 528 | 336 data, 207 gen | 32 | SHELL-1 |
| FE-PIECE-29 | 367 | Chat UI | privacy/realtime | 1,179 | 120 | 216 data, 142 gen | 18 | CHAT-2 |
| FE-PIECE-30 | 368 | Call UI and WebRTC interop | privacy/realtime | 973 | 0 | 270 data, 187 gen | 19 | CALL-3 |
| FE-PIECE-31 | 369 | AI coach widget UI | high-traffic | 450 | 148 | 180 data, 112 gen | 11 | AI-2 |
| FE-PIECE-32 | 370 | Assessment pages (catalog, form, history) | data/privacy | 1,533 | 216 | 426 data, 317 gen | 16 | ASM-3 |
| FE-PIECE-33 | 371 | Learning path pages (member and admin) | high-traffic | 1,124 | 194 | 476 data, 209 gen | 17 | PATH-2 |
| FE-PIECE-34 | 372 | Exercise pages and components | high-traffic | 1,575 | 750 | 626 data, 452 gen | 19 | EX-2 |
| FE-PIECE-35 | 373 | Blog: services, API and seed | high-traffic | 984 | 297 | - | 25 | BLOG-1 |
| FE-PIECE-36 | 374 | Blog pages (public and admin editor) | high-traffic | 1,202 | 155 | - | 16 | BLOG-2 |
| FE-PIECE-37 | 375 | Course authoring: admin services, API and seed content | admin | 1,106 | 778 | 5,083 data | 37 | CRSA-1, CRSA-2 |
| FE-PIECE-38 | 376 | Course authoring UI (admin courses, lessons, modals) | admin | 2,004 | 484 | - | 17 | CRSA-3 |
| FE-PIECE-39 | 377 | Admin assessment pages | admin | 944 | 62 | - | 8 | ASM-4 |
| FE-PIECE-40 | 378 | Testimonials (public and admin) | admin | 1,213 | 403 | - | 24 | TEST-1 |
| FE-PIECE-41 | 379 | Categories (public and admin) | admin | 675 | 432 | 246 data, 167 gen | 24 | CAT-1 |
| FE-PIECE-42 | 380 | Course reviews and moderation | admin | 517 | 526 | 320 data, 131 gen | 27 | REV-1 |
| FE-PIECE-43 | 381 | Demo data seeding and seed test suite | cosmetic | 480 | 2,193 | 124 data | 15 | SEED-1 |
| FE-PIECE-44 | 382 | Exercise content, 1,746 images and asset manifest | cosmetic | 226 | 81 | 31,574 data | 1,753 | EX-3 |
| FE-PIECE-45 | 383 | Shared UI components, forms and JS interop | cosmetic | 1,268 | 146 | - | 41 | UI-1, UI-2 |
| FE-PIECE-46 | 384 | Design tokens, global CSS, static assets, SEO and site settings | cosmetic | 1,371 | 263 | 10 data | 25 | DESIGN-1, SEO-1 |
| FE-PIECE-47 | 385 | Build gates, coverage, format and tooling | cosmetic | 1,674 | 0 | 1,150 gen | 34 | TOOL-1 |
| FE-PIECE-47b | 386 | Docs and governance | cosmetic | 0 | 0 | 84 data, about 2,200 doc lines | 10 | TOOL-2 |
| FE-PIECE-48 | 387 | Test infrastructure: TestSupport, app factories and e2e suite | cosmetic | 0 | 891 | 4,822 gen | 32 | TESTINFRA-1 |

Note: FE-PIECE-47 was split on 2026-11-15 into 47 (build gates, coverage, format, tooling) and 47b (docs and governance); the old 84 data lines (docs/assets/asset-manifest.json) now sit with 47b. FE-PIECE-06b owns no files: it edits 06's files and lands DB-4, DB-7, DB-9, DB-12 and DQ-6 as one migration after 06.

Note: FE-PIECE-06 carries 2,719 lines of scaffolded migrations on top of its 1,114 production lines, kept as one task as requested (migrations and DbContext are reviewed as a chain). FE-PIECE-48 is test-only code, so its size is its test lines.

## 3. Features by role

| Role | Feature and routes | Piece |
|---|---|---|
| Anonymous | Landing page `/` | LAND-1 |
| Anonymous | Course catalog `/courses`, course detail `/courses/{id}` | CRSUI-1, CRSUI-2 |
| Anonymous | Learning paths `/paths`, `/paths/{id}` | PATH-2 |
| Anonymous | Exercise library `/exercises`, `/exercises/{slug}` | EX-2 |
| Anonymous | Blog `/blog`, `/blog/{slug}` | BLOG-2 |
| Anonymous | Pricing `/pricing` | BILL-3 |
| Anonymous | Search `/search` and header search box | SRCH-1 |
| Anonymous | Login, register, forgot password; reset/confirm email (planned, FE-EMAIL-01) | ACCT-1, ACCT-2 |
| Anonymous | Certificate verification `/certificate/{id}` | CERT-2 |
| Anonymous | Privacy `/privacy`, Terms `/terms` | LEGAL |
| Anonymous | AI coach widget (when enabled), language switch, not-found/disabled pages | AI-2, L10N-1, SHELL-1 |
| Any signed-in user | Lesson viewer `/lessons/{id}` | LESSON-1 |
| Any signed-in user | Billing `/billing`, checkout `/subscription/success` | BILL-3 |
| Any signed-in user | Chat `/chat` (hub /hubs/chat) and calls (hub /hubs/call) | CHAT-1, CHAT-2, CALL-1, CALL-2, CALL-3 |
| Any signed-in user | Notifications bell and `/notifications` (hub /hubs/notifications) | NOTIF-1 |
| Any signed-in user | Profile `/profile` | PROF-1, PROF-2 |
| Any signed-in user | Live sessions `/sessions` | SESS-1 |
| Any signed-in user | AI coach conversations | AI-1, AI-2 |
| Student | Assessments `/assessments`, `/assessments/{id}`, `/assessments/mine` | ASM-1, ASM-3 |
| Student | My certificates `/my-certificates`, enrollment, dashboard on `/` | CERT-1, CERT-2, CRS-1, LAND-1 |
| Admin | Users and impersonation `/admin/users` | ADMUSER-1 |
| Admin | Analytics `/admin/analytics` | ADMUSER-2 |
| Admin | Courses, lessons `/admin/courses...`, `/admin/lessons/{moduleId}` | CRSA-1, CRSA-3 |
| Admin | Course reviews `/admin/course-reviews` | REV-1 |
| Admin | Learning paths `/admin/paths...` | PATH-1, PATH-2 |
| Admin | Assessments `/admin/assessments...` | ASM-1, ASM-4 |
| Admin | Blog `/admin/blog...` | BLOG-1, BLOG-2 |
| Admin | Testimonials `/admin/testimonials...` | TEST-1 |
| Admin | Categories `/admin/categories` | CAT-1 |
| Admin | Live sessions `/admin/sessions`; assistant reindex API | SESS-1, AI-1 |

## 4. Web API controllers, hubs and endpoints by piece

| Controller or hub | Route | Actions | Piece |
|---|---|---|---|
| AdminAnalyticsController | /api/admin/analytics | 1 | ADMUSER-2 |
| AdminAssessmentsController | /api/admin/assessments | 8 | ASM-1 |
| AdminAssistantController | /api/admin/assistant | 1 | AI-1 |
| AdminBlogController | /api/admin/blog | 8 | BLOG-1 |
| AdminCategoriesController | /api/admin/categories | 5 | CAT-1 |
| AdminController | /api/admin | 13 | ADMUSER-1 |
| AdminCourseReviewsController | /api/admin/course-reviews | 3 | REV-1 |
| AdminCoursesController | /api/admin/courses | 7 | CRSA-1 |
| AdminLearningPathsController | /api/admin/paths | 11 | PATH-1 |
| AdminLessonsController | /api/admin/lessons | 7 | CRSA-1 |
| AdminModulesController | /api/admin/modules | 5 | CRSA-1 |
| AdminSessionsController | /api/admin/sessions | 4 | SESS-1 |
| AdminTestimonialsController | /api/admin/testimonials | 10 | TEST-1 |
| AssessmentsController | /api/assessments | 4 | ASM-1 |
| AssistantController | /api/assistant | 2 | AI-1 |
| AuthController | /api/auth | 9 | AUTH-1 |
| BlogController | /api/blog | 2 | BLOG-1 |
| CategoriesController | /api/categories | 1 | CAT-1 |
| CertificatesController | /api/certificates | 4 | CERT-1 |
| ChatController | /api/chat | 6 | CHAT-1 |
| CoursesController | /api/courses | 8 | CRS-1 |
| ExercisesController | /api/exercises | 4 | EX-1 |
| LandingController | /api/landing | 1 | LAND-1 |
| LessonAssetsController | /api/lessons | 1 | MEDIA-1 |
| MediaController | /api/media | 1 | MEDIA-1 |
| NotificationsController | /api/notifications | 4 | NOTIF-1 |
| PathsController | /api/paths | 2 | PATH-1 |
| ProfileController | /api/profile | 8 | PROF-1 |
| SearchController | /api/search | 1 | SRCH-1 |
| SessionsController | /api/sessions | 4 | SESS-1 |
| SiteSettingsController | /api/site | 2 | SEO-1 |
| SubscriptionController | /api/subscriptions | 6 | BILL-1 |
| TestimonialsController | /api/testimonials | 1 | TEST-1 |
| ChatHub | /hubs/chat | SendMessage, MarkAsRead | CHAT-1 |
| CallHub | /hubs/call | StartCall, AcceptCall, DeclineCall, CancelCall, LeaveCall, InviteToCall, RejoinCall, UpdateMediaState, SendOffer, SendAnswer, SendIceCandidate | CALL-1 |
| NotificationHub | /hubs/notifications | server push only | NOTIF-1 |
| Minimal endpoints | /auth/complete, /auth/signout, /culture/set, /sitemap.xml, /health/live, /health/ready | 6 | AUTH-2 |
| Inline endpoint in Program.cs (internal re-execute target of UseStatusCodePagesWithReExecute; branches on the original request path so /api/* keeps its JSON contract) | /__status-code-dispatch | 1 | START-1 |
| OpenAPI document (Development only, Program.cs:37-38; content built by API-1) | /openapi/v1.json | 1 | START-1 |
| Swagger UI (Development only, Program.cs:40-44; Swashbuckle.AspNetCore.SwaggerUI reads /openapi/v1.json) | /swagger | 1 | START-1 |

Background services: RefreshTokenPurgeService (AUTH-1), SubscriptionExpirySweeper (BILL-2), CallRingMonitor (CALL-1), SessionStartMonitor (SESS-1), AssistantIndexer and OllamaBootstrapService (AI-1), LogErrorDigestService and GracefulShutdownNotifier (START-2), BulkStudentSeedingService (SEED-1).

Resource families (resx + .el.resx + Designer.cs): Admin, Global, Messages/Error, Messages/Success (L10N-1); Assessment (ASM-3); Assistant (AI-2); Billing, Pricing, SubscriptionSuccess (BILL-3); Call (CALL-3); Category (CAT-1); Certificate (CERT-2); Chat (CHAT-2); Course (CRSUI-1); Exercise (EX-2); Home (LAND-1); Legal (LEGAL); Lesson (LESSON-1); NavMenu (SHELL-1); Notification (NOTIF-1); Path (PATH-2); Profile (PROF-2); Review (REV-1); Search (SRCH-1); Session (SESS-1).

Cross-cutting dimensions without their own files (reviewed through the owning pieces via the checklist): accessibility WCAG 2.2 AA, responsive layout (tools/responsive-check and the e2e responsive spec belong to TOOL-1 and TESTINFRA-1), security headers/CSP (SEC-1), authn/authz (AUTH-1, SEC-1), rate limiting (SEC-1), antiforgery and circuit lifetimes (SEC-2, SHELL-1), logging (START-2), error and status pages (SHELL-1, SHARED UI UI-2), static assets and design tokens (DESIGN-1), JS interop (UI-2, CHAT-2, CALL-3, CERT-1).

## 5. Piece inventory

### FE-PIECE-01 (order 338): Authentication, sessions and sign-in endpoints

#### AUTH-1: Authentication core: Identity, JWT, cookies, refresh tokens

- Purpose: Registers, signs in, confirms email, resets passwords and mints/rotates JWT and refresh tokens; cookie and role/policy setup.
- Layer: Web + Application + Infrastructure; risk class: security; task: FE-PIECE-01
- Public surface: API /api/auth/* (register, login, refresh, confirm-email, forgot/reset password, dev-only confirm/reset)
- Lines: 1,300 production, 1,272 test; 36 files
- Source files: src/FitEdu.Application/ApiInterfaces/ IAuthApiService.cs, IAuthService.cs, ICurrentUserAccessor.cs, ITokenService.cs; src/FitEdu.Application/ApiServices/ AuthApiService.cs; src/FitEdu.Application/Common/ AnonymousUser.cs, UserClaimsBuilder.cs; src/FitEdu.Application/DTOs/Auth/ AdminSetPasswordDto.cs, AuthResponseDto.cs, ConfirmEmailRequestDto.cs, DevResetPasswordRequestDto.cs, ForgotPasswordRequestDto.cs, LoginRequestDto.cs, RefreshTokenRequestDto.cs, RegisterRequestDto.cs, ResetPasswordRequestDto.cs; src/FitEdu.Application/DTOs/ AuthCompletionTicket.cs; src/FitEdu.Application/Mappings/ RegistrationMappings.cs; src/FitEdu.Domain/Domain/Entities/ RefreshToken.cs; src/FitEdu.Domain/Identity/ ApplicationUser.cs; src/FitEdu.Infrastructure/ApiServices/ TokenService.cs; src/FitEdu.Infrastructure/Services/ AuthService.cs; src/FitEdu.Web/Controllers/ AuthController.cs; src/FitEdu.Web/Services/ HttpContextCurrentUserAccessor.cs, LocalizedIdentityErrorDescriber.cs, RefreshTokenPurgeService.cs; src/FitEdu.Web/Startup/ AuthenticationSetupExtensions.cs
- Tests: AuthApiServiceTests, RegistrationMappingsTests, RequestDtoValidationTests, ApplicationUserTests, AuthServiceTests, TokenServiceTests, AuthControllerTests, LocalizedIdentityErrorDescriberTests, RefreshTokenPurgeServiceTests

#### AUTH-2: Sign-in completion, sign-out, culture switch, sitemap and health endpoints

- Purpose: Minimal endpoints that finish cookie sign-in from a ticket, sign out, switch culture, publish sitemap.xml and expose liveness/readiness.
- Layer: Web; risk class: security; task: FE-PIECE-01
- Public surface: GET /auth/complete, /auth/signout, /culture/set, /sitemap.xml, /health/live, /health/ready
- Lines: 231 production, 153 test; 2 files
- Source files: src/FitEdu.Web/Startup/ InfrastructureEndpointsExtensions.cs
- Tests: MinimalEndpointsTests

### FE-PIECE-02 (order 339): Account pages (login, registration, forgot password) and email flows

#### ACCT-1: Account pages: login, registration, forgot password

- Purpose: Anonymous entry pages with the shared AuthCard, consent links and return-URL handling.
- Layer: Web UI; risk class: security; task: FE-PIECE-02
- Public surface: @page /login, /register, /forgot-password
- Lines: 911 production, 277 test; 9 files
- Source files: src/FitEdu.Web/Pages/ ForgotPassword.razor, ForgotPassword.razor.cs, Login.razor, Login.razor.cs, Register.razor, Register.razor.cs; src/FitEdu.Web/Shared/Components/Layout/ AuthCard.razor, AuthCard.razor.css
- Tests: AuthAndSiteChromeTests

#### ACCT-2: Email delivery: SMTP sender, stub sender, templates

- Purpose: Sends confirmation and reset emails (SMTP or logging stub) from localized templates.
- Layer: Infrastructure; risk class: security; task: FE-PIECE-02
- Public surface: IEmailService
- Lines: 167 production, 130 test; 7 files
- Source files: src/FitEdu.Application/ApiInterfaces/ IEmailService.cs; src/FitEdu.Infrastructure/ApiServices/ EmailTemplates.cs, SmtpEmailService.cs, StubEmailService.cs; src/FitEdu.Infrastructure/Configuration/ EmailOptions.cs
- Tests: SmtpEmailServiceTests, StubEmailServiceTests

### FE-PIECE-03 (order 340): HTTP security pipeline (headers, CSP, rate limiting) and service composition

#### SEC-1: Security headers, CSP, rate limiting, static file caching and authorization matrix

- Purpose: Response security headers and CSP, public rate limiter, cache headers for static files.
- Layer: Web (cross-cutting); risk class: security; task: FE-PIECE-03
- Public surface: middleware (all responses)
- Lines: 79 production, 470 test; 7 files
- Source files: src/FitEdu.Web/Startup/ PublicRateLimit.cs, SecurityHeadersMiddlewareExtensions.cs, StaticFileCaching.cs
- Tests: AdminCrudAuthMatrixTests, CrossCuttingTests, PublicRateLimitTests, StaticFileCachingTests

#### SEC-2: Service composition: DI registrations, lifetimes, SignalR, data protection

- Purpose: Registers every service, option, hosted service, HTTP client, SignalR hub options and data protection keys.
- Layer: Web (cross-cutting); risk class: security; task: FE-PIECE-03
- Public surface: builder.Services.* composition
- Lines: 297 production, 64 test; 2 files
- Source files: src/FitEdu.Web/Startup/ ServiceRegistrationExtensions.cs
- Tests: ServiceRegistrationExtensionsTests

Audit scope only (files owned elsewhere): src/FitEdu.Web/Program.cs lines 32-161, the middleware order (owner FE-PIECE-15). Touched files for SEC-5 + DEP-5, landed as one change (vendor Quill, drop jsDelivr from App.razor and the CSP; the Quill download needs the owner's OK, batched): src/FitEdu.Web/App.razor (FE-PIECE-28), libman.json (FE-PIECE-47), docs/assets/ASSET-MANIFEST.md (FE-PIECE-47b), new src/FitEdu.Web/wwwroot/lib/quill/ files (FE-PIECE-46 once added). bootstrap-icons was already vendored at a822b9e, so only Quill remains.

### FE-PIECE-04 (order 341): Admin user management, impersonation and analytics

#### ADMUSER-1: Admin user management and impersonation

- Purpose: Admin lists, edits, disables users, sets passwords and impersonates a member (banner and restore).
- Layer: Web + Application + UI; risk class: security; task: FE-PIECE-04
- Public surface: API /api/admin/* (users); @page /admin/users
- Lines: 1,264 production, 470 test; 20 files
- Source files: src/FitEdu.Application/ApiInterfaces/ IAdminUserService.cs; src/FitEdu.Application/ApiServices/ AdminUserService.cs; src/FitEdu.Application/DTOs/ AdminDtos.cs; src/FitEdu.Application/Extensions/ UserSearchExtensions.cs; src/FitEdu.Domain/Domain/Enums/ UserStatus.cs; src/FitEdu.Web/Consumers/ AdminUserConsumer.cs, IAdminUserConsumer.cs; src/FitEdu.Web/Controllers/ AdminController.cs; src/FitEdu.Web/Extensions/ RoleLabels.cs, UserStatusLabels.cs; src/FitEdu.Web/Layout/ ImpersonationBanner.razor, ImpersonationBanner.razor.cs, ImpersonationBanner.razor.css; src/FitEdu.Web/Pages/ AdminUsers.razor, AdminUsers.razor.cs, AdminUsers.razor.css
- Tests: AdminUserServiceTests, UserSearchExtensionsTests, AdminUsersIntegrationTests, UserStatusLabelsTests

#### ADMUSER-2: Admin analytics

- Purpose: Admin dashboard counts and completion rates.
- Layer: Web API + UI; risk class: cosmetic; task: FE-PIECE-04
- Public surface: API /api/admin/analytics; @page /admin/analytics
- Lines: 272 production, 0 test; 6 files
- Source files: src/FitEdu.Web/Consumers/ AdminAnalyticsConsumer.cs, IAdminAnalyticsConsumer.cs; src/FitEdu.Web/Controllers/ AdminAnalyticsController.cs; src/FitEdu.Web/Pages/ AdminAnalytics.razor, AdminAnalytics.razor.cs, AdminAnalytics.razor.css
- Tests: no test file of its own; read-only related tests owned by other pieces: RemainingPagesTests.AdminAnalytics_ShowsFourTilesAndCompletionBars (FE-PIECE-28), MediaAndAnalyticsIntegrationTests.Analytics_Admin_Returns200 and Analytics_Student_Returns403 (FE-PIECE-05)

### FE-PIECE-05 (order 342): File storage, uploads and media serving

#### MEDIA-1: File storage, uploads, media and lesson-asset serving

- Purpose: Stores uploads under App_Data and serves them back with a sandboxing CSP and signed lesson-asset tickets; file picker UI.
- Layer: Infrastructure + Web API; risk class: security; task: FE-PIECE-05
- Public surface: API /api/media/*, /api/lessons/* (assets)
- Lines: 427 production, 405 test; 13 files
- Source files: src/FitEdu.Application/ApiInterfaces/ IFileStorage.cs; src/FitEdu.Application/DTOs/ LessonAssetTicket.cs; src/FitEdu.Infrastructure/ApiServices/ LocalFileStorage.cs; src/FitEdu.Web/Controllers/ LessonAssetsController.cs, MediaController.cs; src/FitEdu.Web/Extensions/ MediaUrls.cs; src/FitEdu.Web/Shared/Components/Forms/ FilePicker.razor, FilePicker.razor.css
- Tests: LocalFileStorageTests, FilePickerTests, LessonAssetsIntegrationTests, MediaAndAnalyticsIntegrationTests, MediaUrlsTests

### FE-PIECE-06 (order 343): Database context, EF configurations and migrations

#### DB-1: DbContext, EF configurations, value converters

- Purpose: ApplicationDbContext, one configuration per entity, encrypted-string converter, design-time factory and the Application-level context interface.
- Layer: Infrastructure; risk class: data; task: FE-PIECE-06
- Public surface: IApplicationDbContext
- Lines: 1,114 production, 403 test; 37 files
- Source files: src/FitEdu.Application/Data/ IApplicationDbContext.cs; src/FitEdu.Domain/Domain/Entities/ AuditableEntity.cs; src/FitEdu.Infrastructure/Data/ ApplicationDbContext.cs, DesignTimeDbContextFactory.cs, EncryptedStringConverter.cs, EncryptionAwareModelCacheKeyFactory.cs; src/FitEdu.Infrastructure/Data/Configurations/ (29 files)
- Tests: EnumValueTests, ApplicationDbContextTests

#### DB-2: EF migrations chain and model snapshot

- Purpose: 39 files: 18 migrations with Designer files plus the model snapshot.
- Layer: Infrastructure; risk class: data; task: FE-PIECE-06
- Public surface: dotnet ef migrations
- Lines: 0 production, 63 test, 2,719 scaffold, 27,843 generated; 40 files
- Source files: src/FitEdu.Infrastructure/Data/Migrations/ (39 files)
- Tests: MigrationChainTests

### FE-PIECE-06b (order 344): Schema changes (DB-4, DB-7, DB-9, DB-12, DQ-6) as one migration

Not a piece of its own: this task owns no files (FE-PIECE-06 keeps them all in piece-files.json) and edits them as touched files after FE-PIECE-06 has audited the DbContext, configurations and migration chain (depends_on FE-PIECE-06).

- Findings: DB-4 (AuditableEntity publish/soft-delete columns), DB-7 (optimistic concurrency), DB-9 (UserSubscriptions.UserId index), DB-12 (redundant indexes), DQ-6 (one-active-subscription unique index on SQL Server only).
- Touched files (FE-PIECE-06 owns all but the entity files, which several pieces own; it may edit other pieces' files and reruns their tests): src/FitEdu.Domain/Domain/Entities/ (AuditableEntity.cs and the entities that get a concurrency token), src/FitEdu.Infrastructure/Data/ApplicationDbContext.cs, src/FitEdu.Infrastructure/Data/Configurations/, src/FitEdu.Infrastructure/Data/Migrations/ (the one new migration and the snapshot), tests ApplicationDbContextTests and MigrationChainTests.
- Gate: tools/check.ps1 -Migrations (applies the chain to a throwaway LocalDB database).

### FE-PIECE-07 (order 345): Assessments: services, API, schema mapping and seed content

#### ASM-1: Assessments: services, API, schema mapping

- Purpose: Assessment definitions, submissions (encrypted answers), scoring and schema-to-form mapping; member and admin APIs.
- Layer: Application + Web API; risk class: data/privacy; task: FE-PIECE-07
- Public surface: API /api/assessments/*, /api/admin/assessments/*
- Lines: 1,230 production, 695 test; 27 files
- Source files: src/FitEdu.Application/ApiInterfaces/ IAssessmentService.cs; src/FitEdu.Application/ApiServices/ AssessmentService.cs; src/FitEdu.Application/Common/ MultiSelectAnswer.cs; src/FitEdu.Application/DTOs/ AssessmentDtos.cs; src/FitEdu.Application/Mappings/ AssessmentMappings.cs; src/FitEdu.Domain/Domain/Entities/ AssessmentDefinition.cs, AssessmentSubmission.cs; src/FitEdu.Domain/Extensions/ AssessmentSearchExtensions.cs, AssessmentSubmissionSearchExtensions.cs; src/FitEdu.Web/Consumers/ AdminAssessmentConsumer.cs, AssessmentConsumer.cs, IAdminAssessmentConsumer.cs, IAssessmentConsumer.cs; src/FitEdu.Web/Controllers/ AdminAssessmentsController.cs, AssessmentsController.cs; src/FitEdu.Web/Extensions/ AssessmentSchemaInfo.cs; src/FitEdu.Web/Shared/ AssessmentSchemaMapper.cs, AssessmentSchemaModels.cs
- Tests: AssessmentServiceTests, MultiSelectAnswerTests, AssessmentSearchExtensionsTests, AssessmentSubmissionSearchExtensionsTests, AdminAssessmentsIntegrationTests, AssessmentEncryptionTests, AssessmentSchemaInfoTests, AssessmentSchemaMapperTests, AssessmentsIntegrationTests

#### ASM-2: Assessment seed content (19 JSON schemas)

- Purpose: Seeder and the 19 versioned assessment JSON definitions.
- Layer: Content; risk class: data; task: FE-PIECE-07
- Public surface: seed on startup
- Lines: 151 production, 0 test, 247 data; 21 files
- Source files: src/FitEdu.Application/DTOs/Seed/ AssessmentSeedDto.cs; src/FitEdu.Infrastructure/Seeding/ AssessmentSeeder.cs; src/FitEdu.Shared/JSON/Assessments/ (19 files)
- Tests: none dedicated

### FE-PIECE-08 (order 346): Profile, privacy and legal pages

#### PROF-1: Profile service and API, training stats

- Purpose: Reads/updates the member profile, avatar, preferred language and training stats.
- Layer: Application + Web API; risk class: privacy; task: FE-PIECE-08
- Public surface: API /api/profile/*
- Lines: 462 production, 148 test; 8 files
- Source files: src/FitEdu.Application/ApiInterfaces/ IProfileService.cs; src/FitEdu.Application/ApiServices/ ProfileService.cs; src/FitEdu.Application/Common/ PreferredLanguageSaver.cs; src/FitEdu.Application/DTOs/ ProfileDtos.cs; src/FitEdu.Web/Consumers/ IProfileConsumer.cs, ProfileConsumer.cs; src/FitEdu.Web/Controllers/ ProfileController.cs
- Tests: ProfileTrainingStatsTests

#### PROF-2: Profile page

- Purpose: Edit personal data, avatar, language, password, training stats.
- Layer: Web UI; risk class: privacy; task: FE-PIECE-08
- Public surface: @page /profile
- Lines: 680 production, 476 test, 402 data, 297 generated; 8 files
- Source files: src/FitEdu.Shared/Resources/ ProfileRes.Designer.cs, ProfileRes.el.resx, ProfileRes.resx; src/FitEdu.Web/Pages/ Profile.razor, Profile.razor.cs, Profile.razor.css
- Tests: ProfileIntegrationTests, ProfilePageTests

#### LEGAL: Privacy policy and Terms pages

- Purpose: Static legal documents (EN/EL).
- Layer: Web UI; risk class: privacy; task: FE-PIECE-08
- Public surface: @page /privacy, /terms
- Lines: 205 production, 0 test, 338 data, 212 generated; 7 files
- Source files: src/FitEdu.Shared/Resources/ LegalRes.Designer.cs, LegalRes.el.resx, LegalRes.resx; src/FitEdu.Web/Pages/ Privacy.razor, Terms.razor; src/FitEdu.Web/Shared/Components/Layout/ LegalDocument.razor, LegalDocument.razor.css
- Tests: none dedicated

### FE-PIECE-09 (order 347): Subscriptions and billing backend

#### BILL-1: Subscriptions and billing services/API

- Purpose: Plans, subscription lifecycle (mock checkout), billing transactions, tier limits.
- Layer: Application + Web API + Domain; risk class: payments; task: FE-PIECE-09
- Public surface: API /api/subscriptions/*
- Lines: 858 production, 608 test; 20 files
- Source files: src/FitEdu.Application/ApiInterfaces/ ISubscriptionService.cs; src/FitEdu.Application/ApiServices/ SubscriptionService.cs; src/FitEdu.Application/Common/ PaymentOptions.cs, TierLabels.cs; src/FitEdu.Application/DTOs/Subscriptions/ BillingDtos.cs, SubscriptionDtos.cs; src/FitEdu.Domain/Domain/Entities/ BillingTransaction.cs, SubscriptionPlan.cs, UserSubscription.cs; src/FitEdu.Domain/Domain/Enums/ BillingPeriod.cs, SubscriptionTier.cs; src/FitEdu.Domain/Extensions/ BillingTransactionSearchExtensions.cs; src/FitEdu.Infrastructure/Seeding/ SubscriptionPlanSeeder.cs; src/FitEdu.Web/Consumers/ ISubscriptionConsumer.cs, SubscriptionConsumer.cs; src/FitEdu.Web/Controllers/ SubscriptionController.cs
- Tests: SubscriptionServiceTests, TierLabelsTests, BillingTransactionSearchExtensionsTests, SubscriptionIntegrationTests

#### BILL-2: Subscription expiry sweeper (background)

- Purpose: Hosted service that expires lapsed subscriptions.
- Layer: Web background service; risk class: payments; task: FE-PIECE-09
- Public surface: hosted service
- Lines: 109 production, 116 test; 2 files
- Source files: src/FitEdu.Web/Services/ SubscriptionExpirySweeper.cs
- Tests: SubscriptionExpirySweeperTests

### FE-PIECE-10 (order 348): Pricing, billing and checkout pages

#### BILL-3: Pricing, billing history and checkout success pages

- Purpose: Plan comparison and mock checkout, billing history, post-checkout confirmation, upgrade prompt and money/limit text helpers.
- Layer: Web UI; risk class: payments; task: FE-PIECE-10
- Public surface: @page /pricing, /billing, /subscription/success
- Lines: 1,301 production, 254 test, 804 data, 556 generated; 27 files
- Source files: src/FitEdu.Shared/Resources/ BillingRes.Designer.cs, BillingRes.el.resx, BillingRes.resx, PricingRes.Designer.cs, PricingRes.el.resx, PricingRes.resx, SubscriptionSuccessRes.Designer.cs, SubscriptionSuccessRes.el.resx, SubscriptionSuccessRes.resx; src/FitEdu.Web/Extensions/ CourseLimitText.cs, MoneyFormatter.cs; src/FitEdu.Web/Pages/ Billing.razor, Billing.razor.cs, Billing.razor.css, Pricing.razor, Pricing.razor.cs, Pricing.razor.css, SubscriptionSuccess.razor, SubscriptionSuccess.razor.cs, SubscriptionSuccess.razor.css; src/FitEdu.Web/Shared/Components/Layout/ UpgradePrompt.razor, UpgradePrompt.razor.css
- Tests: BillingPageTests, CourseLimitTextTests, MoneyFormatterTests, PricingPageTests, SubscriptionSuccessPageTests

### FE-PIECE-11 (order 349): Chat: services, API and hub

#### CHAT-1: Chat services, API, hub and presence

- Purpose: One-to-one and group conversations, message history, read receipts, SignalR hub and online presence.
- Layer: Application + Web (hub) + Domain; risk class: privacy/realtime; task: FE-PIECE-11
- Public surface: API /api/chat/*; hub /hubs/chat: SendMessage, MarkAsRead
- Lines: 918 production, 690 test; 18 files
- Source files: src/FitEdu.Application/ApiInterfaces/ IChatCommandService.cs, IChatQueryService.cs; src/FitEdu.Application/ApiServices/ ChatCommandService.cs, ChatQueryService.cs; src/FitEdu.Application/DTOs/Chat/ ChatDtos.cs; src/FitEdu.Application/Mappings/ ChatMappings.cs; src/FitEdu.Domain/Domain/Entities/ ChatConversation.cs, ChatMessage.cs; src/FitEdu.Web/Controllers/ ChatController.cs; src/FitEdu.Web/Hubs/ ChatHub.cs; src/FitEdu.Web/Interfaces/ IChatService.cs; src/FitEdu.Web/Services/ ChatService.cs, PresenceService.cs
- Tests: ChatCommandServiceTests, ChatQueryServiceTests, ChatHubTests, ChatIntegrationTests, PresenceServiceTests

### FE-PIECE-12 (order 350): Calls: signaling hub, live state and call persistence

#### CALL-1: Call signaling hub, live state, ring monitor

- Purpose: WebRTC signaling over SignalR, in-memory call registry, media state, ring timeout and dangling-session sweep.
- Layer: Web (hub + services); risk class: privacy/realtime; task: FE-PIECE-12
- Public surface: hub /hubs/call: StartCall, AcceptCall, DeclineCall, CancelCall, LeaveCall, InviteToCall, RejoinCall, UpdateMediaState, SendOffer, SendAnswer, SendIceCandidate
- Lines: 1,342 production, 895 test; 12 files
- Source files: src/FitEdu.Web/Hubs/ CallHub.Signaling.cs, CallHub.cs; src/FitEdu.Web/Interfaces/ ICallService.cs; src/FitEdu.Web/Services/ CallRegistry.cs, CallRingMonitor.cs, CallService.Media.cs, CallService.cs, WebRtcOptions.cs
- Tests: CallHubTests, CallIntegrationTests, CallRegistryTests, CallRingMonitorTests

#### CALL-2: Call persistence and history

- Purpose: Persists call sessions, participants and events; call history queries.
- Layer: Application + Domain; risk class: privacy; task: FE-PIECE-12
- Public surface: ICallEventService, ICallQueryService
- Lines: 264 production, 230 test; 12 files
- Source files: src/FitEdu.Application/ApiInterfaces/ ICallEventService.cs, ICallQueryService.cs; src/FitEdu.Application/ApiServices/ CallEventService.cs, CallQueryService.cs; src/FitEdu.Application/DTOs/Call/ CallDtos.cs; src/FitEdu.Domain/Domain/Entities/ CallParticipant.cs, CallSession.cs; src/FitEdu.Domain/Domain/Enums/ CallEndReason.cs, CallEventKind.cs, CallParticipantStatus.cs
- Tests: CallEventServiceTests, CallQueryServiceTests

### FE-PIECE-13 (order 351): AI coach (Ollama): retrieval, tools, indexing and API

#### AI-1: AI coach backend: retrieval, tools, indexing, Ollama bootstrap, API

- Purpose: Local Ollama coach (qwen3 + bge-m3): chunking, embeddings, in-memory retrieval, tool calls, indexer, health check, admin reindex.
- Layer: Application + Web + Domain; risk class: security/data; task: FE-PIECE-13
- Public surface: API /api/assistant/*, /api/admin/assistant/*
- Lines: 1,289 production, 1,293 test; 37 files
- Source files: src/FitEdu.Application/ApiInterfaces/ IAssistantIndexingService.cs, IAssistantRetrievalService.cs, IAssistantService.cs, IAssistantTools.cs; src/FitEdu.Application/ApiServices/ AssistantIndexingService.cs, AssistantRetrievalService.cs, AssistantService.cs, AssistantTools.cs, DisabledAssistantRetrievalService.cs, DisabledAssistantService.cs; src/FitEdu.Application/Common/ AssistantChunkCache.cs, AssistantChunker.cs, AssistantIndexVersion.cs, AssistantOptions.cs, AssistantRuntimeState.cs, EmbeddingCodec.cs; src/FitEdu.Application/DTOs/Assistant/ AssistantDtos.cs; src/FitEdu.Domain/Domain/Entities/ AssistantContentChunk.cs; src/FitEdu.Domain/Domain/Enums/ AssistantSourceType.cs; src/FitEdu.Web/Consumers/ AssistantConsumer.cs, IAssistantConsumer.cs; src/FitEdu.Web/Controllers/ AdminAssistantController.cs, AssistantController.cs; src/FitEdu.Web/Services/ AssistantHealthCheck.cs, AssistantIndexSignal.cs, AssistantIndexer.cs, OllamaBootstrapService.cs, OllamaChatSettings.cs
- Tests: AssistantChunkerTests, AssistantIndexingServiceTests, AssistantRetrievalServiceTests, AssistantServiceTests, AssistantToolsTests, AssistantControllerTests, AssistantHealthCheckTests, AssistantLiveSmokeTests, OllamaChatSettingsTests

### FE-PIECE-14 (order 352): Certificates: PDF generation, verification, download and pages

#### CERT-1: Certificates: PDF generation, verification, download

- Purpose: Issues certificates on course completion, renders QuestPDF per language, serves downloads and public verification.
- Layer: Infrastructure + Web API + Domain; risk class: data; task: FE-PIECE-14
- Public surface: API /api/certificates/*
- Lines: 643 production, 584 test; 13 files
- Source files: src/FitEdu.Application/ApiInterfaces/ ICertificateService.cs; src/FitEdu.Application/DTOs/Certificates/ CertificateDtos.cs; src/FitEdu.Application/Mappings/ CertificateMappings.cs; src/FitEdu.Domain/Domain/Entities/ Certificate.cs; src/FitEdu.Domain/Domain/Enums/ CertificateStatus.cs; src/FitEdu.Infrastructure/ApiServices/ CertificateService.cs; src/FitEdu.Web/Consumers/ CertificateConsumer.cs, ICertificateConsumer.cs; src/FitEdu.Web/Controllers/ CertificatesController.cs; src/FitEdu.Web/wwwroot/js/ cert-interop.js
- Tests: CertificateServiceTests, CertificateDownloadTests, CertificatesIntegrationTests

#### CERT-2: Certificate pages

- Purpose: Member certificate list and public verification page.
- Layer: Web UI; risk class: data; task: FE-PIECE-14
- Public surface: @page /my-certificates, /certificate/{VerificationId}
- Lines: 356 production, 125 test, 326 data, 217 generated; 10 files
- Source files: src/FitEdu.Shared/Resources/ CertificateRes.Designer.cs, CertificateRes.el.resx, CertificateRes.resx; src/FitEdu.Web/Pages/ MyCertificates.razor, MyCertificates.razor.cs, MyCertificates.razor.css, VerifyCertificate.razor, VerifyCertificate.razor.cs, VerifyCertificate.razor.css; tests/FitEdu.Web.Tests/ MemberPagesTests.cs
- Tests: MemberPagesTests (MyCertificates_*; moved here from FE-PIECE-18, also renders the Notifications and Search pages); read-only related: RemainingPagesTests.VerifyCertificate_* (FE-PIECE-28) renders the VerifyCertificate page

### FE-PIECE-15 (order 353): Startup, configuration, logging and health

#### START-1: Program, startup validation, configuration, env loading, boot seeding

- Purpose: Composition root, config validation, .env loader, auto-migrate and bootstrap seeding, settings files.
- Layer: Web (cross-cutting); risk class: ops; task: FE-PIECE-15
- Public surface: Program.cs, appsettings*.json
- Lines: 475 production, 127 test; 10 files
- Source files: / .env.template; src/FitEdu.Web/ Program.cs, appsettings.Development.json, appsettings.json; src/FitEdu.Web/Properties/ launchSettings.json; src/FitEdu.Web/Startup/ DatabaseSeedingExtensions.cs, EnvFileLoader.cs, StartupConfigValidation.cs, StartupLog.cs
- Tests: StartupConfigValidationTests

#### START-2: File logging, error digest, health checks, graceful shutdown

- Purpose: File logger provider, error digest service, database health check, shutdown notifier.
- Layer: Web (cross-cutting); risk class: ops; task: FE-PIECE-15
- Public surface: ILoggerProvider, health checks
- Lines: 230 production, 0 test; 6 files
- Source files: src/FitEdu.Web/Logging/ FileLogger.cs, FileLoggerExtensions.cs, FileLoggerProvider.cs; src/FitEdu.Web/Services/ DatabaseHealthCheck.cs, GracefulShutdownNotifier.cs, LogErrorDigestService.cs
- Tests: none dedicated

### FE-PIECE-16 (order 356): Courses: catalog, enrollment and progress (services and API)

#### CRS-1: Courses: catalog, enrollment, progress (services/API)

- Purpose: Published course listing and detail, enrollment with plan limits, lesson completion and progress.
- Layer: Application + Web API + Domain; risk class: high-traffic; task: FE-PIECE-16
- Public surface: API /api/courses/* (reviews endpoints live in the same controller)
- Lines: 879 production, 955 test; 25 files
- Source files: src/FitEdu.Application/ApiInterfaces/ ICourseService.cs; src/FitEdu.Application/ApiServices/ CourseService.cs; src/FitEdu.Application/DTOs/Courses/ CourseDetailDtos.cs, CourseListItemDto.cs, EnrollmentResultDtos.cs, LessonDetailDto.cs; src/FitEdu.Application/Mappings/ CourseContentMappings.cs; src/FitEdu.Domain/Domain/Entities/ Course.cs, Enrollment.cs, Lesson.cs, LessonCompletion.cs, LessonExercise.cs, Module.cs; src/FitEdu.Domain/Domain/Enums/ ContentType.cs, CourseLevel.cs, EnrollmentStatus.cs, FitnessGoal.cs; src/FitEdu.Domain/Extensions/ CourseSearchExtensions.cs; src/FitEdu.Web/Consumers/ CourseConsumer.cs, ICourseConsumer.cs; src/FitEdu.Web/Controllers/ CoursesController.cs
- Tests: CourseServiceTests, CourseSearchExtensionsTests, CoursesAnonymousTests, CoursesIntegrationTests

### FE-PIECE-17 (order 357): Landing page and member dashboard

#### LAND-1: Landing page and member dashboard

- Purpose: Anonymous marketing home (hero, stats, blog, stories) and the signed-in dashboard (next lesson, stats, recommendations).
- Layer: Application + Web UI; risk class: high-traffic; task: FE-PIECE-17
- Public surface: @page /; API /api/landing
- Lines: 1,279 production, 556 test, 548 data, 387 generated; 16 files
- Source files: src/FitEdu.Application/ApiInterfaces/ ILandingService.cs; src/FitEdu.Application/ApiServices/ LandingService.cs; src/FitEdu.Application/DTOs/Landing/ LandingOverviewDto.cs; src/FitEdu.Shared/Resources/ HomeRes.Designer.cs, HomeRes.el.resx, HomeRes.resx; src/FitEdu.Web/Consumers/ ILandingConsumer.cs, LandingConsumer.cs; src/FitEdu.Web/Controllers/ LandingController.cs; src/FitEdu.Web/Pages/ Home.razor, Home.razor.cs, Home.razor.css
- Tests: LandingServiceTests, HomeDashboardTests, HomeLandingTests, LandingControllerTests

### FE-PIECE-18 (order 358): Notifications: service, hub, bell and page

#### NOTIF-1: Notifications: service, API, hub, bell, page

- Purpose: In-app notifications created by features, pushed over SignalR, listed in the bell and /notifications.
- Layer: Application + Web + UI; risk class: high-traffic; task: FE-PIECE-18
- Public surface: API /api/notifications/*; hub /hubs/notifications; @page /notifications
- Lines: 1,022 production, 457 test, 320 data, 197 generated; 32 files
- Source files: src/FitEdu.Application/ApiInterfaces/ INotificationDispatcher.cs, INotificationService.cs; src/FitEdu.Application/ApiServices/ NotificationService.cs; src/FitEdu.Application/DTOs/ NotificationDtos.cs; src/FitEdu.Application/Mappings/ NotificationMappings.cs; src/FitEdu.Domain/Domain/Entities/ Notification.cs; src/FitEdu.Domain/Domain/Enums/ NotificationType.cs; src/FitEdu.Domain/Extensions/ NotificationSearchExtensions.cs; src/FitEdu.Shared/Resources/ NotificationRes.Designer.cs, NotificationRes.el.resx, NotificationRes.resx; src/FitEdu.Web/Consumers/ INotificationConsumer.cs, NotificationConsumer.cs; src/FitEdu.Web/Controllers/ NotificationsController.cs; src/FitEdu.Web/Extensions/ RelativeTimeFormatter.cs; src/FitEdu.Web/Hubs/ NotificationHub.cs; src/FitEdu.Web/Layout/ NotificationBell.razor, NotificationBell.razor.cs, NotificationBell.razor.css; src/FitEdu.Web/Pages/ Notifications.razor, Notifications.razor.cs, Notifications.razor.css; src/FitEdu.Web/Services/ AvatarChangedNotifier.cs, NotificationConnectionTracker.cs, NotificationDispatcher.cs, NotificationMessageFormatter.cs
- Tests: NotificationServiceTests, NotificationSearchExtensionsTests, NotificationHubTests, NotificationMessageFormatterTests, NotificationsControllerTests, RelativeTimeFormatterTests; read-only related: MemberPagesTests.Notifications_* (owned by FE-PIECE-14)

### FE-PIECE-19 (order 359): Scheduled live sessions (member and admin)

#### SESS-1: Scheduled live sessions (member and admin)

- Purpose: Live classes: schedule, register/cancel, start monitor, member and admin pages.
- Layer: Application + Web + UI; risk class: high-traffic; task: FE-PIECE-19
- Public surface: API /api/sessions/*, /api/admin/sessions/*; @page /sessions, /admin/sessions
- Lines: 1,309 production, 582 test, 404 data, 181 generated; 29 files
- Source files: src/FitEdu.Application/ApiInterfaces/ IScheduledSessionService.cs; src/FitEdu.Application/ApiServices/ ScheduledSessionService.cs; src/FitEdu.Application/DTOs/Sessions/ ScheduledSessionDtos.cs; src/FitEdu.Application/Mappings/ SessionMappings.cs; src/FitEdu.Domain/Domain/Entities/ ScheduledSession.cs, SessionRegistration.cs; src/FitEdu.Domain/Domain/Enums/ ScheduledSessionStatus.cs; src/FitEdu.Domain/Extensions/ ScheduledSessionSearchExtensions.cs; src/FitEdu.Shared/Resources/ SessionRes.Designer.cs, SessionRes.el.resx, SessionRes.resx; src/FitEdu.Web/Consumers/ AdminSessionConsumer.cs, IAdminSessionConsumer.cs, ISessionConsumer.cs, SessionConsumer.cs; src/FitEdu.Web/Controllers/ AdminSessionsController.cs, SessionsController.cs; src/FitEdu.Web/Extensions/ SessionLabels.cs; src/FitEdu.Web/Pages/ AdminSessions.razor, AdminSessions.razor.cs, Sessions.razor, Sessions.razor.cs, Sessions.razor.css; src/FitEdu.Web/Services/ SessionStartMonitor.cs
- Tests: ScheduledSessionServiceTests, ScheduledSessionSearchExtensionsTests, AdminSessionsControllerTests, SessionsControllerTests, SessionsPageTests

### FE-PIECE-20 (order 360): Learning paths: services, API and seed content

#### PATH-1: Learning paths: services, API, seed

- Purpose: Ordered programmes of courses (member browse, admin CRUD) with seed content.
- Layer: Application + Web API + Domain; risk class: high-traffic; task: FE-PIECE-20
- Public surface: API /api/paths/*, /api/admin/paths/*
- Lines: 721 production, 499 test, 66 data; 20 files
- Source files: src/FitEdu.Application/ApiInterfaces/ ILearningPathService.cs; src/FitEdu.Application/ApiServices/ LearningPathService.cs; src/FitEdu.Application/DTOs/Paths/ LearningPathDtos.cs; src/FitEdu.Application/DTOs/Seed/ LearningPathSeedDto.cs; src/FitEdu.Domain/Domain/Entities/ LearningPath.cs, LearningPathStep.cs; src/FitEdu.Domain/Extensions/ LearningPathSearchExtensions.cs; src/FitEdu.Infrastructure/Seeding/ LearningPathSeeder.cs; src/FitEdu.Shared/JSON/Paths/ README.md, paths.json; src/FitEdu.Web/Consumers/ AdminLearningPathConsumer.cs, IAdminLearningPathConsumer.cs, IPathConsumer.cs, PathConsumer.cs; src/FitEdu.Web/Controllers/ AdminLearningPathsController.cs, PathsController.cs
- Tests: LearningPathServiceTests, LearningPathSearchExtensionsTests, AdminLearningPathsControllerTests, PathsControllerTests

### FE-PIECE-21 (order 361): Exercise library: services and API

#### EX-1: Exercise library: services and API

- Purpose: Searchable exercise library with localized names, equipment codes and image path resolution.
- Layer: Application + Web API + Domain; risk class: high-traffic; task: FE-PIECE-21
- Public surface: API /api/exercises/*
- Lines: 469 production, 611 test; 16 files
- Source files: src/FitEdu.Application/ApiInterfaces/ IExerciseService.cs; src/FitEdu.Application/ApiServices/ ExerciseService.cs; src/FitEdu.Application/Common/ EquipmentCodeList.cs, ExerciseImagePaths.cs, ExerciseLabels.cs; src/FitEdu.Application/DTOs/Exercises/ ExerciseDtos.cs; src/FitEdu.Application/Mappings/ ExerciseMappings.cs; src/FitEdu.Domain/Domain/Entities/ Exercise.cs; src/FitEdu.Web/Consumers/ ExerciseConsumer.cs, IExerciseConsumer.cs; src/FitEdu.Web/Controllers/ ExercisesController.cs
- Tests: ExerciseImagePathsTests, ExerciseMappingsTests, ExerciseServiceTests, ExerciseLabelsTests, ExercisesControllerTests

### FE-PIECE-22 (order 362): Site search (service, API, search box, page)

#### SRCH-1: Site search

- Purpose: Cross-content search with header search box and results page.
- Layer: Application + Web + UI; risk class: high-traffic; task: FE-PIECE-22
- Public surface: API /api/search; @page /search
- Lines: 746 production, 307 test, 200 data, 97 generated; 17 files
- Source files: src/FitEdu.Application/ApiInterfaces/ ISiteSearchService.cs; src/FitEdu.Application/ApiServices/ SiteSearchService.cs; src/FitEdu.Application/DTOs/ SearchDtos.cs; src/FitEdu.Shared/Resources/ SearchRes.Designer.cs, SearchRes.el.resx, SearchRes.resx; src/FitEdu.Web/Consumers/ ISearchConsumer.cs, SearchConsumer.cs; src/FitEdu.Web/Controllers/ SearchController.cs; src/FitEdu.Web/Layout/ SiteSearchBox.razor, SiteSearchBox.razor.cs, SiteSearchBox.razor.css; src/FitEdu.Web/Pages/ Search.razor, Search.razor.cs, Search.razor.css
- Tests: SiteSearchServiceTests, SearchControllerTests; read-only related: MemberPagesTests.Search_* (owned by FE-PIECE-14)

### FE-PIECE-23 (order 354): API plumbing: OpenAPI, ServiceResult, paging and Web-to-API consumer base

#### API-1: API conventions: OpenAPI, ServiceResult, paging, ProblemDetails

- Purpose: ServiceResult to HTTP mapping, paging contracts, OpenAPI document and its realtime schemas.
- Layer: Web + Application (cross-cutting); risk class: cosmetic; task: FE-PIECE-23
- Public surface: /openapi/v1.json
- Lines: 493 production, 172 test; 11 files
- Source files: src/FitEdu.Application/Common/ PagingParams.cs, ServiceResult.cs; src/FitEdu.Application/DTOs/ ApiResponseDtos.cs, PagedResult.cs; src/FitEdu.Web/Extensions/ QueryValues.cs, ServiceResultExtensions.cs; src/FitEdu.Web/OpenApi/ OpenApiExtensions.cs
- Tests: PagedResultTests, PagingParamsTests, ServiceResultTests, OpenApiDocumentTests

#### API-2: Web-to-API consumer infrastructure

- Purpose: ApiClientBase, lookup, SSR loopback handler, bearer-token and Accept-Language handlers used by every consumer.
- Layer: Web (cross-cutting); risk class: cosmetic; task: FE-PIECE-23
- Public surface: HttpClient pipeline
- Lines: 179 production, 449 test; 8 files
- Source files: src/FitEdu.Web/Consumers/ ApiClientBase.cs, ApiLookup.cs; src/FitEdu.Web/Services/ AcceptLanguageHandler.cs, ApiTokenProvider.cs, SsrApiHandler.cs
- Tests: AcceptLanguageHandlerTests, ApiClientResilienceTests, ConsumerTests

### FE-PIECE-24 (order 355): Localization EN/EL infrastructure and shared resources

#### L10N-1: Localization EN/EL infrastructure and shared resources

- Purpose: Culture switching, hub language, content-language helpers and the Global/Admin/Error/Success resource families (resx + .el.resx + Designer.cs).
- Layer: Shared + cross-cutting; risk class: cosmetic; task: FE-PIECE-24
- Public surface: GlobalRes, AdminRes, ErrorMessagesRes, SuccessMessagesRes
- Lines: 148 production, 258 test, 3,341 data, 2,518 generated; 26 files
- Source files: src/FitEdu.Application/Common/ Localized.cs, ResourceFormat.cs; src/FitEdu.Domain/Identity/ UserLanguage.cs; src/FitEdu.Shared/Resources/ AdminRes.Designer.cs, AdminRes.el.resx, AdminRes.resx, GlobalRes.Designer.cs, GlobalRes.el.resx, GlobalRes.resx; src/FitEdu.Shared/Resources/Messages/ ErrorMessagesRes.Designer.cs, ErrorMessagesRes.el.resx, ErrorMessagesRes.resx, SuccessMessagesRes.Designer.cs, SuccessMessagesRes.el.resx, SuccessMessagesRes.resx; src/FitEdu.Web/Extensions/ AdminText.cs, ContentLanguageText.cs; src/FitEdu.Web/Layout/ CultureSelector.razor, CultureSelector.razor.cs, CultureSelector.razor.css; src/FitEdu.Web/Services/ HubConnectionLanguage.cs
- Tests: LocalizedTests, UserLanguageTests, AdminLabelsTests, AdminTextTests, HubConnectionLanguageTests

### FE-PIECE-25 (order 363): Course catalog UI (list, filters, cards)

#### CRSUI-1: Course catalog UI: list, filters, cards

- Purpose: Public course listing with category/goal/level filters and course cards.
- Layer: Web UI; risk class: high-traffic; task: FE-PIECE-25
- Public surface: @page /courses
- Lines: 1,203 production, 673 test, 576 data, 442 generated; 17 files
- Source files: src/FitEdu.Shared/Resources/ CourseRes.Designer.cs, CourseRes.el.resx, CourseRes.resx; src/FitEdu.Web/Extensions/ CourseLabels.cs; src/FitEdu.Web/Pages/ Courses.razor, Courses.razor.cs, Courses.razor.css; src/FitEdu.Web/Shared/Components/Cards/ CourseCard.razor, CourseCard.razor.css; src/FitEdu.Web/Shared/Components/Data/ CategoryFilterBar.razor, CategoryFilterBar.razor.css; src/FitEdu.Web/Shared/Components/Fitness/ CourseCover.razor, CourseCover.razor.css, LevelBadge.razor
- Tests: CardComponentTests, CourseLabelsTests, CoursesPageTests

### FE-PIECE-26 (order 364): Course detail page

#### CRSUI-2: Course detail page

- Purpose: Course overview, syllabus, enrollment, reviews and SEO.
- Layer: Web UI; risk class: high-traffic; task: FE-PIECE-26
- Public surface: @page /courses/{CourseId:guid}
- Lines: 1,241 production, 491 test; 6 files
- Source files: src/FitEdu.Web/Pages/ CourseDetail.razor, CourseDetail.razor.cs, CourseDetail.razor.css
- Tests: CourseDetailPageTests, CourseSeoTests, PageStatusCodeTests

### FE-PIECE-27 (order 365): Lesson viewer and Markdown rendering

#### LESSON-1: Lesson viewer and Markdown rendering

- Purpose: Lesson player: Markdown/HTML content, exercises, completion.
- Layer: Web UI; risk class: high-traffic; task: FE-PIECE-27
- Public surface: @page /lessons/{LessonId:guid}
- Lines: 1,079 production, 501 test, 354 data, 257 generated; 9 files
- Source files: src/FitEdu.Shared/Resources/ LessonRes.Designer.cs, LessonRes.el.resx, LessonRes.resx; src/FitEdu.Web/Extensions/ LessonMarkdown.cs; src/FitEdu.Web/Pages/ LessonViewer.razor, LessonViewer.razor.cs, LessonViewer.razor.css
- Tests: LessonMarkdownTests, LessonViewerTests

### FE-PIECE-28 (order 366): App shell: layout, navigation, routing and error pages

#### SHELL-1: App shell: layout, navigation, routing, error pages

- Purpose: MainLayout, top nav, bottom nav, avatar menu, footer, routing, not-found/disabled pages, prerender status.
- Layer: Web UI; risk class: high-traffic; task: FE-PIECE-28
- Public surface: @page /not-found, /disabled; all routes
- Lines: 1,254 production, 528 test, 336 data, 207 generated; 32 files
- Source files: src/FitEdu.Shared/Resources/ NavMenuRes.Designer.cs, NavMenuRes.el.resx, NavMenuRes.resx; src/FitEdu.Web/ App.razor, Routes.razor, _Imports.razor; src/FitEdu.Web/Extensions/ AuthenticationStateExtensions.cs, PrerenderStatus.cs; src/FitEdu.Web/Layout/ (16 files); src/FitEdu.Web/Pages/ Disabled.razor, NotFound.razor; src/FitEdu.Web/Shared/Components/Layout/ SiteFooter.razor, SiteFooter.razor.css
- Tests: CircuitStartSizeTests, NavigationComponentTests, PrerenderStatusTests, RemainingPagesTests

### FE-PIECE-29 (order 367): Chat UI

#### CHAT-2: Chat UI

- Purpose: Conversation list, message pane, user picker, presence dots.
- Layer: Web UI; risk class: privacy/realtime; task: FE-PIECE-29
- Public surface: @page /chat
- Lines: 1,179 production, 120 test, 216 data, 142 generated; 18 files
- Source files: src/FitEdu.Shared/Resources/ ChatRes.Designer.cs, ChatRes.el.resx, ChatRes.resx; src/FitEdu.Web/Pages/ Chat.razor, Chat.razor.cs, Chat.razor.css; src/FitEdu.Web/Shared/Components/Chat/ ConversationSidebar.razor, ConversationSidebar.razor.css, MessagePane.razor, MessagePane.razor.cs, MessagePane.razor.css, UserPickerModal.razor, UserPickerModal.razor.cs, UserPickerModal.razor.css; src/FitEdu.Web/Shared/Components/Data/ PresenceIndicator.razor, PresenceIndicator.razor.css; src/FitEdu.Web/wwwroot/js/ chat-interop.js
- Tests: ChatComponentTests

### FE-PIECE-30 (order 368): Call UI and WebRTC interop

#### CALL-3: Call UI and WebRTC interop

- Purpose: Call overlay, active call view, controls, tiles, incoming toast, user picker, webrtc-interop.js.
- Layer: Web UI + JS; risk class: privacy/realtime; task: FE-PIECE-30
- Public surface: components in MainLayout
- Lines: 973 production, 0 test, 270 data, 187 generated; 19 files
- Source files: src/FitEdu.Shared/Resources/ CallRes.Designer.cs, CallRes.el.resx, CallRes.resx; src/FitEdu.Web/Shared/Components/Call/ (15 files); src/FitEdu.Web/wwwroot/js/ webrtc-interop.js
- Tests: none dedicated

### FE-PIECE-31 (order 369): AI coach widget UI

#### AI-2: AI coach widget UI

- Purpose: Floating chat widget and message renderer for the coach.
- Layer: Web UI; risk class: high-traffic; task: FE-PIECE-31
- Public surface: component in MainLayout
- Lines: 450 production, 148 test, 180 data, 112 generated; 11 files
- Source files: src/FitEdu.Shared/Resources/ AssistantRes.Designer.cs, AssistantRes.el.resx, AssistantRes.resx; src/FitEdu.Web/Shared/Components/Assistant/ AssistantMessage.razor, AssistantMessage.razor.cs, AssistantMessage.razor.css, AssistantWidget.razor, AssistantWidget.razor.cs, AssistantWidget.razor.css
- Tests: AssistantMessageTests, AssistantWidgetTests

### FE-PIECE-32 (order 370): Assessment pages (catalog, form, history)

#### ASM-3: Assessment pages: catalog, form, history

- Purpose: Student assessment catalog, dynamic form from JSON schema, history.
- Layer: Web UI; risk class: data/privacy; task: FE-PIECE-32
- Public surface: @page /assessments, /assessments/{AssessmentId:guid}, /assessments/mine
- Lines: 1,533 production, 216 test, 426 data, 317 generated; 16 files
- Source files: src/FitEdu.Shared/Resources/ AssessmentRes.Designer.cs, AssessmentRes.el.resx, AssessmentRes.resx; src/FitEdu.Web/Pages/ AssessmentForm.razor, AssessmentForm.razor.cs, AssessmentForm.razor.css, AssessmentHistory.razor, AssessmentHistory.razor.cs, AssessmentHistory.razor.css, Assessments.razor, Assessments.razor.cs, Assessments.razor.css; src/FitEdu.Web/Shared/Components/Cards/ AssessmentCard.razor, AssessmentCard.razor.css
- Tests: AssessmentFormTests, AssessmentsPageTests

### FE-PIECE-33 (order 371): Learning path pages (member and admin)

#### PATH-2: Learning path pages (member and admin)

- Purpose: Browse paths, path detail, admin list and editor.
- Layer: Web UI; risk class: high-traffic; task: FE-PIECE-33
- Public surface: @page /paths, /paths/{Id:guid}, /admin/paths, /admin/paths/new, /admin/paths/{Id:guid}
- Lines: 1,124 production, 194 test, 476 data, 209 generated; 17 files
- Source files: src/FitEdu.Shared/Resources/ PathRes.Designer.cs, PathRes.el.resx, PathRes.resx; src/FitEdu.Web/Pages/ AdminLearningPathEditor.razor, AdminLearningPathEditor.razor.cs, AdminLearningPathEditor.razor.css, AdminLearningPaths.razor, AdminLearningPaths.razor.cs, PathDetail.razor, PathDetail.razor.cs, PathDetail.razor.css, Paths.razor, Paths.razor.cs, Paths.razor.css; src/FitEdu.Web/Shared/Components/Cards/ PathCard.razor, PathCard.razor.css
- Tests: PathPagesTests

### FE-PIECE-34 (order 372): Exercise pages and components

#### EX-2: Exercise pages and components

- Purpose: Library list/detail and the exercise card/media/credit/chips components.
- Layer: Web UI; risk class: high-traffic; task: FE-PIECE-34
- Public surface: @page /exercises, /exercises/{Slug}
- Lines: 1,575 production, 750 test, 626 data, 452 generated; 19 files
- Source files: src/FitEdu.Shared/Resources/ ExerciseRes.Designer.cs, ExerciseRes.el.resx, ExerciseRes.resx; src/FitEdu.Web/Pages/ ExerciseDetail.razor, ExerciseDetail.razor.cs, ExerciseDetail.razor.css, Exercises.razor, Exercises.razor.cs, Exercises.razor.css; src/FitEdu.Web/Shared/Components/Fitness/ ExerciseCard.razor, ExerciseCard.razor.css, ExerciseMedia.razor, ExerciseMedia.razor.css, ExerciseSourceCredit.razor, ExerciseSourceCredit.razor.css, MuscleChips.razor, MuscleChips.razor.css
- Tests: ExercisePagesTests, FitnessComponentTests

### FE-PIECE-35 (order 373): Blog: services, API and seed

#### BLOG-1: Blog: services, API, seed

- Purpose: Blog articles with tags, cover images, public and admin APIs, seed articles.
- Layer: Application + Web API + Domain; risk class: high-traffic; task: FE-PIECE-35
- Public surface: API /api/blog/*, /api/admin/blog/*
- Lines: 984 production, 297 test; 25 files
- Source files: src/FitEdu.Application/ApiInterfaces/ IBlogArticleService.cs; src/FitEdu.Application/ApiServices/ BlogArticleService.cs; src/FitEdu.Application/Common/ SlugHelper.cs; src/FitEdu.Application/DTOs/Blog/ AdminBlogArticleDto.cs, BlogArticleDto.cs, BlogArticleSummaryDto.cs, BlogSeedData.cs, SaveBlogArticleRequest.cs; src/FitEdu.Domain/Domain/Entities/ BlogArticle.cs; src/FitEdu.Domain/Extensions/ BlogArticleSearchExtensions.cs; src/FitEdu.Infrastructure/Seeding/ BlogArticleSeeder.cs; src/FitEdu.Web/Consumers/ AdminBlogConsumer.cs, BlogConsumer.cs, IAdminBlogConsumer.cs, IBlogConsumer.cs; src/FitEdu.Web/Controllers/ AdminBlogController.cs, BlogController.cs; src/FitEdu.Web/wwwroot/images/blog/ five-minute-warm-up-routine.webp, how-much-protein-do-you-need.webp, progressive-overload-explained.webp, sleep-is-your-best-recovery-tool.webp
- Tests: BlogArticleServiceTests, SlugHelperTests, BlogArticleSearchExtensionsTests, BlogIntegrationTests

### FE-PIECE-36 (order 374): Blog pages (public and admin editor)

#### BLOG-2: Blog pages (public and admin editor)

- Purpose: Blog list, article page, admin list and Quill editor.
- Layer: Web UI; risk class: high-traffic; task: FE-PIECE-36
- Public surface: @page /blog, /blog/{Slug}, /admin/blog, /admin/blog/new, /admin/blog/{Id:guid}
- Lines: 1,202 production, 155 test; 16 files
- Source files: src/FitEdu.Web/Extensions/ BlogTagLabels.cs; src/FitEdu.Web/Pages/ AdminBlog.razor, AdminBlog.razor.cs, AdminBlogEditor.razor, AdminBlogEditor.razor.cs, AdminBlogEditor.razor.css, Blog.razor, Blog.razor.cs, Blog.razor.css, BlogArticle.razor, BlogArticle.razor.cs, BlogArticle.razor.css; src/FitEdu.Web/Shared/Components/Cards/ BlogCard.razor, BlogCard.razor.css
- Tests: BlogPagesTests, BlogTagLabelsTests

### FE-PIECE-37 (order 375): Course authoring: admin services, API and seed content

#### CRSA-1: Course authoring: admin services/API

- Purpose: Admin CRUD for courses, modules, lessons and lesson exercises.
- Layer: Application + Web API; risk class: admin; task: FE-PIECE-37
- Public surface: API /api/admin/courses/*, /api/admin/modules/*, /api/admin/lessons/*
- Lines: 807 production, 778 test; 13 files
- Source files: src/FitEdu.Application/ApiInterfaces/ IAdminCourseService.cs; src/FitEdu.Application/ApiServices/ AdminCourseService.cs; src/FitEdu.Web/Consumers/ AdminCourseConsumer.cs, AdminLessonConsumer.cs, AdminModuleConsumer.cs, IAdminCourseConsumer.cs, IAdminLessonConsumer.cs, IAdminModuleConsumer.cs; src/FitEdu.Web/Controllers/ AdminCoursesController.cs, AdminLessonsController.cs, AdminModulesController.cs
- Tests: AdminCourseServiceTests, AdminLessonExercisesIntegrationTests

#### CRSA-2: Course content seed (20 JSON courses)

- Purpose: CourseSeeder and the 20 course JSON files.
- Layer: Content; risk class: data; task: FE-PIECE-37
- Public surface: seed on startup
- Lines: 299 production, 0 test, 5,083 data; 24 files
- Source files: src/FitEdu.Application/DTOs/Seed/ CourseSeedDtos.cs; src/FitEdu.Infrastructure/Seeding/ CategorySeedHelper.cs, CourseSeeder.cs, CourseTitleLookup.cs; src/FitEdu.Shared/JSON/Courses/ (20 files)
- Tests: none dedicated

### FE-PIECE-38 (order 376): Course authoring UI (admin courses, lessons, modals)

#### CRSA-3: Course authoring UI

- Purpose: Admin course list, course editor, lesson editor and modals.
- Layer: Web UI; risk class: admin; task: FE-PIECE-38
- Public surface: @page /admin/courses, /admin/courses/new, /admin/courses/{CourseId:guid}, /admin/lessons/{ModuleId:guid}
- Lines: 2,004 production, 484 test; 17 files
- Source files: src/FitEdu.Web/Pages/ AdminCourseEdit.razor, AdminCourseEdit.razor.cs, AdminCourseEdit.razor.css, AdminCourses.razor, AdminCourses.razor.cs, AdminCourses.razor.css, AdminLessonEdit.razor, AdminLessonEdit.razor.cs, AdminLessonEdit.razor.css; src/FitEdu.Web/Shared/Components/Forms/ LessonEditorModal.razor, LessonEditorModal.razor.cs, LessonEditorModal.razor.css, ModuleEditorModal.razor, ModuleEditorModal.razor.cs
- Tests: AdminCourseEditTests, AdminCoursesPageTests, LessonEditorModalTests; read-only related: RemainingPagesTests.AdminCourseEditLabelTests (FE-PIECE-28) renders AdminCourseEdit

### FE-PIECE-39 (order 377): Admin assessment pages

#### ASM-4: Admin assessment pages

- Purpose: Admin assessment list, editor and submissions.
- Layer: Web UI; risk class: admin; task: FE-PIECE-39
- Public surface: @page /admin/assessments, /admin/assessments/new, /admin/assessments/{AssessmentId:guid}/edit, /admin/assessments/{AssessmentId:guid}/submissions
- Lines: 944 production, 62 test; 8 files
- Source files: src/FitEdu.Web/Pages/ AdminAssessmentEdit.razor, AdminAssessmentEdit.razor.cs, AdminAssessmentEdit.razor.css, AdminAssessmentSubmissions.razor, AdminAssessmentSubmissions.razor.cs, AdminAssessments.razor, AdminAssessments.razor.cs
- Tests: AdminAssessmentEditTests

### FE-PIECE-40 (order 378): Testimonials (public and admin)

#### TEST-1: Testimonials (public and admin)

- Purpose: Member stories shown on the landing page; admin list and editor.
- Layer: Application + Web + UI; risk class: admin; task: FE-PIECE-40
- Public surface: API /api/testimonials/*, /api/admin/testimonials/*; @page /admin/testimonials(/new|/{Id})
- Lines: 1,213 production, 403 test; 24 files
- Source files: src/FitEdu.Application/ApiInterfaces/ ITestimonialService.cs; src/FitEdu.Application/ApiServices/ TestimonialService.cs; src/FitEdu.Application/DTOs/Testimonials/ AdminTestimonialDto.cs, SaveTestimonialRequest.cs, TestimonialDto.cs; src/FitEdu.Domain/Domain/Entities/ Testimonial.cs; src/FitEdu.Domain/Extensions/ TestimonialSearchExtensions.cs; src/FitEdu.Web/Consumers/ AdminTestimonialConsumer.cs, IAdminTestimonialConsumer.cs, ITestimonialConsumer.cs, TestimonialConsumer.cs; src/FitEdu.Web/Controllers/ AdminTestimonialsController.cs, TestimonialsController.cs; src/FitEdu.Web/Pages/ AdminTestimonialEditor.razor, AdminTestimonialEditor.razor.cs, AdminTestimonialEditor.razor.css, AdminTestimonials.razor, AdminTestimonials.razor.cs; src/FitEdu.Web/Shared/Components/Cards/ TestimonialCard.razor, TestimonialCard.razor.css
- Tests: TestimonialServiceTests, TestimonialSearchExtensionsTests, AdminTestimonialEditorTests, TestimonialsIntegrationTests

### FE-PIECE-41 (order 379): Categories (public and admin)

#### CAT-1: Categories (public and admin)

- Purpose: Course categories with icons; admin CRUD page.
- Layer: Application + Web + UI; risk class: admin; task: FE-PIECE-41
- Public surface: API /api/categories, /api/admin/categories/*; @page /admin/categories
- Lines: 675 production, 432 test, 246 data, 167 generated; 24 files
- Source files: src/FitEdu.Application/ApiInterfaces/ IAdminCategoryService.cs, ICategoryService.cs; src/FitEdu.Application/ApiServices/ AdminCategoryService.cs, CategoryService.cs; src/FitEdu.Application/DTOs/Categories/ CategoryDtos.cs; src/FitEdu.Application/Mappings/ CategoryMappings.cs; src/FitEdu.Domain/Domain/Entities/ Category.cs; src/FitEdu.Domain/Extensions/ CategorySearchExtensions.cs; src/FitEdu.Shared/Resources/ CategoryRes.Designer.cs, CategoryRes.el.resx, CategoryRes.resx; src/FitEdu.Web/Consumers/ AdminCategoryConsumer.cs, CategoryConsumer.cs, IAdminCategoryConsumer.cs, ICategoryConsumer.cs; src/FitEdu.Web/Controllers/ AdminCategoriesController.cs, CategoriesController.cs; src/FitEdu.Web/Extensions/ CategoryIcons.cs; src/FitEdu.Web/Pages/ AdminCategories.razor, AdminCategories.razor.cs
- Tests: AdminCategoryServiceTests, CategoryServiceTests, CategorySearchExtensionsTests, AdminCategoriesPageTests

### FE-PIECE-42 (order 380): Course reviews and moderation

#### REV-1: Course reviews and moderation

- Purpose: Star reviews on courses, moderation list for admins.
- Layer: Application + Web + UI; risk class: admin; task: FE-PIECE-42
- Public surface: API /api/courses/{id}/reviews, /api/admin/course-reviews/*; @page /admin/course-reviews
- Lines: 517 production, 526 test, 320 data, 131 generated; 27 files
- Source files: src/FitEdu.Application/ApiInterfaces/ ICourseReviewService.cs; src/FitEdu.Application/ApiServices/ CourseReviewService.cs; src/FitEdu.Application/DTOs/Reviews/ AdminCourseReviewDto.cs, CourseReviewDto.cs, CourseReviewsResponseDto.cs, SaveCourseReviewRequest.cs; src/FitEdu.Application/Mappings/ ReviewMappings.cs; src/FitEdu.Domain/Domain/Entities/ CourseReview.cs; src/FitEdu.Domain/Domain/Enums/ ReviewStatus.cs; src/FitEdu.Domain/Extensions/ CourseReviewSearchExtensions.cs; src/FitEdu.Shared/Resources/ ReviewRes.Designer.cs, ReviewRes.el.resx, ReviewRes.resx; src/FitEdu.Web/Consumers/ AdminCourseReviewConsumer.cs, IAdminCourseReviewConsumer.cs; src/FitEdu.Web/Controllers/ AdminCourseReviewsController.cs; src/FitEdu.Web/Extensions/ ReviewLabels.cs; src/FitEdu.Web/Pages/ AdminCourseReviews.razor, AdminCourseReviews.razor.cs, AdminCourseReviews.razor.css; src/FitEdu.Web/Shared/Components/Data/ StarRating.razor, StarRating.razor.css
- Tests: CourseReviewServiceTests, CourseReviewSearchExtensionsTests, AdminCourseReviewsControllerTests, CoursesControllerReviewsTests, ReviewLabelsTests

### FE-PIECE-43 (order 381): Demo data seeding and seed test suite

#### SEED-1: Demo data seeding and seed test suite

- Purpose: Showcase testimonials/live classes, student and bulk-student seeders, seed integrity tests.
- Layer: Infrastructure + Content; risk class: cosmetic; task: FE-PIECE-43
- Public surface: seed on startup (Development)
- Lines: 480 production, 2,193 test, 124 data; 15 files
- Source files: src/FitEdu.Application/DTOs/Seed/ ShowcaseSeedDtos.cs, StudentSeedDto.cs; src/FitEdu.Infrastructure/Seeding/ BulkStudentSeeder.cs, BulkStudentSeedingService.cs, SeedContentException.cs, ShowcaseSeeder.cs, StudentSeeder.cs; src/FitEdu.Shared/JSON/Showcase/ README.md, live-classes.json, testimonials.json; src/FitEdu.Shared/JSON/Students/ students.json
- Tests: RealSeedJsonSeedingTests, SeedContentIntegrityTests, SeedJsonFiles, SeederTests

### FE-PIECE-44 (order 382): Exercise content, 1,746 images and asset manifest

#### EX-3: Exercise content, images and asset manifest

- Purpose: ExerciseSeeder, EN/EL exercise JSON and 1,746 exercise images.
- Layer: Content; risk class: cosmetic; task: FE-PIECE-44
- Public surface: seed + static files /images/exercises
- Lines: 226 production, 81 test, 31,574 data; 1753 files
- Source files: src/FitEdu.Application/DTOs/Seed/ ExerciseSeedDtos.cs; src/FitEdu.Infrastructure/Seeding/ ExerciseSeeder.cs; src/FitEdu.Shared/JSON/Exercises/ README.md, exercises.el.json, exercises.json; src/FitEdu.Shared/JSON/Exercises/el/ .gitkeep; src/FitEdu.Web/wwwroot/images/exercises/3-4-sit-up/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/90-90-hamstring/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/ab-crunch-machine/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/ab-roller/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/adductor-groin/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/adductor/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/advanced-kettlebell-windmill/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/air-bike/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/all-fours-quad-stretch/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/alternate-hammer-curl/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/alternate-heel-touchers/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/alternate-incline-dumbbell-curl/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/alternate-leg-diagonal-bound/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/alternating-cable-shoulder-press/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/alternating-deltoid-raise/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/alternating-floor-press/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/alternating-hang-clean/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/alternating-kettlebell-press/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/alternating-kettlebell-row/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/alternating-renegade-row/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/ankle-circles/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/ankle-on-the-knee/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/anterior-tibialis-smr/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/anti-gravity-press/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/arm-circles/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/arnold-dumbbell-press/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/around-the-worlds/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/atlas-stone-trainer/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/atlas-stones/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/axle-deadlift/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/back-flyes-with-bands/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/backward-drag/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/backward-medicine-ball-throw/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/balance-board/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/ball-leg-curl/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/band-assisted-pull-up/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/band-good-morning-pull-through/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/band-good-morning/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/band-hip-adductions/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/band-pull-apart/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/band-skull-crusher/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/barbell-ab-rollout-on-knees/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/barbell-ab-rollout/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/barbell-bench-press-medium-grip/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/barbell-curl/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/barbell-curls-lying-against-an-incline/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/barbell-deadlift/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/barbell-full-squat/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/barbell-glute-bridge/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/barbell-guillotine-bench-press/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/barbell-hack-squat/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/barbell-hip-thrust/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/barbell-incline-bench-press-medium-grip/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/barbell-incline-shoulder-raise/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/barbell-lunge/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/barbell-rear-delt-row/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/barbell-rollout-from-bench/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/barbell-seated-calf-raise/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/barbell-shoulder-press/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/barbell-shrug-behind-the-back/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/barbell-shrug/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/barbell-side-bend/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/barbell-side-split-squat/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/barbell-squat-to-a-bench/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/barbell-squat/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/barbell-step-ups/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/barbell-walking-lunge/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/battling-ropes/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/bear-crawl-sled-drags/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/behind-head-chest-stretch/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/bench-dips/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/bench-jump/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/bench-press-powerlifting/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/bench-press-with-bands/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/bench-press-with-chains/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/bench-sprint/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/bent-arm-barbell-pullover/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/bent-arm-dumbbell-pullover/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/bent-knee-hip-raise/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/bent-over-barbell-row/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/bent-over-dumbbell-rear-delt-raise-with-head-on-bench/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/bent-over-low-pulley-side-lateral/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/bent-over-one-arm-long-bar-row/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/bent-over-two-arm-long-bar-row/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/bent-over-two-dumbbell-row-with-palms-in/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/bent-over-two-dumbbell-row/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/bent-press/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/bicycling-stationary/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/bicycling/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/board-press/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/body-tricep-press/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/body-up/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/bodyweight-flyes/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/bodyweight-mid-row/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/bodyweight-squat/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/bodyweight-walking-lunge/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/bosu-ball-cable-crunch-with-side-bends/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/bottoms-up-clean-from-the-hang-position/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/bottoms-up/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/box-jump-multiple-response/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/box-skip/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/box-squat-with-bands/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/box-squat-with-chains/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/box-squat/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/brachialis-smr/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/bradford-rocky-presses/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/butt-lift-bridge/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/butt-ups/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/butterfly/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/cable-chest-press/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/cable-crossover/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/cable-crunch/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/cable-deadlifts/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/cable-hammer-curls-rope-attachment/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/cable-hip-adduction/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/cable-incline-pushdown/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/cable-incline-triceps-extension/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/cable-internal-rotation/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/cable-iron-cross/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/cable-judo-flip/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/cable-lying-triceps-extension/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/cable-one-arm-tricep-extension/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/cable-preacher-curl/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/cable-rear-delt-fly/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/cable-reverse-crunch/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/cable-rope-overhead-triceps-extension/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/cable-rope-rear-delt-rows/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/cable-russian-twists/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/cable-seated-crunch/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/cable-seated-lateral-raise/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/cable-shoulder-press/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/cable-shrugs/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/cable-wrist-curl/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/calf-machine-shoulder-shrug/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/calf-press-on-the-leg-press-machine/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/calf-press/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/calf-raise-on-a-dumbbell/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/calf-raises-with-bands/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/calf-stretch-elbows-against-wall/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/calf-stretch-hands-against-wall/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/calves-smr/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/car-deadlift/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/car-drivers/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/carioca-quick-step/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/cat-stretch/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/catch-and-overhead-throw/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/chain-handle-extension/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/chain-press/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/chair-leg-extended-stretch/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/chair-lower-back-stretch/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/chair-squat/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/chair-upper-body-stretch/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/chest-and-front-of-shoulder-stretch/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/chest-push-from-3-point-stance/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/chest-push-multiple-response/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/chest-push-single-response/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/chest-push-with-run-release/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/chest-stretch-on-stability-ball/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/childs-pose/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/chin-to-chest-stretch/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/chin-up/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/circus-bell/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/clean-and-jerk/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/clean-and-press/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/clean-deadlift/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/clean-from-blocks/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/clean-pull/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/clean-shrug/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/clean/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/clock-push-up/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/close-grip-barbell-bench-press/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/close-grip-dumbbell-press/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/close-grip-ez-bar-curl-with-band/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/close-grip-ez-bar-curl/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/close-grip-ez-bar-press/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/close-grip-front-lat-pulldown/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/close-grip-push-up-off-of-a-dumbbell/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/close-grip-standing-barbell-curl/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/cocoons/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/conans-wheel/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/concentration-curls/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/cross-body-crunch/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/cross-body-hammer-curl/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/cross-over-with-bands/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/crossover-reverse-lunge/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/crucifix/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/crunch-hands-overhead/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/crunch-legs-on-exercise-ball/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/crunches/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/cuban-press/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/dancers-stretch/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/dead-bug/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/deadlift-with-bands/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/deadlift-with-chains/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/decline-barbell-bench-press/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/decline-close-grip-bench-to-skull-crusher/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/decline-crunch/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/decline-dumbbell-bench-press/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/decline-dumbbell-flyes/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/decline-dumbbell-triceps-extension/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/decline-ez-bar-triceps-extension/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/decline-oblique-crunch/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/decline-push-up/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/decline-reverse-crunch/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/decline-smith-press/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/deficit-deadlift/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/depth-jump-leap/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/dip-machine/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/dips-chest-version/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/dips-triceps-version/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/donkey-calf-raises/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/double-kettlebell-alternating-hang-clean/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/double-kettlebell-jerk/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/double-kettlebell-push-press/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/double-kettlebell-snatch/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/double-kettlebell-windmill/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/double-leg-butt-kick/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/downward-facing-balance/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/drag-curl/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/drop-push/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/dumbbell-alternate-bicep-curl/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/dumbbell-bench-press-with-neutral-grip/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/dumbbell-bench-press/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/dumbbell-bicep-curl/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/dumbbell-clean/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/dumbbell-floor-press/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/dumbbell-flyes/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/dumbbell-incline-row/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/dumbbell-incline-shoulder-raise/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/dumbbell-lunges/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/dumbbell-lying-one-arm-rear-lateral-raise/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/dumbbell-lying-pronation/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/dumbbell-lying-rear-lateral-raise/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/dumbbell-lying-supination/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/dumbbell-one-arm-shoulder-press/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/dumbbell-one-arm-triceps-extension/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/dumbbell-one-arm-upright-row/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/dumbbell-prone-incline-curl/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/dumbbell-raise/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/dumbbell-rear-lunge/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/dumbbell-scaption/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/dumbbell-seated-box-jump/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/dumbbell-seated-one-leg-calf-raise/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/dumbbell-shoulder-press/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/dumbbell-shrug/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/dumbbell-side-bend/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/dumbbell-squat-to-a-bench/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/dumbbell-squat/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/dumbbell-step-ups/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/dumbbell-tricep-extension-pronated-grip/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/dynamic-back-stretch/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/dynamic-chest-stretch/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/elbow-circles/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/elbow-to-knee/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/elbows-back/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/elevated-back-lunge/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/elevated-cable-rows/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/elliptical-trainer/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/exercise-ball-crunch/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/exercise-ball-pull-in/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/extended-range-one-arm-kettlebell-floor-press/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/external-rotation-with-band/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/external-rotation-with-cable/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/external-rotation/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/ez-bar-curl/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/ez-bar-skullcrusher/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/face-pull/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/farmers-walk/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/fast-skipping/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/finger-curls/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/flat-bench-cable-flyes/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/flat-bench-leg-pull-in/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/flat-bench-lying-leg-raise/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/flexor-incline-dumbbell-curls/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/floor-glute-ham-raise/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/floor-press-with-chains/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/floor-press/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/flutter-kicks/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/foot-smr/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/forward-drag-with-press/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/frankenstein-squat/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/freehand-jump-squat/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/frog-hops/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/frog-sit-ups/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/front-barbell-squat-to-a-bench/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/front-barbell-squat/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/front-box-jump/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/front-cable-raise/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/front-cone-hops-or-hurdle-hops/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/front-dumbbell-raise/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/front-incline-dumbbell-raise/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/front-leg-raises/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/front-plate-raise/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/front-raise-and-pullover/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/front-squat-clean-grip/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/front-squats-with-two-kettlebells/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/front-two-dumbbell-raise/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/full-range-of-motion-lat-pulldown/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/gironda-sternum-chins/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/glute-ham-raise/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/glute-kickback/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/goblet-squat/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/good-morning-off-pins/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/good-morning/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/gorilla-chin-crunch/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/groin-and-back-stretch/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/groiners/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/hack-squat/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/hammer-curls/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/hammer-grip-incline-db-bench-press/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/hamstring-smr/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/hamstring-stretch/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/handstand-push-ups/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/hang-clean-below-the-knees/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/hang-clean/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/hang-snatch-below-knees/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/hang-snatch/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/hanging-bar-good-morning/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/hanging-leg-raise/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/hanging-pike/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/heaving-snatch-balance/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/heavy-bag-thrust/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/high-cable-curls/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/hip-circles-prone/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/hip-extension-with-bands/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/hip-flexion-with-band/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/hip-lift-with-band/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/hug-a-ball/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/hug-knees-to-chest/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/hurdle-hops/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/hyperextensions-back-extensions/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/hyperextensions-with-no-hyperextension-bench/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/iliotibial-tract-smr/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/inchworm/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/incline-barbell-triceps-extension/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/incline-bench-pull/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/incline-cable-chest-press/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/incline-cable-flye/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/incline-dumbbell-bench-with-palms-facing-in/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/incline-dumbbell-curl/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/incline-dumbbell-flyes-with-a-twist/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/incline-dumbbell-flyes/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/incline-dumbbell-press/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/incline-hammer-curls/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/incline-inner-biceps-curl/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/incline-push-up-close-grip/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/incline-push-up-depth-jump/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/incline-push-up-medium/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/incline-push-up-reverse-grip/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/incline-push-up-wide/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/incline-push-up/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/intermediate-groin-stretch/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/intermediate-hip-flexor-and-quad-stretch/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/internal-rotation-with-band/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/inverted-row-with-straps/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/inverted-row/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/iron-cross/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/iron-crosses-stretch/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/isometric-chest-squeezes/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/isometric-neck-exercise-front-and-back/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/isometric-neck-exercise-sides/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/isometric-wipers/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/it-band-and-glute-stretch/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/jackknife-sit-up/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/janda-sit-up/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/jefferson-squats/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/jerk-balance/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/jerk-dip-squat/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/jm-press/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/jogging-treadmill/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/keg-load/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/kettlebell-arnold-press/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/kettlebell-dead-clean/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/kettlebell-figure-8/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/kettlebell-hang-clean/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/kettlebell-one-legged-deadlift/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/kettlebell-pass-between-the-legs/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/kettlebell-pirate-ships/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/kettlebell-pistol-squat/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/kettlebell-seated-press/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/kettlebell-seesaw-press/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/kettlebell-sumo-high-pull/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/kettlebell-thruster/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/kettlebell-turkish-get-up-lunge-style/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/kettlebell-turkish-get-up-squat-style/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/kettlebell-windmill/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/kipping-muscle-up/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/knee-across-the-body/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/knee-circles/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/knee-hip-raise-on-parallel-bars/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/knee-tuck-jump/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/kneeling-arm-drill/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/kneeling-cable-crunch-with-alternating-oblique-twists/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/kneeling-cable-triceps-extension/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/kneeling-forearm-stretch/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/kneeling-high-pulley-row/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/kneeling-hip-flexor/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/kneeling-jump-squat/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/kneeling-single-arm-high-pulley-row/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/kneeling-squat/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/landmine-180s/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/landmine-linear-jammer/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/lateral-bound/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/lateral-box-jump/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/lateral-cone-hops/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/lateral-raise-with-bands/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/latissimus-dorsi-smr/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/leg-extensions/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/leg-lift/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/leg-over-floor-press/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/leg-press/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/leg-pull-in/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/leg-up-hamstring-stretch/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/leverage-chest-press/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/leverage-deadlift/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/leverage-decline-chest-press/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/leverage-high-row/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/leverage-incline-chest-press/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/leverage-iso-row/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/leverage-shoulder-press/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/leverage-shrug/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/linear-3-part-start-technique/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/linear-acceleration-wall-drill/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/linear-depth-jump/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/log-lift/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/london-bridges/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/looking-at-ceiling/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/low-cable-crossover/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/low-cable-triceps-extension/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/low-pulley-row-to-neck/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/lower-back-curl/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/lower-back-smr/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/lunge-pass-through/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/lunge-sprint/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/lying-bent-leg-groin/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/lying-cable-curl/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/lying-cambered-barbell-row/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/lying-close-grip-bar-curl-on-high-pulley/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/lying-close-grip-barbell-triceps-extension-behind-the-head/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/lying-close-grip-barbell-triceps-press-to-chin/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/lying-crossover/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/lying-dumbbell-tricep-extension/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/lying-face-down-plate-neck-resistance/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/lying-face-up-plate-neck-resistance/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/lying-glute/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/lying-hamstring/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/lying-high-bench-barbell-curl/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/lying-leg-curls/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/lying-machine-squat/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/lying-one-arm-lateral-raise/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/lying-prone-quadriceps/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/lying-rear-delt-raise/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/lying-supine-dumbbell-curl/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/lying-t-bar-row/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/lying-triceps-press/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/machine-bench-press/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/machine-bicep-curl/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/machine-preacher-curls/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/machine-shoulder-military-press/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/machine-triceps-extension/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/medicine-ball-chest-pass/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/medicine-ball-full-twist/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/medicine-ball-scoop-throw/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/middle-back-shrug/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/middle-back-stretch/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/mixed-grip-chin/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/monster-walk/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/mountain-climbers/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/moving-claw-series/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/muscle-snatch/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/muscle-up/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/narrow-stance-hack-squats/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/narrow-stance-leg-press/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/narrow-stance-squats/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/natural-glute-ham-raise/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/neck-press/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/neck-smr/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/oblique-crunches-on-the-floor/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/oblique-crunches/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/olympic-squat/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/on-your-back-quad-stretch/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/on-your-side-quad-stretch/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/one-arm-against-wall/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/one-arm-chin-up/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/one-arm-dumbbell-bench-press/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/one-arm-dumbbell-preacher-curl/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/one-arm-dumbbell-row/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/one-arm-flat-bench-dumbbell-flye/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/one-arm-floor-press/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/one-arm-high-pulley-cable-side-bends/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/one-arm-incline-lateral-raise/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/one-arm-kettlebell-clean-and-jerk/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/one-arm-kettlebell-clean/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/one-arm-kettlebell-floor-press/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/one-arm-kettlebell-jerk/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/one-arm-kettlebell-military-press-to-the-side/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/one-arm-kettlebell-para-press/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/one-arm-kettlebell-push-press/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/one-arm-kettlebell-row/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/one-arm-kettlebell-snatch/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/one-arm-kettlebell-split-jerk/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/one-arm-kettlebell-split-snatch/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/one-arm-kettlebell-swings/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/one-arm-lat-pulldown/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/one-arm-long-bar-row/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/one-arm-medicine-ball-slam/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/one-arm-open-palm-kettlebell-clean/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/one-arm-overhead-kettlebell-squats/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/one-arm-pronated-dumbbell-triceps-extension/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/one-arm-side-deadlift/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/one-arm-side-laterals/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/one-arm-supinated-dumbbell-triceps-extension/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/one-half-locust/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/one-handed-hang/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/one-knee-to-chest/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/one-leg-barbell-squat/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/one-legged-cable-kickback/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/open-palm-kettlebell-clean/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/otis-up/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/overhead-cable-curl/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/overhead-lat/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/overhead-slam/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/overhead-squat/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/overhead-stretch/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/overhead-triceps/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/pallof-press-with-rotation/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/pallof-press/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/palms-down-dumbbell-wrist-curl-over-a-bench/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/palms-down-wrist-curl-over-a-bench/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/palms-up-barbell-wrist-curl-over-a-bench/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/palms-up-dumbbell-wrist-curl-over-a-bench/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/parallel-bar-dip/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/pelvic-tilt-into-bridge/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/peroneals-smr/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/peroneals-stretch/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/physioball-hip-bridge/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/pin-presses/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/piriformis-smr/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/plank/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/plate-pinch/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/plate-twist/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/platform-hamstring-slides/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/plie-dumbbell-squat/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/plyo-kettlebell-pushups/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/plyo-push-up/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/posterior-tibialis-stretch/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/power-clean-from-blocks/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/power-clean/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/power-jerk/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/power-partials/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/power-snatch-from-blocks/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/power-snatch/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/power-stairs/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/preacher-curl/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/preacher-hammer-dumbbell-curl/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/press-sit-up/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/prone-manual-hamstring/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/prowler-sprint/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/pull-through/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/pullups/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/push-press-behind-the-neck/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/push-press/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/push-up-to-side-plank/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/push-up-wide/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/push-ups-close-triceps-position/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/push-ups-with-feet-elevated/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/push-ups-with-feet-on-an-exercise-ball/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/pushups-close-and-wide-hand-positions/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/pushups/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/pyramid/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/quad-stretch/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/quadriceps-smr/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/quick-leap/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/rack-delivery/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/rack-pull-with-bands/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/rack-pulls/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/rear-leg-raises/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/recumbent-bike/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/return-push-from-stance/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/reverse-band-bench-press/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/reverse-band-box-squat/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/reverse-band-deadlift/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/reverse-band-power-squat/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/reverse-band-sumo-deadlift/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/reverse-barbell-curl/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/reverse-barbell-preacher-curls/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/reverse-cable-curl/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/reverse-crunch/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/reverse-flyes-with-external-rotation/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/reverse-flyes/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/reverse-grip-bent-over-rows/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/reverse-grip-triceps-pushdown/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/reverse-hyperextension/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/reverse-machine-flyes/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/reverse-plate-curls/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/reverse-triceps-bench-press/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/rhomboids-smr/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/rickshaw-carry/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/rickshaw-deadlift/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/ring-dips/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/rocket-jump/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/rocking-standing-calf-raise/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/rocky-pull-ups-pulldowns/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/romanian-deadlift-from-deficit/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/romanian-deadlift/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/rope-climb/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/rope-crunch/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/rope-jumping/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/rope-straight-arm-pulldown/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/round-the-world-shoulder-stretch/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/rowing-stationary/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/runners-stretch/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/running-treadmill/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/russian-twist/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/sandbag-load/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/scapular-pull-up/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/scissor-kick/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/scissors-jump/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/seated-band-hamstring-curl/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/seated-barbell-military-press/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/seated-barbell-twist/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/seated-bent-over-one-arm-dumbbell-triceps-extension/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/seated-bent-over-rear-delt-raise/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/seated-bent-over-two-arm-dumbbell-triceps-extension/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/seated-biceps/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/seated-cable-rows/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/seated-cable-shoulder-press/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/seated-calf-raise/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/seated-calf-stretch/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/seated-close-grip-concentration-barbell-curl/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/seated-dumbbell-curl/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/seated-dumbbell-inner-biceps-curl/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/seated-dumbbell-palms-down-wrist-curl/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/seated-dumbbell-palms-up-wrist-curl/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/seated-dumbbell-press/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/seated-flat-bench-leg-pull-in/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/seated-floor-hamstring-stretch/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/seated-front-deltoid/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/seated-glute/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/seated-good-mornings/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/seated-hamstring-and-calf-stretch/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/seated-hamstring/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/seated-head-harness-neck-resistance/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/seated-leg-curl/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/seated-leg-tucks/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/seated-one-arm-cable-pulley-rows/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/seated-one-arm-dumbbell-palms-down-wrist-curl/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/seated-one-arm-dumbbell-palms-up-wrist-curl/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/seated-overhead-stretch/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/seated-palm-up-barbell-wrist-curl/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/seated-palms-down-barbell-wrist-curl/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/seated-side-lateral-raise/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/seated-triceps-press/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/seated-two-arm-palms-up-low-pulley-wrist-curl/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/see-saw-press-alternating-side-press/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/shotgun-row/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/shoulder-circles/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/shoulder-press-with-bands/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/shoulder-raise/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/shoulder-stretch/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/side-bridge/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/side-hop-sprint/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/side-jackknife/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/side-lateral-raise/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/side-laterals-to-front-raise/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/side-leg-raises/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/side-lying-floor-stretch/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/side-lying-groin-stretch/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/side-neck-stretch/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/side-standing-long-jump/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/side-to-side-box-shuffle/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/side-to-side-chins/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/side-wrist-pull/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/single-arm-cable-crossover/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/single-arm-linear-jammer/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/single-arm-push-up/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/single-cone-sprint-drill/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/single-dumbbell-raise/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/single-leg-butt-kick/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/single-leg-glute-bridge/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/single-leg-high-box-squat/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/single-leg-hop-progression/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/single-leg-lateral-hop/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/single-leg-leg-extension/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/single-leg-push-off/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/single-leg-stride-jump/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/sit-squats/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/sit-up/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/skating/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/sled-drag-harness/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/sled-overhead-backward-walk/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/sled-overhead-triceps-extension/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/sled-push/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/sled-reverse-flye/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/sled-row/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/sledgehammer-swings/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/smith-incline-shoulder-raise/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/smith-machine-behind-the-back-shrug/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/smith-machine-bench-press/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/smith-machine-bent-over-row/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/smith-machine-calf-raise/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/smith-machine-close-grip-bench-press/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/smith-machine-decline-press/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/smith-machine-hang-power-clean/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/smith-machine-hip-raise/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/smith-machine-incline-bench-press/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/smith-machine-leg-press/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/smith-machine-one-arm-upright-row/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/smith-machine-overhead-shoulder-press/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/smith-machine-pistol-squat/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/smith-machine-reverse-calf-raises/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/smith-machine-squat/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/smith-machine-stiff-legged-deadlift/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/smith-machine-upright-row/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/smith-single-leg-split-squat/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/snatch-balance/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/snatch-deadlift/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/snatch-from-blocks/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/snatch-pull/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/snatch-shrug/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/snatch/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/speed-band-overhead-triceps/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/speed-box-squat/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/speed-squats/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/spell-caster/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/spider-crawl/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/spider-curl/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/spinal-stretch/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/split-clean/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/split-jerk/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/split-jump/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/split-snatch/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/split-squat-with-dumbbells/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/split-squats/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/squat-jerk/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/squat-with-bands/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/squat-with-chains/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/squat-with-plate-movers/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/squats-with-bands/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/stairmaster/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/standing-alternating-dumbbell-press/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/standing-barbell-calf-raise/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/standing-barbell-press-behind-neck/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/standing-bent-over-one-arm-dumbbell-triceps-extension/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/standing-bent-over-two-arm-dumbbell-triceps-extension/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/standing-biceps-cable-curl/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/standing-biceps-stretch/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/standing-bradford-press/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/standing-cable-chest-press/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/standing-cable-lift/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/standing-cable-wood-chop/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/standing-calf-raises/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/standing-concentration-curl/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/standing-dumbbell-calf-raise/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/standing-dumbbell-press/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/standing-dumbbell-reverse-curl/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/standing-dumbbell-straight-arm-front-delt-raise-above-head/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/standing-dumbbell-triceps-extension/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/standing-dumbbell-upright-row/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/standing-elevated-quad-stretch/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/standing-front-barbell-raise-over-head/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/standing-gastrocnemius-calf-stretch/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/standing-hamstring-and-calf-stretch/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/standing-hip-circles/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/standing-hip-flexors/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/standing-inner-biceps-curl/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/standing-lateral-stretch/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/standing-leg-curl/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/standing-long-jump/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/standing-low-pulley-deltoid-raise/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/standing-low-pulley-one-arm-triceps-extension/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/standing-military-press/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/standing-olympic-plate-hand-squeeze/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/standing-one-arm-cable-curl/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/standing-one-arm-dumbbell-curl-over-incline-bench/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/standing-one-arm-dumbbell-triceps-extension/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/standing-overhead-barbell-triceps-extension/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/standing-palm-in-one-arm-dumbbell-press/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/standing-palms-in-dumbbell-press/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/standing-palms-up-barbell-behind-the-back-wrist-curl/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/standing-pelvic-tilt/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/standing-rope-crunch/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/standing-soleus-and-achilles-stretch/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/standing-toe-touches/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/standing-towel-triceps-extension/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/standing-two-arm-overhead-throw/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/star-jump/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/step-mill/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/step-up-with-knee-raise/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/stiff-leg-barbell-good-morning/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/stiff-legged-barbell-deadlift/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/stiff-legged-dumbbell-deadlift/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/stomach-vacuum/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/straight-arm-dumbbell-pullover/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/straight-arm-pulldown/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/straight-bar-bench-mid-rows/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/straight-raises-on-incline-bench/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/stride-jump-crossover/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/sumo-deadlift-with-bands/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/sumo-deadlift-with-chains/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/sumo-deadlift/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/superman/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/supine-chest-throw/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/supine-one-arm-overhead-throw/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/supine-two-arm-overhead-throw/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/suspended-fallout/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/suspended-push-up/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/suspended-reverse-crunch/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/suspended-row/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/suspended-split-squat/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/svend-press/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/t-bar-row-with-handle/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/tate-press/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/the-straddle/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/thigh-abductor/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/thigh-adductor/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/tire-flip/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/toe-touchers/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/torso-rotation/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/trail-running-walking/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/trap-bar-deadlift/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/tricep-dumbbell-kickback/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/tricep-side-stretch/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/triceps-overhead-extension-with-rope/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/triceps-pushdown-rope-attachment/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/triceps-pushdown-v-bar-attachment/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/triceps-pushdown/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/triceps-stretch/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/tuck-crunch/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/two-arm-dumbbell-preacher-curl/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/two-arm-kettlebell-clean/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/two-arm-kettlebell-jerk/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/two-arm-kettlebell-military-press/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/two-arm-kettlebell-row/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/underhand-cable-pulldowns/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/upper-back-leg-grab/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/upper-back-stretch/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/upright-barbell-row/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/upright-cable-row/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/upright-row-with-bands/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/upward-stretch/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/v-bar-pulldown/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/v-bar-pullup/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/vertical-swing/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/walking-treadmill/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/weighted-ball-hyperextension/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/weighted-ball-side-bend/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/weighted-bench-dip/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/weighted-crunches/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/weighted-jump-squat/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/weighted-pull-ups/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/weighted-sissy-squat/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/weighted-sit-ups-with-bands/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/weighted-squat/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/wide-grip-barbell-bench-press/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/wide-grip-decline-barbell-bench-press/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/wide-grip-decline-barbell-pullover/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/wide-grip-lat-pulldown/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/wide-grip-pulldown-behind-the-neck/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/wide-grip-rear-pull-up/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/wide-grip-standing-barbell-curl/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/wide-stance-barbell-squat/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/wide-stance-stiff-legs/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/wind-sprints/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/windmills/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/worlds-greatest-stretch/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/wrist-circles/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/wrist-roller/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/wrist-rotations-with-straight-bar/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/yoke-walk/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/zercher-squats/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/zottman-curl/ 0.webp, 1.webp; src/FitEdu.Web/wwwroot/images/exercises/zottman-preacher-curl/ 0.webp, 1.webp
- Tests: AssetManifestTests

### FE-PIECE-45 (order 383): Shared UI components, forms and JS interop

#### UI-1: Shared UI: data, table, modal and widget components

- Purpose: Pagination, sortable headers, modals, skeletons, badges, rings and tiles.
- Layer: Web UI; risk class: cosmetic; task: FE-PIECE-45
- Public surface: components
- Lines: 608 production, 81 test; 21 files
- Source files: src/FitEdu.Web/Shared/Components/Data/ (14 files); src/FitEdu.Web/Shared/Components/Fitness/ ProgressRing.razor, ProgressRing.razor.css, StatTile.razor, StatTile.razor.css; src/FitEdu.Web/Shared/ KeyboardEventArgsExtensions.cs
- Tests: ModalCancelButtonTests, SortableColumnHeaderTests

#### UI-2: Shared UI: forms, page-state components and JS interop

- Purpose: Form sections, Quill editor, alerts, spinners, empty/status states and the modal/input/scroll/lazy-css/quill JS.
- Layer: Web UI + JS; risk class: cosmetic; task: FE-PIECE-45
- Public surface: components, wwwroot/js
- Lines: 660 production, 65 test; 20 files
- Source files: src/FitEdu.Web/Extensions/ HtmlText.cs; src/FitEdu.Web/Shared/Components/Forms/ FormCardSection.razor, QuillEditor.razor, SaveCancelBar.razor; src/FitEdu.Web/Shared/Components/Layout/ AppPageTitle.razor, DismissibleAlert.razor, EmptyState.razor, EmptyState.razor.css, LoadingSpinner.razor, LoadingSpinner.razor.css, PageStateContainer.razor, StatusPanel.razor, StatusPanel.razor.css; src/FitEdu.Web/wwwroot/js/ input-interop.js, lazy-css.js, modal-interop.js, quill-interop.js, scroll-regions.js
- Tests: HtmlTextTests, LoadingSpinnerTests

### FE-PIECE-46 (order 384): Design tokens, global CSS, static assets, SEO and site settings

#### DESIGN-1: Design tokens, global CSS, static assets, PWA manifest, vendored libraries

- Purpose: app.css and shared-components.css, favicons, manifest, robots, hero/OG images, vendored Bootstrap and Bootstrap Icons.
- Layer: Web (static); risk class: cosmetic; task: FE-PIECE-46
- Public surface: static files
- Lines: 1,140 production, 21 test, 10 data; 16 files
- Source files: src/FitEdu.Web/wwwroot/css/ app.css, shared-components.css; src/FitEdu.Web/wwwroot/ favicon.png, favicon.svg, icon-192.png, manifest.webmanifest, robots.txt; src/FitEdu.Web/wwwroot/images/ hero-home.webp, og-home.jpg; src/FitEdu.Web/wwwroot/lib/bootstrap-icons/ LICENSE; src/FitEdu.Web/wwwroot/lib/bootstrap-icons/font/ bootstrap-icons.min.css; src/FitEdu.Web/wwwroot/lib/bootstrap-icons/font/fonts/ bootstrap-icons.woff, bootstrap-icons.woff2; src/FitEdu.Web/wwwroot/lib/bootstrap/dist/css/ bootstrap.min.css, bootstrap.min.css.map
- Tests: OutlineButtonThemeTests

#### SEO-1: SEO and site settings

- Purpose: SeoHead meta tags, sitemap builder, site settings endpoint, site options and clock.
- Layer: Web + Application; risk class: cosmetic; task: FE-PIECE-46
- Public surface: API /api/site/*
- Lines: 231 production, 242 test; 9 files
- Source files: src/FitEdu.Application/Common/ SiteClock.cs, SiteOptions.cs; src/FitEdu.Domain/Domain/Entities/ SiteSetting.cs; src/FitEdu.Web/Controllers/ SiteSettingsController.cs; src/FitEdu.Web/Services/ SitemapBuilder.cs; src/FitEdu.Web/Shared/Components/Layout/ SeoHead.razor
- Tests: SiteClockTests, SeoHeadTests, SiteSettingsIntegrationTests

### FE-PIECE-47 (order 385): Build gates, coverage, format and tooling

#### TOOL-1: Tooling and build configuration

- Purpose: tools/check.ps1 gate, asset and responsive-check scripts, Azure demo deploy script, project files, lockfiles, solution, editorconfig.
- Layer: Tooling; risk class: cosmetic; task: FE-PIECE-47
- Public surface: tools/*, build files
- Lines: 1,674 production, 0 test, 1,150 generated; 34 files
- Source files: .config/ dotnet-tools.json; / .editorconfig, .gitignore, Directory.Build.props, Directory.Packages.props, FitEdu.sln, global.json, libman.json; src/FitEdu.Application/ FitEdu.Application.csproj, packages.lock.json; src/FitEdu.Domain/ FitEdu.Domain.csproj, packages.lock.json; src/FitEdu.Infrastructure/ FitEdu.Infrastructure.csproj, packages.lock.json; src/FitEdu.Shared/ FitEdu.Shared.csproj, packages.lock.json; src/FitEdu.Web/ FitEdu.Web.csproj, packages.lock.json; tools/assets/ README.md, blog-cover-template.html, brand-templates.css, convert-exercise-images.mjs, images.mjs, og-template.html, render-brand-images.mjs; tools/azure-demo/ Deploy-AzureDemo.ps1, README.md; tools/ check.ps1; tools/responsive-check/ README.md, check-pages.mjs, page-checks.mjs, report.mjs, routes.mjs; tools/shared/ browser.mjs
- Tests: none dedicated
- Findings: CQ-8, TEST-9, BUILD-3..8, DEP-8. BUILD-4 and the CI part of CQ-8 are obsolete: CI was removed in f7afa81, the owner rule is no GitHub Actions ever, and the gate is tools/check.ps1.

### FE-PIECE-47b (order 386): Docs and governance

#### TOOL-2: Docs and governance

- Purpose: README, CLAUDE.md pointer, LICENSE, ADDING-A-FIELD, DEPLOYMENT, LANGUAGE-GLOSSARY, runbook, asset manifest docs.
- Layer: Docs; risk class: cosmetic; task: FE-PIECE-47b
- Public surface: docs/*
- Lines: 0 production, 0 test, 84 data, about 2,200 doc lines; 10 files
- Source files: / CLAUDE.md, LICENSE, README.md; docs/ ADDING-A-FIELD.md, DEPLOYMENT.md, LANGUAGE-GLOSSARY.md, runbook.md; docs/assets/ ASSET-MANIFEST.md, asset-manifest.json, exercise-slugs.txt
- Tests: none dedicated
- Findings: DOC-4, DOC-7, DOC-8, GOV-3..8, AVAIL-8. GOV-4 (branch protection, a GitHub API write) and GOV-5 (history rewrite plus force push): record the decision, no action without the owner.

### FE-PIECE-48 (order 387): Test infrastructure: TestSupport, app factories and e2e suite

#### TESTINFRA-1: Test infrastructure: TestSupport, app factories, e2e suite

- Purpose: Shared test helpers, WebApplicationFactory variants, Playwright e2e specs, test project files.
- Layer: Tests; risk class: cosmetic; task: FE-PIECE-48
- Public surface: tests/*
- Lines: 0 production, 891 test, 4,822 generated; 32 files
- Source files: none
- Tests: Directory.Build.props, FitEdu.Application.Tests.csproj, packages.lock.json, FitEdu.Domain.Tests.csproj, packages.lock.json, FitEdu.Infrastructure.Tests.csproj, packages.lock.json, CultureScope, DbContextFactory, FitEdu.TestSupport.csproj, FixedTimeProvider, IdentityMocks, RecordingLogger, RepoPaths, StubHttpMessageHandler, packages.lock.json, CustomWebAppFactory, FitEdu.Web.Tests.csproj, SelfCallingWebAppFactory, SqliteRelationalIntegrationTests, SqliteWebAppFactory, packages.lock.json, README.md, auth.spec.mjs, call.spec.mjs, global-setup.mjs, helpers.mjs, package-lock.json, package.json, pages.spec.mjs, playwright.config.mjs, responsive.spec.mjs

## 6. Open audit findings (FE-AUD-21..45) and FE-EMAIL-01 mapped to tasks

110 findings in FE-AUD-21..45 (83 Low, 27 Info; counted from the report headings on 2026-11-15, all Low or Info), plus FE-EMAIL-01 (scope: the unbuilt tasks 3-9 of the 2026-06-25 email-auth-flows plan) mapped to FE-PIECE-02. Note: an earlier draft said 111 findings; that came from a stale CQ Info count of 2 in plans/22-audit-code-quality.md and 00-INDEX.md (the report has 1 Info heading), now fixed to CQ Info 1, total 110, Info total 27. Rule: a finding goes to the task holding its root cause; findings spanning several pieces go to the cross-cutting piece named in the note.

Counts per task:

| Task | Findings | Low | Info |
|---|---|---|---|
| FE-PIECE-01 Authentication, sessions and sign-in endpoints | 10 | 10 | 0 |
| FE-PIECE-02 Account pages (login, registration, forgot password) and email flows | 3 (+ FE-EMAIL-01) | 2 | 1 |
| FE-PIECE-03 HTTP security pipeline (headers, CSP, rate limiting) and service composition | 6 | 5 | 1 |
| FE-PIECE-06 Database context, EF configurations and migrations | 6 | 4 | 2 |
| FE-PIECE-06b Schema changes as one migration | 5 | 5 | 0 |
| FE-PIECE-07 Assessments: services, API, schema mapping and seed content | 1 | 1 | 0 |
| FE-PIECE-08 Profile, privacy and legal pages | 3 | 2 | 1 |
| FE-PIECE-09 Subscriptions and billing backend | 2 | 2 | 0 |
| FE-PIECE-10 Pricing, billing and checkout pages | 1 | 0 | 1 |
| FE-PIECE-11 Chat: services, API and hub | 2 | 2 | 0 |
| FE-PIECE-12 Calls: signaling hub, live state and call persistence | 5 | 2 | 3 |
| FE-PIECE-13 AI coach (Ollama): retrieval, tools, indexing and API | 6 | 4 | 2 |
| FE-PIECE-14 Certificates: PDF generation, verification, download and pages | 2 | 1 | 1 |
| FE-PIECE-15 Startup, configuration, logging and health | 14 | 11 | 3 |
| FE-PIECE-16 Courses: catalog, enrollment and progress (services and API) | 3 | 3 | 0 |
| FE-PIECE-23 API plumbing: OpenAPI, ServiceResult, paging and Web-to-API consumer base | 12 | 8 | 4 |
| FE-PIECE-24 Localization EN/EL infrastructure and shared resources | 1 | 1 | 0 |
| FE-PIECE-28 App shell: layout, navigation, routing and error pages | 2 | 1 | 1 |
| FE-PIECE-32 Assessment pages (catalog, form, history) | 1 | 1 | 0 |
| FE-PIECE-45 Shared UI components, forms and JS interop | 1 | 1 | 0 |
| FE-PIECE-46 Design tokens, global CSS, static assets, SEO and site settings | 2 | 2 | 0 |
| FE-PIECE-47 Build gates, coverage, format and tooling | 9 | 7 | 2 |
| FE-PIECE-47b Docs and governance | 10 | 6 | 4 |
| FE-PIECE-48 Test infrastructure: TestSupport, app factories and e2e suite | 3 | 2 | 1 |

| Finding | Severity | Source | Task | Text | Note |
|---|---|---|---|---|---|
| ARCH-6 | Low | FE-AUD-21 | FE-PIECE-06 | IApplicationDbContext is a leaky abstraction — Identity tables in the interface, UserManager throughout Application |  |
| ARCH-7 | Low | FE-AUD-21 | FE-PIECE-28 | Global InteractiveServer render mode forecloses per-page static SSR | render mode is set in App.razor |
| ARCH-8 | Low | FE-AUD-21 | FE-PIECE-03 | Divergent DI lifetimes for the two hub-owning services, with correctness resting on comments | the two lifetimes are registered in ServiceRegistrationExtensions (comment-only invariant) |
| ARCH-9 | Info | FE-AUD-21 | FE-PIECE-23 | The "pages only talk to consumers" boundary is convention-only — currently held, structurally unenforced |  |
| ARCH-10 | Info | FE-AUD-21 | FE-PIECE-12 | Calls feature: live state is a Web-layer in-memory singleton, persistence is Application — a coherent but process-local design |  |
| CQ-4 | Low | FE-AUD-22 | FE-PIECE-01 | TokenService's two mint methods still duplicate the signing/token-construction boilerplate |  |
| CQ-5 | Low | FE-AUD-22 | FE-PIECE-01 | returnUrl sanitization copy-pasted three times in one file | the three copies are in InfrastructureEndpointsExtensions.cs |
| CQ-6 | Low | FE-AUD-22 | FE-PIECE-23 | DTO organization: folders don't match the flat namespace, and one-type-per-file vs grab-bag files coexist | DTO layout spans all areas; fixed once in the API conventions piece |
| CQ-7 | Low | FE-AUD-22 | FE-PIECE-23 | Generic PagedResult<T> hardcodes a domain-specific default, `SortBy = "email"` |  |
| CQ-8 | Low | FE-AUD-22 | FE-PIECE-47 | Residual spaced-paren formatting in 4 files, and no automated format gate to prevent regression | the CI part is OBSOLETE (CI removed in f7afa81); the local format gate is tools/check.ps1 |
| CQ-9 | Info | FE-AUD-22 | FE-PIECE-23 | Interface placement in the Web project follows three different conventions |  |
| MAINT-6 | Low | FE-AUD-23 | FE-PIECE-23 | OpenAPI realtime-schema list is a hand-curated registry |  |
| MAINT-7 | Low | FE-AUD-23 | FE-PIECE-06 | `Domain/Domain/Entities` path stutter | folder layout of the Domain project, grouped with the data model |
| MAINT-8 | Low | FE-AUD-23 | FE-PIECE-24 | The "Shared" project is a resources-and-seed-data project wearing a shared-kernel name |  |
| MAINT-9 | Low | FE-AUD-23 | FE-PIECE-15 | EnvFileLoader silently walks up five directories and hand-parses .env |  |
| MAINT-10 | Info | FE-AUD-23 | FE-PIECE-03 | Correctness-bearing DI lifetime invariants are enforced only by registration comments |  |
| TEST-6 | Low | FE-AUD-24 | FE-PIECE-01 | Auth-plumbing and infrastructure utilities have no direct tests | missing tests for auth plumbing are added with the auth piece |
| TEST-7 | Low | FE-AUD-24 | FE-PIECE-48 | CustomWebAppFactory triplicates its user-provisioning block |  |
| TEST-8 | Low | FE-AUD-24 | FE-PIECE-48 | The factory configures the app via process-wide environment variables in a static constructor |  |
| TEST-9 | Low | FE-AUD-24 | FE-PIECE-47 | No coverage measurement anywhere | coverage measurement is tooling |
| TEST-10 | Info | FE-AUD-24 | FE-PIECE-48 | Architecture invariants that the codebase relies on are not test-enforced |  |
| SEC-5 | Low | FE-AUD-25 | FE-PIECE-03 | CSP `style-src` still relies on `'unsafe-inline'`; one CDN origin remains | lands with DEP-5 as one change (see DEP-5) |
| SEC-6 | Low | FE-AUD-25 | FE-PIECE-01 | DEBUG-only auth-bypass endpoints allow arbitrary email-confirm and password reset |  |
| SEC-7 | Low | FE-AUD-25 | FE-PIECE-02 | Account enumeration via distinct "email not confirmed" response on the Blazor login path |  |
| SEC-8 | Low | FE-AUD-25 | FE-PIECE-01 | Weak password policy and no breach/compromised-password check |  |
| SEC-9 | Low | FE-AUD-25 | FE-PIECE-01 | Admin-backup impersonation cookie uses `SameSite=Lax`, not `Strict` | the impersonation cookie is written in AuthService and the auth endpoints |
| SEC-10 | Info | FE-AUD-25 | FE-PIECE-15 | `.env.template` ships weak default development secrets | .env.template is part of startup configuration |
| REL-3 | Low | FE-AUD-26 | FE-PIECE-23 | SSR loopback consumers swallow non-success responses into blank UI |  |
| REL-7 | Low | FE-AUD-26 | FE-PIECE-01 | Security-stamp revalidation performs a DB lookup on every authenticated request |  |
| REL-8 | Low | FE-AUD-26 | FE-PIECE-01 | Refresh-token rotation has no uniqueness/transaction guard against a double-spend race |  |
| REL-9 | Low | FE-AUD-26 | FE-PIECE-01 | Sitemap endpoint throws (500) when `Sitemap:BaseUrl` is unconfigured | the sitemap endpoint is in InfrastructureEndpointsExtensions.cs |
| BIZ-5 | Low | FE-AUD-27 | FE-PIECE-07 | Assessment list surfaces items above the user's `RequiredTier` |  |
| BIZ-6 | Low | FE-AUD-27 | FE-PIECE-16 | Enrollment course-limit is a TOCTOU soft limit |  |
| BIZ-7 | Low | FE-AUD-27 | FE-PIECE-16 | Completed enrollment and issued certificate are not re-evaluated when lessons are added later |  |
| BIZ-8 | Low | FE-AUD-27 | FE-PIECE-09 | No proration or credit on upgrade/downgrade/plan-switch |  |
| DQ-5 | Low | FE-AUD-28 | FE-PIECE-09 | Subscription plans are re-seeded with fresh GUIDs and never repaired |  |
| DQ-6 | Low | FE-AUD-28 | FE-PIECE-06b | One-active-subscription unique index exists only on SQL Server | schema change, landed with the others as one migration (check.ps1 -Migrations) |
| DQ-8 | Info | FE-AUD-28 | FE-PIECE-06 | Chat/call `Restrict` FKs mean deleting a conversation leaves call sessions dangling by design |  |
| COMP-5 | Low | FE-AUD-29 | FE-PIECE-08 | No data-retention policy for chat/call/assessment history | retention policy spans chat/call/assessment; policy owner is the privacy piece |
| COMP-6 | Low | FE-AUD-29 | FE-PIECE-02 | Under-18 registration proceeds without parental-consent enforcement |  |
| COMP-7 | Low | FE-AUD-29 | FE-PIECE-08 | Consent is all-or-nothing with no granular purpose or withdrawal mechanism |  |
| COMP-8 | Info | FE-AUD-29 | FE-PIECE-08 | Personal-data inventory (from this audit) | personal-data inventory belongs with the privacy pages |
| DB-4 | Low | FE-AUD-30 | FE-PIECE-06b | `AuditableEntity`'s publish/soft-delete columns are still shared by entities that don't use them | schema change, landed with the others as one migration (check.ps1 -Migrations) |
| DB-7 | Low | FE-AUD-30 | FE-PIECE-06b | No optimistic concurrency control on any domain entity | schema change, landed with the others as one migration (check.ps1 -Migrations) |
| DB-9 | Low | FE-AUD-30 | FE-PIECE-06b | The plain UserSubscriptions.UserId index was silently replaced by the filtered unique index | schema change, landed with the others as one migration (check.ps1 -Migrations) |
| DB-10 | Low | FE-AUD-30 | FE-PIECE-06 | Delete paths mix redundant client-side cascades with genuinely required ones | cascade behaviour is defined by the EF configurations |
| DB-12 | Low | FE-AUD-30 | FE-PIECE-06b | Redundant and low-value indexes | schema change, landed with the others as one migration (check.ps1 -Migrations) |
| DB-13 | Info | FE-AUD-30 | FE-PIECE-06 | Startup auto-migrate + seed, and a hardcoded fallback connection string in the design-time factory |  |
| DB-14 | Info | FE-AUD-30 | FE-PIECE-13 | AssistantContentChunk storage design is sound for its scale | AssistantContentChunk storage is part of the AI coach |
| API-1 | Low | FE-AUD-31 | FE-PIECE-23 | Auth failure envelope and outcome-embedded DTOs stay outside ProblemDetails |  |
| API-10 | Low | FE-AUD-31 | FE-PIECE-23 | Success bodies for admin mutations are an inconsistent mix of primitives, strings, and empty 200s |  |
| API-11 | Low | FE-AUD-31 | FE-PIECE-23 | CancellationToken plumbing is inconsistent across endpoints |  |
| API-12 | Low | FE-AUD-31 | FE-PIECE-23 | Public endpoints reuse admin DTO types |  |
| API-13 | Low | FE-AUD-31 | FE-PIECE-01 | State-changing GET for email confirmation, aimed at a JSON API route |  |
| API-14 | Info | FE-AUD-31 | FE-PIECE-23 | No API versioning strategy beyond the "v1" document name |  |
| API-16 | Info | FE-AUD-31 | FE-PIECE-14 | Certificate verification returns 200 with Valid=false for unknown IDs | the endpoint is in CertificatesController |
| UI-11 | Low | FE-AUD-32 | FE-PIECE-46 | Static inline styles scattered through markup instead of scoped CSS | global CSS and design tokens are the root fix |
| UI-12 | Low | FE-AUD-32 | FE-PIECE-45 | Data tables have no caption or accessible name |  |
| UI-14 | Low | FE-AUD-32 | FE-PIECE-46 | Bootstrap default palette leaks into the themed UI | global CSS and design tokens are the root fix |
| UI-15 | Info | FE-AUD-32 | FE-PIECE-28 | `role="menu"` dropdown without arrow-key or Escape handling |  |
| UX-14 | Low | FE-AUD-33 | FE-PIECE-32 | AssessmentForm's `h1` is empty while the assessment loads |  |
| UX-16 | Info | FE-AUD-33 | FE-PIECE-10 | Mock-checkout success on Pricing gives no confirmation feedback |  |
| PERF-8 | Low | FE-AUD-34 | FE-PIECE-11 | Opening a conversation loads messages twice (page 1, then the real last page) | ChatQueryService is where the double load can be removed |
| PERF-9 | Low | FE-AUD-34 | FE-PIECE-16 | Published-courses listing executes the filtered query three times |  |
| PERF-10 | Low | FE-AUD-34 | FE-PIECE-13 | Assistant index pass materializes every chunk row (embeddings included) just to diff hashes |  |
| PERF-11 | Low | FE-AUD-34 | FE-PIECE-06 | Read-only queries left on the change tracker | a DbContext-wide default (QueryTrackingBehavior) is the root fix |
| PERF-12 | Low | FE-AUD-34 | FE-PIECE-03 | No response compression; cache headers only on shipped images |  |
| PERF-13 | Info | FE-AUD-34 | FE-PIECE-13 | Assistant retrieval and chat-render hot paths are well built at current scale |  |
| SCALE-10 | Low | FE-AUD-35 | FE-PIECE-13 | Assistant retrieval keeps the whole index in RAM per instance and scans it linearly per question |  |
| SCALE-11 | Low | FE-AUD-35 | FE-PIECE-11 | Chat/message and call-history tables grow without bound, and every conversation open re-counts them |  |
| SCALE-12 | Info | FE-AUD-35 | FE-PIECE-12 | WebRTC media is peer-to-peer mesh — the server scales with calls' signaling only |  |
| AVAIL-7 | Low | FE-AUD-36 | FE-PIECE-12 | `CallRingMonitor`'s startup dangling-session sweep is the one unguarded step in an otherwise well-guarded service |  |
| AVAIL-8 | Low | FE-AUD-36 | FE-PIECE-47b | LocalDB / a single SQL Server instance is the platform's one true single point of failure, with no documented production guard | documentation of the single SQL Server dependency belongs with deployment docs |
| AVAIL-9 | Info | FE-AUD-36 | FE-PIECE-12 | Reconnect and dangling-session recovery are genuine strengths worth preserving |  |
| LOG-5 | Low | FE-AUD-37 | FE-PIECE-15 | No log retention or cleanup — unbounded growth |  |
| LOG-7 | Low | FE-AUD-37 | FE-PIECE-15 | Hardcoded `Information` floor ignores configured log levels |  |
| LOG-8 | Low | FE-AUD-37 | FE-PIECE-15 | Scopes are discarded — per-request context never reaches the file |  |
| LOG-9 | Low | FE-AUD-37 | FE-PIECE-15 | No HTTP request/access logging |  |
| OBS-4 | Low | FE-AUD-38 | FE-PIECE-15 | Logs are unstructured flat text — nothing can ingest them |  |
| OBS-5 | Low | FE-AUD-38 | FE-PIECE-12 | Real-time call/hub layer has no instrumentation |  |
| OBS-6 | Low | FE-AUD-38 | FE-PIECE-13 | Assistant pipeline quality is untracked |  |
| CFG-6 | Low | FE-AUD-39 | FE-PIECE-15 | Behavioral constants hardcoded in code that belong in configuration | configuration surface is owned by startup/config piece |
| CFG-7 | Low | FE-AUD-39 | FE-PIECE-15 | Three overlapping base-URL keys must agree but nothing relates them |  |
| CFG-8 | Info | FE-AUD-39 | FE-PIECE-15 | Single launch profile; no Production-like local profile |  |
| BUILD-3 | Low | FE-AUD-40 | FE-PIECE-47 | No publish artifact, versioning, or release process |  |
| BUILD-4 | Low | FE-AUD-40 | FE-PIECE-47 | CI hygiene: duplicate runs, no NuGet cache, SDK selection not tied to global.json | OBSOLETE: CI was removed in f7afa81, the owner rule is no GitHub Actions ever, the gate is tools/check.ps1 |
| BUILD-5 | Low | FE-AUD-40 | FE-PIECE-47 | No code-coverage collection or gate |  |
| BUILD-6 | Low | FE-AUD-40 | FE-PIECE-47 | No warnings-as-errors gate; the recommended analyzers stay advisory |  |
| BUILD-7 | Low | FE-AUD-40 | FE-PIECE-47 | No Dockerfile or container build target |  |
| BUILD-8 | Info | FE-AUD-40 | FE-PIECE-47 | Pinning baseline is strong (positive observation) |  |
| CLOUD-3 | Low | FE-AUD-41 | FE-PIECE-03 | DataProtection at-rest encryption is Windows-only; Linux hosts get plaintext keys silently | data protection is configured in ServiceRegistrationExtensions |
| CLOUD-4 | Low | FE-AUD-41 | FE-PIECE-13 | Ollama sidecar topology is undefined beyond localhost |  |
| CLOUD-6 | Low | FE-AUD-41 | FE-PIECE-15 | No production TLS/endpoint configuration for Kestrel |  |
| CLOUD-7 | Info | FE-AUD-41 | FE-PIECE-02 | SMTP egress is the one external dependency that is deployment-ready | SMTP sender is part of the email piece |
| OPS-6 | Low | FE-AUD-42 | FE-PIECE-15 | Admin bootstrap has no rotation or recovery story |  |
| OPS-7 | Low | FE-AUD-42 | FE-PIECE-15 | No maintenance mode or feature kill switches |  |
| OPS-8 | Info | FE-AUD-42 | FE-PIECE-15 | Environment gating of seeding is otherwise correct (positive observation) |  |
| DEP-5 | Low | FE-AUD-43 | FE-PIECE-03 | Two runtime CDN dependencies with no local fallback | the CDN dependency is the Quill editor and its interop; lands with SEC-5 as one change: vendor Quill into wwwroot/lib (download needs the owner's OK, batched), drop jsDelivr from App.razor and the CSP; bootstrap-icons was already vendored at a822b9e |
| DEP-6 | Low | FE-AUD-43 | FE-PIECE-14 | QuestPDF Community-license condition is relied on but recorded nowhere |  |
| DEP-8 | Info | FE-AUD-43 | FE-PIECE-47 | SDK and tool pinning is done right — keep dotnet-ef in lockstep when bumping EF |  |
| DOC-4 | Low | FE-AUD-44 | FE-PIECE-47b | Code comments reference plan documents that were deleted from the repo | comments in many projects; fixed once under docs |
| DOC-7 | Low | FE-AUD-44 | FE-PIECE-47b | No architecture overview or decision records beyond a 7-line folder tree |  |
| DOC-8 | Info | FE-AUD-44 | FE-PIECE-47b | No CHANGELOG |  |
| DOC-9 | Info | FE-AUD-44 | FE-PIECE-23 | Strength — XML doc coverage is high and wired into the OpenAPI pipeline |  |
| GOV-3 | Low | FE-AUD-45 | FE-PIECE-47b | Commit-message conventions are inconsistent, though recent history is strong |  |
| GOV-4 | Low | FE-AUD-45 | FE-PIECE-47b | No PR-based merge gate; branch protection unverifiable locally | record the decision, no action without the owner (branch protection is a GitHub API write) |
| GOV-5 | Low | FE-AUD-45 | FE-PIECE-47b | Four author identities for one developer muddy history attribution | record the decision, no action without the owner (history rewrite plus force push) |
| GOV-6 | Info | FE-AUD-45 | FE-PIECE-47b | No repo health files (CONTRIBUTING, issue/PR templates, CODEOWNERS, SECURITY.md) — acceptable, but record the decision |  |
| GOV-7 | Info | FE-AUD-45 | FE-PIECE-47b | No .gitattributes — line-ending normalization depends on each clone's autocrlf |  |
| GOV-8 | Info | FE-AUD-45 | FE-PIECE-47b | Strength — plan-driven work packages with recorded review outcomes and CI on every push |  |
| FE-EMAIL-01 | scope | FE-EMAIL-01 | FE-PIECE-02 | Email auth flows: finish or drop tasks 3-9 of the 2026-06-25 plan | login/register/forgot pages and email delivery live in this task; AuthService changes land via FE-PIECE-01 files and are coordinated |


## 7. Files added by the piece audits

piece-files.json is the full assignment; this list names what each audit added, so §5 stays the inventory as audited.

- FE-PIECE-01 (2026-11-16, EduFit dd53e10..04bd0eb):
  - FE-PIECE-01: src/FitEdu.Application/ApiInterfaces/IAuthAttemptLimiter.cs; src/FitEdu.Application/Common/ AppOptions.cs, AuthLinks.cs, CommonPasswordValidator.cs, CommonPasswords.cs, PasswordRules.cs, RefreshTokenRevocation.cs, UnconfirmedAccountPasswordCheck.cs, UnknownUserPasswordCheck.cs; src/FitEdu.Infrastructure/ApiServices/ JwtOptions.cs, JwtTokenSigner.cs; src/FitEdu.Infrastructure/Services/ AuthAttemptLimiter.cs, CircuitClientAddress.cs; src/FitEdu.Web/Services/ClientAddressCircuitHandler.cs; src/FitEdu.Web/Startup/AuthRateLimit.cs; tests: CommonPasswordTests, AuthAttemptLimiterTests, AuthRateLimitTests, ClientAddressCircuitHandlerTests, JwtValidationTests, SsrApiHandlerTests.
  - FE-PIECE-02: src/FitEdu.Web/Pages/ ConfirmEmail.razor(.cs), ResetPassword.razor(.cs); tests/FitEdu.Web.Tests/EmailLinkPagesTests.cs.
  - FE-PIECE-06: migration 20261115210806_RefreshTokenRevokedAtConcurrencyToken (+ Designer).
- FE-PIECE-02 (2026-11-16, EduFit 04bd0eb..7893a4f):
  - FE-PIECE-02: src/FitEdu.Application/DTOs/Auth/ AuthFailure.cs, ResendConfirmationRequestDto.cs; src/FitEdu.Infrastructure/ApiServices/ EmailDispatcher.cs, EmailOutbox.cs, QueuedEmailService.cs; tests: EmailDispatcherTests, QueuedEmailServiceTests, AuthServiceStaleReadTests.
- FE-PIECE-03 (2026-11-16, EduFit 7893a4f..7b88673):
  - FE-PIECE-03: src/FitEdu.Web/Services/SelfCallHandler.cs; src/FitEdu.Web/Startup/ DataProtectionKeyProtection.cs, DataProtectionKeyRiskWarning.cs, LoopbackProxyWarning.cs, SelfCallMarker.cs; tests: DataProtectionKeyProtectionTests, EndpointAuthorizationTests, LoopbackProxyWarningTests, SecurityHeadersTests, SelfCallRateLimitTests, ServiceLifetimeTests.
  - FE-PIECE-48: tests/e2e/admin-editor.spec.mjs.
  - Removed: src/FitEdu.Web/wwwroot/js/lazy-css.js (FE-PIECE-45; dead once Quill loads lazily).
- FE-PIECE-04 (2026-11-16, EduFit 7b88673..53c68d4):
  - FE-PIECE-04: src/FitEdu.Application/ApiInterfaces/ILiveConnectionCloser.cs; src/FitEdu.Domain/Identity/RoleNames.cs; src/FitEdu.Web/Consumers/ApiActionResult.cs; src/FitEdu.Web/Hubs/ActiveSessionHubFilter.cs; src/FitEdu.Web/Services/LiveConnectionRegistry.cs; tests: ActiveSessionHubFilterScopeTests, ActiveSessionHubFilterTests, AdminLayoutCssTests, AdminUserConsumerTests, AdminUsersPageTests, LiveConnectionRegistryTests.
  - FE-PIECE-06: migration 20261116014025_DisableUsersLockedOutByTheOldCode (+ Designer).
  - FE-PIECE-08: tests/FitEdu.Application.Tests/ProfileAvatarUploadTests.cs.
  - FE-PIECE-45: tests/FitEdu.Web.Tests/ ModalFocusTests.cs, ScrollableTableTests.cs.
- FE-PIECE-05 (2026-11-16, EduFit 53c68d4..4b80350):
  - FE-PIECE-05: src/FitEdu.Application/Common/ BlogCoverRules.cs, FileStorageExtensions.cs, UploadLimits.cs, UploadValidator.cs; src/FitEdu.Web/Extensions/ StoredFileResults.cs, UploadSizeText.cs; tests: UploadValidatorTests (Application), AdminBlogEditorTests, AdminLessonConsumerTests, AdminLessonEditTests, BlogCoverRequestTests, FakeBrowserFile, LessonAssetsControllerTests, MediaServingTests, UploadEndpointsTests, UploadReplacementOrderTests, UploadRequestSizeLimitTests, UploadSamples (Web).
- FE-QUILL-01 (2026-11-16, EduFit 4b80350..5e884a8):
  - FE-PIECE-46: src/FitEdu.Web/wwwroot/lib/quill/2.0.3/ LICENSE, quill.js, quill.snow.css (Quill 2.0.3 vendored byte for byte from `npm pack`).
  - FE-PIECE-47: .gitattributes (keeps the vendored Quill files byte for byte, so their integrity hashes hold).
- FE-ADMIN-AUDIT-01 (2026-11-16, EduFit 5e884a8..db4ec42):
  - FE-PIECE-04: src/FitEdu.Domain/Domain/ Entities/AdminAuditEntry.cs, Enums/AdminAuditAction.cs; src/FitEdu.Application/ ApiInterfaces/IAdminAuditService.cs, ApiServices/AdminAuditService.cs, Common/AdminAuditStaging.cs; src/FitEdu.Web/ Consumers/AdminAuditConsumer.cs, Consumers/IAdminAuditConsumer.cs, Controllers/AdminAuditController.cs, Extensions/AuditActionLabels.cs, Pages/AdminAudit.razor (+ .cs, .css); tests: AdminAuditServiceTests (Application), AdminAuditEntryPersistenceTests (Infrastructure), AdminAuditConsumerTests, AdminAuditIntegrationTests, AdminAuditPageTests, AuditActionLabelsTests (Web).
  - FE-PIECE-06: src/FitEdu.Infrastructure/Data/ Configurations/AdminAuditEntryConfiguration.cs, Migrations/20261116061133_AddAdminAuditEntries.cs (+ .Designer.cs).
  - FE-PIECE-48: tests/FitEdu.TestSupport/FailingSaveInterceptor.cs.
- FE-PIECE-06 (2026-11-16, EduFit db4ec42..a9d5df3):
  - FE-PIECE-06: migration 20261116070636_BillingTransactionKeepsRecordAfterUserDelete (+ Designer).
  - FE-PIECE-09: src/FitEdu.Application/Common/BillingRetention.cs; src/FitEdu.Web/Services/BillingRetentionPurgeService.cs; tests: BillingRetentionTests (Application), BillingRetentionPurgeServiceTests (Web).
- FE-PIECE-06b (2026-11-16, EduFit a9d5df3..229b852):
  - FE-PIECE-06: src/FitEdu.Domain/Domain/Entities/ IPublishable.cs, ISoftDeletable.cs; migration 20261116074511_TrimUnusedColumnsAndIndexesAddTestimonialRowVersion (+ Designer).
  - FE-PIECE-37: tests/FitEdu.Web.Tests/ AdminConcurrencyConflictTests.cs, AdminDeleteCascadeTests.cs.
- FE-PIECE-07 (2026-12-08, EduFit 229b852..311f28b):
  - FE-PIECE-07: src/FitEdu.Application/Common/ AssessmentAnswerCheck.cs, AssessmentAnswerRows.cs, AssessmentQuestionKinds.cs, AssessmentSchemaCache.cs, AssessmentSchemaQuestions.cs, AssessmentSchemaValidator.cs, LikeSearch.cs, UnreadableAnswers.cs; tests: AssessmentAnswerRowsTests, AssessmentSchemaValidatorTests (Application).
  - FE-PIECE-06: migration 20261208110937_AddAssessmentSubmissionSchemaSnapshot (+ Designer); tests/FitEdu.Infrastructure.Tests/EncryptedStringConverterTests.cs.
  - FE-PIECE-32: tests/FitEdu.Web.Tests/AssessmentSubmissionPagesTests.cs.
- FE-PIECE-08 (2026-12-26, branch claude/exciting-gauss-2q5v3k from 311f28b):
  - FE-PIECE-08: src/FitEdu.Application/Common/SignUpAge.cs; src/FitEdu.Web/Extensions/NotWhileImpersonatingAttribute.cs; tests: PreferredLanguageSaverTests, ProfilePasswordTests, UserClaimsBuilderNameTests (Application). Owner decisions COMP-5 and COMP-7: IHealthConsentService.cs, HealthConsentService.cs, HistoryRetention.cs, HistoryRetentionPurgeService.cs, HistoryRetentionPurgeServiceTests.cs, migration AddHealthDataConsentDate. Renamed: UnconfirmedAccountPasswordCheck.cs is now AccountPasswordCheck.cs (FE-PIECE-01).
- FE-PIECE-09 (2026-12-26):
  - FE-PIECE-09: src/FitEdu.Application/Common/SubscriptionCacheKeys.cs; src/FitEdu.Application/Extensions/UserSubscriptionExtensions.cs; tests: StripeWebhookTests (Web).
  - FE-PIECE-39: tests/FitEdu.Web.Tests/AdminAssessmentsPageTests.cs.
