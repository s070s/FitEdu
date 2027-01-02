# docs/plans — Open Audit Backlog Index

Created: 2026-07-11 · Codebase snapshot: commit `b2dd9bd` (master) · Pruned to open findings: 2026-07-14 · Medium backlog cleared: 2026-07-15 · DEP backlog closed: 2026-09-05 · Completed-work sweep: 2026-09-08 · Cleanup sweep: 2026-09-22 · Fitness-redesign recheck of UI/UX: 2026-10-13

This folder holds the **open backlog** from the 2026-07-11 audit suite (originally 4 implementation plans,
25 audit reports, a Critical/High synthesis, and 255 findings). Everything completed has been removed:
all four plans are implemented, and every Critical/High **and Medium** finding is now fixed, downgraded
after a partial fix, or consciously accepted. The accepted set is: the Critical/High Redis/architecture
cluster (`ARCH-1`, `PERF-1`, `SCALE-1/2/3`, `AVAIL-4` — "Accepted since audit" banners in reports 21/34/35/36),
plus three Medium items closed out on 2026-07-15 — `MAINT-2`, `MAINT-3` (large-effort structural refactors)
and `BIZ-3` (real payments, blocked on a live Stripe account). What remains open is the Low/Info backlog
below — "fix opportunistically" / "observation only" — plus the deferred cosmetic polish note. Full history
of what was fixed lives in git (`git log docs/plans/`).

## Reports

| # | Document | Cluster | Finding prefix |
|---|----------|---------|----------------|
| 21 | [21-audit-architecture.md](21-audit-architecture.md) | Foundation | ARCH |
| 22 | [22-audit-code-quality.md](22-audit-code-quality.md) | Foundation | CQ |
| 23 | [23-audit-maintainability.md](23-audit-maintainability.md) | Foundation | MAINT |
| 24 | [24-audit-testability.md](24-audit-testability.md) | Foundation | TEST |
| 25 | [25-audit-security.md](25-audit-security.md) | Security & correctness | SEC |
| 26 | [26-audit-reliability.md](26-audit-reliability.md) | Security & correctness | REL |
| 27 | [27-audit-business-logic.md](27-audit-business-logic.md) | Security & correctness | BIZ |
| 28 | [28-audit-data-quality.md](28-audit-data-quality.md) | Security & correctness | DQ |
| 29 | [29-audit-compliance.md](29-audit-compliance.md) | Security & correctness | COMP |
| 30 | [30-audit-database.md](30-audit-database.md) | Data & API | DB |
| 31 | [31-audit-api.md](31-audit-api.md) | Data & API | API |
| 32 | [32-audit-user-interface.md](32-audit-user-interface.md) | Frontend | UI |
| 33 | [33-audit-ux.md](33-audit-ux.md) | Frontend | UX |
| 34 | [34-audit-performance.md](34-audit-performance.md) | Runtime | PERF |
| 35 | [35-audit-scalability.md](35-audit-scalability.md) | Runtime | SCALE |
| 36 | [36-audit-availability.md](36-audit-availability.md) | Runtime | AVAIL |
| 37 | [37-audit-logging-monitoring.md](37-audit-logging-monitoring.md) | Operations | LOG |
| 38 | [38-audit-observability.md](38-audit-observability.md) | Operations | OBS |
| 39 | [39-audit-configuration.md](39-audit-configuration.md) | Operations | CFG |
| 40 | [40-audit-build-deployment.md](40-audit-build-deployment.md) | Operations | BUILD |
| 41 | [41-audit-cloud-infrastructure.md](41-audit-cloud-infrastructure.md) | Operations | CLOUD |
| 42 | [42-audit-operational-readiness.md](42-audit-operational-readiness.md) | Operations | OPS |
| 43 | [43-audit-dependency-management.md](43-audit-dependency-management.md) | Governance | DEP |
| 44 | [44-audit-documentation.md](44-audit-documentation.md) | Governance | DOC |
| 45 | [45-audit-project-governance.md](45-audit-project-governance.md) | Governance | GOV |

