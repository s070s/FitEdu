# FitEdu EN/EL language audit and fixes

## Context
The owner asked for a native-speaker audit of every label and text in English and Greek across the solution, followed by clarifying questions. The previous plan (the fitness transformation) is finished and merged at c55fb77.

The audit ran read-only on 2026-10-18 with 3 Opus reviewers, plus rg checks:
- all 25 resx families, EN and EL;
- hardcoded C# strings;
- seed content: all titles in full; lesson text, assessments and exercises sampled.

Overall the Greek is good. Most problems are consistency, not grammar. Nothing has been changed yet.

## Audit findings (summary; full tables were in the reviewer reports)

**UI (resx)**
1. **EN capitalisation.** EN mixes Title Case and sentence case: about 60% of Admin/Global/Billing/Certificate labels are Title Case, and so are many in Assessment/Profile/Pricing/NavMenu. Rule: sentence case everywhere, except document names such as "Privacy Policy".
2. **US spellings in the British baseline.** "enroll/enrollment" appears in 7 or more keys. EN UI copy also says "course" in plan descriptions, emails, the assistant prompt and controllers, where the UI uses "programme".
3. **Same concept, several terms.**
   - assessments: Assessments / Self-checks / Self-assessments; Αξιολογήσεις / Αυτοαξιολογήσεις / αυτοέλεγχοι / «αξιολογήσεις αυτοελέγχου»;
   - testimonials: μαρτυρίες / Ευχαριστημένοι χρήστες / Ιστορίες μελών / Παράθεση;
   - impersonation: 4 Greek terms (προσομοίωση, υποκατάσταση…);
   - upload: μεταφόρτωση / ανέβασμα;
   - email confirmation: επαλήθευση / επιβεβαίωση;
   - tier: πλάνο / πακέτο / βαθμίδα;
   - "Plan" means both the subscription and "Today's plan";
   - μάθημα means both a lesson and a live class;
   - Αποκατάσταση (Recovery) reads as injury rehab, and Αποθεραπεία is already the cool-down heading in all 19 courses.
4. **Greek gender.**
   - slashes: Αρχάριος/α, Προχωρημένος/η, συνδεδεμένος/η, υπεύθυνος/η, Ο/Η {0};
   - masculine-only forms: Ήδη εγγεγραμμένος, συνδεδεμένος ως, ως αρχάριος;
   - wrong agreement: notifications «αναγνωσμένα» (should be feminine), reviews «Όλα», session «Πλήρης», «επιλεγμένα», «Διαχωρισμένα» (tags).
5. **Plural after {0}.** EN and EL both produce "1 reviews / 1 κριτικές", "πριν από 1 ημέρες", "1 programmes", "1 sets", "{0} days". The existing helper `ResourceFormat.Count` (`src/FitEdu.Application/Common/ResourceFormat.cs:19`) already handles this.
6. **Punctuation.**
   - Greek uses straight "…" quotes in Notification/Session/Search; it should use «».
   - "..." and "…" are mixed.
   - ακόμα and ακόμη are mixed.
   - Full stops are missing on about 8 "not found" messages.
   - Error style has 5 patterns per language. Rule: "Couldn't … Please try again." and «Δεν ήταν δυνατή η … Δοκίμασε ξανά.»
7. **Calques and wrong words.**
   - Τιμολόγηση (means invoicing) for Pricing;
   - «τη φορά» for "at a time";
   - Επικίνδυνη ζώνη;
   - Συγγραφέας for a reviewer;
   - Οικοδεσπότης for the host;
   - «ισόβια»;
   - Μη έγκυρα διαπιστευτήρια;
   - refresh-token jargon;
   - the Ollama developer message shown to members;
   - «Επανάληψη» for Retake, which clashes with reps;
   - «Μέση πλάτη», where «μέση» means the lower back;
   - Register consent: «τους Όροι χρήσης» is a case error.
8. **Hardcoded EN-only strings.** About 12 of them, so Greek members see English: `AssistantService.cs:107`, `ChatHub.cs:93`, `CallHub.cs:297/303`, `CallHub.Signaling.cs:30`, `CertificatesController.cs:86`, `SubscriptionController.cs:88`, `LessonAssetsController.cs:86/97/117/129`, plus admin controllers.
9. **Leftover resx template keys.** HomeRes/NavMenuRes `Name1 = "this is my long string"` (check whether these are real data rows or header comments before deleting).

