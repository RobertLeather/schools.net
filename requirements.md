# School MIS Platform — Implementation Requirements

> Spec for agentic coding. Treat IDs as the source of truth. Do not invent scope outside the current phase unless a later phase is explicitly requested.
>
> Product: multi-tenant Management Information System (MIS) for UK schools, with primary-focused assessment tools, secondary analytics, and shared engagement/operations modules on one platform.
>
> Stack: **C# on .NET 10** with **Domain-Driven Design** — shared Domain class library, Blazor FluentUI website, HTTP API, PostgreSQL, Redis — each runtime service in its own container. Development uses Podman. JavaScript packages via cdnjs. Redis holds shared session state so multiple website and API instances can run against PostgreSQL.

---

## 0. How to use this file

- Implement **Must** items in the active phase. **Should** items if they fit without delaying Must. **Could** items are stubs or deferred UX only.
- Every requirement has an ID (`REC-01`, `ATT-02`, …). Tests and PR descriptions should cite IDs.
- Both the **website** and the **API** require unit tests (TEST-01, TEST-02). New behaviour ships with unit coverage in the matching project.
- Website UI targets **WCAG 2.2 Level AAA** for at least 80% of pages; verify with open-source a11y tooling (A11Y-01–A11Y-04).
- Tenant isolation is non-negotiable: each school has its own PostgreSQL database. A cross-school data leak is a release blocker.
- Prefer extension points over hard-coding school-specific behaviour.
- Use **Domain-Driven Design**. Put all shared domain objects in the shared **Domain** class library (DDD-01, DDD-02).
- Work only the phase the user names. Later phases are planning context, not permission to build.

---

## 1. Vision

One secure platform for school data and operations:

1. **Core MIS** — attendance, people records, behaviour, SEND/safeguarding, meals, statutory returns and assessments, reporting, CTF/S2S transfers, SSO and compliance-grade security. Primary use is the first delivery focus; secondary MIS essentials follow with school input.
2. **Primary-focused components** — PASS Tracker fed by MIS assessment data; role-specific views for teachers, business managers, SLT, and MAT leaders.
3. **Secondary-focused components** — PASS Analytics, Pupil Progress; remaining secondary MIS essentials defined with early-adopter schools (“the 30% schools actually use”).
4. **School website and engagement** — DfE-compliant school website per tenant (Phase 6), and the default starting point of the application (the home page). Communicate (TheHub), Events, PASS Observe, and MAT dashboards (Phase 7). All linked to MIS data. The MIS itself is a separate surface under `/mis`.
5. **Out of this programme** — Education App / Parent App (staff and parent mobile access); hardening PostgreSQL into a more resilient/HA production topology.

The platform is the system of record for school operational and statutory data. Modules share identity, tenancy, pupil/staff IDs, and audit.

---

## 2. Architecture

```
[Browser]
        |
        | HTTPS, tenant host or slug
        v
┌───────────────────────────────────────────────────────────────┐
│ Podman Compose (dev) / Compose-compatible orchestrator        │
│                                                               │
│  [website × N]  →  [api × N]                                  │
│  Blazor FluentUI    /api/v1                                   │
│         │               │                                     │
│         └───────┬───────┘                                     │
│                 v                                             │
│          [redis container]                                    │
│          session management                                   │
│                 │                                             │
│                 v                                             │
│          [db container]                                       │
│          PostgreSQL server                                    │
│   platform DB  |  school_oak DB  |  school_river DB …       │
└───────────────────────────────────────────────────────────────┘
        |                           |
        v                           v
[Object storage]            [SMTP / SMS providers]
```

- **Separate containers**: website, API, PostgreSQL, and Redis. Communicate over the container network; do not co-locate services in one container.
- **Development runtime is Podman.** Use `podman` / `podman compose` (or `podman-compose`). Document Podman commands in the README.
- One deployment serves many schools (tenants) and optional MAT (multi-academy trust) groupings.
- **Horizontal scale:** multiple website and API instances may run against the same PostgreSQL server. **Redis** provides shared **session management** so auth/session state is not pinned to a single process.
- **Database-per-school:** each school is allocated its **own PostgreSQL database** on the shared PostgreSQL server. School MIS data is segmented at the database boundary to meet DfE secure-segmentation expectations. Do not store multiple schools’ pupil/staff MIS data in one shared school schema with only a `tenant_id` column.
- A **platform (catalog) database** holds tenant registry, MAT groupings, routing (slug → database name), and platform-operator config. After resolving the tenant, the API opens a connection to that school’s database for all school-scoped work.
- Tenant resolved from **Host** (`{slug}.portal.example`) and/or path prefix; bind tenant **and school DB connection** to every authenticated request.
- **Two surfaces.** The school website is the default starting point and the home page. The MIS is separate: the two do not share pages or navigation, and the MIS can be implemented as its own site. For now both are served by the current website host, and the entire MIS is under `/mis`. A later update serves the school website at `www.{school domain}` and the MIS at `mis.{school domain}`. Do not add those hostnames until that update.
- **Paths.** Published school website: `/` (welcome, the home page) and `/{slug}` for other published pages. Website generator authoring stays on the school website at `/edit` (status bar only, WEB-03) and is not part of the MIS. Move every current `/app` MIS page under `/mis` (for example `/app/pupils` becomes `/mis/pupils`, and `/app` becomes `/mis`). Sign-in stays at `/login`.
- **Published pages are static.** `/` and `/{slug}` are Blazor static server-rendered pages. Most of each page is solid static markup in the first response. Any dynamic element on those pages is filled by JavaScript from JSON API values. A published page does not open an Interactive Server circuit. The rest of the solution stays dynamic Interactive Server: the MIS under `/mis`, website authoring at `/edit`, and sign-in. Third-party scripts still load from cdnjs; the school-website script that reads the JSON API is first-party.
- API instances are otherwise stateless (durable data in PostgreSQL; shared session state in Redis). Background jobs allowed for census export, CTF generation, SMS/email queues (document and containerise workers if introduced).
- The MIS, authoring, and sign-in are a reactive Blazor UI (Fluent UI on **.NET 10**). The published school website is static Blazor, with JavaScript for the dynamic parts. API is **ASP.NET Core on .NET 10**. All application code is **C#**.
- **Domain-Driven Design (DDD):** model the MIS as bounded contexts (e.g. identity/tenancy, pupils, attendance, behaviour). Express ubiquitous language in code. Keep domain logic in the domain model — not only in controllers or Blazor pages.
- **Shared Domain class library:** one .NET class library (e.g. `SchoolsNet.Domain`) holds **all shared domain objects** — entities, value objects, aggregates, domain events, repository ports/interfaces, and shared enums/IDs. Website and API both reference this library. Do not duplicate shared types across projects; do not put infrastructure (EF, Redis, HTTP) inside the Domain project.
- Typical solution shape: `Domain` ← `Application` (use cases) ← `Infrastructure` (PostgreSQL, Redis) ← `Api` / `Website` (or Api and Website depending on Application + Infrastructure). Adjust project names to the repo, but keep the Domain library free of UI and persistence concerns.
- **Website and API are multi-language** from Phase 0: English, Welsh, Spanish, Bulgarian, with resource packs so further languages can be added later.
- **JavaScript packages load from cdnjs** (cdnjs.cloudflare.com), not from a local npm/bundler pipeline for third-party scripts.
- **Out of scope:** evolving the single PostgreSQL server into a more resilient HA/clustered production topology. This programme assumes one PostgreSQL server (with per-school databases) suitable for development and initial deployment.

