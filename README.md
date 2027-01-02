# FitEdu

A mobile-first, bilingual (English/Greek) fitness-courses app. Members follow training programmes whose workouts are built from a public-domain library of 873 exercises with start and end photos, track their workouts, streak and progress, and earn a certificate when they finish a course. Around that sit learning paths, self-assessments, course reviews, scheduled live classes, real-time chat, video calls, in-app notifications, subscriptions, a blog, testimonials, site search, and a local AI coach. Every page is laid out for a phone first (with a bottom tab bar below 768 px) and widens to a desktop layout.

**Status (December 2026):** version 0.9.0, in active development. Two things to know before you try it: no payment provider is connected, so a paid plan can be taken only through the mock checkout in Development (see [Subscriptions and plans](#subscriptions-and-plans)), and there is no hosted demo yet, so run it locally with the [Quickstart](#quickstart) or put your own on Azure with [`tools/azure-demo/`](tools/azure-demo/README.md).

## Screenshots

<p>
  <img src="docs/assets/screenshots/home-guest-375.webp" width="250" alt="Guest Home page on a phone: the hero with the Start free and Browse exercises buttons above the bottom tab bar">
  <img src="docs/assets/screenshots/course-detail-375.webp" width="250" alt="Course detail page on a phone: the Bodyweight Basics programme with its level, goal and schedule chips and a Continue training bar">
  <img src="docs/assets/screenshots/workout-lesson-375.webp" width="250" alt="Workout lesson on a phone: The Push-Up, Done Right, with its exercise count, progress bar and coaching text">
</p>

<img src="docs/assets/screenshots/dashboard-1280.webp" alt="Student dashboard on a desktop: today's planned workout with a Continue workout button and four progress stat tiles">

Phone shots are 375 px wide and the dashboard is 1280 px, all in English with the Development seed data (student Alice). They are the first-screen captures of the [responsive sweep](#responsive-sweep-local), converted to WebP with `tools/assets/convert-exercise-images.mjs --single <capture> <output.webp> <width> 0.8`.

---

## Quickstart

```bash
# 1. Clone
git clone https://github.com/s070s/FitEdu.git
cd FitEdu

# 2. Trust HTTPS dev certificate (once per machine)
dotnet dev-certs https --trust

# 3. Set up secrets — copy the template and fill in your own values
cp .env.template .env          # keep .env at the repo root (next to .env.template)
# Edit .env and set at minimum:
#   AdminUser__Password=YourAdminPassword123!
#   SeedData__StudentPassword=YourStudentPassword123!
#   Jwt__Key=your-dev-jwt-key-at-least-32-chars   ← must be ≥ 32 characters

# 4. Restore packages
dotnet restore

# 5. Build
dotnet build

# 6. Run
dotnet run --project src/FitEdu.Web
# Visual Studio: right-click Solution → Configure Startup Projects → set FitEdu.Web → F5

# 7. (Optional) Install Ollama for the local AI assistant — everything else is automatic
winget install Ollama.Ollama   # see the "AI Assistant" section below
```

> **Database is created and migrated automatically on first run.** If you drop the database (e.g. from SSMS), just restart the app — it will recreate and reseed it.

> **Reseeding after a seed file changes:** each seeder fills its table only when that table is empty, so an edited JSON file does not reach a database that was already seeded. To reseed everything, stop the app, drop the `FitEduDb` database and start the app again (LocalDB: `sqlcmd -S "(localdb)\MSSQLLocalDB" -Q "ALTER DATABASE [FitEduDb] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [FitEduDb]"`). The startup log then reports what each seeder wrote; a fresh Development database gets 873 exercises, 19 courses, 19 assessments, 4 learning paths, 6 testimonials, 6 live classes, 10 named students (`students.json`) plus the bulk students added in the background (`SeedData:BulkStudentCount`, default 10). Dropping the database also deletes users, enrolments and chat history, so do it only on a development machine.

> **Database connection string — do you need to change it on a new PC?** The default targets SQL Server **LocalDB** (`Server=(localdb)\MSSQLLocalDB`), whose instance name is the same on every machine, so **cloning onto a new PC needs no change** — just have LocalDB installed (it ships with Visual Studio and SQL Server Express). Only set `ConnectionStrings__DefaultConnection` in `.env` if you point the app at a **different** SQL Server — a named instance, SQL Express, a remote server, or SQL authentication — because that server name is specific to the machine it runs on. Since `.env` is gitignored it never travels with a clone: on a new PC you recreate it from `.env.template` (LocalDB default) and adjust the connection string only if you are *not* using LocalDB. The app reads `.env` first and falls back to the dev default in `appsettings.Development.json`.

**Admin:** `admin@fitedu.local` / *(password you set in `.env`)*

> Seed data (blog articles, the public-domain exercise library, courses, assessments, students, learning paths, testimonials, live classes) runs automatically in Development when `SeedData:Enabled = true` in `appsettings.Development.json`. Any other environment seeds it only when `SeedData:AllowOutsideDevelopment = true` is set as well (a public demo, see [docs/DEPLOYMENT.md](docs/DEPLOYMENT.md#public-demo)); a published app reads the JSON from its own `SeedJson/` folder. The bulk student seeder runs in the background after startup. Set `SeedData:BulkStudentCount` in `.env` to control the count (default: 10). Each folder below is named by a `SeedData:JsonPaths:<Folder>` key in `appsettings.Development.json` (for example `SeedData:JsonPaths:Exercises` = `../FitEdu.Shared/JSON/Exercises`, resolved from `src/FitEdu.Web`); when a key is missing the app falls back to the same folder next to the web project. The exercise library is seeded first, because course lessons name their exercises by slug. The seed catalogue, all in English and Greek:
>
> | Folder under `src/FitEdu.Shared/JSON/` | What it seeds |
> |---|---|
> | `Exercises/` | 873 public-domain exercises with photos ([source, licence and Greek format](src/FitEdu.Shared/JSON/Exercises/README.md)). `exercises.el.json` gives the Greek name and steps of all 873. |
> | `Courses/` | 19 fitness courses: 51 modules, 131 lessons and 382 exercise prescriptions linked by slug ([file format](src/FitEdu.Shared/JSON/Courses/README.md)). Seven categories (Strength, Cardio, Mobility, Core, Nutrition, Recovery, Performance), Beginner to Advanced, 9 Free, 5 Plus and 5 Pro. |
> | `Assessments/` | 19 self-assessment questionnaires (one file per key, e.g. `training_readiness_v1.json`) grouped as Readiness, Mobility, Nutrition, Recovery, Safety, Cardio, Strength, Mindset and Setup. They share the category list with the courses, so a shared name (e.g. Mobility) has the same Greek name in both. |
> | `Students/` | The 10 demo students (`first.last@fitedu.local`). |
> | `Paths/` | 4 published learning paths of 4 courses each (Beginner Start, Fat Loss, Muscle Building, Better Movement). Each step names its course by English title, so an unknown title stops the seed ([file format](src/FitEdu.Shared/JSON/Paths/README.md)). |
> | `Showcase/` | 6 Home-page testimonials and 6 live classes hosted by the admin account, dated on the next six weekdays after the seed date (UTC) and capped at 6 people like the video call ([file format](src/FitEdu.Shared/JSON/Showcase/README.md)). |
>
> The blog articles are seeded from code: `src/FitEdu.Application/DTOs/Blog/BlogSeedData.cs` holds 4 fitness articles in English and Greek (progressive overload, protein, sleep, a five-minute warm-up) by "FitEdu", with covers under `wwwroot/images/blog/` and English keyword tags (Strength, Nutrition, Recovery, Mobility, Beginners) that the cards and article pages show in the page language (`BlogTagLabels`, `HomeRes.BlogTag_*`).
>
> The three subscription plans are kept in line with the code at every start, in every environment: `SubscriptionPlanSeeder` adds a missing plan and updates the texts, price, period and features of a stored one in place (a plan switched off stays off). It writes Free (starter courses and the exercise library, 1 active course), Plus (every Free and Plus course plus assessments, 10 active courses) and Pro (everything, plus certificates and priority support), each with an English and a Greek description. Live classes are open to every signed-in member, so no plan sells them.
>
> `SeedContentIntegrityTests` checks every seed file (counts, Greek text, exercise slugs and photos — every library exercise has both photos and its slugs match docs/assets/exercise-slugs.txt — language-neutral `reps`, Greek imperatives, Greek titles in sentence case) and the resx files (EN, EL and Designer keys match; no untranslated Greek copies; a `CourseRes` label for every level, goal and equipment code). Copy-style checks enforce [docs/LANGUAGE-GLOSSARY.md](docs/LANGUAGE-GLOSSARY.md), the EN/EL wording rulebook: no gender slashes in Greek, «» quotes in Greek resx, "…" instead of "...", Greek list letters (Α, Β), British "enrolment", sentence case for short English labels, and unique Greek exercise names with lowercase brackets. It also keeps vocabulary left over from the previous, non-fitness product out of the seed JSON, every resx file and the C# seed data (`BlogSeedData.cs`, the `Infrastructure/Seeding` seeders such as `SubscriptionPlanSeeder.cs`, and `DatabaseSeedingExtensions.cs`) and out of the member-facing text written in C# (the assistant prompt in `AssistantService.cs`, the certificate text in `CertificateService.cs`, the email wording in `EmailTemplates.cs`, the Swagger request examples in `OpenApiExtensions.cs`). `RealSeedJsonSeedingTests` runs the real seeders on these folders and checks every seeded text against its SQL Server column length, so a broken file fails `dotnet test` instead of a fresh database.

> **Never commit `.env`** — it is already in `.gitignore`. Use `.env.template` to document which keys are needed.

> **Known build issue (OpenApi pin):** package versions are pinned centrally in `Directory.Packages.props`, and committed `packages.lock.json` files with `--locked-mode` restores (`tools/check.ps1`) guard against drift. If a `restore`/`build` ever fails with a `Microsoft.OpenApi` version conflict (some restore paths silently rewrite that pin), recover with `git checkout Directory.Packages.props` (and any changed `.csproj`), then restore again.
>
> **Known build issue (SDK-supplied lock entry):** `src/FitEdu.Web/packages.lock.json` carries a `Direct` entry for `Microsoft.AspNetCore.App.Internal.Assets` that **no file in this repo declares** — its version comes from the installed .NET SDK's bundled-versions props. So an SDK servicing update changes what restore resolves, and `--locked-mode` then fails on a lock file nobody edited. This has already required seven manual bumps (`9d8764c` → 10.0.10, `2df6bac` → 10.0.11, `1513d66` → 10.0.12, 10.0.13 with SDK 10.0.402 on 2026-10-18, 10.0.14 with SDK 10.0.403 on 2026-10-30, 10.0.15 with SDK 10.0.404 on 2026-11-15, and 10.0.16 with SDK 10.0.405 on 2026-12-27). Recovery when it happens locally is the same each time: `dotnet restore FitEdu.sln --force-evaluate` and commit the refreshed lock file. **The lock entry matches the SDK it was refreshed with:** `$PinnedSdkVersion` in `tools/check.ps1` names it (10.0.405, which bundles ASP.NET Core 10.0.16), and the script stops before the restore when `dotnet --version` resolves another SDK (an unpinned SDK broke the build on 2026-10-30 and on 2026-09-09 as soon as SDK 10.0.401 shipped with 10.0.12). **The SDK and the lock entry are one unit and must be changed together** — editing the lock file alone breaks the locked-mode restore just as surely as letting the SDK float did, which is exactly what happened on 2026-09-12 when `1513d66` moved the lock to 10.0.12 while the pin still said 10.0.400. So after any `--force-evaluate` refresh, commit the refreshed lock file only together with the new `$PinnedSdkVersion`. The upstream problem — a lock file containing an SDK-supplied package cannot be shared across SDK versions — is tracked at [dotnet/aspnetcore#64897](https://github.com/dotnet/aspnetcore/issues/64897).

---

## Tech Stack

| Layer | Technology |
|-------|------------|
| Runtime | .NET 10 |
| Frontend / Backend | Blazor SSR + ASP.NET Core Web API |
| ORM | Entity Framework Core 10 (SQL Server) |
| Auth | ASP.NET Core Identity · Cookie (SSR) · JWT Bearer · Refresh tokens |
| Real-time | SignalR — chat (`/hubs/chat`), video-call signaling (`/hubs/call`), and notifications (`/hubs/notifications`) |
| Video calls | Self-hosted WebRTC (P2P mesh, up to 6 participants) with SignalR signaling |
| API docs | OpenAPI (`Microsoft.AspNetCore.OpenApi`) + Swagger UI — `/swagger` (Development only) |
| PDF | QuestPDF 2026.8.0 (certificates: one landscape page in the brand palette with the dumbbell mark) |
| Localization | English + Greek (`.resx`); the Greek culture uses a 24-hour clock (`21:00`), and the loopback API calls and the chat/call hub connections carry the page language as `Accept-Language`, so server and hub errors come back in that language |
| Testing | xUnit + Shouldly + NSubstitute · EF Core InMemory/SQLite · `WebApplicationFactory` · Playwright e2e (local) |
| Checks | Local only: `tools/check.ps1` (no GitHub Actions) |
| Logging | Custom daily file logger |
| Email | MailKit `SmtpEmailService` whenever `Email:Smtp:Host` is configured, behind an in-memory `EmailOutbox` that `EmailDispatcher` empties in the background (a request never waits for the relay; a send times out after `Email:Smtp:TimeoutSeconds`, default 15; a message still waiting when the app stops is lost); `StubEmailService` (logs to file) as the Development fallback; startup throws in Production if neither. Both take their subjects and bodies from `EmailTemplates`, in English or Greek: the request language when the member asks for the email, the member's stored language when an admin triggers it |
| Security | HSTS · Content-Security-Policy · `X-Content-Type-Options` · `X-Frame-Options` · `Referrer-Policy` · `Permissions-Policy` |
| AI Assistant | Local Ollama sidecar via `Microsoft.Extensions.AI` — `qwen3:8b` chat (tool-calling agent) + `bge-m3` embeddings, auto-pulled at startup, no cloud API |

---

## Solution Structure

```
FitEdu.sln
├── src/
│   ├── FitEdu.Domain/          Entities, enums, value objects — no framework dependencies
│   ├── FitEdu.Application/     Service interfaces, DTOs, application services, entity→DTO mapping helpers (Mappings/)
│   ├── FitEdu.Infrastructure/  EF Core DbContext, migrations, service implementations
│   ├── FitEdu.Web/             Blazor SSR + API controllers — the only deployable project
│   └── FitEdu.Shared/          Localization resources (.resx EN/EL + Designer classes), JSON seed data
├── docs/                                Runbook, deployment notes, adding-a-field checklist, asset manifest and licences, screenshots, EN/EL language glossary
├── tests/                               Unit, integration, e2e (Playwright), and shared test-support projects
├── tools/check.ps1                      Every local check in one script (restore, build, style, tests; -Migrations adds LocalDB)
├── tools/azure-demo/                    PowerShell script that puts a free public demo on Azure (see its README)
├── tools/assets/                        Node scripts that convert and render the shipped images (see its README)
├── tools/responsive-check/              Node sweep that checks every page at phone and desktop size (see its README)
└── tools/shared/                        Headless Chrome launcher both tool folders use (needs PLAYWRIGHT_CORE)
```

> Adding a field to an entity touches several layers (entity → EF config → migration → DTO → mapping helper → controller → consumer → page → resx). Follow the checklist in [docs/ADDING-A-FIELD.md](docs/ADDING-A-FIELD.md) so no step is missed — a skipped step surfaces as a silently blank value, not an error.

---

## Quality & Tests

Run the full suite locally:

```bash
dotnet test FitEdu.sln
```

The test projects mirror the application layers under `tests/`: `Domain.Tests`, `Application.Tests`, `Infrastructure.Tests`, and `Web.Tests`, plus `FitEdu.TestSupport` for shared fixtures. On 2026-11-15 the suite ran 2,093 tests: Domain 208, Application 563, Infrastructure 274 and Web 1,048 (the Web project includes the bUnit component tests, the asset-licence guard and the integration tests; Infrastructure includes the seed-content guards). The suite uses free/permissive test dependencies only: xUnit, Shouldly, NSubstitute, EF Core InMemory/SQLite, and `Microsoft.AspNetCore.Mvc.Testing`.

Web integration tests boot the real ASP.NET Core pipeline through `WebApplicationFactory<Program>`. The test host supplies dummy JWT/admin settings, runs in Development, swaps SQL Server for InMemory, and uses SQLite only for provider behaviors InMemory cannot execute, such as `EF.Functions.Like` or `ExecuteUpdateAsync`.

There is no GitHub Actions; every check runs locally with `pwsh tools/check.ps1`: a locked-mode restore, a Release build that fails on any compiler or analyzer warning (`-warnaserror`; the solution builds warning-free), a **code-style gate** (`dotnet format style --verify-no-changes` — a file that drifts from `.editorconfig` fails the check), and `dotnet test`. With `-Migrations` it also applies the full migration chain to a throwaway LocalDB database (dropped afterwards) to catch migrations that pass on InMemory/SQLite but break on SQL Server. There is no coverage gate or coverage artifact yet; the definition of done is a green `tools/check.ps1`. Style and the recommended analyzers also run in every local build (`EnforceCodeStyleInBuild`), surfacing as warnings rather than blocking day-to-day work.

### End-to-end tests (local)

A Playwright smoke suite under [`tests/e2e/`](tests/e2e/README.md) covers the browser-only behaviors the .NET suite can't reach: login through the real auth redirect chain, a consumer-backed page actually rendering data (the silent-blank-render failure mode), the Greek culture switch, the key public pages fitting phone and desktop screens with working images, the admin blog editor loading the vendored Quill (and falling back to a plain text box without it), and a two-user video call connecting with fake media (24 tests in five spec files: 16 of them are the eight public pages on a phone and a desktop screen). It runs locally on demand (needs Node.js and the seeded Development database — it is not part of `tools/check.ps1`):

```bash
cd tests/e2e
npm install
npx playwright install chromium   # first time only
npx playwright test
```

### Responsive sweep (local)

[`tools/responsive-check/`](tools/responsive-check/README.md) opens every page of a running app as a guest, a student and an admin, at 375×812 and 1280×800, in English and Greek, and reports sideways scrolling, broken images, console errors and failed requests, visible error messages, the phone tab bar, small tap targets, raw resource keys and English-looking text on Greek pages. When the student is enrolled nowhere it first enrols them in a free programme, so the lesson page itself is checked. It needs no `npm install` (it borrows an existing `playwright-core`, named by the required `PLAYWRIGHT_CORE` variable, and the installed Chrome). With the app running, pass the seeded passwords in `FITEDU_STUDENT_PASSWORD` and `FITEDU_ADMIN_PASSWORD` and run `node tools/responsive-check/check-pages.mjs http://127.0.0.1:5090 <output-folder>` (keep the folder outside the repo); it writes `report.md`, `report.json` and two screenshots per visit, and exits non-zero on any defect. The 2026-10-13 sweep visited 65 role and page pairs at both sizes in both languages (260 visits) with no defects; `/admin/audit` was added to the list since, so a sweep now covers 66 pairs.

### Monitoring & diagnostics

The app exposes two health endpoints for uptime probes and orchestrators:

- `GET /health/live` — liveness (process is up; runs no checks).
- `GET /health/ready` — readiness (database reachable; the AI assistant reports `Degraded`, not down, when Ollama is unreachable).

For live runtime metrics (GC, thread pool, request rate, exceptions) without any extra setup, attach the built-in .NET counters to a running instance:

```bash
dotnet counters monitor -n FitEdu.Web
```

A full metrics/tracing stack (OpenTelemetry + an OTLP backend) is intentionally *not* wired in — this single-instance project has no metrics backend to ship to, and `dotnet-counters` plus the daily log error-digest cover live diagnostics. Adopting OpenTelemetry is the documented next step if the app is ever run unattended (see the observability audit, kept in the project records: `.claude/project/FitEdu/docs/plans/38-audit-observability.md`).

---

## API Documentation (Swagger / OpenAPI)

Interactive API docs are generated from the code (built-in `Microsoft.AspNetCore.OpenApi` + Swagger UI) and served **in Development only**:

| Resource | URL |
|----------|-----|
| Swagger UI | `https://localhost:7090/swagger` |
| OpenAPI document (JSON) | `https://localhost:7090/openapi/v1.json` |

**Authorize / test secured endpoints:** click **Authorize** in Swagger UI, then paste a JWT obtained from `POST /api/auth/login` — paste the token value only (the `Bearer ` prefix is added for you). The lock icon on each operation reflects whether it requires authentication.

**What's covered:**
- Every API controller, grouped by tag (e.g. *Authentication*, *Courses*, *Admin · Users & Roles*), with summaries, parameter descriptions, response codes (`200 / 201 / 204 / 400 / 401 / 403 / 404 / 409 / 500`), and request-body examples pre-filled for "Try it out".
- The five browser-navigation endpoints (`/culture/set`, `/auth/complete`, `/auth/exit-impersonation`, `/auth/signout`, `/sitemap.xml`) under the **Infrastructure** tag.
- The **SignalR chat hub** (`/hubs/chat`) — documented in the document description (invoke methods, server events, query-string JWT auth) with the `ChatMessageDto` / `ChatNotificationDto` payload shapes under **Schemas**. SignalR is not a REST protocol, so it appears as reference rather than callable operations.
- The **AI Assistant chat endpoint** (`POST /api/assistant/chat`) — a normal HTTP operation but with a `text/event-stream` (Server-Sent Events) response; the document description explains the `AssistantStreamEvent` frame shape (see [AI Assistant](#ai-assistant)).
- The **SignalR call hub** (`/hubs/call`) is the WebRTC signaling channel for video calls; like the chat hub it is a bidirectional WebSocket protocol, so it is not represented as callable REST operations (see [Video Calls](#video-calls)).

> **Production:** the Swagger UI and `/openapi/v1.json` endpoints are mapped only when `ASPNETCORE_ENVIRONMENT=Development`; they are **not** exposed in Production.

**Implementation:** `src/FitEdu.Web/OpenApi/OpenApiExtensions.cs` (info metadata, JWT bearer security scheme, per-operation security/lock, parameter & response descriptions, request examples, hub documentation). Action/DTO summaries flow into the doc via `<GenerateDocumentationFile>` on the `FitEdu.Web` and `FitEdu.Application` projects.

The tables below are a quick static reference; **Swagger UI is the authoritative, always-current source.**

---

## Endpoints

### Auth — `api/auth`

| Method | Route | Description | Auth |
|--------|-------|-------------|------|
| `POST` | `api/auth/register` | Register new user (Student role). Needs a date of birth; under 15 on the members' date (Greece's age of digital consent) is refused, so there is no parental-consent flow | No |
| `POST` | `api/auth/confirm-email` | Confirm email with the `userId` and `token` of the emailed link (body: `ConfirmEmailRequestDto`) | No |
| `POST` | `api/auth/login` | Log in — returns JWT + refresh token | No |
| `POST` | `api/auth/forgot-password` | Request password-reset email (an unconfirmed account gets its confirmation link instead; one email per account every 2 minutes) | No |
| `POST` | `api/auth/resend-confirmation` | Ask for the confirmation email again (body: `ResendConfirmationRequestDto`; the same answer for every email, one email per account every 2 minutes) | No |
| `POST` | `api/auth/reset-password` | Reset password with token | No |
| `GET` | `api/auth/me` | Current user info from JWT | Yes |
| `POST` | `api/auth/refresh` | Rotate refresh token — returns new JWT + refresh token pair | No |
| `POST` | `api/auth/dev/reset-password` | Dev-only: the e2e suite's sign-in fixture, resets a password without email (**compiled out in Release builds**) | Dev |

### Profile — `api/profile`

| Method | Route | Description | Auth |
|--------|-------|-------------|------|
| `GET` | `api/profile` | Get current user's profile | Yes |
| `PUT` | `api/profile` | Update profile; a new date of birth must meet the sign-up age (15), a null one keeps the stored date | Yes |
| `DELETE` | `api/profile` | Delete own account (GDPR erasure); the body carries `currentPassword`; returns `204 No Content`, `400` for a wrong password, `403` while an admin is logged in as the member | Yes |
| `GET` | `api/profile/export` | Download own data (GDPR access/portability); `403` while an admin is logged in as the member | Yes |
| `POST` | `api/profile/avatar` | Upload avatar | Yes |
| `GET` | `api/profile/avatar` | Get avatar | Yes |
| `POST` | `api/profile/change-password` | Change password; ends every session of the member (the page signs in again by itself); `403` while an admin is logged in as the member | Yes |
| `GET` | `api/profile/health-consent` | The member's consent for self-assessment answers (date or null) and how many submissions are stored | Yes |
| `POST` | `api/profile/health-consent` | Give that consent; `403` while an admin is logged in as the member | Yes |
| `DELETE` | `api/profile/health-consent` | Withdraw it and delete every stored self-assessment answer; `403` while an admin is logged in as the member | Yes |
| `GET` | `api/profile/training-stats` | Home dashboard stats: workouts completed, minutes trained, daily streak (days of the members' time zone, `Site:TimeZone`), the programme to continue, goal and level | Yes |

### Courses — `api/courses`

The catalogue reads are public so guests can browse programmes: a guest gets no enrolment or progress, and the detail shows lesson titles, kinds, minutes and exercise counts but never lesson content. Joining, lessons, completion and writing a review need a signed-in member. The catalogue keeps its filters and page number in the address (`/courses?category={id}&search=core&goal=FatLoss&level=Beginner&equipment=none&page=2`), so other pages can link to a filtered list and Back returns to it. The pages `/courses` and `/courses/{id}` are open to guests too (the guest header and menu link to **Programmes**; the phone tab bar keeps its four guest tabs): a guest sees no plan banner, paid programmes link to `/pricing`, and a programme page offers **Sign up free to start** (`/register?returnUrl=/courses/{id}`) and **Log in** (`/login?returnUrl=/courses/{id}`) in place of Join. Both bring them back to the programme: the sign-up page passes the return address on to its log-in links, and the log-in page to its sign-up link; an address that points to another site is dropped.

| Method | Route | Description | Auth |
|--------|-------|-------------|------|
| `GET` | `api/courses` | List published courses (optional `?categoryId=` and `?search=` filters — see [Content Categories](#content-categories) — plus `?goal=` and `?level=` by enum name and `?equipment=` by one equipment code). Items carry level, goal, equipment, weeks, sessions per week, a cover image URL and, for a member, whether they joined (`isEnrolled`) and finished (`isCompleted`) it | No |
| `GET` | `api/courses/{courseId}` | Course detail with modules, lessons and the same fitness fields | No |
| `GET` | `api/courses/enrolment-count` | How many programmes the member has joined, counted the same way as the plan limit (the catalogue's plan banner shows it) | Yes |
| `POST` | `api/courses/{courseId}/enroll` | Enroll in a course | Yes |
| `GET` | `api/courses/lessons/{lessonId}` | Lesson detail, including the prescribed exercises (sets, reps, rest, notes, photos) in lesson order | Yes |
| `POST` | `api/courses/lessons/{lessonId}/complete` | Mark lesson complete | Yes |
| `GET` | `api/courses/{courseId}/reviews` | Approved reviews and aggregate rating of a published course (none for an unpublished one), and the caller's own review (none for a guest) — see [Course Reviews](#course-reviews) | No |
| `POST` | `api/courses/{courseId}/reviews` | Create/update own review (enrolled only; edits reset it to Pending for moderation) | Yes |

### Exercises — `api/exercises`

The public exercise library (published exercises only). Photos are served from `/images/exercises/{slug}/0.webp` (start position) and `1.webp` (end position). The public pages `/exercises` (library grid with muscle, level, type and equipment filters, search and pages, all kept in the address such as `/exercises?muscle=chest&page=2`, so a link or Back shows the same list) and `/exercises/{slug}` (photos, muscles, steps and the workouts that use it) read these endpoints.

| Method | Route | Description | Auth |
|--------|-------|-------------|------|
| `GET` | `api/exercises` | Paged list ordered by name (`?page=1&pageSize=24&lang=en`; optional `search`, `muscle`, `equipment`, `level`, `category` filters) | No |
| `GET` | `api/exercises/facets` | Every muscle, equipment, level and category value with its exercise count (drives the filter chips; cached for 60 s) | No |
| `GET` | `api/exercises/{slug}` | Exercise detail with muscles, force, mechanic and step-by-step instructions (`?lang=en`) | No |
| `GET` | `api/exercises/{slug}/lessons` | Lessons of published courses that prescribe the exercise (`?lang=en`) | No |

### Lesson Assets — `api/lessons`

| Method | Route | Description | Auth |
|--------|-------|-------------|------|
| `GET` | `api/lessons/{lessonId}/asset?type=pdf\|video` | Download lesson PDF or video (enrolled members of a published programme only; `ETag` and range requests, `Cache-Control: private, no-cache`) | Yes (or an `assetToken`) |

### Assessments — `api/assessments`

| Method | Route | Description | Auth |
|--------|-------|-------------|------|
| `GET` | `api/assessments` | List published assessments (paged; `403` on a plan without assessments, see [Self-assessments](#self-assessments); optional `?categoryId=` and `?search=` filters — see [Content Categories](#content-categories)) | Yes |
| `GET` | `api/assessments/{id}` | Assessment detail; `403` on a plan without assessments or below the one this assessment asks for | Yes |
| `POST` | `api/assessments/{id}/submit` | Submit answers (`AnswersJson` max 50 000 chars; a multi-select answer is a JSON array of the ticked options, since options may contain commas); `403` without the consent for self-assessment answers, and while an admin is logged in as the member | Yes |
| `GET` | `api/assessments/mine` | Current user's submissions, each answer under its question label (paged, sortable; `?lang=en`) | Yes |
| `GET` | `api/assessments/mine/completed` | Ids of the assessments the current user has submitted at least once (the completed marks in the list) | Yes |

### Categories — `api/categories`

| Method | Route | Description | Auth |
|--------|-------|-------------|------|
| `GET` | `api/categories?scope=courses\|assessments&lang=en` | Categories with ≥1 published item in the scope, with counts (drives the browse/filter chips). Public for both scopes because the guest course catalogue shows the chips; for assessments a guest learns only category names and counts, while the assessments stay members-only | No |

### Certificates — `api/certificates`

| Method | Route | Description | Auth |
|--------|-------|-------------|------|
| `GET` | `api/certificates/my` | List current user's certificates | Yes |
| `POST` | `api/certificates/issue/{courseId}` | Issue certificate for completed course (certificate-enabled plan required) | Yes |
| `GET` | `api/certificates/{certificateId}/download` | Download certificate PDF in the member's language (English or Greek); each language is rendered on its own first download and kept | Yes |
| `GET` | `api/certificates/verify/{verificationId}` | Public certificate verification | No |

### Learning Paths — `api/paths`

Curated, ordered sequences of courses (see [Learning Paths](#learning-paths)). Public catalog; reads the caller's identity when present to project per-user step progress.

| Method | Route | Description | Auth |
|--------|-------|-------------|------|
| `GET` | `api/paths` | Published learning paths for the catalog (`?lang=en`) | No |
| `GET` | `api/paths/{id}` | Path detail with ordered steps and, for signed-in users, per-step progress (locked / next / done) | No |

### Landing — `api/landing`

Numbers and showcase for the guest home page in one call. The page's numbers strip shows four tiles: programmes, exercises, lessons, and the member count once it reaches 100 (before that, the published self-assessments take the fourth place).

| Method | Route | Description | Auth |
|--------|-------|-------------|------|
| `GET` | `api/landing` | Published course and lesson counts, exercise, member and published self-assessment counts, the six most-enrolled courses, and whether a custom hero photo is set (`?lang=en`; cached for 60 s per language) | No |

### Scheduled Sessions — `api/sessions`

Upcoming live sessions an admin schedules and users register for (see [Scheduled Sessions](#scheduled-sessions)).

| Method | Route | Description | Auth |
|--------|-------|-------------|------|
| `GET` | `api/sessions` | Upcoming (Scheduled/Live) sessions, soonest first (`?lang=en`) | Yes |
| `POST` | `api/sessions/{id}/register` | Register the current user for a session | Yes |
| `POST` | `api/sessions/{id}/unregister` | Unregister from a session | Yes |
| `POST` | `api/sessions/{id}/link-call` | Record the video-call session a participant started for this scheduled session | Yes |

### Subscriptions — `api/subscriptions`

| Method | Route | Description | Auth |
|--------|-------|-------------|------|
| `GET` | `api/subscriptions/plans` | List plans, with the description in the chosen language (`?lang=en`) | No |
| `GET` | `api/subscriptions/status` | Current user's subscription status | Yes |
| `POST` | `api/subscriptions/checkout` | Take a plan: the Development mock assigns it at once without a charge; everywhere else `503`, because no payment provider is connected | Yes |
| `POST` | `api/subscriptions/webhook` | Stripe webhook: checks the signature and the age of the event and acknowledges it; events are not processed yet | No (signed) |
| `POST` | `api/subscriptions/cancel` | Cancel the plan; it stays active until the end of the paid period (`409` when already cancelled) | Yes |
| `GET` | `api/subscriptions/billing` | Billing history | Yes |

### Chat — `api/chat` + SignalR `/hubs/chat`

| Method | Route | Description | Auth |
|--------|-------|-------------|------|
| `GET` | `api/chat/conversations` | List conversations | Yes |
| `GET` | `api/chat/conversations/{conversationId}/messages` | Load messages | Yes |
| `POST` | `api/chat/conversations/start` | Start conversation | Yes |
| `DELETE` | `api/chat/conversations/{conversationId}` | Delete conversation | Yes |
| `GET` | `api/chat/users` | Users available to chat | Yes |
| `GET` | `api/chat/unread-count` | Unread message count | Yes |
| — | `/hubs/chat` (SignalR) | Real-time hub | Yes (JWT via query string) |

### Video Calls — SignalR `/hubs/call`

Video calls have **no REST endpoints** — everything runs over the SignalR hub (WebRTC signaling) plus browser-to-browser media. Like chat, they are available to **every authenticated user**. See [Video Calls](#video-calls) for the full flow.

| Method | Route | Description | Auth |
|--------|-------|-------------|------|
| — | `/hubs/call` (SignalR) | Call signaling hub — `StartCall` / `AcceptCall` / `DeclineCall` / `CancelCall` / `LeaveCall` / `InviteToCall` / `RejoinCall` / `UpdateMediaState` / `GetCallableUsers`, plus `SendOffer` / `SendAnswer` / `SendIceCandidate` for WebRTC negotiation | Yes (JWT via query string) |

### Notifications — `api/notifications` + SignalR `/hubs/notifications`

An in-app notification inbox with a bell badge and live push (see [Notifications](#notifications)). Available to every authenticated user.

| Method | Route | Description | Auth |
|--------|-------|-------------|------|
| `GET` | `api/notifications` | Paged, sortable notification history (`?page=&pageSize=&sortBy=&sortDir=`) | Yes |
| `GET` | `api/notifications/unread-count` | Unread count for the bell badge | Yes |
| `POST` | `api/notifications/{id}/read` | Mark one notification read | Yes |
| `POST` | `api/notifications/read-all` | Mark all of the caller's notifications read | Yes |
| — | `/hubs/notifications` (SignalR) | Live push of new notifications | Yes (JWT via query string) |

### Blog — `api/blog`

| Method | Route | Description | Auth |
|--------|-------|-------------|------|
| `GET` | `api/blog/summaries` | Latest published summaries (`?count=6&lang=en`) | No |
| `GET` | `api/blog/{slug}` | Single article by slug (`?lang=en`) | No |

### Testimonials — `api/testimonials`

| Method | Route | Description | Auth |
|--------|-------|-------------|------|
| `GET` | `api/testimonials` | All active testimonials ordered by `DisplayOrder`, role and quote in the requested language (`?lang=en`; Greek falls back to English when a testimonial has no Greek text) | No |

### Search — `api/search`

| Method | Route | Description | Auth |
|--------|-------|-------------|------|
| `GET` | `api/search` | Site-wide search over published courses, assessments, blog articles and exercises (`?q=&limit=8&lang=en`; empty `q` returns no results; exercises are matched by name, in the title search, which gives every source a hit before any source gets a second, and beside the AI index's meaning-based hits, which hold no exercises; those hits show a snippet of the matching text in the search language) | No |

### Site Settings — `api/site`

| Method | Route | Description | Auth |
|--------|-------|-------------|------|
| `GET` | `api/site/background-image` | Landing page background image (`ETag`, cached for 5 minutes) | No |
| `POST` | `api/admin/site/background-image` | Upload landing page background image (lives under `api/admin/*` like every other admin-only surface) | Admin |

### Media — `api/media`

| Method | Route | Description | Auth |
|--------|-------|-------------|------|
| `GET` | `api/media/{*filePath}` | Serve public media files (allowed folders: `blog/covers`, `testimonials/avatars`; allowed extensions: `.jpg .jpeg .png .gif .webp`; uploads are named by a GUID, so the response is `Cache-Control: public, max-age=31536000, immutable` with `ETag` and range support) | No |

### Admin — Users — `api/admin`

| Method | Route | Description | Auth |
|--------|-------|-------------|------|
| `GET` | `api/admin/users` | List users (paged, searchable) | Admin |
| `GET` | `api/admin/users/{userId}` | User detail | Admin |
| `GET` | `api/admin/users/search` | Search users | Admin |
| `POST` | `api/admin/users/{userId}/roles/{roleName}` | Add role; the user's current sessions end and their open live connections are closed, so the next sign-in carries the new role | Admin |
| `DELETE` | `api/admin/users/{userId}/roles/{roleName}` | Remove role; the user's current sessions end and their open live connections are closed. The Admin role cannot be removed from yourself or from the last admin | Admin |
| `GET` | `api/admin/roles` | List all roles | Admin |
| `POST` | `api/admin/roles/{roleName}` | Create role | Admin |
| `POST` | `api/admin/users/{userId}/disable` | Disable user: sets `IsEnabled` to false, signs them out everywhere (new security stamp, refresh tokens revoked), closes their open live connections (chat, call and notifications; a chat or call action from a stale session is refused) and blocks sign-in; Admin accounts and your own account are refused | Admin |
| `POST` | `api/admin/users/{userId}/enable` | Enable user: sets `IsEnabled` to true and clears any lock-out date | Admin |
| `DELETE` | `api/admin/users/{userId}` | Delete user for good with their chat and call history and profile photo; returns `204 No Content`, or `409` for a member who hosts a scheduled session | Admin |
| `POST` | `api/admin/users/{userId}/force-password-reset` | Force password reset — emails reset link to user; returns `204 No Content` | Admin |
| `POST` | `api/admin/users/{userId}/set-password` | Directly set password (not for Admin accounts); the member's open live connections are closed, and they get a notice email in their stored language, with no password and no link | Admin |
| `POST` | `api/admin/users/{userId}/impersonate` | Generate temporary JWT as that user; the target must be an enabled Student, and the `auth` rate limit applies | Admin |

### Admin — Audit log — `api/admin/audit`

| Method | Route | Description | Auth |
|--------|-------|-------------|------|
| `GET` | `api/admin/audit` | The admin audit log, newest first (paged; `?memberId=` limits it to the actions done to one member, also after the account is deleted); read-only, see [Admin audit log](#admin-audit-log) | Admin |

### Admin — Courses — `api/admin/courses`

| Method | Route | Description | Auth |
|--------|-------|-------------|------|
| `GET` | `api/admin/courses` | List all courses | Admin |
| `GET` | `api/admin/courses/{id}` | Course detail with modules and enrollments | Admin |
| `POST` | `api/admin/courses` | Create course (incl. level, goal, equipment codes, weeks, sessions per week, cover exercise slug; a slug that is not a published library exercise, or an equipment code outside `Course.EquipmentCodes`, returns 400) | Admin |
| `PUT` | `api/admin/courses/{id}` | Update course (same fields and checks) | Admin |
| `DELETE` | `api/admin/courses/{id}` | Delete course | Admin |
| `POST` | `api/admin/courses/{id}/publish` | Publish | Admin |
| `POST` | `api/admin/courses/{id}/unpublish` | Unpublish | Admin |

### Admin — Modules — `api/admin/modules`

| Method | Route | Description | Auth |
|--------|-------|-------------|------|
| `GET` | `api/admin/modules/course/{courseId}` | List modules for a course | Admin |
| `GET` | `api/admin/modules/{id}` | Module detail | Admin |
| `POST` | `api/admin/modules` | Create module | Admin |
| `PUT` | `api/admin/modules/{id}` | Update module | Admin |
| `DELETE` | `api/admin/modules/{id}` | Delete module | Admin |

### Admin — Lessons — `api/admin/lessons`

| Method | Route | Description | Auth |
|--------|-------|-------------|------|
| `GET` | `api/admin/lessons/module/{moduleId}` | List lessons for a module | Admin |
| `GET` | `api/admin/lessons/{id}` | Lesson detail, including its exercise rows in order | Admin |
| `POST` | `api/admin/lessons` | Create lesson, optionally with its exercises (slug, sets, reps, rest, notes EN/EL) | Admin |
| `PUT` | `api/admin/lessons/{id}` | Update lesson; an `exercises` list replaces the lesson's exercises wholesale in list order (omit it to keep them; an unknown or unpublished slug returns 400) | Admin |
| `DELETE` | `api/admin/lessons/{id}` | Delete lesson | Admin |
| `POST` | `api/admin/lessons/{id}/upload/pdf` | Upload PDF | Admin |
| `POST` | `api/admin/lessons/{id}/upload/video` | Upload video | Admin |

### Admin — Assessments — `api/admin/assessments`

| Method | Route | Description | Auth |
|--------|-------|-------------|------|
| `GET` | `api/admin/assessments` | List assessments (paged) | Admin |
| `GET` | `api/admin/assessments/{id}` | Assessment detail | Admin |
| `POST` | `api/admin/assessments` | Create assessment | Admin |
| `PUT` | `api/admin/assessments/{id}` | Update assessment | Admin |
| `DELETE` | `api/admin/assessments/{id}` | Delete assessment | Admin |
| `POST` | `api/admin/assessments/{id}/publish` | Publish | Admin |
| `POST` | `api/admin/assessments/{id}/unpublish` | Unpublish | Admin |
| `GET` | `api/admin/assessments/{id}/submissions` | List submissions | Admin |

### Admin — Categories — `api/admin/categories`

| Method | Route | Description | Auth |
|--------|-------|-------------|------|
| `GET` | `api/admin/categories` | List categories with usage counts (paged) | Admin |
| `GET` | `api/admin/categories/all` | All categories (unpaged) — for course/assessment editor dropdowns | Admin |
| `POST` | `api/admin/categories` | Create category | Admin |
| `PUT` | `api/admin/categories/{id}` | Rename category | Admin |
| `DELETE` | `api/admin/categories/{id}` | Delete category — referencing courses/assessments become uncategorized, not hidden | Admin |

### Admin — Blog — `api/admin/blog`

| Method | Route | Description | Auth |
|--------|-------|-------------|------|
| `GET` | `api/admin/blog` | List articles (paged, searchable) | Admin |
| `GET` | `api/admin/blog/{id}` | Article detail | Admin |
| `POST` | `api/admin/blog` | Create article | Admin |
| `PUT` | `api/admin/blog/{id}` | Update article | Admin |
| `POST` | `api/admin/blog/{id}/publish` | Publish | Admin |
| `POST` | `api/admin/blog/{id}/unpublish` | Unpublish | Admin |
| `DELETE` | `api/admin/blog/{id}` | Delete article | Admin |
| `POST` | `api/admin/blog/{id}/upload/cover` | Upload cover image | Admin |

### Admin — Testimonials — `api/admin/testimonials`

| Method | Route | Description | Auth |
|--------|-------|-------------|------|
| `GET` | `api/admin/testimonials` | List testimonials (paged) | Admin |
| `GET` | `api/admin/testimonials/{id}` | Testimonial by id | Admin |
| `POST` | `api/admin/testimonials` | Create | Admin |
| `PUT` | `api/admin/testimonials/{id}` | Update | Admin |
| `POST` | `api/admin/testimonials/{id}/toggle-active` | Toggle active | Admin |
| `POST` | `api/admin/testimonials/{id}/move-up` | Move up | Admin |
| `POST` | `api/admin/testimonials/{id}/move-down` | Move down | Admin |
| `POST` | `api/admin/testimonials/{id}/upload/avatar` | Upload avatar | Admin |
| `DELETE` | `api/admin/testimonials/{id}/avatar` | Remove avatar | Admin |
| `DELETE` | `api/admin/testimonials/{id}` | Delete | Admin |

### Admin — Learning Paths — `api/admin/paths`

| Method | Route | Description | Auth |
|--------|-------|-------------|------|
| `GET` | `api/admin/paths` | List all learning paths (paged) | Admin |
| `GET` | `api/admin/paths/{id}` | Path detail with steps | Admin |
| `POST` | `api/admin/paths` | Create path (unpublished, no steps) | Admin |
| `PUT` | `api/admin/paths/{id}` | Update path details | Admin |
| `POST` | `api/admin/paths/{id}/publish` | Publish to the public catalog | Admin |
| `POST` | `api/admin/paths/{id}/unpublish` | Unpublish | Admin |
| `DELETE` | `api/admin/paths/{id}` | Delete path and its steps | Admin |
| `POST` | `api/admin/paths/{id}/steps` | Append a course as the next step | Admin |
| `DELETE` | `api/admin/paths/{id}/steps/{stepId}` | Remove a step (remaining steps re-sequenced) | Admin |
| `POST` | `api/admin/paths/{id}/steps/{stepId}/move-up` | Move a step one position earlier | Admin |
| `POST` | `api/admin/paths/{id}/steps/{stepId}/move-down` | Move a step one position later | Admin |

### Admin — Scheduled Sessions — `api/admin/sessions`

| Method | Route | Description | Auth |
|--------|-------|-------------|------|
| `GET` | `api/admin/sessions` | List all scheduled sessions (paged) | Admin |
| `POST` | `api/admin/sessions` | Create a session (the creating admin becomes host) | Admin |
| `PUT` | `api/admin/sessions/{id}` | Update session details | Admin |
| `POST` | `api/admin/sessions/{id}/cancel` | Cancel a session | Admin |

### Admin — Course Reviews — `api/admin/course-reviews`

| Method | Route | Description | Auth |
|--------|-------|-------------|------|
| `GET` | `api/admin/course-reviews` | Moderation queue (paged; `?status=Pending\|Approved\|Rejected`) | Admin |
| `POST` | `api/admin/course-reviews/{id}/approve` | Approve — makes the review visible on the course page | Admin |
| `POST` | `api/admin/course-reviews/{id}/reject` | Reject a pending review | Admin |

### Admin — Analytics — `api/admin/analytics`

| Method | Route | Description | Auth |
|--------|-------|-------------|------|
| `GET` | `api/admin/analytics/summary` | Dashboard summary | Admin |

### AI Assistant — `api/assistant`

| Method | Route | Description | Auth |
|--------|-------|-------------|------|
| `POST` | `api/assistant/chat?lang=en\|el` | Grounded, streaming answer — response is `text/event-stream`, not JSON (see [AI Assistant](#ai-assistant)) | Yes |
| `GET` | `api/assistant/status` | Whether the local model backend is reachable | Yes |

### Admin — AI Assistant — `api/admin/assistant`

| Method | Route | Description | Auth |
|--------|-------|-------------|------|
| `POST` | `api/admin/assistant/reindex` | Re-index published content immediately instead of waiting for the next scheduled pass | Admin |

---

## Roles

| Role | Access |
|------|--------|
| `Admin` | Full access — content authoring, user/role management, site settings |
| `Student` | Enroll in courses, follow learning paths, view lessons, take assessments, review courses, register for scheduled sessions, chat and call, manage profile/subscription, download certificates |

---

## Configuration

All secrets are loaded from `.env` at startup (see `.env.template`). The `.env` file is gitignored — never commit it.

| Key | Where | Notes |
|-----|-------|-------|
| `ConnectionStrings__DefaultConnection` | `.env` | Full SQL Server connection string. `appsettings.json` intentionally blank. Dev default (with `TrustServerCertificate=True`) is in `appsettings.Development.json`. |
| `Jwt__Key` | `.env` | **≥ 32 bytes required** — startup throws if shorter. |
| `Jwt:AccessTokenExpirationMinutes` | `appsettings.json` | Default `15`. |
| `Jwt:RefreshTokenExpirationDays` | `appsettings.json` | Default `7`. |
| `AdminUser__Password` | `.env` | Admin seed account password. |
| `SeedData__StudentPassword` | `.env` | Seed student password. Required whenever sample content is seeded (`SeedData:Enabled = true`, plus `SeedData:AllowOutsideDevelopment = true` outside Development). |
| `Payment:MockEnabled` | `appsettings.Development.json` | `true` in dev: checkout assigns the plan without a charge. Ignored outside Development, where checkout answers `503` (no payment provider is connected). |
| `Payment__WebhookSecret` | `.env` | Stripe HMAC signing secret for the webhook, which only verifies events so far. Leave unset in dev. |
| `AllowedHosts` | `.env` or env var | Default `localhost;127.0.0.1`. **Set to your production domain** (e.g. `fitedu.com;www.fitedu.com`) before deploying. |
| `SelfBaseUrl` | `.env` | The app's own real bound base address (used for its self-calling loopback API consumers). Defaults to `https://localhost:7090` in Development only — **startup throws** outside Development if unset or still pointing at localhost. |
| `SelfCall__Secret` | `.env` (optional) | The secret the app's own HttpClients send in `X-FitEdu-Self-Call` so the rate limiters do not count its own calls against an outside address (outside Development it calls itself at `SelfBaseUrl`). Unset: a random secret is made at every start, which is right for one instance. Set it (≥ 32 characters, the same on every instance) only when several instances call each other through a load balancer. Never logged; startup throws when it is set shorter than 32 characters. |
| `DataProtection__CertificatePath` (+ `CertificatePassword`) or `DataProtection__CertificateThumbprint` | `.env` (optional) | A certificate that encrypts the Data Protection keys (they sign the auth cookies and encrypt the assessment answers) on every OS: a `.pfx` file with its password, or a certificate with a private key in the CurrentUser/LocalMachine `My` store. **Startup throws** when the file is missing, the password is wrong, the certificate has no private key, the thumbprint is not found, or both are set. Without one, Windows keeps DPAPI (only this Windows account on this machine can read the keys) and Linux stores the keys unencrypted; outside Development the start logs one warning. Back the certificate up offline: a database restored onto another host or account loses every sign-in session and every encrypted assessment answer without it (see [docs/DEPLOYMENT.md](docs/DEPLOYMENT.md#dataprotection-key-ring)). |
| `Email__Smtp__Host` (+ `Port`/`Username`/`Password`/`FromAddress`) | `.env` | SMTP relay for real email via `SmtpEmailService` (MailKit). Set it to send real mail; leave unset in Development to use the logging stub. **Required outside Development** — startup throws without it. |
| `Assistant__Enabled` / `Assistant__BaseUrl` | `.env` or `appsettings.json` | Toggle the local AI assistant (default on) and point it at a non-default Ollama host. |
| `Site:TimeZone` | `appsettings.json` | The members' time zone as an IANA id (default `Europe/Athens`). The dashboard date, the training-streak day boundary and every date and time the pages show use it (`SiteClock`), never UTC or the server's own zone; admins type class start times in it too. **Startup throws** on an unknown id. |
| `Sitemap:BaseUrl` | `appsettings.json` | Public site address (default `https://fitedu.com`). `/sitemap.xml` lists the public pages (home, programmes, exercises, paths, blog, pricing, privacy, terms), every published blog article, programme, learning path and exercise under it (a missing exercise, article or programme page answers 404 with its friendly not-found view, so crawlers drop dead addresses; when the API could not be asked it answers 503 instead, so an outage never makes a real page look gone), and `SeoHead` builds each page's canonical, Open Graph and Twitter URLs from it. **Required** — startup throws without it. |
| `App:BaseUrl` | `appsettings.json` | Public site address the links in account emails start with (`/confirm-email?userId=…&token=…`, `/reset-password?email=…&token=…`, every value URL-escaped). Taken from configuration, never from the request's `Host` header, so a forged header cannot redirect a reset link. Default `https://fitedu.com`, `https://localhost:7090` in Development. Must be an absolute `http`/`https` address without a query or fragment — startup throws otherwise. |

`appsettings.Development.json`: `SeedData:Enabled`, `SeedData:BulkStudentCount`, `SeedData:JsonPaths:*`, `Payment:MockEnabled`, dev connection string.

**Production checklist:** (see [docs/DEPLOYMENT.md](docs/DEPLOYMENT.md) for the full detail behind the SelfBaseUrl/loopback-TLS, DataProtection key-ring, and email-transport items)
- `ASPNETCORE_ENVIRONMENT=Production`
- Real `Jwt__Key` (≥ 32 bytes), `ConnectionStrings__DefaultConnection` (no `TrustServerCertificate=True`)
- `AllowedHosts` set to the production domain
- `SelfBaseUrl` set to the app's real bound address (startup throws otherwise)
- A `DataProtection:CertificatePath`/`CertificateThumbprint` certificate (backed up offline) for the key ring, so a restore onto another host or account keeps sign-in sessions and the encrypted assessment answers; without one the app logs a warning at every start
- `Email:Smtp:Host` (+ credentials) configured so `SmtpEmailService` sends real email (startup throws in Production when no SMTP host is set)
- `App:BaseUrl` set to the public site address, so the confirm and reset links in emails point at the live site
- `Payment__WebhookSecret` set if Stripe webhooks are used — the webhook endpoint returns **503** without it and never skips signature verification. (`Payment:MockEnabled` is ignored outside Development, so mock checkout can't grant free upgrades in production.)
- **Behind a reverse proxy** (nginx/Caddy/IIS ARR/cloud LB terminating TLS): the app processes `X-Forwarded-Proto`/`X-Forwarded-For` automatically and trusts a loopback (same-host) proxy. **A same-host proxy must send `X-Forwarded-For`** (nginx: `proxy_set_header X-Forwarded-For $proxy_add_x_forwarded_for;`; Caddy does by default; IIS ARR: Server Proxy Settings, "Preserve client IP in the following header: X-Forwarded-For"): the rate limiters never limit a loopback caller, so a proxy without it makes every visitor look like loopback and switches the limits off (outside Development the app logs one warning when a loopback request arrives without the header). For a proxy on a different host, list its IP(s) in `ForwardedHeaders:KnownProxies` — otherwise HTTPS redirects loop and the Secure auth cookie is refused.
- **Persistent state outside the deploy folder** so a redeploy isn't destructive: point `Storage:UploadsPath` (uploaded avatars/PDFs/videos) and `Logging:File:Directory` (log files) at durable paths; the database and DataProtection keys already live in SQL Server, not on disk.
- Migrations run automatically at startup (`MigrateAsync`, with bounded retry-with-backoff if the database isn't reachable yet); ensure the DB user has `dbcreator` or schema-alter rights on first deploy
- `/health/live` (process up, no dependency checks) and `/health/ready` (database + AI assistant status) are available for a load balancer/orchestrator to poll

**Operating it:** [docs/runbook.md](docs/runbook.md) covers backup & restore, the update/migration procedure, and first-response steps for the likely incident scenarios (app won't start, empty pages, login/email/assistant failures, admin lockout).

---

## Email

The email transport is selected at startup from configuration:

- **`Email:Smtp:Host` configured** → `SmtpEmailService` (MailKit) sends real email — point it at a local catcher (Papercut/Mailhog) in Development or any SMTP relay (SES, SendGrid SMTP, etc.) in production. Settings live under `Email:Smtp:*` (host, port, StartTLS, credentials, from address, timeout in seconds). Every account email (sign-up, forgotten password, resend confirmation, admin forced reset) is only queued (`EmailOutbox`, up to 500 waiting); `EmailDispatcher` sends them one at a time in the background and logs a failure with the subject (and the relay's status code when it refused), never the address.
- **No SMTP host, Development** → `StubEmailService` logs all emails to file instead of sending them — find links in `Logs/log-YYYY-MM-DD.txt` (search `STUB EMAIL`).
- **No SMTP host, Production** → the application **throws at startup**, so emails are never silently swallowed.

The confirmation and password-reset emails come in English or Greek (`EmailTemplates`); both say how long the link works (24 hours: `EmailTemplates.LinkLifetimeHours`, which is also the Identity token lifetime) and that the email can be ignored when the member did not ask for it. Each member's language is stored on the account (`ApplicationUser.PreferredLanguage`, `en` or `el`, default `en`): it is set at sign-up from the page language, saved again at every sign-in (the page language the member signs in from, so a switch made while signed out or a Greek browser is picked up), and can be changed on the Profile page (which switches the site to it only when the stored language changes). The anonymous forgot-password and resend-confirmation requests do not save it, since anyone who knows the email could send it. The language switcher (`/culture/set`) changes only the site language cookie, never the stored language: it is a plain GET link that any site could send a member to. Emails the member asks for themselves use the request language (the pages' loopback API calls send it as `Accept-Language`); emails someone else triggers, such as an admin's forced password reset, use the member's stored language, so a Greek member gets the Greek email even when the admin reads the site in English. When an admin sets a member's password, the member also gets a short notice email (no password, no link) through the same queue; if the queue is full the password change still stands and a warning with the member's id is logged.

In Development, with no SMTP host, open the confirmation or reset link the stub service logs (search `STUB EMAIL` in `Logs/log-<today>.txt`); no page has a self-confirm button.

One dev endpoint is left, for the Playwright e2e suite (`tests/e2e/global-setup.mjs` signs the seeded members in through it):

| Endpoint | Purpose |
|----------|---------|
| `POST api/auth/dev/reset-password` | Reset a password without an email (the e2e sign-in fixture) |

> ⚠️ It is wrapped in `#if DEBUG` and is **not compiled into Release builds**, and answers 404 outside Development: it will 404 in production.

---

## Exercise Library (public domain)

The app ships 873 exercises from [Free Exercise DB](https://github.com/yuhonas/free-exercise-db), which is released under the Unlicense (a public-domain dedication). Its names, steps and photos may be reused and edited freely; we credit the project on the exercise pages anyway.

- **Data:** each exercise has a slug, name, category, level, force, mechanic, equipment, primary and secondary muscles and numbered steps, in English and Greek. The English text is the upstream `exercises.json`, trimmed, with the instructions edited (typos fixed, British spelling, metric units), as described in [its README](src/FitEdu.Shared/JSON/Exercises/README.md); `exercises.el.json` adds the Greek name and steps. The full slug list is [docs/assets/exercise-slugs.txt](docs/assets/exercise-slugs.txt).
- **Photos:** a start and an end photo per exercise, converted to 480 px WebP by [`tools/assets/`](tools/assets/README.md) and served from `/images/exercises/{slug}/0.webp` and `1.webp`. The UI loops between the two to show the movement; when the visitor asks for reduced motion it shows both photos side by side instead.
- **Pages:** `/exercises` is the public library (search, muscle, level, type and equipment filters, pages); `/exercises/{slug}` shows the photos, muscles, steps and the workouts that use the exercise.
- **In workouts:** a lesson lists its exercises in order with sets, reps, rest and a coaching note (EN/EL). Course JSON names them by slug, and admins pick them in the lesson editor; an unknown slug stops the course seed, is refused by the admin API (400, which also refuses an unpublished exercise, since members never see one) and fails `SeedContentIntegrityTests`.

## Assets & Licences

Every image the app ships is public domain (Free Exercise DB, the Unlicense), CC0 (the Home hero photo from Wikimedia Commons) or our own work (logo, icons, social preview). [docs/assets/ASSET-MANIFEST.md](docs/assets/ASSET-MANIFEST.md) records the source, licence, where the licence is stated and the download date for each file family, quotes the licence text as it was on the download date, and lists the front-end code libraries (Bootstrap, Bootstrap Icons, Quill) and the seed data. `AssetManifestTests` fails when a shipped image has no licence row, when a row matches no file, or when a row names any other licence. Videos are deliberately not used: no CC0 exercise videos could be verified.

## Content Categories

Admins classify **courses and assessments** with a shared pool of categories, and students browse/filter the public Courses and Assessments pages by them.

- **One category per item** (nullable) drawn from a **single shared pool** used by both content types. Each category has bilingual names (`NameEn` required, `NameEl` optional, falling back to English).
- **Authoring:** pick a category in the course/assessment editor, or create one inline while authoring. A dedicated **`/admin/categories`** page manages the pool (create, rename, delete) with usage counts.
- **Browsing:** the public Courses and Assessments pages show a category chip on each card plus a filter bar of chips (with per-category counts) and a debounced search box. Both filters are applied server-side via the `?categoryId=` and `?search=` query params before pagination, so page totals stay correct.
- **Deleting a category** soft-deletes it and nulls the reference on any course/assessment that used it — that content becomes "uncategorized" and stays visible, never hidden.

## Self-assessments

Questionnaires (readiness, mobility, nutrition and so on) that a member fills in for themselves. They are descriptive: nothing is scored.

- **Who can take them:** members whose plan includes assessments (Plus and Pro). An admin can also set a required plan per assessment; the card shows it, and a lower plan is refused when opening or submitting it.
- **Consent first:** the answers can be health data, so a separate consent is asked before the first one, and the API stores nothing without it. Withdrawing it on the Profile page deletes every stored answer.
- **Answers:** checked against the questions on submit, encrypted at rest and deleted after 12 months (see [History retention](#history-retention)). Each submission keeps a copy of the questions it answered, so a later admin edit does not change the history.
- **Reading them:** the member's history (`/assessments/mine`) and the admin submissions page show each answer under its question, in the page language.

## Learning Paths

Curated, ordered sequences of courses that guide a student from one topic to the next.

- **Authoring:** an admin builds a path by appending published courses as ordered **steps** (reorderable and removable), then publishes it to the public catalog (`api/admin/paths`).
- **Per-user progress:** for a signed-in user each step is projected as **locked**, **next**, or **done** from their course completions, so the path shows exactly where to resume; anonymous visitors see the steps without progress.
- **Bilingual:** path titles and descriptions carry EN/EL like the rest of the content. The public catalog is `api/paths`.

## Course Reviews

Enrolled students can leave a **one-per-course rating and review**, moderated before it appears publicly.

- **Write:** an enrolled user posts or edits their review (`POST api/courses/{courseId}/reviews`); any edit resets it to **Pending** for re-moderation. Admins cannot review courses.
- **Read:** the course page shows approved reviews, the aggregate star rating, and the caller's own review at whatever moderation status it's in (`GET api/courses/{courseId}/reviews`).
- **Moderate:** admins work an approve/reject queue (`api/admin/course-reviews`); approving a review notifies its author (see [Notifications](#notifications)).

## Video Calls

One-to-one and group video calls, started from the existing chat. Self-hosted **WebRTC** (peer-to-peer mesh, up to 6 participants) with **SignalR** (`/hubs/call`) handling only signaling — media flows browser-to-browser and never touches the server.

- **Access:** identical to chat — **every authenticated user** can make and receive calls, regardless of role or subscription tier.
- **Features:** mic mute, camera toggle, screen share, and call events (started / missed / ended + duration) persisted into chat history. If no camera is available (none present, or held by another app/browser on the same machine), the call joins **audio-only** instead of failing.
- **"Ring anywhere":** an incoming-call overlay pops up on any page via a single call-host component mounted in the layout. 1:1 calls start from the conversation header; group calls from a multi-select picker, and participants can be added mid-call.
- **Reliability:** a background `CallRingMonitor` times out unanswered rings (45 s default), reaps disconnected participants after a short grace period, and sweeps dangling sessions left by a server restart. Ring timeout, max participants, and ICE/STUN servers are configurable under the `WebRtc` section of `appsettings.json`.

> **Browser permissions:** the site's `Permissions-Policy` header allows `camera`, `microphone`, and `display-capture` for same-origin so calls work; JWT for the call hub is passed as the `access_token` query-string parameter, same as the chat hub.

---

## Scheduled Sessions

Admin-scheduled live classes (e.g. a group mobility class or a coach Q&A) that users register for and join over the existing video-call stack.

- **Schedule:** an admin creates a session with a start time and becomes its host (`api/admin/sessions`); it can be updated or cancelled.
- **Register:** users see upcoming sessions and register or unregister (`api/sessions`). A background monitor sends registrants a reminder as the start time approaches (see [Notifications](#notifications)).
- **Join:** when a participant starts the call, the client links the live call session back to the schedule (`POST api/sessions/{id}/link-call`) so everyone joins the same room.

---

## Presence & online status

Signed-in users show a live **online/offline dot** and a **"last seen"** time across the app — in the chat conversation sidebar, the chat and call user pickers, and the admin users list.

- **How it's tracked:** presence rides on the SignalR call hub that every user's browser already holds open (established globally by the call-host component). `PresenceService` seeds from the hub's online-user snapshot and updates live on `PresenceChanged` events, so status stays current without polling and re-seeds automatically after a reconnect.
- **Last seen:** each account persists a `LastSeenAt` timestamp (`ApplicationUser.LastSeenAt`); the UI renders it as a relative time ("last seen 5 min ago") and a live event overrides the stored value the moment a user goes offline.

---

## Notifications

An in-app notification inbox with a **bell badge** and live push over SignalR (`/hubs/notifications`), available to every authenticated user.

- **What triggers one:** a new chat message, a subscription activating or ending, an approaching scheduled-session reminder, a certificate being issued, and a course review being approved.
- **Inbox:** a paged, sortable history (`api/notifications`) with an unread count for the badge, plus mark-one-read and mark-all-read. New notifications arrive live without a refresh, falling back to the stored history on reconnect.
- **Bilingual:** titles and bodies are resource-keyed (EN/EL) and formatted with per-notification arguments, and each carries a deep link to the relevant page. Certificate, review and session-reminder notifications store both the English and the Greek title, so each language shows its own (older rows hold only the English title, which both languages then show).

---

## Admin audit log

Every admin action on a member account is recorded in the `AdminAuditEntries` table: disable, enable, role added, role removed, password set, account deleted, and the start of an impersonation ("log in as user" on the admin users page, or `POST api/admin/users/{userId}/impersonate`).

- **What a row holds:** its id, the acting admin's id, the member's id, the action, a short detail (the role name for a role change, otherwise empty) and the time in UTC. Never a password, a token, an email or any free text about a person.
- **Written with the action:** the row is saved in the same database save as the action it records, so there is no action without its row and no row for an action that failed. A member erasing their own account (`DELETE api/profile`) is not an admin action and has no row. Not recorded: creating a role, and the forced password-reset email (it changes nothing on the account until the member follows the link).
- **Retention:** the two user ids are plain columns, not foreign keys, so a row outlives the member and the admin it names and never blocks or cascades an account deletion: once an account is deleted its rows keep only its id. The app never purges rows, and nothing in it edits or deletes one (the only endpoint is a GET).
- **Reading it:** admins read the log on `/admin/audit` (admin menu, "Audit log"): newest first, paged, in English or Greek, with the time in the site time zone, or through `GET api/admin/audit`. Both show an account's email only while the account exists.

## Subscriptions and plans

| Plan | Price | Active courses | Courses it opens | Extras |
|------|-------|----------------|------------------|--------|
| Free | €0 | 1 | Free | The exercise library |
| Plus | €9.99 a month | 10 | Free and Plus | Self-assessments |
| Pro | €19.99 a month | Unlimited | All | Self-assessments, certificates, priority support |

- **No real payments yet:** with `Payment:MockEnabled` in Development, checkout assigns the plan at once and marks its billing record `[MOCK]`. Everywhere else checkout answers `503`, and the Stripe webhook verifies signatures but does not process events.
- **Changing plan:** renewing the same plan early adds a period to the running one. Switching to another plan starts a new period at once, with no credit for the rest of the old one; before one paid plan replaces another the pricing page asks first. No plan renews by itself: it ends at the end of its period.
- **Cancelling:** the plan stays active until the end of its period, and until then the pricing page offers "Renew plan", which adds a period and undoes the cancellation. `SubscriptionExpirySweeper` runs every 15 minutes, moves ended subscriptions to Free, records it in the billing history and notifies the member; access already stops at the end date, before the sweep.
- **Where the plans are set:** `SubscriptionPlanSeeder`, applied at every start (see [Quickstart](#quickstart)).

## Billing records and data retention

Every checkout or plan change writes one billing record (`BillingTransactions`: the plan, the amount, the currency, the type, a short description, the payment session id and the time). The records are tax records, so they are kept for **five full years after the end of the financial year they belong to**. The financial year is the calendar year in Europe/Athens (it does not follow `Site:TimeZone`): a record of 2020 is kept through 2025 and deleted in 2026.

- **Where the period is set:** `BillingRetention.RetentionYearsAfterFinancialYear` in `src/FitEdu.Application/Common/BillingRetention.cs` (5, the minimum the owner took from the Greek bookkeeping rules). `BillingRetention.CutoffUtc` turns it into the moment before which a record is past its retention: 1 January of (this year minus 5) at 00:00 in Athens, so 2020-12-31 22:00 UTC during 2026.
- **Account deletion:** deleting an account (self-service on the Profile page or by an admin) keeps its billing records and detaches them: the database sets `UserId` to NULL (`ON DELETE SET NULL`). A record holds no name and no email, so nothing that names the person stays; the "download my data" export lists only the records still attached to the member. Rolling the migration back is refused while detached records exist ([runbook](docs/runbook.md#update--migration-procedure-ops-3)).
- **Deletion after the period:** `BillingRetentionPurgeService` runs at app start and then every 24 hours, deletes the records whose `CreatedAt` is before the cutoff in batches of 500 and logs how many it deleted. It is the only thing in the app that deletes a billing record.

## History retention

Chat messages, "new message" notifications, calls and self-assessment answers are deleted **12 months** after they were made, also while the account exists.

- **Where the period is set:** `HistoryRetention.Months` in `src/FitEdu.Application/Common/HistoryRetention.cs` (an owner decision; no law names a period). The privacy page states it in words, and a test fails when the two differ.
- **The job:** `HistoryRetentionPurgeService` runs at app start and then every 24 hours, in batches of 500, and logs how many records of each kind it deleted. One kind that fails does not stop the others.
- **What stays:** the conversation itself, empty, so both members can go on writing in it.

## AI Assistant

A grounded, bilingual (EN/EL) AI helper available to every authenticated user, regardless of subscription tier. It answers site questions from a background index of published courses (with every lesson in them, as students see them), assessments, and blog articles, and — as a **tool-calling agent** — can look up the signed-in user's own enrollments, lesson progress, assessment results and subscription, plus search and recommend courses and search the exercise library. Everything runs **locally** via [Ollama](https://ollama.com) — no cloud API, no per-token cost, no data leaves the machine.

**Setup:** the assistant needs [Ollama](https://ollama.com) running locally; everything after that is automatic (the app pulls the models itself). If the widget shows *"The coach is unavailable right now. Please try again later."* (the app can't reach Ollama), work through these three steps.

1. **Install Ollama** — download from <https://ollama.com/download>, or on Windows:
   ```powershell
   winget install Ollama.Ollama
   ```
   The installer starts Ollama and keeps it running in the background (look for its icon in the system tray).

2. **Confirm it's actually running** — this is exactly what the "*coach is unavailable*" message checks. Open <http://localhost:11434> in a browser (it should say *"Ollama is running"*), or run `ollama list` in a terminal. If nothing responds, start it: launch **Ollama** from the Start menu, or run `ollama serve`.

3. **Run the app:**
   ```powershell
   dotnet run --project src/FitEdu.Web
   ```
   On first start the app **auto-pulls the two models it needs** — `qwen3:8b` (chat, ≈ 5.2 GB) and `bge-m3` (embeddings, ≈ 1.2 GB); ~6.4 GB total, one-time. The assistant widget shows live download progress. The app then loads the chat model into memory (the first load after an install or reboot can take about a minute) and goes live once it is loaded. After each answer Ollama keeps the model in memory for an hour (instead of its default 5 minutes), so later answers start quickly; this holds about 5.6 GB of GPU memory while the coach is in use.

You can install or start Ollama **after** the app is already running — it keeps probing and recovers on its own, no restart needed. To pull the models yourself instead (e.g. on a metered connection): `ollama pull qwen3:8b && ollama pull bge-m3`. If Ollama runs on a different machine or port, point the app at it with `Assistant__BaseUrl` (see the table below).

**How it works:** the assistant introduces itself as *FitEdu Coach*: it helps with courses, exercises and weekly planning, and sends anything medical to a doctor or physiotherapist. A background service chunks and embeds published content into an `AssistantContentChunks` table (incrementally — only re-embedding what changed); a lesson's text also lists its exercises and their primary muscles, so a question about a muscle finds the workouts that train it. Each question embeds the query, retrieves the top matching chunks by cosine similarity, and injects them plus the user's tier and enrolled course titles into a scoped system prompt (RAG grounding). For questions about the user's *own* data, the model calls server-side tools (`get_my_enrollments`, `get_my_progress`, `get_my_assessment_results`, `get_subscription_status`, `search_courses`, `search_exercises` (exercise library by name, primary muscle and equipment), `recommend_courses`); the authenticated identity is captured server-side — no tool accepts a user id, so prompt injection can never read another user's data, and raw assessment answers never reach the model. Replies stream to a floating chat widget over Server-Sent Events. Answers are kept short; one that still hits `Assistant__MaxOutputTokens` is cut back to its last full sentence. The widget sends only the current question and the two exchanges before it, and a "New chat" button clears the conversation. The widget appears bottom-right on every page for signed-in users; when Ollama is unreachable or a model is downloading, it shows a live state instead, and the rest of the app is unaffected.

| Key | Where | Default | Notes |
|-----|-------|---------|-------|
| `Assistant__Enabled` | `.env` / `appsettings.json` | `true` | Master switch. When `false`, the API and widget gracefully report the assistant as unavailable. Test hosts pin it off. |
| `Assistant__BaseUrl` | `appsettings.json` | `http://localhost:11434` | Ollama's default local address. |
| `Assistant__ChatModel` | `appsettings.json` | `qwen3:8b` | ~5.2 GB. Multilingual (incl. Greek) with native tool calling; needs a GPU with 8 GB of memory to answer quickly (slow on CPU only). On weaker hardware use `qwen3:4b` or `qwen3:1.7b` (fast, but its Greek is poor). |
| `Assistant__EmbeddingModel` | `appsettings.json` | `bge-m3` | ~1.2 GB. Multilingual (EN/EL) retrieval embeddings. |
| `Assistant__AutoPullModels` | `appsettings.json` | `true` | Auto-download missing models at startup. Set `false` in restricted environments and pull manually. |
| `Assistant__MaxContextChunks` | `appsettings.json` | `3` | Retrieved chunks injected per question (each shortened to 400 characters). More made the chat model lose track of the question. |
| `Assistant__MaxOutputTokens` | `appsettings.json` | `800` | Caps answer length. |
| `Assistant__Temperature` | `appsettings.json` | `0.1` | Lower = more deterministic/grounded answers. Kept just above 0: qwen3 can repeat itself at 0. |
| `Assistant__PresencePenalty` | `appsettings.json` | `1.5` | Discourages repeated words; stops qwen3 looping on one sentence at a low temperature. Range 0–2. |
| `Assistant__RequestsPerMinute` | `appsettings.json` | `10` | Per-user rate limit on `POST api/assistant/chat`. |
| `Assistant__MaxToolRounds` | `.env` / `appsettings.json` (not listed there; the default is in code) | `3` | Caps tool-invocation rounds per request (loop guardrail). |

**Hardware guidance:** the default `qwen3:8b` answers quickly on a GPU with 8 GB of memory. It also runs without a GPU, but slowly; on such a machine set `Assistant__ChatModel` to `qwen3:4b` or `qwen3:1.7b` (faster, with weaker Greek). The rest of the app needs neither Ollama nor a GPU.

**Live smoke test** (optional, needs Ollama running): `FITEDU_OLLAMA_LIVE=1 dotnet test --filter AssistantLiveSmoke` unloads the chat model, boots the app against local Ollama, waits for Ready (so the cold-start path is covered), and asserts streamed answers to English and Greek questions; it prints the answers for a read-through. Without the variable the test self-passes, so `tools/check.ps1` never needs Ollama.

---

## Troubleshooting

| Problem | Fix |
|---------|-----|
| DB connection fails | `sqllocaldb info MSSQLLocalDB`. Verify connection string. If the instance is stopped: `sqllocaldb start MSSQLLocalDB`. |
| Database missing / dropped | Just restart the app — `MigrateAsync` at startup recreates and reseeds it automatically. |
| Adding a new migration | `dotnet ef migrations add <Name> --project src/FitEdu.Infrastructure --startup-project src/FitEdu.Web` — then restart; migrations apply on next run. |
| Seed data missing or out of date | `SeedData:Enabled = true` in `appsettings.Development.json`. Seeders only fill empty tables, so to load changed seed files drop `FitEduDb` and restart (see [docs/runbook.md](docs/runbook.md#reseeding-the-demo-content-development-only)). |
| Email link not found | Search `STUB EMAIL` in `Logs/log-<today>.txt`. |
| Role-based page inaccessible | Check `AspNetUserRoles` table. Admin pages require `Admin` role. |
| Chat not connecting | JWT via `access_token` query string. Check token expiry (default 15 min) — use `api/auth/refresh` to rotate. |
| Video call has no camera/mic | Grant the browser camera/microphone permission for the site, and use HTTPS (WebRTC requires a secure context). When testing with two browsers on one PC, only one can hold the physical webcam — the other joins audio-only (expected). |
| `401` after login | Match `Jwt:Key/Issuer/Audience`. Disabled accounts, and tokens with a stale security stamp, get 401. |
| HTTPS not trusted | `dotnet dev-certs https --trust` |
| Assistant shows "The coach is unavailable right now. Please try again later." | Ollama isn't reachable at `http://localhost:11434`. Install it (`winget install Ollama.Ollama`) and make sure it's running — open <http://localhost:11434> (should say "Ollama is running") or run `ollama list`; if not, start it via the Ollama app or `ollama serve`. The app re-probes automatically and recovers without a restart. See the [AI Assistant](#ai-assistant) setup steps. |
| Assistant stuck "downloading its model" | Normal on first run (~6.4 GB total). Progress shows in the widget and in `Logs/`. On a metered/blocked network set `Assistant__AutoPullModels=false` and pull manually: `ollama pull qwen3:8b && ollama pull bge-m3`. |
| Assistant's first answer is slow | Expected — Ollama cold-loads the model into memory on first request after startup/idle. Subsequent answers are faster. |

---

## Security

| Feature | Details |
|---------|---------|
| Auth cookies | `HttpOnly`, `SameSite=Strict`, `Secure` (non-dev), 24 h sliding window; "remember me" makes it a 7-day cookie that is renewed while the member stays active, otherwise it ends with the browser session |
| JWT tokens | HS256, 15-min expiry, security-stamp validated on every request, key ≥ 32 bytes enforced at startup |
| Passwords | At least 8 characters (`PasswordRules.MinimumLength`, the one source for Identity and the request DTOs), a capital letter, a lowercase letter and a digit; about 220 of the most common passwords (`CommonPasswords`, a list in the code: no download, no outside service) are refused with a translated message on every path that sets a password |
| Refresh tokens | SHA-256-hashed, single-use rotation that keeps the issued lifetime (7 days, or 30 with "remember me"); revoked token chain tracked; `RevokedAt` is a concurrency token, so two requests rotating the same token cannot both succeed |
| XSS prevention | All rich-text inputs sanitised with Ganss.Xss (`IHtmlSanitizer`) |
| Rate limiting | `"auth"` policy (per caller IP, an IPv6 caller as its whole /64 network, 10 requests a minute) on register / login / refresh / confirm-email / forgot-password / resend-confirmation / reset-password and the admin impersonation endpoint; the sign-in, sign-up and forgot-password pages run inside the Blazor circuit, past that limiter, so `AuthAttemptLimiter` counts their attempts per email (10 a minute), then per client address (an IPv6 client as its /64 network; 20 a minute; the address is read once when the circuit opens, and clients without a known or a loopback address share one "unknown" budget), then for everyone together (1000 a minute, a flood-only cap); `"assistant"` and `"sensitive"` policies (per-user) on the AI chat endpoint and on state-changing account actions (password change, avatar upload, checkout and plan cancellation, assessment submission, giving and withdrawing the self-assessment consent, account delete/export) and on the admin force-password-reset and set-password endpoints; `"public"` policy (per caller IP, 120 requests a minute) on the anonymous reads (exercises, landing, the course list/detail/reviews, categories, paths, blog, testimonials, search, subscription plans, certificate verification, `/sitemap.xml`); not limited on purpose: the media files (blog covers, testimonial avatars), the lesson assets and the site background image (the browser fetches them with every page), the signed payment webhook (it reads at most 256 KB, and only once a signing secret is set and the signature header is present), the health probes, and `/auth/complete`, `/auth/signout` and `/auth/exit-impersonation`. The app's own calls are exempt from `"auth"` and `"public"`, because every guest's Blazor page reaches the API through them: they are recognised by a loopback address or by the `X-FitEdu-Self-Call` secret header that the app's own HttpClients send to its own base address only (outside Development that address is the public one, so those calls arrive from an outside address); behind a reverse proxy set `ForwardedHeaders:KnownProxies` so each visitor counts as their own address |
| Anonymous reads | Open without signing in: `GET api/exercises/*`, `api/landing`, `api/courses`, `api/courses/{id}`, `api/courses/{id}/reviews`, `api/categories`, `api/paths/*`, `api/blog/*`, `api/testimonials`, `api/search`, `api/subscriptions/plans` and `api/certificates/verify/{id}`. A guest gets no enrolment, progress or own review, and never lesson content; an unpublished programme shows no reviews or rating. The two that every guest page asks for, `api/landing` (one entry per language) and `api/exercises/facets`, are served from a 60-second in-memory cache, so a burst of visitors costs one set of queries a minute |
| Admin audit log | Disable, enable, role changes, set-password, account deletion and the start of an impersonation each write one append-only `AdminAuditEntries` row in the save of the action itself (ids, action, UTC time; no passwords, tokens or free text); rows survive the member's deletion, admins read them on `/admin/audit`, and the app has no way to edit or delete one (see [Admin audit log](#admin-audit-log)) |
| Sign-in tickets and impersonation | The page sign-in hands `/auth/complete` a signed ticket that is valid for 5 minutes: a sign-in link that was already opened cannot be opened again (replay), while a still-unopened link can be forwarded within its 5 minutes. A disabled account gets no session. Only an Admin can start an impersonation, on an enabled Student; it lasts for the browser session. `/auth/exit-impersonation` signs the admin back in only when the session's `impersonatedBy` claim matches the signed admin-backup cookie (`SameSite=Strict`, session-only) and that admin is still an enabled Admin |
| Login return address | `/login?returnUrl=` only follows a path on this site (starts with `/`, not `//` or `/\`); anything else goes to the home page, so the link cannot redirect to another site |
| HSTS | Enabled in Production, `max-age` one year (`SecurityHeadersMiddlewareExtensions.HstsMaxAge`), for this host only: no `includeSubDomains`, no `preload` (owner decision); skipped in Development |
| Security headers | `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, `Referrer-Policy: strict-origin-when-cross-origin`, `Permissions-Policy` (`camera`/`microphone`/`display-capture` allowed same-origin for video calls; `geolocation` denied). They are set as the response starts, so a 500 from the exception handler carries them too. The one exception is the lesson PDF (`api/lessons/{id}/asset?type=pdf`), which the lesson page shows in an iframe: it sends `X-Frame-Options: SAMEORIGIN` and `Content-Security-Policy: frame-ancestors 'self'` instead |
| Content-Security-Policy | `default-src 'self'`; scripts from this site only (the admin rich-text editor, Quill 2.0.3, is vendored in `wwwroot/lib/quill/2.0.3` with its BSD-3-Clause licence: `quill-interop.js` loads it when the first editor opens, with integrity hashes, and falls back to a plain HTML text box when it cannot be loaded), no inline scripts; `style-src` adds `'unsafe-inline'` (Blazor's built-in reconnect popup builds a `<style>` element and many components bind `style="..."`); `connect-src` this site only (plus `localhost` dev tools in Development); `object-src 'none'`, `base-uri 'self'`, `form-action 'self'`, `frame-ancestors 'none'`. `SecurityHeadersTests` checks the exact policy on a Development and a Production host |
| File uploads | One validator on every upload endpoint: the declared content type must be in the endpoint's set (image / PDF / video), the size within `UploadLimits`, and the first bytes the signature of that type (an SVG sent as `image/png` is refused); files are stored as `{guid}{extension}` (the client's file name never reaches the path), every stored path is resolved inside the uploads folder, and a replaced file is deleted only after the new one is saved; extension allowlist on media serve |
| Sitemap | Slugs XML-escaped via `SecurityElement.Escape()` |
| Account enumeration | Login (a disabled account, and on the sign-up site an unconfirmed one, is only reported after the right password; an unknown or unconfirmed account costs a password hash too, and the API answers an unconfirmed account like a wrong password; a wrong password on an unconfirmed account counts toward the lockout like on a confirmed one), forgot-password, resend-confirmation and reset-password return generic messages (an email that is unconfirmed, confirmed or unknown gets the same one), and `POST api/auth/register` maps a taken email to a generic error. The sign-up page deliberately tells the visitor an email is already registered (owner decision: its UX), an accepted Low. A locked account answers "account locked", so repeated wrong guesses show that it exists, as with any Identity lockout (accepted) |
| Logs | Auth logs carry user ids and Identity error codes, never email addresses |
| Sensitive data at rest | Special-category assessment answers (`AnswersJson`/`SummaryJson`) encrypted at rest via ASP.NET Core Data Protection (transparent EF value converter); the Data Protection key ring is persisted to the database and encrypted with the configured certificate (`DataProtection:CertificatePath`/`CertificateThumbprint`; keys made before it was set keep their old protection, and the current one keeps protecting new data until Data Protection replaces it, about 2 days before its 90-day lifetime ends); without one it is DPAPI-protected on Windows and unencrypted on Linux, with a startup warning outside Development |
| GDPR posture | Bilingual Privacy Policy (`/privacy`) and Terms (`/terms`) linked from the registration consent and the landing footer; registration requires explicit consent with captured timestamp; self-service account erasure and "download my data" export from the Profile page (the export covers the profile and photo, programmes, completed lessons, assessments, reviews, live classes, certificates, subscriptions, billing, calls, notifications and own chat messages, with titles in the member's language; erasure asks for the current password; neither works while an admin is logged in as the member); a separate consent for self-assessment answers, asked before the first one and withdrawn on the Profile page, which deletes the answers (without it the API refuses to store any); chat messages, call history and self-assessment answers deleted after 12 months on a background sweep (see [History retention](#history-retention)); expired refresh tokens purged on a background sweep; billing records kept five full years after their financial year, detached from a deleted account and then purged on a background sweep (see [Billing records and data retention](#billing-records-and-data-retention)) |

---

## Logging

Daily rotating log files at `src/FitEdu.Web/Logs/log-YYYY-MM-DD.txt`. The `Logs/` directory and all `*.log` files are gitignored.

---

## License

Released under the [MIT License](LICENSE) — © 2026 s070s. Third-party dependencies keep their own licenses; note that QuestPDF is used under its **Community** tier, whose eligibility is conditional on the vendor's annual-revenue threshold (see `CertificateService.cs`). Shipped images are public domain (Free Exercise DB, the Unlicense), CC0 (the Home hero photo) or our own work; each is recorded in [docs/assets/ASSET-MANIFEST.md](docs/assets/ASSET-MANIFEST.md), and `AssetManifestTests` fails on an image without a licence row. The same file lists the front-end code libraries (Bootstrap, Bootstrap Icons, Quill) and their licences.