> **Plan 13 — deferred cosmetic polish: done 2026-11-15** (FE-P13-01..04). Token sweep (fb42605), nav-link
> underline scale-in (0ba1c12), `SkeletonBlock` on the 10 remaining list pages (5ae0d5e, f09dc9d, 09e6d17),
> and the first formal measurements (FE-P13-04, below). Scripts: `docs/perf/` (Lighthouse 13.5.0 from the npx
> cache; paint/frame trace with playwright-core + system Chrome).
>
> Lighthouse 2026-11-15, Release publish served by Kestrel on localhost (performance / accessibility /
> best practices / SEO). Accessibility, best practices and SEO are 100 on every page in both modes.
>
> | Page | Mobile perf | Mobile LCP | Desktop perf | Desktop LCP |
> |---|---|---|---|---|
> | `/` | 56 | 8.1 s | 83 | 1.5 s |
> | `/courses` | 57 | 6.8 s | 85 | 1.2 s |
> | `/blog` | 59 | 5.9 s | 85 | 1.2 s |
> | `/paths` | 59 | 5.9 s | 85 | 1.2 s |
> | `/exercises` | 57 | 6.8 s | 85 | 1.3 s |
> | `/pricing` | 58 | 6.6 s | 85 | 1.2 s |
>
> CLS is 0 everywhere and TBT is at most 40 ms. The mobile score is held down by first paint (5.3-6.2 s):
> CSS and JS go out uncompressed and must be revalidated on every load (`UseStaticFiles`, not `MapStaticAssets`),
> the bootstrap-icons CSS and font load render-blocking from jsdelivr, and `webrtc-interop.js` loads on every
> page. Filed as FE-PERF-01.
>
> Caveat: the table above was measured with the release preview's own-API base URL still on the dev port,
> which slowed server rendering. FE-PERF-01 (2026-11-15) re-measured both builds with the base URL fixed:
>
> | Page | Mobile before → after | Desktop before → after |
> |---|---|---|
> | `/` | 64 → 77 | 92 → 98 |
> | `/courses` | 61 → 86 | 92 → 99 |
> | `/blog` | 62 → 87 | 94 → 99 |
> | `/paths` | 64 → 91 | 94 → 100 |
> | `/exercises` | 56 → 80 | 91 → 99 |
> | `/pricing` | 61 → 91 | 94 → 100 |
>
> Mobile first paint went from 4.5-6.5 s to 1.8-2.2 s. What still holds the phone scores under 90 on four pages:
> the largest image's download on throttled 4G. The home hero (281 KB, 1920x1440) fills a box that needs about
> 1500 device pixels on a phone, so a smaller variant would change how it looks. The first exercise and course
> cards are already small (480x320).
>
> Paint and frame traces (1280 px, CPU 1x and 4x): no Layout event in any interaction (nav underline hover,
> button hover, card hover, scroll-reveal, scrolling); every window keeps p95 frame time at 18 ms (34.5 ms for
> card hover at 4x) with no frame over 50 ms. Paint-only work: the nav link colour/background transition and
> the card border-colour transition repaint their own box, and the course cards repaint their whole layer about
> 4 times a frame while `/courses` scrolls. Filed as FE-PERF-02.
>
> FE-PERF-02 (2026-11-15, dd53e10): the `/courses` scroll repaints were the skeleton shimmer, which animated
> `background-position`. It now moves a wide `::after` strip with `transform`, so the compositor runs it without
> repaints. `docs/perf/skeleton-css-compare.js` shows the old and new shimmer are the same picture at 8 moments of
> the cycle (largest colour difference 2 of 255). A composited hover ring for the cards was tried and reverted:
> the card clips its content (`overflow: hidden`), so the ring could not sit on the border without changing the
> look (`docs/perf/card-hover-shot.js`), and the border-colour transition costs no frames (p95 18 ms). The nav link
> transitions stay too: they repaint only their own small box.

## Severity scale (audits)

| Severity | Meaning |
|----------|---------|
| Critical | Broken or exploitable **now**, in the app's actual (dev/demo) usage |
| High | Will bite before or immediately upon any real deployment |
| Medium | Ongoing friction / technical debt; worth scheduling |
| Low | Polish; fix opportunistically |
| Info | Observation, no action required |

Severity is judged in context: this is a university certificate project, not a production system
(e.g. "no CD pipeline" cannot be Critical here).

## Effort scale

| Effort | Meaning |
|--------|---------|
| S | Under ~2 hours |
| M | Half a day to 2 days |
| L | More than 2 days |

## Finding IDs and cross-referencing

- Every audit finding has a stable ID: `<PREFIX>-<n>` (e.g. `SEC-3`), heading format
  `### SEC-3: Title  [High] [Effort: S]`. Prefixes are assigned in the table above and are unique per report.