| Layer | Mandate |
| --- | --- |
| Language / runtime | **C#** on **.NET 10** for website, API, Domain, and test projects |
| Architecture | **Domain-Driven Design**; shared **Domain** class library for all shared objects |
| Domain | Class library: entities, value objects, aggregates, domain events, ports — no EF/Redis/HTTP dependencies |
| Frontend | Blazor Web App (.NET 10), own container; scale out to N instances; references Domain (and Application as needed). Published school pages are static server render; dynamic spots on those pages use JavaScript and the JSON API. MIS, authoring, and sign-in stay Interactive Server with Fluent UI (`Microsoft.FluentUI.AspNetCore.Components`) |
| JS packages | cdnjs script/link tags |
| Backend | ASP.NET Core HTTP API (.NET 10) with OpenAPI from code, own container; scale out to N instances; references Domain / Application / Infrastructure |
| DB | PostgreSQL 16+ in own container; **one database per school** plus a platform catalog DB; forward migrations applied per school DB |
| Session store | **Redis** in own container — shared session management across website/API instances |
| Orchestration (dev) | Podman + Compose file (`website`, `api`, `db`, `redis`) |
| Auth | SSO (OIDC/SAML) + local fallback; sessions in Redis; HttpOnly Secure cookies or access + rotating refresh |
| IDs | UUID v4 / v7 for tenants, people, modules; retain DfE / UPN / ULN / Staff ID where statutory |

Do not introduce a second application language for the website or API. Stick to C# / .NET 10.

---

## 3. Development phases

| Phase | Name | Goal | Status |
| --- | --- | --- | --- |
| **0** | Platform foundation | DDD + shared Domain library, tenancy, per-school PostgreSQL databases, Redis session store, SSO/security baseline, core people records, roles, audit, multi-language (EN/CY/ES/BG), WCAG 2.2 a11y tests, health, Compose-on-Podman | **Done** |
| **1** | Core MIS — attendance & behaviour | Daily registers, trends/intervention signals, behaviour incidents; SEND/safeguarding fields with behaviour | **Done** |
| **2** | Core MIS — meals & statutory | Meal register/eligibility; School Census & SWF Census collect/validate/submit; statutory assessments; CTF/S2S | Not started |
| **3** | Core MIS — reporting | Operational and decision-making reports over MIS data | **Done** |
| **4** | Primary components | PASS Tracker (EYFS–KS2), MIS→Tracker assessment feed, role views (teacher, SBM, SLT, MAT) | **Done** |
| **5** | Secondary components | PASS Analytics (KS3–5), Pupil Progress; secondary MIS essentials with early adopters | **Done** |
| **6** | School website | DfE-compliant school website per tenant; content managed per tenant and tied to school identity; dedicated three-panel website generator editor | **Done** |
| **7** | Engagement & operations | Communicate (TheHub), Events, PASS Observe, MAT dashboards — the work that remains after the school website is split out of Phase 6 | Not started |
| **Later** | Out of scope | Education App / Parent App; PostgreSQL HA / resilient topology | Out of scope |

Phase dependencies: 0 → 1 → 2 → 3 for Core MIS. Phase 4 needs Phase 0 people/assessment hooks and benefits from Phase 2 statutory assessments. Phase 5 needs Phase 0–3 data. Phase 6 consumes MIS identity and pupil/parent contacts from Phase 0+ and delivers the DfE-compliant school website per tenant. Phase 7 consumes MIS identity, contacts, and groups from Phase 0+ and delivers Communicate, Events, PASS Observe, and MAT dashboards.

---

## 4. Domain model (foundation)

Shared types below are implemented in the **Domain** class library (DDD-02). Persistence mappings live in Infrastructure; HTTP/Blazor DTOs may mirror Domain concepts but must not replace them.

### 4.1 Data placement

| Database | Holds |
| --- | --- |
| **Platform catalog DB** | `tenants` (including `database_name`), `mats` / `tenant_groups`, platform operators, global feature flags, routing metadata |
| **School DB** (one per school) | That school’s users (school-scoped), roles assignments, pupils, contacts, staff, groups/classes, modules flags, IdP config, audit events, and all MIS module tables |

Provisioning a tenant **creates** its PostgreSQL database (naming convention documented, e.g. `school_{slug}`), runs school-schema migrations, and registers the mapping in the platform catalog. Decommissioning marks the tenant suspended/deleted and retains or archives the DB per retention policy — it does not drop data silently.

### 4.2 Core entities

| Table / concept | Database | Purpose |
| --- | --- | --- |
| `tenants` | Platform | School registry. `slug`, `name`, `urn`/`la_estab`, `phase`, `status`, **`database_name`** |
| `mats` / `tenant_groups` | Platform | Trust grouping for MAT dashboards |
| `users` | School (and platform operators as designed) | Login principals linked to staff/parent/pupil where relevant |
| `roles` | School | `platform_operator`, `mat_leader`, `headteacher`, `slt`, `school_business_manager`, `teacher`, `staff`, `sen_co`, `dsl`, `parent` (parent UI limited until apps phase) |
| `pupils` | School | One secure pupil record for that school |
| `contacts` / `guardians` | School | Parents/carers with relationship and parental responsibility flags |
| `staff` | School | Staff records for workforce and access |
| `groups` / `classes` / `year_groups` | School | Organisation structures for registers and teaching |
| `modules` / `tenant_modules` | School | Feature flags for that school |
| `audit_events` | School | Who did what, when, on which record (school-local) |
| `idp_configs` | School | OIDC/SAML metadata for that school |

