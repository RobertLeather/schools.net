# Accessibility page inventory (A11Y-01)

Phase 0 website routes and WCAG 2.2 target levels.

| Route | Page | Target | Notes |
| --- | --- | --- | --- |
| `/` | Home / landing | **AAA** | Landmarks, language switcher, skip link |
| `/login` | Login | **AAA** | Labels, error text, focus order |
| `/app` | App shell home | **AAA** | Nav landmarks, heading hierarchy |
| `/app/pupils` | Pupil list | **AAA** | Table headers, filter labels |
| `/app/pupils/{id}` | Pupil detail | **AAA** | Form labels, role-filtered fields |
| `/app/staff` | Staff list | **AAA** | Same patterns as pupils |
| `/app/settings` | Settings / language | **AAA** | Language preference controls |
| `/app/settings/idp` | IdP config | **AA** | Admin-only denser form (AA floor) |
| `/not-found` | Not found | **AAA** | Simple message + link back |
| `/Error` | Error | **AA** | Generic error surface |

**Coverage:** 8 of 10 Phase 0 pages target AAA → **80%** (A11Y-01).

Automated gate: axe-core via Playwright (`a11y/`) and optional Pa11y. Serious/critical violations on AAA-target routes fail the gate (A11Y-02, A11Y-03).

Manual residual checks (A11Y-05): keyboard-only pass, visible focus, 200% zoom, screen-reader smoke on login and pupil list.