- **Primary-home rule:** each finding lives in exactly **one** report — the one whose kind of fix resolves it.
  Other reports reference it by ID with a one-line note, never duplicating the body.
  Every report ends with a "Related findings elsewhere" section.

| Overlap | Split |
|---------|-------|
| Logging & Monitoring vs Observability | LOG = current state of the custom file logger (coverage, quality, rotation, alerting gaps). OBS = forward-looking instrumentation (OTel, health checks, correlation IDs, metrics, dashboards). |
| Performance vs Scalability vs Availability | Fixed by code optimization → PERF. Blocker to >1 instance / user growth → SCALE. Failure modes, uptime, recovery → AVAIL. |
| Code Quality vs Maintainability | Micro (naming, duplication, dead code, warnings) → CQ. Macro (coupling, layering, change cost, onboarding) → MAINT. |
| UI vs UX | Component-level visual correctness / consistency / a11y → UI. Flow-level (navigation, feedback, empty states, bilingual experience) → UX. |
| Security vs Compliance | Technical vulnerabilities → SEC. Regulatory posture (GDPR, retention, consent) → COMP. |
| Database vs Data Quality | Schema / migrations / indexes / EF usage → DB. Constraint gaps, validation holes, seed & orphan integrity → DQ. |

## Finding counts

| Report | Critical | High | Medium | Low | Info | Total |
|--------|----------|------|--------|-----|------|-------|
| ARCH (21) | 0 | 0 | 0 | 1 | 2 | 3 |
| CQ (22) | 0 | 0 | 0 | 3 | 1 | 4 |
| MAINT (23) | 0 | 0 | 0 | 4 | 0 | 4 |
| TEST (24) | 0 | 0 | 0 | 4 | 1 | 5 |
| SEC (25) | 0 | 0 | 0 | 0 | 1 | 1 |
| REL (26) | 0 | 0 | 0 | 1 | 0 | 1 |
| BIZ (27) | 0 | 0 | 0 | 3 | 0 | 3 |
| DQ (28) | 0 | 0 | 0 | 0 | 0 | 0 |
| COMP (29) | 0 | 0 | 0 | 0 | 1 | 1 |
| DB (30) | 0 | 0 | 0 | 0 | 1 | 1 |
| API (31) | 0 | 0 | 0 | 4 | 2 | 6 |
| UI (32) | 0 | 0 | 0 | 3 | 1 | 4 |
| UX (33) | 0 | 0 | 0 | 1 | 0 | 1 |
| PERF (34) | 0 | 0 | 0 | 3 | 1 | 4 |
| SCALE (35) | 0 | 0 | 0 | 2 | 1 | 3 |
| AVAIL (36) | 0 | 0 | 0 | 2 | 1 | 3 |
| LOG (37) | 0 | 0 | 0 | 4 | 0 | 4 |
| OBS (38) | 0 | 0 | 0 | 3 | 0 | 3 |
| CFG (39) | 0 | 0 | 0 | 2 | 1 | 3 |
| BUILD (40) | 0 | 0 | 0 | 5 | 1 | 6 |
| CLOUD (41) | 0 | 0 | 0 | 2 | 0 | 2 |
| OPS (42) | 0 | 0 | 0 | 2 | 1 | 3 |
| DEP (43) | 0 | 0 | 0 | 2 | 1 | 3 |
| DOC (44) | 0 | 0 | 0 | 2 | 2 | 4 |
| GOV (45) | 0 | 0 | 0 | 3 | 3 | 6 |
| **Total** | **0** | **0** | **0** | **56** | **22** | **78** |

Counts reflect **open** findings only — fixed findings were removed from their reports as the work landed, downgraded findings (still open, less severe) sit in their new severity row, and consciously **accepted** findings are excluded (like fixed ones) though their bodies may be retained with an acceptance note. Of the original 255 findings, all 31 Critical/High are resolved and, as of 2026-07-15, so is the entire **Medium** backlog: every Medium is fixed except three consciously accepted as large-effort or externally-blocked — MAINT-2 and MAINT-3 (Effort-M structural refactors, see [23-audit-maintainability.md](23-audit-maintainability.md)) and BIZ-3 (real payments, blocked on a live Stripe account, see [27-audit-business-logic.md](27-audit-business-logic.md)). The earlier accepted Critical/High cluster (Redis/architecture — ARCH-1, PERF-1, SCALE-1/2/3, AVAIL-4) is recorded in the "Accepted since audit" banners in reports 21/34/35/36. What remains open is the Low/Info backlog. The record of every fix lives in git history.
