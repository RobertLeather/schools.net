# Operations runbook (SEC-07)

ISO 27001-aligned practices for this repo. Secrets, TLS, backups, access logging, vulnerability handling, and change control.

## Secrets

- Do not commit production secrets or a populated `.env`.
- Local Compose uses development credentials in `compose.yaml` / `compose-dev.yaml` only.
- Production: inject `ConnectionStrings__Platform`, `ConnectionStrings__Redis`, `SchoolsNet__PublicApiBaseUrl`, `SchoolsNet__WebsiteBaseUrl`, S2S credentials (`SchoolsNet__S2S__Endpoint`, `SchoolsNet__S2S__Username`, `SchoolsNet__S2S__Password`; see `docs/runbooks/s2s.md`), and any IdP client secrets from the orchestrator or a secret store.
- Password hashes use bcrypt cost ≥ 12. Invite tokens are stored hashed.

## TLS

- Website and API use HTTPS outside local development (`UseHttpsRedirection` / HSTS on the website when not Development).
- Terminate TLS at the reverse proxy or load balancer in production.
- Session cookies are `HttpOnly`; `Secure` is set when the request is HTTPS.

## Access logging

API requests are logged by `AccessLoggingMiddleware`:

- Method, path, status code, tenant slug, user id, duration
- No request/response bodies, passwords, session tokens, or query strings

Retain application logs according to the operator’s policy. Do not ship logs that contain pupil payloads.

## Backup and restore

Each school has its own PostgreSQL database. Backup per database:

```bash
podman exec schoolsnet-db pg_dump -U schoolsnet school_oak > oak.bak
podman exec -i schoolsnet-db psql -U schoolsnet school_oak < oak.bak
```

Platform catalog (`schoolsnet` / configured platform DB) must be backed up as well — it maps slug → `database_name`. Restore a school DB only onto the database name registered for that tenant.

Redis sessions are ephemeral; do not back them up as MIS records.

## Vulnerability management

- Track .NET, Npgsql, Redis, Bootstrap (cdnjs), and container base image advisories.
- Apply patch releases on a defined cadence; emergency patches for remotely exploitable issues.
- `dotnet list package --vulnerable` (and container image scans) before a production promotion.
- Do not load third-party browser JavaScript from npm/bundlers; use cdnjs with SRI.

## Change practices

- Work on a branch; cite requirement IDs (`SEC-01`, `REC-04`, …) in tests and PR description.
- `dotnet test` must pass. The a11y gate (`cd a11y && npm run test:a11y`) must pass on AAA-target routes before website UI is accepted.
- Do not merge changes that weaken tenant isolation, session revoke, or role field filters.
- Schema changes to school databases must be applied to every school DB, never only the catalog. The API hosted migrator enumerates tenants from the platform catalog and runs `Database.MigrateAsync` on each school database. Add new model changes as EF migrations in `src/SchoolsNet.Infrastructure/Persistence/Migrations`.
- Production deploys are reviewed; rollback is redeploy the previous image set and, if needed, restore the affected school database from backup.

## Health

- Live: `GET /healthz`
- Ready: `GET /readyz` (platform PostgreSQL and Redis)

If ready fails, do not send traffic to that API instance.
