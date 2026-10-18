# schools.net

School MIS platform (C# / .NET 10, Domain-Driven Design, shared Domain library) with PostgreSQL per school, Redis sessions, Blazor website (Bootstrap 5 from cdnjs), and ASP.NET Core API — each in its own container. Development uses **Podman**.

## Solution map (DDD)

| Project | Role |
| --- | --- |
| `src/SchoolsNet.Domain` | Shared domain objects: entities, value objects, aggregates, events, ports. No ASP.NET/EF/Redis/Blazor. |
| `src/SchoolsNet.Application` | Use cases / handlers |
| `src/SchoolsNet.Infrastructure` | PostgreSQL (EF Core), Redis sessions, bcrypt, demo seeder |
| `src/SchoolsNet.Api` | HTTP API `/api/v1` |
| `src/SchoolsNet.Website` | Blazor SPA with Bootstrap 5 |
| `src/SchoolsNet.SandboxIdp` | Development sandbox OIDC provider (authorization code + PKCE) |
| `tests/*` | Domain, Application, Api, Website unit tests |
| `a11y/` | Open-source WCAG 2.2 gate (axe-core + Playwright) |
| `docs/a11y/page-inventory.md` | AAA ≥80% inventory |
| `requirements.md` | MIS implementation spec |
| `websiterequirements.md` | School website spec (separate project, later epic) |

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

Set `ASPNETCORE_ENVIRONMENT=Development` on the website so `blazor.web.js` and scoped styles load from the project. `--no-launch-profile` defaults the host to Production, which looks for those files under `wwwroot/` and leaves the app unstyled. Compose website containers already set `ASPNETCORE_ENVIRONMENT=Development`. Bootstrap CSS and Icons load from cdnjs (see `Components/App.razor`).

The API uses `localhost:5432` (platform DB) and `localhost:6379` (Redis) from `src/SchoolsNet.Api/appsettings.json`. The website calls the API at `http://localhost:8080`. Stop data services with `podman compose -f compose-dev.yaml down`.

## Website shell

Layout lives in `src/SchoolsNet.Website/Components/Layout/MainLayout.razor`. A fixed top status bar (`header.app-header`) shows the Demo school heading and schoolhouse icon on the left and language plus sign-in/out on the right. The public homepage at `/` and sign-in at `/login` are header-only (no left navigation); `/edit` is header-only when that route is present. MIS routes keep a left sidebar (`aside#app-sidebar`) with a `nav` landmark (Home, Pupils, Contacts, Staff, Attendance, Behaviour, Meals, Returns, Assessments, Transfers, Reports, PASS Tracker, PASS Analytics, Pupil Progress, Exams, Settings) and a skip link. Links for disabled school modules are hidden. Public `/` and `/mis` share that header brand and type, with distinct content width and density (`app-shell--public` vs `app-shell--mis`).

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

On Windows run these commands with Node from `C:\Program Files\nodejs` (`npx.cmd`). On WSL the suite downloads `libnspr4`/`libnss3`/`libasound` into `~/.cache/ms-playwright/syslibs` so Linux Chromium can start (`sudo npx playwright install-deps chromium` is the distro-package equivalent). AA-floor only: `npm run test:a11y:aa`.

Serious/critical axe violations on AAA-target routes fail the gate (A11Y-03). Specs are split by completed phase (`a11y/tests/phase0-a11y.spec.ts`–`phase7-a11y.spec.ts`) plus `aa-floor.spec.ts` and a single signed-in walk (`signed-in-a11y.spec.ts`) so login stays within the 5/min rate limit. The suite covers public routes, signed-out shells for every inventory page (including New Pupil), Phase 7 Light/Dark and chrome states, and signed-in Phases 0–7 when demo login succeeds (`admin@oak.schools.local` / `ChangeMe!123` with API and data services running). Inventory: `docs/a11y/page-inventory.md`. Website session cookies keep the signed-in circuit after the post-login `/session` persist redirect. This command is the documented pipeline failure gate until the a11y job is enabled in CI against a running website.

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

Implement only the phase named in the request. Spec: `requirements.md`. Current branch completes **Phase 6 — Engagement & operations** (Communicate hub with MIS audiences, Events, PASS Observe, MAT dashboards) on the Phase 0–5 foundation. Modules `communicate`, `events`, `pass-observe`, and `mat-dashboards` are enabled for all demo schools. Demo secondary is `river` (`admin@river.schools.local`, `teacher@river.schools.local`, `sbm@river.schools.local`, password `ChangeMe!123`). Oak remains the primary demo (`teacher@oak.schools.local`, `sbm@oak.schools.local`, `admin@oak.schools.local`, `mat@oak.schools.local`). MAT `riverside` groups `oak` and `river`; MAT leaders open `/mis/mat` for trust attendance, behaviour, and assessment aggregates. S2S credentials: `docs/runbooks/s2s.md`.

The DfE-compliant school website is a **separate project**. A Phase 6 prototype in this solution was rolled back because of its complexity. Spec: `websiterequirements.md`. A later epic will stand up that project. If a local PostgreSQL volume applied the rolled-back `Phase6SchoolWebsite` migration, recreate volumes once: `podman compose down -v`.

School-schema upgrades: the API applies EF Core migrations to the platform catalog, then to every school database listed in the catalog (`SchemaMigrationHostedService`). New tenants are migrated in `ISchoolDbProvisioner`. Do not use `EnsureCreated` for production upgrades.
