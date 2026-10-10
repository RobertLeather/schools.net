# Accessibility page inventory (A11Y-01)

Phase 0–6 website routes and WCAG 2.2 target levels.

| Route | Page | Target | Notes |
| --- | --- | --- | --- |
| `/` | Home / landing | **AAA** | Skip link, fixed status bar, left sidebar landmark, language switcher |
| `/login` | Login | **AAA** | Labels, error text, focus order; SSO links; same shell |
| `/login/oidc/complete` | OIDC complete | **AAA** | Transient SSO callback; error text if session missing |
| `/app` | App shell home | **AAA** | Status bar and left nav landmarks, heading hierarchy |
| `/app/pupils` | Pupil list | **AAA** | Table headers, filter labels |
| `/app/pupils/{id}` | Pupil detail | **AAA** | Form labels, role-filtered fields, contact link workflow |
| `/app/contacts` | Contact list | **AAA** | Table headers, create-contact labels |
| `/app/staff` | Staff list | **AAA** | Same patterns as pupils |
| `/app/staff/{id}` | Staff detail | **AAA** | Employment fields, link-user form |
| `/app/attendance` | Attendance registers | **AAA** | Group picker, date/session labels, register table |
| `/app/attendance/registers/{id}` | Take / amend register | **AAA** | Mark selects labelled per pupil, save/reopen |
| `/app/attendance/trends` | Attendance trends | **AAA** | Date filters, rate and intervention tables |
| `/app/behaviour` | Behaviour incidents | **AAA** | Incident list and log form labels |
| `/app/behaviour/{id}` | Incident detail | **AAA** | Timeline, outcomes, SEND context when authorised |
| `/app/meals` | Meal registers and eligibility | **AAA** | Open register, eligibility form labels, tables |
| `/app/meals/registers/{id}` | Take meal register | **AAA** | Choice selects labelled per pupil |
| `/app/meals/reports` | Meal counts | **AAA** | Date filters, counts by choice and eligibility |
| `/app/returns` | Census / SWF list | **AAA** | Create-return labels, table headers |
| `/app/returns/{id}` | Census workspace | **AAA** | Collect/validate/submit, override labels, issues |
| `/app/assessments` | Statutory assessments | **AAA** | Record-result labels, submission table |
| `/app/transfers` | CTF / S2S | **AAA** | Export pupil checkboxes, import XML, conflict actions |
| `/app/reports` | Report catalog | **AAA** | Operational and decision report list, recent runs |
| `/app/reports/{reportId}` | Run / export report | **AAA** | Date filters, result tables, CSV/PDF export |
| `/app/tracker` | PASS Tracker classes and gaps | **AAA** | Class list, gap table, MIS feed action |
| `/app/tracker/{groupId}` | Class tracker | **AAA** | Term filters, labelled per-pupil subject selects |
| `/app/analytics` | PASS Analytics | **AAA** | KS3–KS5 progress, interventions, SEF evidence |
| `/app/progress` | Pupil Progress | **AAA** | Year, subject, and checkpoint filters; labelled grade selects |
| `/app/exams` | Exam entries | **AAA** | Series filter, entry form, result and withdraw actions |
| `/app/website` | School website editor | **AAA** | Status bar only; hierarchy, page editor, and layout templates |
| `/site` | Public school website | **AAA** | Published pages, contact details, statutory list, parent notices |
| `/site/{slug}` | Public website page | **AAA** | Published page content and in-page links |
| `/app/settings` | Settings / language | **AAA** | User language and school-admin default language |
| `/app/settings/idp` | IdP config | **AA** | Admin-only denser form (AA floor) |
| `/not-found` | Not found | **AAA** | Simple message + link back |
| `/Error` | Error | **AA** | Generic error surface |

**Coverage:** 33 of 35 in-scope pages target AAA → **94%** (A11Y-01).

## Shared shell (A11Y-04)

Every listed route uses `MainLayout.razor`. Chrome is a fixed top status bar (`header.app-header`) with the schools.net heading, language select, and sign-in/out, plus a left sidebar (`aside#app-sidebar`) with skip link and `nav` (Home, Pupils, Contacts, Staff, Attendance, Behaviour, Meals, Returns, Assessments, Transfers, Reports, PASS Tracker, PASS Analytics, Pupil Progress, Exams, School website, Settings). Disabled modules are omitted from the nav. `/app/website`, `/site`, and `/site/{slug}` keep the status bar and omit the left sidebar so the website editor and public site use the full working area. On viewports at or below 720px those routes stack the three panels and do not open the MIS drawer.

- **Desktop:** sidebar shows icon plus label. Collapse reduces the rail to icons (visually-hidden labels keep accessible names; collapse control uses `aria-expanded`). Expand restores labels. Preference: `localStorage` key `schoolsnet.navCollapsed`. Language and sign-in stay in the status bar.
- **≤720px:** hamburger in the status bar opens a labelled drawer; collapse control is hidden. Sign-in/out is icon-only in the status bar (accessible name retained).
- Targets are at least 44×44px; focus-visible ring is 3px. Collapse/Expand and Open/Close menu strings are localised (`en`/`cy`/`es`/`bg`).

Automated scans load this shell on every AAA route. Manual residual checks must cover the status bar, expanded and collapsed desktop states, and the mobile drawer.

Automated gate: axe-core via Playwright (`a11y/`) and optional Pa11y. Serious/critical violations on AAA-target routes fail the gate (A11Y-02, A11Y-03). The suite scans public routes, signed-out app shells, and signed-in AAA routes when demo login succeeds.

Documented pipeline failure (A11Y-03): `cd a11y && npm ci && npx playwright install chromium && npm run test:a11y` must exit non-zero on serious/critical violations. Unit tests run in CI (`.github/workflows/ci.yml`). Enable the a11y job in that workflow when the website is served in CI.

Manual residual checks (A11Y-05): keyboard-only pass (skip link, status bar language and sign-in, sidebar, collapse/expand, hamburger drawer), visible focus, 200% zoom, screen-reader smoke on login and pupil list.