School databases are single-tenant: school tables do **not** rely on a `tenant_id` column for isolation. Isolation is the separate database. MAT aggregate reads use explicit, authorised cross-DB queries or materialised aggregates — never an accidental shared school schema.

### 4.3 Constraints

- Unique `email` within a school DB; unique `tenants.slug` and `tenants.database_name` in the platform DB; unique statutory identifiers within a school where DfE rules require.
- Soft-delete people and tenants (`status` / `deleted_at`). No hard-delete of pupil history in production without an approved purge process.
- Prepared statements only. Never trust client-supplied tenant or database name over host/session resolution from the platform catalog.
- Migrations run against **each** school database (and the platform DB). New school provision applies the current school schema version.

---

## 5. Functional requirements by area

Priority: **Must** / **Should** / **Could**. **Phase** is when it must work.

### 5.1 Security, access, and compliance (Phase 0+)

Status: **Done** (acceptance met) · **Partial** (in repo, gaps remain) · **Open** (not started) · **Ongoing** (every-phase rule) · **—** (later phase).

| ID | Requirement | Pri | Phase | Status | Acceptance |
| --- | --- | --- | --- | --- | --- |
| SEC-01 | Multi-tenant isolation via per-school DB | Must | 0 | Done | Each school has its own PostgreSQL database; automated tests prove requests for school A cannot read/write school B’s database; aligns with DfE secure data segmentation |
| SEC-01a | School DB provisioning | Must | 0 | Done | Creating a tenant creates and migrates a dedicated school database and registers `database_name` in the platform catalog |
| SEC-02 | Role-based access control | Must | 0 | Done | Right information shown to right role; deny by default |
| SEC-03 | Single sign-on (OIDC/SAML) | Must | 0 config / 1 live | Done | Tenant stores IdP metadata; at least one sandbox OIDC login path |
| SEC-04 | Local invite/password fallback | Must | 0 | Done | Modern hash (Argon2id or bcrypt cost ≥ 12); lockout; rate limits |
| SEC-04a | Redis session management | Must | 0 | Done | Auth/session state stored in Redis so multiple website and API instances share sessions; logout revokes the Redis-backed session |
| SEC-05 | Audit trail | Must | 0 | Done | Admin and sensitive data changes logged with actor, tenant, timestamp |
| SEC-06 | UK GDPR / DPA 2018 design | Must | 0 | Done | Data minimisation, purpose limitation, retention hooks documented |
| SEC-07 | ISO 27001-aligned controls | Must | 0–2 | Done | Secrets from env; TLS non-local; access logging; documented backup/restore; vulnerability and change practices in README/runbooks |
| SEC-08 | Sensitive record protection | Must | 1 | Done | SEND/safeguarding fields restricted to authorised roles (e.g. SENCO, DSL) |

### 5.2 Pupil, parent, and staff records (Phase 0)

| ID | Requirement | Pri | Phase | Status | Acceptance |
| --- | --- | --- | --- | --- | --- |
| REC-01 | Pupil record | Must | 0 | Done | Create/read/update pupil with core identity, year group, registration group |
| REC-02 | Parent/carer contacts | Must | 0 | Done | Link contacts to pupils with relationship and priority |
| REC-03 | Staff record | Must | 0 | Done | Staff linked to user account and basic employment fields needed for later SWF |
| REC-04 | Role-filtered views | Must | 0 | Done | Teacher sees teaching-relevant fields; SBM/admin sees admin fields; DSL/SENCO see protected fields when authorised |
| REC-05 | One secure record | Must | 0 | Done | Single pupil/staff ID reused by attendance, behaviour, meals, returns, modules |

### 5.2a Internationalisation — website and API (Phase 0)

Both the **website** and the **API** must support multiple languages from Phase 0.

| ID | Requirement | Pri | Phase | Status | Acceptance |
| --- | --- | --- | --- | --- | --- |
| I18N-01 | Launch languages | Must | 0 | Done | English (`en`), Welsh (`cy`), Spanish (`es`), and Bulgarian (`bg`) are fully selectable for UI chrome and user-facing API messages |
| I18N-02 | Language selection | Must | 0 | Done | User (or tenant default) can choose language; preference persists across sessions (cookie/profile); `Accept-Language` respected as fallback |
| I18N-03 | Website localisation | Must | 0 | Done | All Phase 0 website strings (login, shell, settings, records UI) come from resource files / localisation pipeline — no hard-coded user-facing copy in one language only |
| I18N-04 | API localisation | Must | 0 | Done | User-facing API error and validation `message` values are localised for the request language; stable `error.code` remains language-independent |
| I18N-05 | Extensible language pack | Must | 0 | Done | Adding a new language is done by adding resource packs (and registering the culture) without rewriting features; document the add-language steps in README |
| I18N-06 | Locale-aware formatting | Should | 0 | Done | Dates/numbers displayed per selected culture; storage remains UTC ISO-8601 and culture-neutral in the database |
| I18N-07 | Tenant default language | Should | 0 | Done | School admin can set a default language for the tenant; users may override |

Initial cultures: **English, Welsh, Spanish, Bulgarian**. Further languages are expected after Phase 0 via I18N-05.

### 5.2b Domain-Driven Design and shared Domain library (Phase 0+)

| ID | Requirement | Pri | Phase | Status | Acceptance |
| --- | --- | --- | --- | --- | --- |
| DDD-01 | Domain-Driven Design | Must | 0 | Done | Solution is structured around DDD: bounded contexts, aggregates/entities/value objects, and application use cases sitting outside the Domain model. Controllers and Blazor pages orchestrate; they do not own core business invariants. |
| DDD-02 | Shared Domain class library | Must | 0 | Done | A single Domain class library contains **all shared domain objects** used by website and API. Both host projects reference it. No duplicate copies of shared entities/VOs/enums across projects. |
| DDD-03 | Domain purity | Must | 0 | Done | Domain project has no dependency on ASP.NET, EF Core, Redis clients, or Blazor. Persistence and UI adapters live in Infrastructure / presentation projects. |
| DDD-04 | New features extend Domain | Must | every | Ongoing | New MIS capabilities add or extend types in the Domain library (and Application) before wiring API/UI; PRs cite the bounded context touched. |

