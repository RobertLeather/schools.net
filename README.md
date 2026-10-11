# schools.net

School MIS platform (C# / .NET 10, Domain-Driven Design, shared Domain library) with PostgreSQL per school, Redis sessions, Blazor FluentUI website, and ASP.NET Core API — each in its own container. Development uses **Podman**.

## Solution map (DDD)

| Project | Role |
| --- | --- |
| `src/SchoolsNet.Domain` | Shared domain objects: entities, value objects, aggregates, events, ports. No ASP.NET/EF/Redis/Blazor. |
| `src/SchoolsNet.Application` | Use cases / handlers |
| `src/SchoolsNet.Infrastructure` | PostgreSQL (EF Core), Redis sessions, bcrypt, demo seeder |
| `src/SchoolsNet.Api` | HTTP API `/api/v1` |
| `src/SchoolsNet.Website` | Blazor FluentUI SPA |
| `src/SchoolsNet.SandboxIdp` | Development sandbox OIDC provider (authorization code + PKCE) |
| `tests/*` | Domain, Application, Api, Website unit tests |
| `a11y/` | Open-source WCAG 2.2 gate (axe-core + Playwright) |
| `docs/a11y/page-inventory.md` | AAA ≥80% inventory |

## Prerequisites

- .NET 10 SDK
- Podman + `podman compose` (or `podman-compose`)
- Node.js 20+ (a11y suite only)

## Quick start (Podman)

Full stack (website, API, PostgreSQL, Redis):

```bash
podman compose up --build
```

PostgreSQL, Redis, and the sandbox IdP (`compose-dev.yaml`), for running the API and website on the host — see **Development initialisation** below.

Do not run `compose.yaml` and `compose-dev.yaml` at the same time (same ports and container names). Stop any host `dotnet run` API or website first — a process on port 8080 or 8081 leaves the compose website mapped but not running, which shows as `ERR_CONNECTION_RESET` in the browser.

- Website: http://localhost:8081
- API: http://localhost:8080
- Sandbox OIDC IdP: http://localhost:8082
- OpenAPI: http://localhost:8080/openapi/v1.json
- Health: http://localhost:8080/healthz · http://localhost:8080/readyz

Demo tenants (separate school databases):

| Slug | Database | Sign-in form | Sandbox IdP |
| --- | --- | --- | --- |
| `oak` | `school_oak` | `admin@oak.schools.local` / `ChangeMe!123` | same email / `Passw0rd!` |
| `oak` (teacher) | `school_oak` | `teacher@oak.schools.local` / `ChangeMe!123` | — |
| `oak` (SBM) | `school_oak` | `sbm@oak.schools.local` / `ChangeMe!123` | — |
| `oak` (MAT leader) | `school_oak` | `mat@oak.schools.local` / `ChangeMe!123` | — |
| `river` | `school_river` | `admin@river.schools.local` / `ChangeMe!123` | same email / `Passw0rd!` |

`Passw0rd!` is only for **Continue with Sandbox IdP**. The password form uses `ChangeMe!123`. Pass tenant via header `X-Tenant-Slug: oak` or website `?tenant=oak`.

Opening the website (http://localhost:8081, with `?tenant=oak` or `?tenant=river`) is that school's published website — the home page. MIS pages are under `/mis`.

## Sites

The school website and the MIS are separate surfaces. They do not share pages or navigation, and the MIS can be its own site.

| Surface | Path now | Later host |
| --- | --- | --- |
| School website (home page) | `/` welcome, `/{slug}` other published pages | `www.{school domain}` |
| Website authoring | `/edit` (status bar only) | `www.{school domain}` |
| MIS | `/mis/...` | `mis.{school domain}` |

For now both stay on this host. Move the whole MIS under `/mis` (the current `/app` tree: home, pupils, contacts, staff, attendance, behaviour, meals, returns, assessments, transfers, reports, PASS Tracker, PASS Analytics, Pupil Progress, exams, settings). Serve the published school website at `/` and `/{slug}` instead of `/site`. Keep authoring on the school website at `/edit`, not under `/mis`. Leave the `www.` and `mis.` hostnames for a later update. Sign-in stays at `/login`.

Published pages (`/` and `/{slug}`) are Blazor static pages. Most of the page is solid static markup. Dynamic elements on those pages are filled by JavaScript from the JSON API, and those pages do not open an Interactive Server circuit. The rest of the solution stays dynamic: MIS under `/mis`, authoring at `/edit`, and sign-in.

### Single sign-on (SEC-03)

Compose starts a sandbox OIDC provider (`idp` on port 8082). Demo tenants are seeded with that IdP. From **Sign in**, choose **Continue with Sandbox IdP**, then at the IdP use:

| Email | Password |
| --- | --- |
| `admin@oak.schools.local` | `Passw0rd!` |
| `admin@river.schools.local` | `Passw0rd!` |

The authorization-code + PKCE callback lands on `/api/v1/auth/oidc/callback` and creates a Redis session, the same as local password login. School admins can add further OIDC providers under **Settings → Identity providers**.

Existing local volumes created with `EnsureCreated` are baselined onto EF migrations on first API start. For a clean schema, recreate volumes once: `podman compose down -v`.

## Development initialisation (host API and website)

Start PostgreSQL, Redis, and the sandbox IdP, then run the API and website on the host. Use two terminals for the `dotnet run` processes.

```bash
podman compose -f compose-dev.yaml up --build -d
```

```bash
dotnet run --project src/SchoolsNet.Api --no-launch-profile --urls http://localhost:8080
```

```bash
ASPNETCORE_ENVIRONMENT=Development dotnet run --project src/SchoolsNet.Website --no-launch-profile --urls http://localhost:8081
```

`--no-launch-profile --urls` keeps the API on port 8080 and the website on port 8081 so `Api:BaseUrl`, the OIDC redirect URI, and `SchoolsNet:WebsiteBaseUrl` match compose. Without those flags, the API `launchSettings.json` binds `http://localhost:5235`. The website profile already uses port 8081.

Set `ASPNETCORE_ENVIRONMENT=Development` on the website so Fluent UI static web assets (CSS, `blazor.web.js`, scoped styles) load from the project. `--no-launch-profile` defaults the host to Production, which looks for those files under `wwwroot/` and leaves the login form and Fluent controls unstyled. Compose website containers already set `ASPNETCORE_ENVIRONMENT=Development`.

The API uses `localhost:5432` (platform DB) and `localhost:6379` (Redis) from `src/SchoolsNet.Api/appsettings.json`. The website calls the API at `http://localhost:8080`. Stop data services with `podman compose -f compose-dev.yaml down`.

## Website shell

The school website is the home page. `/` and `/{slug}` are static Blazor pages: most elements are solid markup, and any dynamic element is loaded with JavaScript from the JSON API. `/edit` is the dynamic authoring screen (status bar only, no MIS sidebar).

The MIS shell stays dynamic and applies under `/mis`. Layout lives in `src/SchoolsNet.Website/Components/Layout/MainLayout.razor`. A fixed top status bar (`header.app-header`) shows the schools.net heading on the left and language plus sign-in/out on the right. Navigation is a left sidebar (`aside#app-sidebar`) with a `nav` landmark (Home, Pupils, Contacts, Staff, Attendance, Behaviour, Meals, Returns, Assessments, Transfers, Reports, PASS Tracker, PASS Analytics, Pupil Progress, Exams, Settings) and a skip link. Links for disabled school modules are hidden.

- **Desktop:** the sidebar shows icon plus label. **Collapse navigation** reduces it to a 4.5rem icon rail; **Expand navigation** restores labels. The preference is stored in `localStorage` under `schoolsnet.navCollapsed`.
- **Narrow viewports (max-width 720px):** a hamburger in the status bar opens a labelled drawer. The collapse control is hidden so the overlay always shows labels. Sign-in/out is an icon in the status bar.
- Language changes go through `GET /culture` (cookie) and a full reload so Interactive Server picks up the new culture. Signed-in users keep the Redis session because the website origin holds HttpOnly `schoolsnet.sid` / `schoolsnet.tenant` cookies, restored on the new circuit.
- Chrome strings, including Open/Close menu and Collapse/Expand navigation, are in `UiStrings*.resx` (`en`, `cy`, `es`, `bg`).

## Tests

```bash
dotnet test                          # all unit tests (CI: .github/workflows/ci.yml)
dotnet test tests/SchoolsNet.Domain.Tests
dotnet test tests/SchoolsNet.Application.Tests
dotnet test tests/SchoolsNet.Api.Tests
dotnet test tests/SchoolsNet.Website.Tests
```

### Accessibility (A11Y-01–A11Y-03)

```bash
cd a11y && npm install && npx playwright install chromium
# with website running:
npm run test:a11y
```

Serious/critical axe violations on AAA-target routes fail the gate (A11Y-03). The suite covers public routes, signed-out app shells, and signed-in AAA pages when demo login succeeds (`admin@oak.schools.local` / `ChangeMe!123` with API and data services running). Inventory: `docs/a11y/page-inventory.md`. Website session cookies keep the signed-in circuit after the post-login `/session` persist redirect. This command is the documented pipeline failure gate until the a11y job is enabled in CI against a running website.

Manual residual checks (A11Y-05): keyboard-only navigation (skip link, status bar language and sign-in, sidebar links, collapse/expand, mobile hamburger drawer), visible focus, 200% zoom, screen-reader smoke on login and pupil list. Exercise the shell expanded and collapsed on a wide viewport, and the labelled drawer at ≤720px.

## Adding a language (I18N-05)

1. Add `ApiMessages.{culture}.resx` under `src/SchoolsNet.Api/Resources/`.
2. Add `UiStrings.{culture}.resx` under `src/SchoolsNet.Website/Resources/`.
3. Register the culture in API and Website `RequestLocalization` options and in `SupportedLanguages.Register("xx")` at startup if needed.
4. Extend a11y/manual checks for new UI chrome.

Launch languages: **en**, **cy**, **es**, **bg**.

## Security notes

- Secrets from environment / Compose; never commit `.env` with production secrets.
- Sessions live in Redis (SEC-04a); logout deletes the Redis key. The website origin stores HttpOnly `schoolsnet.sid` and `schoolsnet.tenant` cookies so a language change, refresh, or new Blazor circuit can restore the Redis session via `GET /api/v1/auth/me`. Login and OIDC complete persist those cookies through `GET /session`; logout clears them through `GET /session/clear`.
- Each school has its own PostgreSQL database (SEC-01); platform catalog maps slug → `database_name`. Isolation tests live under `tests/SchoolsNet.Api.Tests/Security` and `tests/SchoolsNet.Application.Tests/People`.
- Passwords hashed with bcrypt cost ≥ 12. Login is limited to 5 requests / minute / IP+tenant; invites to 10 / minute / IP+tenant (SEC-04).
- API access logs method, path, status, tenant, and user id — not bodies or secrets (SEC-07).
- Third-party browser JavaScript loads from cdnjs with SRI (`what-input` in `App.razor`).
- GDPR / DPA 2018 design notes: `docs/compliance/gdpr.md` (SEC-06).
- Operations runbook (secrets, TLS, backup, vulnerabilities, change): `docs/runbooks/operations.md` (SEC-07).
- PostgreSQL HA is out of scope (OPS-01).

## Backup / restore (per-school DB)

```bash
podman exec schoolsnet-db pg_dump -U schoolsnet school_oak > oak.bak
podman exec -i schoolsnet-db psql -U schoolsnet school_oak < oak.bak
```

## Phase scope

Implement only the phase named in the request. Spec: `requirements.md`. Current branch completes **Phase 6 — School website** (DfE-compliant site per tenant, parent notices linked to class data, and the three-panel authoring editor) on the Phase 0–5 foundation. Module `school-website` is enabled for every school phase. The published school website is the application home page (`/` and `/{slug}`) and is static Blazor, with JavaScript and the JSON API for dynamic elements. Authoring is the dynamic page `/edit` (status bar only). The MIS stays dynamic under `/mis`. Later hosts are `www.{school domain}` and `mis.{school domain}`. Demo secondary is `river` (`admin@river.schools.local`, `teacher@river.schools.local`, `sbm@river.schools.local`, password `ChangeMe!123`). Oak remains the primary demo (`teacher@oak.schools.local`, `sbm@oak.schools.local`, `admin@oak.schools.local`, `mat@oak.schools.local`). MAT `riverside` groups `oak` and `river`; the MAT home shows counts only. S2S credentials: `docs/runbooks/s2s.md`.

School-schema upgrades: the API applies EF Core migrations to the platform catalog, then to every school database listed in the catalog (`SchemaMigrationHostedService`). New tenants are migrated in `ISchoolDbProvisioner`. Do not use `EnsureCreated` for production upgrades.
