# Accessibility page inventory (A11Y-01)

Phase 0 website routes and WCAG 2.2 target levels.

| Route | Page | Target | Notes |
| --- | --- | --- | --- |
| `/` | Home / landing | **AAA** | Skip link, left sidebar landmark, language switcher |
| `/login` | Login | **AAA** | Labels, error text, focus order; same shell |
| `/app` | App shell home | **AAA** | Left nav landmarks, heading hierarchy |
| `/app/pupils` | Pupil list | **AAA** | Table headers, filter labels |
| `/app/pupils/{id}` | Pupil detail | **AAA** | Form labels, role-filtered fields, contact link workflow |
| `/app/contacts` | Contact list | **AAA** | Table headers, create-contact labels |
| `/app/staff` | Staff list | **AAA** | Same patterns as pupils |
| `/app/staff/{id}` | Staff detail | **AAA** | Employment fields, link-user form |
| `/app/settings` | Settings / language | **AAA** | User language and school-admin default language |
| `/app/settings/idp` | IdP config | **AA** | Admin-only denser form (AA floor) |
| `/not-found` | Not found | **AAA** | Simple message + link back |
| `/Error` | Error | **AA** | Generic error surface |

**Coverage:** 10 of 12 Phase 0 pages target AAA → **83%** (A11Y-01).

## Shared shell (A11Y-04)

Every listed route uses `MainLayout.razor`. Chrome is a left sidebar (`aside#app-sidebar`) with skip link, branded home link, `nav` (Home, Pupils, Contacts, Staff, Settings), language select, and sign-in/out.

- **Desktop:** icon plus label. Collapse reduces the rail to icons (visually-hidden labels keep accessible names; collapse control uses `aria-expanded`). Expand restores labels. Preference: `localStorage` key `schoolsnet.navCollapsed`.
- **≤720px:** hamburger drawer always shows labels; collapse control is hidden.
- Targets are at least 44×44px; focus-visible ring is 3px. Collapse/Expand and Open/Close menu strings are localised (`en`/`cy`/`es`/`bg`).

Automated scans load this shell on every AAA route. Manual residual checks must cover expanded and collapsed desktop states and the mobile drawer.

Automated gate: axe-core via Playwright (`a11y/`) and optional Pa11y. Serious/critical violations on AAA-target routes fail the gate (A11Y-02, A11Y-03). The suite scans public routes, signed-out app shells, and signed-in AAA routes when demo login succeeds.

Documented pipeline failure (A11Y-03): `cd a11y && npm ci && npx playwright install chromium && npm run test:a11y` must exit non-zero on serious/critical violations. Unit tests run in CI (`.github/workflows/ci.yml`). Enable the a11y job in that workflow when the website is served in CI.

Manual residual checks (A11Y-05): keyboard-only pass (skip link, sidebar, collapse/expand, hamburger drawer), visible focus, 200% zoom, screen-reader smoke on login and pupil list.