### 5.2c Unit testing — website and API (Phase 0+)

| ID | Requirement | Pri | Phase | Status | Acceptance |
| --- | --- | --- | --- | --- | --- |
| TEST-01 | API unit tests | Must | 0 | Done | API project has an automated unit-test suite; Phase 0 domain/auth/tenant-routing logic covered; suite runs in CI (or documented local `test` command) and fails the build on failure |
| TEST-02 | Website unit tests | Must | 0 | Done | Website project has an automated unit-test suite; Phase 0 components/services (e.g. localisation, tenant bootstrap consumption) covered; suite runs in CI (or documented local `test` command) and fails the build on failure |
| TEST-03 | Tests per phase | Must | every | Ongoing | Each phase adds unit tests for new website and API behaviour before that phase is accepted |
| TEST-04 | Domain unit tests | Must | 0 | Done | Domain (and Application) invariants have unit tests in a dedicated test project; aggregate rules tested without a database |

### 5.2d Accessibility — WCAG 2.2 (Phase 0+)

| ID | Requirement | Pri | Phase | Status | Acceptance |
| --- | --- | --- | --- | --- | --- |
| A11Y-01 | WCAG 2.2 Level AAA target | Must | 0 | Done | The website targets **WCAG 2.2 Level AAA** for **at least 80%** of in-scope pages/views (by page inventory). Remaining pages meet **WCAG 2.2 Level AA** as a floor. Document the inventory and which pages are in the AAA 80% set. |
| A11Y-02 | Open-source automated a11y tests | Must | 0 | Done | Compliance is checked with **open-source** tooling (no paid-only gate). Baseline stack: **axe-core** (e.g. `@axe-core/playwright` or equivalent) and/or **Pa11y** / **pa11y-ci**, run against key routes. Prefer axe tags covering WCAG 2.2 including AAA rules where the engine provides them (`wcag2a`, `wcag2aa`, `wcag2aaa`, `wcag21a`, `wcag21aa`, `wcag22aa`, and AAA tags as available). |
| A11Y-03 | A11y tests in the pipeline | Must | 0 | Done | Accessibility suite is runnable via a documented command and fails CI (or the documented gate) on serious/critical automated violations for AAA-target pages. |
| A11Y-04 | Coverage of new UI | Must | every | Ongoing | Each phase that adds website UI extends the a11y page inventory and automated scans; do not ship new primary flows without an a11y scan entry. |
| A11Y-05 | Manual / residual checks | Should | 0 | Done | README notes that automated tools catch only a subset of WCAG issues; include a short manual checklist (keyboard, focus, zoom, screen-reader smoke) for AAA criteria that tools cannot fully assert. |

Design and Fluent UI usage must support keyboard access, visible focus, labelled controls, sufficient contrast (including AAA contrast where targeted), and landmarks on login, shell, and settings from Phase 0.

### 5.3 Attendance register (Phase 1)

| ID | Requirement | Pri | Phase | Status | Acceptance |
| --- | --- | --- | --- | --- | --- |
| ATT-01 | Daily registers | Must | 1 | Done | Take AM/PM (or session) registers by class/group; mark codes; save and reopen same day |
| ATT-02 | Historical registers | Must | 1 | Done | View and authorised amend with audit |
| ATT-03 | Trend analysis | Must | 1 | Done | Absence/attendance rates by pupil, group, year; date range filters |
| ATT-04 | Intervention data | Should | 1 | Done | Flags/lists for persistent absence and declining trends for pastoral use |
| ATT-05 | Safeguarding/returns feed | Must | 1 | Done | Attendance data available to safeguarding views and statutory return extracts without re-keying |

### 5.4 Behaviour, SEND, and safeguarding (Phase 1)

| ID | Requirement | Pri | Phase | Status | Acceptance |
| --- | --- | --- | --- | --- | --- |
| BEH-01 | Incident logging | Must | 1 | Done | Log behaviour incidents against pupil(s), time, location, category, staff |
| BEH-02 | Tracking in one place | Must | 1 | Done | Timeline/history per pupil; filters by date, type, outcome |
| BEH-03 | SEND information with behaviour | Must | 1 | Done | SEND flags/plans visible to authorised roles alongside behaviour context |
| BEH-04 | Safeguarding information with behaviour | Must | 1 | Done | Safeguarding concerns/notes held with appropriate ACL; linked from pupil and incident context |
| BEH-05 | Outcomes and follow-up | Should | 1 | Done | Record actions, sanctions, resolutions; open/closed status |

### 5.5 School meals / meal register (Phase 2)

| ID | Requirement | Pri | Phase | Acceptance |
| --- | --- | --- | --- | --- |
| MEAL-01 | Meal choices | Must | 2 | Record daily meal choice per pupil (or default + exceptions) |
| MEAL-02 | Eligibility | Must | 2 | Store FSM/eligibility markers used for register and reporting |
| MEAL-03 | Meal reporting | Must | 2 | Counts by day/choice/eligibility for kitchen and finance reporting |

### 5.6 Statutory returns (Phase 2)

| ID | Requirement | Pri | Phase | Acceptance |
| --- | --- | --- | --- | --- |
| STAT-01 | School Census collect | Must | 2 | Pull required fields from MIS records into a census preparation workspace |
| STAT-02 | School Census validate | Must | 2 | Run validation rules; surface errors/warnings before submit |
| STAT-03 | School Census submit | Must | 2 | Produce submission artefact / guided submit path without re-keying core data |
| STAT-04 | School Workforce (SWF) Census | Must | 2 | Same collect → validate → submit flow for workforce data from staff records |
| STAT-05 | No re-keying | Must | 2 | Census fields sourced from live MIS entities; manual override audited |

### 5.7 Statutory assessments (Phase 2)

| ID | Requirement | Pri | Phase | Acceptance |
| --- | --- | --- | --- | --- |
| ASM-01 | Record once | Must | 2 | Enter statutory assessment results against pupil once in MIS |
| ASM-02 | Accurate submit | Must | 2 | Export/submit path uses stored results; validation before submit |
| ASM-03 | Feed to PASS Tracker | Must | 4 | Assessment data available via API/events to PASS Tracker without duplicate entry |