**Seed content**
10. **Gym move names.** Each course handles deadlift, bench press, plank and push-up its own way: άρση θανάτου / ρουμανικό deadlift; σανίδα 35× vs plank 32×.
11. **English plural -s on loanwords.** «τα squats/swings/push-ups» about 30× vs «τα squat»; the rule is uninflected.
12. **"Hip hinge" rendered as «κάμψη ισχίου».** That term means hip flexion; it appears in about 8 courses and produces contradictions.
13. **RPE.** Greek has 7 renderings and 2 genders; English mixes "rate" and "rating".
14. **Lesson section labels differ** (Κύριος μυς / Κύριοι μύες / Στόχος; Είδος / Τύπος; Ευκολότερα / -η / -ο).
15. **Muscle names vary** (γλουτοί / γλουτιαίοι, μέγας / μεγάλος προσαγωγός, γοφοί / ισχία, πλατύτατοι, πάνω / άνω πλάτη).
16. **Calque "build".** «χτίσε μυ / χτίσε τον χρόνο» appears about 19×.
17. **Exercise DB Greek names.** 873 names follow no bracket rule; there are agreement errors (πλατύ ραχιαίου, ξαπλωμένος…); «Αρπαγή» is used instead of αρασέ; «Επανάλαβε για τον προτεινόμενο/προβλεπόμενο/επιθυμητό αριθμό» appears in 3 variants about 295×.
18. **Specific course errors.**
    - Lower Body Power = «Δύναμη» (power ≠ strength);
    - «Φάε, κοιμήσου, μεγάλωσε»;
    - «οκταβδόμαδο»;
    - «αθλητικό ποτό»;
    - «Εκπνεύσε»;
    - Latin A/B in the Greek of upper-body-hypertrophy;
    - assessment «Βάση …» for "baseline";
    - testimonial «ρυθμιζόμενοι αλτήρες» (case).
19. **EN content.** Module titles mix "Week 1–2" (8 courses) and "Weeks" (11); "Workout A" vs "Session A".
20. **Third-party EN exercise text (Free Exercise DB).** Typos (an bench, asborbing, "This the", "breathe in. ."), "Lay on" ×22, center/pedaling, imperial units in about 450 lines.

## Decisions (owner, 2026-10-18)
- **Assessments:** EN "Self-assessments" / EL «Αξιολογήσεις», everywhere: nav, Home, Pricing, Profile, Admin, Legal, plan descriptions. This drops Self-checks, αυτοέλεγχοι and «αξιολογήσεις αυτοελέγχου».
- **Live classes:** EN "Live classes" / EL «Live προπονήσεις» (plural); singular «live προπόνηση». «Μάθημα» then means a lesson only.
- **Gym moves:**
  - English gym names in Greek text: deadlift, bench press, plank, push-up, pull-up, squat, lunge, row, curl, swing, hip hinge, RPE.
  - They are uninflected, with no -s plural (τα squat, τα push-up), and stay lowercase mid-sentence.
  - The library names follow the same rule: English move plus Greek detail («Deadlift με αλτήρες», «Bench press σε κεκλιμένο πάγκο»).
  - Stretches and mobility drills with no common gym name stay Greek.
  - In Greek text: «το RPE».
- **Gender:** neutral wording everywhere, including about 140 exercise-instruction lines («σε όρθια θέση», «Αρχάριο επίπεδο», «Έχεις ήδη γραφτεί», «Νέο μήνυμα από {0}»). No slashes.
- **Recovery:** stays «Αποκατάσταση». Cool-down stays «Αποθεραπεία».
- **Training paths:** EL «Κατευθύνσεις» (singular «κατεύθυνση»); EN keeps "Training paths".
- **Testimonials:** «Ιστορίες μελών»; the admin field becomes «Κείμενο ιστορίας».
- **Tiers:** Greek «Δωρεάν», Plus, Pro.
- **English exercise source (Free Exercise DB):**
  - fix typos and grammar, "Lay"→"Lie", UK spelling;
  - convert inches/feet/lb to metric (cm/m/kg, rounded sensibly, e.g. "6 inches" → "15 cm");
  - record "edited copy" in `src/FitEdu.Shared/JSON/Exercises/README.md` and `docs/assets/ASSET-MANIFEST.md`. The Unlicense allows edits.
- **Join:** EN "Join / Joined" (drop "enrol" in member copy); the admin side says "members" / "Enrolments" only where it means stats. Remaining "enrol" stays UK-spelled; no "enroll".
- **Greek buttons:** imperative for member calls to action (Δες, Ξεκίνα, Διάλεξε); nouns for form and admin actions (Αποθήκευση, Διαγραφή, Ακύρωση).

