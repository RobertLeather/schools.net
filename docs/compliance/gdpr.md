# UK GDPR / DPA 2018 design notes (SEC-06)

Phase 0 records how personal data is minimised, purpose-limited, and retained. This is a design record, not a full DPIA.

## Roles

| Role | Notes |
| --- | --- |
| Controller | The school (tenant) for pupil, parent/carer, and staff MIS data held in that school’s database |
| Processor | The platform operator for hosting, backups, and support access |
| Data subjects | Pupils, parents/carers, staff, and school users |

## Data placement

- **Platform catalog** holds tenant registry only (slug, name, URN/LAESTAB, `database_name`, default language). It does not hold pupil or staff MIS records.
- **School databases** hold that school’s users, pupils, contacts, staff, invites, IdP config, and audit events.
- **Redis** holds session identifiers and session claims for the session lifetime, then the key is deleted on logout or expiry.
- Isolation is the database boundary (SEC-01). Do not put another school’s pupil or staff data in a shared school schema.

## Data minimisation

Phase 0 stores only what login, tenancy, and core records need:

- Pupil: name, optional preferred name, date of birth, UPN, year/registration group, status, optional SEND flags and safeguarding notes
- Contact: name, email, phone, relationship/priority/parental responsibility on the link
- Staff: name, email, staff code, start date, employment status, optional linked user id
- User: email, display name, password hash, preferred language, lockout counters

Do not collect extra identifiers, photos, or free-text case files in Phase 0.

## Purpose limitation

| Purpose | Data used |
| --- | --- |
| Authenticate school users | Email, password hash, session, roles |
| Operate the school MIS | Pupil, contact, and staff records in that school DB |
| Audit admin actions | Actor user id/email, action, entity, timestamp |
| Localise the product | Preferred language and tenant default language |

Do not use school MIS data for marketing, cross-school profiling, or training unrelated models.

## Lawful basis (schools)

Typical bases for a school MIS (confirm per deployment):

- Public task / legal obligation for pupil and workforce records the school must keep
- Legitimate interests or contract for staff user accounts
- Consent is not the default basis for core MIS records

Special category data (SEND flags, safeguarding notes) is restricted to authorised roles (REC-04 / SEC-08 hooks). Later phases must keep that ACL on every read and write path.

## Retention hooks

Retention is not a silent delete. Phase 0 hooks:

| Record | Hook |
| --- | --- |
| Tenant | Soft-delete / suspend; school database is retained or archived per operator policy, not dropped on decommission |
| Pupil, contact, staff, user | `DeletedAt` soft-delete; status set to left where applicable |
| Redis session | TTL = session lifetime; logout revokes the key |
| Audit events | Kept in the school database for accountability; purge is an explicit operator job, not an automatic wipe |
| Invites | Expiry timestamp; accepted invites are not reusable |

Document a school-specific retention schedule before production (for example pupil records until the statutory leaving date plus the school’s archive period). Implement timed purge jobs only against that schedule.

## Rights of the data subject

Phase 0 does not ship a self-service rights portal. Operator/school process:

1. **Access / portability** — export the subject’s rows from that school database (pupils, contacts, staff, users, audit involving the subject).
2. **Rectification** — update via pupil/staff/contact APIs; changes are audited.
3. **Erasure** — soft-delete; do not drop audit rows that the school must keep.
4. **Restriction / objection** — suspend the user account (`IsLockedOut` / soft-delete) and record the request in audit.

Cross-school lookup is forbidden. A request for school A is executed only on `school_{slug}` for A.

## Security measures (linked)

- Per-school PostgreSQL databases (SEC-01)
- bcrypt password hashing, lockout, login/invite rate limits (SEC-04)
- Redis session revoke on logout (SEC-04a)
- TLS outside local development; secrets from environment (SEC-07)
- Access logs without request bodies or passwords (SEC-07)
- Role-filtered pupil fields on API read paths (REC-04)

## Breach

Treat a cross-school read or write as a personal-data breach and a release blocker. Notify the school controller and follow ICO timescales. Isolation tests in `tests/SchoolsNet.Api.Tests/Security` and `tests/SchoolsNet.Application.Tests/People` must stay green.