### 5.8 Secure transfers CTF / S2S (Phase 2)

| ID | Requirement | Pri | Phase | Acceptance |
| --- | --- | --- | --- | --- |
| XFR-01 | CTF export | Must | 2 | Generate Common Transfer File for selected pupil(s) |
| XFR-02 | CTF import | Must | 2 | Import CTF into pupil records with conflict handling and audit |
| XFR-03 | S2S integration path | Should | 2 | Documented and implemented path to exchange via School to School (or agreed equivalent); credentials from secrets |

### 5.9 Reporting (Phase 3)

| ID | Requirement | Pri | Phase | Status | Acceptance |
| --- | --- | --- | --- | --- | --- |
| RPT-01 | Operational reports | Must | 3 | Done | Attendance, behaviour, meals, census readiness reports runnable by authorised roles |
| RPT-02 | Decision-making reports | Must | 3 | Done | SLT/MAT summaries: trends, cohorts, exceptions |
| RPT-03 | Export | Should | 3 | Done | CSV/PDF export of standard reports |
| RPT-04 | Tenant and role scoping | Must | 3 | Done | Reports run only against the resolved school database (or authorised MAT aggregate path); never leak other schools; respect SEC-02/SEC-08 |

### 5.10 PASS Tracker — primary (Phase 4)

| ID | Requirement | Pri | Phase | Status | Acceptance |
| --- | --- | --- | --- | --- | --- |
| PT-01 | EYFS–KS2 tracker | Must | 4 | Done | Assessment and progress tracking across year groups EYFS to KS2 |
| PT-02 | Early gap identification | Must | 4 | Done | Surfaces pupils/groups below expected progress for intervention |
| PT-03 | MIS assessment feed | Must | 4 | Done | Statutory/MIS assessment data flows into Tracker (ASM-03); no re-key for those items |
| PT-04 | Teacher workflow | Must | 4 | Done | Classroom teacher can view class trackers and update formative judgements as designed |

### 5.11 Role views (Phase 4)

| ID | Requirement | Pri | Phase | Status | Acceptance |
| --- | --- | --- | --- | --- | --- |
| ROLE-01 | Classroom teacher | Must | 4 | Done | Registers, behaviour, pupil records (teaching-appropriate), PASS Tracker class views |
| ROLE-02 | School business manager | Must | 4 | Done | Returns, admin, meals eligibility, census/SWF workspaces |
| ROLE-03 | Headteacher / SLT | Must | 4 | Done | Whole-school attendance/behaviour/assessment summaries and alerts |
| ROLE-04 | MAT leaders | Must | 4 | Done | Cross-school read of approved aggregates (detail rules documented) |

MAT leader home returns per-school pupil counts, attendance rate, open incident counts, and PASS Tracker gap counts. It does not include pupil names, safeguarding note bodies, or other-school record detail. The signed-in school database still scopes that leader's own PASS Tracker.

### 5.12 Secondary components (Phase 5)

| ID | Requirement | Pri | Phase | Status | Acceptance |
| --- | --- | --- | --- | --- | --- |
| SECND-01 | PASS Analytics | Must | 5 | Done | Whole-school performance KS3–5: progress, interventions, SEF evidence views |
| SECND-02 | Pupil Progress | Must | 5 | Done | In-year tracking across subjects and year groups |
| SECND-03 | Secondary MIS essentials | Should | 5 | Done | Scope “30% schools actually use” with early-adopter schools; backlog and first features delivered under explicit IDs added here |
| SECND-04 | Early-adopter features | Could | 5 | Done | Priority features agreed with pilot secondaries; behind tenant module flags |

PASS Analytics and Pupil Progress are module `pass-analytics` and `pupil-progress`. Both are enabled for secondary and all-through schools and disabled for other phases. Pilot tenant `river` (River Secondary) is the demo secondary. Grades are GCSE 9–1 for KS3–KS4 and A-level A*–U for KS5. Checkpoints are autumn, spring, and summer. A pupil is on track when the current grade meets or beats the target. One grade below is below target; two or more is well below. Whole-school subject lines at or above 75% on track are SEF strengths. Lines below 60% are areas for development. SLT records interventions and SEF statements. Teachers record in-year grades.

Secondary essentials backlog (“the 30% schools actually use”). ESS-01 is delivered for the pilot. ESS-02–ESS-06 stay on the backlog.

| ID | Essential | Status | Module |
| --- | --- | --- | --- |
| ESS-01 | Exam entries and results (GCSE and A level) | Delivered | `exams`, enabled for secondary and all-through only |
| ESS-02 | Detention register | Backlog | — |
| ESS-03 | KS4/KS5 options choices | Backlog | — |
| ESS-04 | Cover arrangements | Backlog | — |
| ESS-05 | Exclusions log | Backlog | — |
| ESS-06 | Homework set and received | Backlog | — |

### 5.13 School website (Phase 6)

| ID | Requirement | Pri | Phase | Acceptance |
| --- | --- | --- | --- | --- |
| WEB-01 | School Website | Must | 6 | DfE-compliant school sites; content managed per tenant; tied to school identity |
| WEB-02 | Parent communication pages | Should | 6 | Site supports parent-facing notices linked to school data where appropriate |
| WEB-03 | Website generator editor | Must | 6 | Authoring UI presents a dedicated editor page with the shared top status bar only; below it a three-panel layout for hierarchy, content editing, and layout templates as specified |

#### Website generator editor UI (WEB-03)

The school website generator presents the user with a dedicated authoring page. This page contains only the top status bar (heading, language, sign-in/out) from the standard application chrome; the left navigation panel is omitted so the full working area is available for the editor.

Below the top bar the working area is divided into three panels:

- **Left panel — page hierarchy** (≤15% of working-area width): Tree of the site. The main welcome page is the root branch; all other pages branch from it (or from intermediate pages). At the top of the panel are icons/actions to create a new page within the hierarchy. When any page other than the main welcome page is selected, a Delete Page action is available.
- **Centre panel — page editor** (60% of working-area width): The active page’s content editor. A toolbar at the top offers elements that can be inserted into the page: text blocks, images, tables, calendars, events, links to other pages (which then behave as sub-pages), horizontal rules, and additional content elements as needed. If no target template is selected on the page these icons are ghosted. When the user clicks on a template added to the page they become active. 
- **Right panel — layout templates** (25% of working-area width): Row-based layout templates. Selecting a template breaks the current content “row” into the corresponding column structure so authors can place content into the defined columns. The options are solid single panel, 50/50 panels, 25/75 panels, 75/25 panels, newspaper style columns.