**Defaults (no question asked)**
- EN quotes: double "…" in UI; Greek: «».
- Ellipsis: always "…" (U+2026). Greek: ακόμη.
- Cardio: κάρντιο. Day: Μέρα. Weightlifting: αρασέ / ζετέ.
- Chat: Συνομιλίες. Pricing nav: «Πλάνα και τιμές». Streak: σερί. Upload: ανέβασμα. Email confirm: επιβεβαίωση; certificate: επαλήθευση. Password label: κωδικός πρόσβασης.
- Cool-down stays Αποθεραπεία, so Recovery cannot also be Αποθεραπεία.
- Greek units in "last seen": singular/plural keys via `ResourceFormat.Count`.

- AI coach: «Προπονητής FitEdu» as the title, «ο προπονητής AI» in body text.
- Impersonation: «σύνδεση ως χρήστης».
- Members vs accounts: «μέλη» for members; «χρήστες» only for admin account management.
- Module titles: EN "Weeks 1–2"; one unit word "Workout A" (not "Session A").
- Lesson labels in Greek: Κύριοι μύες / Συνεργοί / Σταθεροποιητές / Τύπος / Ευκολότερη εκδοχή / Δυσκολότερη εκδοχή.
- Muscle names in Greek: γλουτοί, μέγας προσαγωγός, ισχία, πλατύς ραχιαίος (genitive πλατέος ραχιαίου), πάνω πλάτη.
- Warm-up: «ζέσταμα» (σετ ζεστάματος). Rest: «ξεκούραση».

## Execution model
- Branch `fitedu-language-audit` from master. Small commits, one per resx family or content group.
- Read usage before each batch (60% weekly stop rule).
- Workers:
  - mechanical rules (punctuation, plural keys, "enroll", quotes, ellipsis, metric conversion): Sonnet+medium, or deterministic node/jq scripts;
  - Greek and English prose rewrites: Opus+high, briefed with the glossary file only;
  - final review: Opus+high.
- Sequential Agent calls, at most 3 in parallel on disjoint files. Use the Workflow tool only if the owner asks for it.

## Implementation
1. **Glossary first.** Commit `docs/LANGUAGE-GLOSSARY.md` with the EN/EL term table, the capitalisation, punctuation and gender rules, and the loanword rules. It becomes the brief for every fix agent.
2. **UI resx.**
   - Apply all findings per family in 3 files each: `.resx`, `.el.resx`, and `.Designer.cs`, hand-edited only when a key is added or removed.
   - Edit with the Edit tool or `edit-keep-eol.mjs`, passing Greek via `--find-file`/`--replace-file`, so line endings stay CRLF.
   - Add one/many key pairs and switch their call sites to `ResourceFormat.Count`.
3. **Hardcoded strings.** Move them to ErrorMessagesRes/AssistantRes (new keys + Designer), use them at the call sites, and update the tests that assert the literals.
4. **Seed content.**
   - Courses, assessments, blog, paths, showcase: one agent per course file, briefed with the glossary.
   - Exercise DB Greek overlay:
     - deterministic node passes for the repeated phrases (one fixed line instead of the 3 «Επανάλαβε για τον … αριθμό» variants);
     - agents for the 873 `nameEl` values (English move + Greek detail) and for the gender-neutral instructions, in chunks of about 150;
     - keep the slugs unchanged, because the integrity tests and the images key on them.
   - English exercise source `exercises.json`:
     - a typo, grammar and UK-spelling pass;
     - metric conversion with a node script that lists every changed line for review;
     - `name` and `id` are left unchanged, because the slugs derive from `id`.
   - Lesson text: the same English gym terms as the library, so the integrity tests (slugs, Greek coverage, no career vocabulary) stay green.
5. **Regression guards.** Extend `SeedContentIntegrityTests` (or add `LanguageStyleTests`) with:
   - no gender slashes `[α-ω]/(α|η)`;
   - no straight double quotes inside Greek values;
   - no "..." ;
   - no Latin letters A/B as Greek list labels;
   - no "enroll";
   - no Title Case in EN resx button and label keys, with an allow-list.
6. **Existing databases.** Seeders are seed-once, so an existing dev database keeps the old text. Document a reseed (drop `FitEduDb`) in the README. No data migration.

## Verification
- `dotnet format style FitEdu.sln --verify-no-changes --severity warn`, `dotnet build` with no new warnings, `dotnet test` (Domain 208 / Application 552 / Infrastructure 266 / Web 1011 + new guards).
- Drop LocalDB `FitEduDb`, start `fitedu-main`, then check in EN and EL at 375 px: `/`, `/courses`, one lesson, `/exercises`, `/assessments`, `/pricing`, `/profile`, `/notifications`, `/sessions`, `/register`, admin users.
- Plurals: check the counts 1 and 2 on reviews and notifications.
- A final Opus review checks the full diff against the glossary before the commit; push only when asked.
