# Accessibility page inventory (A11Y-01)

Phase 0–7 MIS website routes and WCAG 2.2 target levels. School-website product routes belong in `websiterequirements.md` (separate project). Shared layout: Bootstrap 5 + Bootstrap Icons from cdnjs (`PageFrame`, `FormField`, `SignInPrompt`, `MetricCard`).

| Route | Page | Target | Notes |
| --- | --- | --- | --- |
| `/` | Demo school home | **AAA** | Header-only chrome (no left sidebar); skip link; language; sign-in; dismissible notice; news filter; events |
| `/login` | Login | **AAA** | Header-only chrome (no left sidebar); labels, error text, focus order; SSO links |
| `/login/oidc/complete` | OIDC complete | **AAA** | Header-only chrome; transient SSO callback; error text if session missing |
| `/mis` | MIS home | **AAA** | Status bar and left nav landmarks, heading hierarchy |
| `/mis/pupils` | Pupil list | **AAA** | Table headers; first-column labelled **View** button opens pupil detail; **New Pupil** button (REC-07) |
| `/mis/pupils/new` | New pupil | **AAA** | Empty two-column labelled editor (rounded box); date of birth calendar; contacts below; no attendance, behaviour, or safeguarding sections |
| `/mis/pupils/{id}` | Pupil detail | **AAA** | Identity card two-column label/value rows (REC-12); form labels, role-filtered fields, contact link workflow |
| `/mis/contacts` | Contact list | **AAA** | Table headers, create-contact labels |
| `/mis/staff` | Staff list | **AAA** | Same patterns as pupils |
| `/mis/staff/{id}` | Staff detail | **AAA** | Employment fields, link-user form |
| `/mis/attendance` | Attendance registers | **AAA** | Group picker, date/session labels, register table |
| `/mis/attendance/registers/{id}` | Take / amend register | **AAA** | Mark selects labelled per pupil, save/reopen |
| `/mis/attendance/trends` | Attendance trends | **AAA** | Date filters, rate and intervention tables |
| `/mis/behaviour` | Behaviour incidents | **AAA** | Incident list and log form labels |
| `/mis/behaviour/{id}` | Incident detail | **AAA** | Timeline, outcomes, SEND context when authorised |
| `/mis/meals` | Meal registers and eligibility | **AAA** | Open register, eligibility form labels, tables |
| `/mis/meals/registers/{id}` | Take meal register | **AAA** | Choice selects labelled per pupil |
| `/mis/meals/reports` | Meal counts | **AAA** | Date filters, counts by choice and eligibility |
| `/mis/returns` | Census / SWF list | **AAA** | Create-return labels, table headers |
| `/mis/returns/{id}` | Census workspace | **AAA** | Collect/validate/submit, override labels, issues |
| `/mis/assessments` | Statutory assessments | **AAA** | Record-result labels, submission table |
| `/mis/transfers` | CTF / S2S | **AAA** | Export pupil checkboxes, import XML, conflict actions |
| `/mis/reports` | Report catalog | **AAA** | Operational and decision report list, recent runs |
| `/mis/reports/{reportId}` | Run / export report | **AAA** | Date filters, result tables, CSV/PDF export |
| `/mis/tracker` | PASS Tracker classes and gaps | **AAA** | Class list, gap table, MIS feed action |
| `/mis/tracker/{groupId}` | Class tracker | **AAA** | Term filters, labelled per-pupil subject selects |
| `/mis/analytics` | PASS Analytics | **AAA** | KS3–KS5 progress, interventions, SEF evidence |
| `/mis/progress` | Pupil Progress | **AAA** | Year, subject, and checkpoint filters; labelled grade selects |
| `/mis/exams` | Exam entries | **AAA** | Series filter, entry form, result and withdraw actions |
| `/mis/communicate` | Communicate hub | **AAA** | Audience pickers, preview table, send form, custom lists |
| `/mis/events` | Events | **AAA** | Create club/trip/parents’ evening; assign, consent, attendance |
| `/mis/observe` | PASS Observe | **AAA** | Improvement priorities and labelled observation form |
| `/mis/mat` | MAT dashboard | **AAA** | Trust totals and per-school attendance, behaviour, assessment counts |
| `/mis/settings` | Settings / language | **AAA** | Appearance (Light/Dark radios), user language, and school-admin default language |
| `/mis/settings/idp` | IdP config | **AA** | Admin-only denser form (AA floor) |
| `/not-found` | Not found | **AAA** | Simple message + link back |
| `/Error` | Error | **AA** | Generic error surface |

**Coverage:** 35 of 37 in-scope pages target AAA → **95%** (A11Y-01).

## Shared shell (A11Y-04)

Every listed route uses `MainLayout.razor`. Chrome is a fixed top status bar (`header.app-header`) with the Demo school heading and schoolhouse icon, language select, and sign-in/out. The public homepage at `/` and sign-in at `/login` (including `/login/oidc/complete`) are header-only. `/edit` is header-only when that route is present. MIS routes (`/mis` and the rest of this inventory) also show a left sidebar (`aside#app-sidebar`) with skip link and `nav` (Home, Pupils, Contacts, Staff, Attendance, Behaviour, Meals, Returns, Assessments, Transfers, Reports, PASS Tracker, PASS Analytics, Pupil Progress, Exams, Communicate, Events, PASS Observe, MAT dashboard, Settings). Disabled modules are omitted from the nav. MAT dashboard appears for MAT leaders. Public `/` uses `app-shell--public` (full-bleed, wider content). `/mis` uses `app-shell--mis` (narrower, denser column). Both share the header brand and Segoe UI type.

- **Desktop:** sidebar shows icon plus label. Collapse reduces the rail to icons (visually-hidden labels keep accessible names; collapse control uses `aria-expanded`). Expand restores labels. Preference: `localStorage` key `schoolsnet.navCollapsed`. Language and sign-in stay in the status bar.
- **≤720px:** hamburger in the status bar opens a labelled drawer; collapse control is hidden. Sign-in/out is icon-only in the status bar (accessible name retained).
- Targets are at least 44×44px; focus-visible ring is 3px. Collapse/Expand and Open/Close menu strings are localised (`en`/`cy`/`es`/`bg`).

Automated scans load this shell on every AAA route. Manual residual checks must cover the status bar, expanded and collapsed desktop states, and the mobile drawer.

Automated gate: axe-core via Playwright (`a11y/`) and optional Pa11y. Serious/critical violations on AAA-target routes fail the gate (A11Y-02, A11Y-03). Specs are split by completed phase (`phase0`–`phase7`) plus an AA-floor spec. Shell scans cover every inventory route, including `/mis/pupils/new`. Signed-in scans (one demo login) cover Phases 0–7 primary flows, Light/Dark on Settings and pupils, and IdP config. Phase 7 also scans public/MIS chrome, collapsed desktop nav, the mobile drawer, and Light/Dark on sample routes.

Documented pipeline failure (A11Y-03): `cd a11y && npm ci && npx playwright install chromium && npm run test:a11y` must exit non-zero on serious/critical violations. Unit tests run in CI (`.github/workflows/ci.yml`). Enable the a11y job in that workflow when the website is served in CI.

Manual residual checks (A11Y-05): keyboard-only pass (skip link, status bar language and sign-in, sidebar, collapse/expand, hamburger drawer), visible focus, 200% zoom, screen-reader smoke on login and pupil list.