The three panels together occupy the full working area beneath the top status bar. Content is persisted per tenant and tied to the school identity (WEB-01). Parent-facing notices (WEB-02) can be authored through the same editor and linked to relevant MIS data where appropriate. Module id `school-website` is enabled for every school phase. The published school website is the application home page: `/` is the welcome page and `/{slug}` is any other published page. Those published pages are Blazor static pages. Most elements are solid static markup. Dynamic elements are obtained with JavaScript from JSON API values, and a published page does not use an Interactive Server circuit. Authoring at `/edit` stays dynamic (status bar only). The MIS stays dynamic under `/mis` until `www.{school domain}` and `mis.{school domain}` replace the path split.

### 5.14 Engagement and operations (Phase 7)

Phase 7 executes the engagement and operations work that remains after the DfE-compliant school website is split into Phase 6.

| ID | Requirement | Pri | Phase | Acceptance |
| --- | --- | --- | --- | --- |
| COM-01 | Communicate (TheHub) | Must | 7 | Email and SMS from a hub using MIS contacts and groups |
| COM-02 | MIS-tied audiences | Must | 7 | Select recipients by year, class, cohort, or custom lists from MIS |
| EVT-01 | Events | Must | 7 | Clubs, trips, parents’ evenings: create, assign pupils, track consents/attendance as designed |
| OBS-01 | PASS Observe | Must | 7 | Lesson observations linked to improvement priorities |
| MAT-01 | MAT dashboards | Must | 7 | Trust-level oversight of attendance, behaviour, assessment aggregates across schools |

### 5.15 Out of scope (do not implement unless asked)

| ID | Scope | Notes |
| --- | --- | --- |
| APP-01 | Education App / Parent App | Staff and parent mobile access — later development outside this programme |
| OPS-01 | PostgreSQL resilience / HA | Clustering, failover, managed multi-AZ, or other hardened production topologies for PostgreSQL — outside this programme. Use a single PostgreSQL server with per-school databases. |

---

## 6. Module contract

Future and phase modules register without rewriting identity or tenancy:

```json
{
  "id": "attendance",
  "title": "Attendance",
  "nav": [{ "label": "Registers", "href": "/mis/attendance", "roles": ["teacher", "slt", "headteacher"] }],
  "apiPrefix": "/api/v1/modules/attendance",
  "requiredRolesToEnable": ["school_business_manager", "headteacher"]
}
```

Rules:

- Module tables live in the **school database** and FK to stable pupil/staff/user UUIDs in that DB.
- Module domain types that are shared across hosts belong in the **Domain** class library (or a Domain project slice per bounded context still referenced as the shared Domain surface).
- Disabled module: hide nav + API 403/404.
- Feature flags are per school (primary vs secondary product mix).
- Phase 0 seeds `portal-shell` (or `mis-core`) in each school DB. Later phases seed their module IDs when migrating school schemas.

---

## 7. API conventions

- Public surface under `/api/v1`; OpenAPI generated from code.
- JSON in/out. Errors: `{ "error": { "code": "...", "message": "..." } }` — `code` is stable English identifier tokens; `message` is localised (I18N-04).
- Resolve request culture from user preference, then `Accept-Language`, then tenant default, then `en`.
- Middleware order: resolve tenant from host/slug via **platform catalog** → open **that school’s database** connection → resolve principal → resolve culture → authorize role → enforce record ACLs (esp. SEND/safeguarding).
- Health: `/healthz` liveness; `/readyz` includes connectivity to the platform DB and Redis (and optionally a smoke check that school DB routing works).

Core authenticated route families (grow per phase):

```
GET/PUT    /api/v1/tenants/current
GET/POST   /api/v1/pupils
GET/PUT    /api/v1/pupils/{id}
GET/POST   /api/v1/staff
GET/POST   /api/v1/attendance/registers
GET/POST   /api/v1/behaviour/incidents
GET/POST   /api/v1/meals/registers
POST       /api/v1/returns/census/...
POST       /api/v1/transfers/ctf/export
POST       /api/v1/transfers/ctf/import
GET        /api/v1/reports/...
GET        /api/v1/modules
GET        /api/v1/progress
POST       /api/v1/progress/records
GET        /api/v1/analytics
GET/POST   /api/v1/analytics/interventions
GET/POST   /api/v1/analytics/sef
GET/POST   /api/v1/exams/entries
GET        /api/v1/website
GET        /api/v1/website/public
PUT        /api/v1/website/contact
PUT        /api/v1/website/publications/{requirementId}
POST       /api/v1/website/pages
PUT/DELETE /api/v1/website/pages/{id}
POST       /api/v1/website/pages/{id}/publish
POST       /api/v1/website/pages/{id}/rows
PUT/DELETE /api/v1/website/pages/{id}/rows/{rowId}
POST       /api/v1/website/pages/{id}/blocks
PUT/DELETE /api/v1/website/pages/{id}/blocks/{blockId}
```

Platform operator:

```
POST /api/v1/platform/tenants
GET  /api/v1/platform/tenants
```

---

## 8. Non-functional requirements

### Experience

- Published school pages (`/` and `/{slug}`) are static Blazor pages and use the top status bar only. Most of the page is static HTML. Dynamic elements on those pages are loaded with JavaScript from the JSON API. The rest of the solution stays dynamic Interactive Server Blazor with Fluent UI for chrome and forms. MIS chrome, used under `/mis`, is a fixed top status bar (heading, language, sign-in/out) plus a left navigation panel (icon plus label, collapsible to icons on desktop; labelled drawer on narrow viewports). Website authoring at `/edit` stays dynamic.
- Include third-party JavaScript from **cdnjs** only.
- Usable from 360px; dates UTC ISO-8601 in storage.
- **Multi-language:** website and API ship with English, Welsh, Spanish, and Bulgarian; architecture allows additional languages without feature rewrites (see §5.2a).
- **Accessibility:** WCAG 2.2 Level **AAA** for at least **80%** of the site (by documented page inventory); Level **AA** minimum elsewhere. Verify with open-source automated tests (axe-core, Pa11y/pa11y-ci) plus manual checks for criteria automation cannot fully cover (see §5.2c).

### Security

