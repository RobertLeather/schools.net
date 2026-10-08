# School to School (S2S) path (XFR-03)

Schools.net generates Common Transfer File (CTF) XML in the MIS, then posts that artefact to a School to School (or agreed equivalent) endpoint. Credentials never travel in the request body or UI.

## Flow

1. Authorised staff (headteacher, SLT, SBM, platform operator) export a CTF for selected pupils (`POST /api/v1/transfers/ctf/export`).
2. The same user sends that export via S2S (`POST /api/v1/transfers/s2s` with `ctfExportId`).
3. `HttpS2SClient` POSTs the XML to the configured endpoint with `Content-Type: application/xml`, `X-File-Name`, and optional HTTP Basic auth.
4. The school database stores an `s2s_transfers` row (status, HTTP code, summary) and an audit event `transfers.s2s_sent` or `transfers.s2s_failed`.

The website Transfers page shows `S2SNotConfigured` copy when the endpoint is unset. Send then returns a validation error until secrets are present.

## Secrets

Set these on the API process from the orchestrator or secret store. Do not commit values.

| Setting | Environment |
| --- | --- |
| Endpoint URL | `SchoolsNet__S2S__Endpoint` |
| Username | `SchoolsNet__S2S__Username` |
| Password | `SchoolsNet__S2S__Password` |

Local Compose can pass the same keys through `compose.yaml`. Leave them empty in development; export and import still work without S2S.

## Local check

```bash
curl -sS -H "X-Tenant-Slug: oak" -H "X-Session-Id: $SESSION" \
  http://127.0.0.1:8080/api/v1/transfers/s2s
```

With no endpoint configured, send is rejected with a stable `validation.failed` code and a message that points at `SchoolsNet__S2S__Endpoint`.
