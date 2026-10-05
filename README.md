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

PostgreSQL and Redis only (`compose-dev.yaml`), for running the API and website on the host:

```bash
podman compose -f compose-dev.yaml up --build -d
```

Stop the data services with `podman compose -f compose-dev.yaml down`. Do not run `compose.yaml` and `compose-dev.yaml` at the same time (same ports and container names).

- Website: http://localhost:8081
- API: http://localhost:8080
- OpenAPI: http://localhost:8080/openapi/v1.json
- Health: http://localhost:8080/healthz · http://localhost:8080/readyz

Demo tenants (separate school databases):

| Slug | Database | Admin |
| --- | --- | --- |
| `oak` | `school_oak` | `admin@oak.schools.local` / `ChangeMe!123` |
| `river` | `school_river` | `admin@river.schools.local` / `ChangeMe!123` |

Pass tenant via header `X-Tenant-Slug: oak` or website `?tenant=oak`.

## Local run without application containers

Start PostgreSQL 16 and Redis 7 with `compose-dev.yaml`, then run the API and website on the host:

```bash
podman compose -f compose-dev.yaml up --build -d
dotnet run --project src/SchoolsNet.Api
dotnet run --project src/SchoolsNet.Website
```

The API uses `localhost:5432` (platform DB) and `localhost:6379` (Redis) from `src/SchoolsNet.Api/appsettings.json`. The website calls the API at `http://localhost:8080`.

## Tests

```bash
dotnet test                          # all unit tests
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

Serious/critical axe violations on AAA-target routes fail the gate. Inventory: `docs/a11y/page-inventory.md`.

Manual residual checks (A11Y-05): keyboard-only navigation, visible focus, 200% zoom, screen-reader smoke on login and pupil list.

## Adding a language (I18N-05)

1. Add `ApiMessages.{culture}.resx` under `src/SchoolsNet.Api/Resources/`.
2. Add `UiStrings.{culture}.resx` under `src/SchoolsNet.Website/Resources/`.
3. Register the culture in API and Website `RequestLocalization` options and in `SupportedLanguages.Register("xx")` at startup if needed.
4. Extend a11y/manual checks for new UI chrome.

Launch languages: **en**, **cy**, **es**, **bg**.

## Security notes

- Secrets from environment / Compose; never commit `.env` with production secrets.
- Sessions live in Redis (SEC-04a); logout deletes the Redis key.
- Each school has its own PostgreSQL database (SEC-01); platform catalog maps slug → `database_name`.
- Passwords hashed with bcrypt cost ≥ 12.
- PostgreSQL HA is out of scope (OPS-01).

## Backup / restore (per-school DB)

```bash
podman exec schoolsnet-db pg_dump -U schoolsnet school_oak > oak.bak
podman exec -i schoolsnet-db psql -U schoolsnet school_oak < oak.bak
```

## Phase scope

Implement only the phase named in the request. Spec: `requirements.md`. Current branch targets **Phase 0 — Platform foundation**.