- TLS in non-local environments.
- Secrets from environment / secret store; never commit.
- Rate-limit login and invite.
- Structured logs include `tenant_id` (or slug), `database_name`, and `request_id`. Never log passwords, tokens, or safeguarding note bodies at info level.

### Operability

- 12-factor config.
- Forward-only migrations in production; reversible in development. Apply school-schema migrations to **every** school database (tooling must enumerate tenants from the platform catalog).
- Document PostgreSQL backup/restore in README, including **per-school database** backup and restore.
- Website, API, PostgreSQL, and Redis each in a **separate container**; **Podman** for development. Compose-compatible file is the documented local/CI path (`website`, `api`, `db`, `redis`). Dev seeds at least two school databases on the one PostgreSQL server.
- Design website and API so instances are interchangeable: no in-process-only session affinity; sessions live in Redis.
- Do not implement PostgreSQL HA/clustering in this programme (OPS-01).
- Website and API unit-test suites are part of the Definition of Done for each phase (TEST-01–TEST-03).
- Open-source WCAG 2.2 accessibility scans (A11Y-01–A11Y-04) are part of the Definition of Done for website UI.

---

## 9. Phase acceptance checklists

### Phase 0 — Platform foundation

Phase 0 remaining foundation work (live OIDC and EF migrations) is on branch `phase0-oidc-migrations`. Checked items are in the repo.

**Done**

- [x] Solution targets **.NET 10** (`net10.0`); website and API are C#
- [x] Shared Domain class library exists; website and API reference it; Domain has no infrastructure dependencies (DDD-01–DDD-03)
- [x] Podman Compose brings up separate `website`, `api`, `db`, and `redis` containers
- [x] Platform catalog DB plus a dedicated PostgreSQL database per sample school
- [x] Two sample tenants on separate school DBs (`oak` → `school_oak`, `river` → `school_river`)
- [x] Tenant provision creates/migrates a new school database (SEC-01a)
- [x] Sessions stored in Redis; logout revokes Redis session (SEC-04a)
- [x] Pupil create/read/update API with core identity, year group, and registration group (REC-01); stable pupil/staff UUIDs (REC-05)
- [x] SSO IdP config stored; local login/invite/logout/`/me` work (SEC-03 config, SEC-04 hash + lockout)
- [x] Audit events for admin actions; `/healthz` and `/readyz`; OpenAPI for `/api/v1` (SEC-05)
- [x] Fluent UI shell (fixed top status bar with heading, language, and sign-in/out; left navigation panel, collapse to icons on desktop, labelled hamburger drawer ≤720px); module registry seeded (`portal-shell`, `mis-core`)
- [x] Website and API support English, Welsh, Spanish, and Bulgarian (I18N-01–I18N-05); language switcher works; README documents how to add a language
- [x] Website and API unit-test suites exist, are runnable, and cover Phase 0 behaviour (TEST-01, TEST-02); Domain unit tests (TEST-04)
- [x] Page inventory documents AAA target (≥80%) vs AA floor; open-source a11y suite (axe-core) is runnable (A11Y-01, A11Y-02, A11Y-05)
- [x] Automated tests that school A cannot read/write school B’s database (SEC-01)
- [x] Parent/carer contact list/read UI and full link workflow on the website (REC-02)
- [x] Staff linked to a user account via API (REC-03); staff get-by-id and update
- [x] Role-filtered pupil fields applied on API read paths and UI (REC-04, SEC-02)
- [x] Login/invite **rate limits** (SEC-04)
- [x] UK GDPR / DPA 2018 design notes: data minimisation, purpose limitation, retention hooks (SEC-06)
- [x] ISO 27001-aligned runbook: access logging, vulnerability and change practices (SEC-07)
- [x] Third-party JavaScript from **cdnjs** (what-input, with SRI)
- [x] Locale-aware date/number formatting (I18N-06)
- [x] School-admin UI to set tenant default language (I18N-07)
- [x] A11y gate on AAA-target Phase 0 routes (authenticated pages included) and documented pipeline failure (A11Y-03)
- [x] Live OIDC login path against a sandbox IdP (SEC-03)
- [x] EF migrations for platform catalog and per-school schema upgrades (replaces `EnsureCreated`)

**Remaining**

- none for Phase 0 Must items

### Phase 1 — Attendance & behaviour

- [x] Daily registers takeable and historied with audit
- [x] Attendance trends and intervention lists available
- [x] Behaviour incidents logged and tracked per pupil
- [x] SEND and safeguarding info held with behaviour under restricted roles (SEC-08)

### Phase 2 — Meals & statutory

- [x] Meal choices and eligibility recorded; basic meal reports
- [x] School Census and SWF: collect, validate, submit without re-keying
- [x] Statutory assessments recorded once with submit path
- [x] CTF export/import; S2S path documented/implemented as agreed

### Phase 3 — Reporting

- [x] Operational and SLT/MAT decision reports with export
- [x] Reports respect tenant isolation and sensitive-field ACLs

### Phase 4 — Primary components

- [x] PASS Tracker covers EYFS–KS2 with gap identification
- [x] MIS assessment data feeds Tracker
- [x] Teacher, SBM, SLT, and MAT leader role views delivered

### Phase 5 — Secondary components

- [x] PASS Analytics (KS3–5) and Pupil Progress live for pilot tenants
- [x] Secondary essentials backlog agreed; first early-adopter features flagged (ESS-01 exams on `river`)

### Phase 6 — School website

- [x] DfE-compliant School Website per tenant (WEB-01, WEB-02)
- [x] Website generator editor UI with hierarchy (≤15%), content editor (60%), and layout templates (25%) panels (WEB-03)

### Phase 7 — Engagement & operations

Remaining Phase 6 work after the school website is split out.

- [ ] Communicate email/SMS with MIS audiences (COM-01, COM-02)
- [ ] Events (clubs, trips, parents’ evenings) (EVT-01)
- [ ] PASS Observe linked to improvement priorities (OBS-01)
- [ ] MAT dashboards for trust oversight (MAT-01)

---

## 10. Implementation order for agents

When asked for a phase, follow this sequence within that phase. Do not start the next phase unprompted.

**Phase 0:** .NET 10 solution scaffold (Domain class library + Application + Infrastructure + C# website + API) with DDD boundaries → Compose/Podman (`website`, `api`, `db`, `redis`) → platform catalog + per-school DB provisioning → school schema migrations → Domain entities for users/roles/pupils/contacts/staff → auth with Redis session store (invite, password, session, IdP config) → i18n resources for `en`/`cy`/`es`/`bg` on website and API → FluentUI shell + cdnjs (keyboard, focus, contrast, landmarks) → Domain/Application + website + API unit-test projects (TEST-01, TEST-02, TEST-04) → open-source WCAG 2.2 a11y suite with axe-core and/or Pa11y (A11Y-01–A11Y-03) → health/OpenAPI/cross-DB isolation tests → seed two demo tenants (two school databases) + README (add-language, unit tests, a11y tests, page inventory, DDD project map; target framework `net10.0`).

**Phase 1:** Groups/classes → attendance registers + codes + trends → behaviour incidents + timeline → SEND/safeguarding ACL fields → teacher-facing register/behaviour UI.

**Phase 2:** Meals register/eligibility → census/SWF pipelines → statutory assessments store/submit → CTF import/export → S2S wiring.

**Phase 3:** Report definitions → authorised runners → CSV/PDF → SLT/MAT summary views.

**Phase 4:** PASS Tracker domain + UI → MIS assessment ingestion → role home dashboards (ROLE-01–04).

**Phase 5:** PASS Analytics → Pupil Progress → workshop-driven secondary essentials behind flags.

**Phase 6:** Website generator/compliance — DfE-compliant school website per tenant (content managed per tenant, tied to school identity, parent-facing notices where appropriate). The published site is the application home page (`/` and `/{slug}`) and is static Blazor: most elements are solid markup, and dynamic elements come from JavaScript reading the JSON API. Deliver the dedicated authoring editor (WEB-03) at `/edit` as a dynamic page: top status bar only, then left hierarchy panel (≤15%, main welcome as root, create/delete page actions), centre page editor (60%, toolbar for text/images/tables/other-pages/hr/etc.), right layout-templates panel (25%, row-based column structures). Keep the MIS dynamic under `/mis`.

**Phase 7:** Communicate hub → Events → PASS Observe → MAT dashboards.

**Stop** before Education/Parent apps or PostgreSQL HA work unless explicitly requested.

---

## 11. Test expectations (every phase)

**Unit tests are required for both the website and the API** (TEST-01, TEST-02, TEST-03). Do not accept a phase that adds website or API behaviour without corresponding unit tests.

**Accessibility compliance tests are required for the website** (A11Y-01–A11Y-04). Use **open-source** solutions only for the automated gate (e.g. **axe-core** via Playwright or similar, and/or **Pa11y** / **pa11y-ci**). Target **WCAG 2.2 Level AAA** on at least **80%** of the site; Level AA elsewhere.

Minimum automated coverage for every phase:

- Unit tests for the **Domain** (and Application) library covering aggregates and invariants without infrastructure (TEST-04)
- Unit tests in the **API** project for new services, validators, tenant/DB routing, and auth logic
- Unit tests in the **website** project for new components, view-models/services, and localisation behaviour
- Shared types live only in the Domain library — tests fail review if the same entity/VO is redefined in Api or Website
- Open-source **WCAG 2.2** scans on in-scope routes; AAA-tagged rules enabled where the engine supports them; serious/critical violations fail the gate on AAA-target pages
- Maintained page inventory showing which routes count toward the ≥80% AAA target
- Tenant isolation for new endpoints and UI routes, including proof that school A’s connection never serves school B’s data (separate databases)
- Role and sensitive-field ACL tests (especially SEND/safeguarding)
- Passwords and tokens never returned in JSON
- Logout invalidates the Redis-backed session (visible to all website/API instances)
- Module-disabled routes return 403/404
- Localised UI/API messages for `en`, `cy`, `es`, and `bg` on a sample of Phase 0 screens and error responses; `error.code` unchanged across languages
- Phase-specific acceptance rows in §9 automated or scripted where practical
- Documented commands to run website unit tests, API unit tests, and a11y scans (README); CI or local gate must fail on unit-test or a11y-gate failure

---

## 12. Glossary

| Term | Meaning |
| --- | --- |
| Tenant | One school’s isolated configuration and data |
| School database | Dedicated PostgreSQL database for one school on the shared server (DfE-aligned segmentation) |
| Platform catalog DB | Registry of tenants, MAT links, and slug → `database_name` routing |
| Redis session store | Shared session management so multiple website and API instances can run against PostgreSQL |
| Launch languages | English (`en`), Welsh (`cy`), Spanish (`es`), Bulgarian (`bg`) — required from Phase 0 on website and API |
| WCAG 2.2 AAA (80%) | Accessibility target: Level AAA on ≥80% of site pages; AA floor on the rest; tested with open-source tools (axe-core, Pa11y) |
| MAT | Multi-academy trust; group of tenants for oversight |
| Core MIS | Attendance, records, behaviour, meals, statutory, transfers, reporting |
| PASS Tracker | Primary assessment/progress tracker (EYFS–KS2) |
| PASS Analytics | Secondary whole-school performance and SEF evidence (KS3–KS5) |
| Pupil Progress | In-year subject grades against target for KS3–KS5 |
| Communicate (TheHub) | Email/SMS hub driven by MIS cohorts |
| CTF | Common Transfer File |
| S2S | School to School transfer service |
| SWF | School Workforce Census |
| .NET 10 | Required runtime/SDK for website, API, Domain, and test projects (`net10.0`) |
| Domain library | Shared class library of all shared domain objects (entities, VOs, aggregates, events, ports) |
| DDD | Domain-Driven Design — bounded contexts and domain model drive the design |
| Fluent UI | UI kit via `Microsoft.FluentUI.AspNetCore.Components` |
| cdnjs | CDN used for third-party JavaScript packages |

---

## 13. Open questions (do not block Phase 0)

- First live IdPs: Entra ID, Google Workspace for Education, AD FS?
- Exact DfE census year schemas and validation pack source of truth?
- S2S: direct integration vs export-for-upload in first release?
- Secondary “30%” essentials: scoped as ESS-01–ESS-06. ESS-01 is live for secondary pilots. ESS-02–ESS-06 remain backlog.
- Parent role: read-only pages on the Phase 6 school website vs wait for Parent App?
- Data residency region for first production cluster?
- Who owns translation updates for Welsh/Spanish/Bulgarian (internal vs external linguists)?
- Next languages after the launch four?
