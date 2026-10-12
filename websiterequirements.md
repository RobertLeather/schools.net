# School Website — Implementation Requirements

> Spec for a **separate project**. Treat IDs as the source of truth.
>
> Product: a DfE-compliant school website per tenant, with a three-panel generator editor, parent-facing notices linked to MIS data, and a published site that is the school’s public home page.
>
> This work was Phase 6 of the schools.net MIS programme. It is rolled back from that solution because of its complexity. A later epic will stand up an entirely separate project. The MIS spec remains `requirements.md`. Do not implement WEB-01–WEB-03 inside the MIS solution.

---

## 0. How to use this file

- Copied from the schools.net MIS documentation (`requirements.md`, `README.md`, and `docs/a11y/page-inventory.md`) plus the content model from the rolled-back prototype.
- Implement **Must** items when the website epic is opened. **Should** items if they fit without delaying Must.
- Every requirement has an ID (`WEB-01`, `WEB-02`, `WEB-03`). Tests and PR descriptions should cite IDs.
- Tenant isolation is non-negotiable: website content is persisted **per school** and tied to that school’s identity.
- Prefer a dedicated website solution over extending the MIS Blazor app. The MIS stays the system of record for people, groups, and identity.

---

## 1. Decision

The DfE-compliant school website is **out of the MIS programme**.

- A Phase 6 prototype lived in the schools.net solution (domain aggregate, JSON API, three-panel editor at `/edit`, published pages at `/` and `/{slug}`, MIS moved under `/mis`).
- That prototype is rolled back. The MIS landing page is `/`; MIS routes stay under `/mis`.
- This document is the spec for a later epic and a separate project.
- The MIS continues independently through engagement and operations (Communicate, Events, PASS Observe, MAT dashboards) as Phase 6 of `requirements.md`.

---

## 2. Vision

A public school website per tenant that:

1. Meets DfE “what maintained schools must publish online” for the school’s phase.
2. Is the default starting point for that school on the web — the home page.
3. Is authored through a dedicated generator editor, not through MIS navigation.
4. Links parent-facing notices to MIS data (year group, class) where appropriate.
5. Shares identity, tenancy, and pupil/parent contacts with the MIS without sharing pages or navigation.

The MIS itself is a separate surface. The two products do not share pages or navigation. Later hosts are `www.{school domain}` for the public site and `mis.{school domain}` for the MIS.

---

## 3. Architecture

```
[Browser]
        |
        | HTTPS, tenant host or slug
        v
┌───────────────────────────────────────────────────────────────┐
│ Website host                                                  │
│                                                               │
│  Published pages  `/` and `/{slug}`                           │
│  Blazor static server render                                  │
│  Dynamic slots filled by first-party JS from JSON API         │
│                                                               │
│  Authoring        `/edit`                                     │
│  Dynamic Interactive Server, status bar only                  │
│                                                               │
│  Sign-in          `/login`                                    │
│  Header toolbar only; SSO or email and password               │
└───────────────────────────────────────────────────────────────┘
        |
        v
[MIS identity / JSON API]
        |
        v
[School PostgreSQL database]     [Redis sessions]
```

- **Two surfaces.** The school website is the default starting point and the home page. The MIS is separate: the two do not share pages or navigation, and the MIS can be implemented as its own site. A later update serves the school website at `www.{school domain}` and the MIS at `mis.{school domain}`. Do not add those hostnames until that update.
- **Paths.** Published school website: `/` (welcome, the home page) and `/{slug}` for other published pages. Website generator authoring stays on the school website at `/edit` (status bar only, WEB-03) and is not part of the MIS. MIS pages remain in the MIS solution (today `/mis/...`). Sign-in stays at `/login`.
- **Sign-in page.** `/login` is a single page in the working area under the header toolbar. It accepts single sign-on or email and password. The left navigation panel is not presented. A signed-out visit to `/edit` presents this same sign-in page under the header toolbar. After a successful sign-in the user returns to the `/edit` path they requested, or to `/edit` when they opened `/login` directly from the website product.
- **Published pages are static.** `/` and `/{slug}` are Blazor static server-rendered pages. Most of each page is solid static markup in the first response. Any dynamic element on those pages is filled by JavaScript from JSON API values. A published page does not open an Interactive Server circuit. Authoring at `/edit` and sign-in stay dynamic Interactive Server. Third-party scripts still load from cdnjs; the school-website script that reads the JSON API is first-party.
- **Content is persisted per tenant** and tied to the school identity (WEB-01). Parent-facing notices (WEB-02) can be authored through the same editor and linked to relevant MIS data where appropriate.
- Module id `school-website` is enabled for every school phase.
- **Domain-Driven Design:** website pages, layout rows, content blocks, and DfE publication items are domain objects. Shared MIS types (tenant, school phase, teaching group, contacts) stay in the MIS Domain library or are consumed through a published contract.
- **Multi-language** from launch: English, Welsh, Spanish, Bulgarian, with resource packs so further languages can be added later.
- **JavaScript packages load from cdnjs** (cdnjs.cloudflare.com) for third-party scripts. The published-page dynamic loader is first-party.

| Layer | Mandate |
| --- | --- |
| Language / runtime | **C#** on **.NET 10** |
| Architecture | **Domain-Driven Design**; website bounded context separate from the MIS solution |
| Frontend | Blazor Web App (.NET 10). Published school pages are static server render; dynamic spots on those pages use JavaScript and the JSON API. Authoring and sign-in stay Interactive Server with Fluent UI (`Microsoft.FluentUI.AspNetCore.Components`) |
| JS packages | cdnjs script/link tags for third-party; first-party script for JSON API slots |
| Backend | ASP.NET Core HTTP API (.NET 10) with OpenAPI from code |
| DB | Website content in the **school database** (or a school-scoped store in the new project) keyed to tenant identity |
| Session store | **Redis** — shared session management so authoring can use MIS identity |
| Auth | SSO (OIDC/SAML) + local fallback; sessions in Redis; HttpOnly Secure cookies |

---

## 4. Relationship to the MIS

The website project consumes MIS capabilities; it does not re-implement them.

| MIS capability | Website use |
| --- | --- |
| Tenant identity (`slug`, `name`, `urn` / `la_estab`, `phase`) | School identity on every published page (WEB-01) |
| School phase (primary, secondary, all-through) | DfE publication catalogue (which statutory items apply) |
| Parent/carer contacts | Audience for parent-facing notices (WEB-02) |
| Year groups and teaching groups | Notice targeting (`AudienceYearGroup`, `AudienceGroupId`) |
| Roles (`headteacher`, `slt`, `school_business_manager`, `teacher`, …) | Who may view or manage the editor |
| SSO / local login / Redis session | Sign-in at `/edit` |
| Module flags | `school-website` enabled for every school phase |

The MIS application home is `/mis`. The website project owns `/`, `/{slug}`, and `/edit` on **its** host.

---

## 5. Requirements

| ID | Requirement | Pri | Acceptance |
| --- | --- | --- | --- |
| WEB-01 | School Website | Must | DfE-compliant school sites; content managed per tenant; tied to school identity |
| WEB-02 | Parent communication pages | Should | Site supports parent-facing notices linked to school data where appropriate |
| WEB-03 | Website generator editor | Must | Authoring UI presents a dedicated editor page with the shared top status bar only; below it a three-panel layout for hierarchy, content editing, and layout templates as specified |

### 5.1 Website generator editor UI (WEB-03)

The school website generator presents the user with a dedicated authoring page. This page contains only the top status bar (heading, language, sign-in/out) from the standard application chrome; the left navigation panel is omitted so the full working area is available for the editor.

Below the top bar the working area is divided into three panels:

- **Left panel — page hierarchy** (≤15% of working-area width): Tree of the site. The main welcome page is the root branch; all other pages branch from it (or from intermediate pages). At the top of the panel are icons/actions to create a new page within the hierarchy. When any page other than the main welcome page is selected, a Delete Page action is available.
- **Centre panel — page editor** (60% of working-area width): The active page’s content editor. A toolbar at the top offers elements that can be inserted into the page: text blocks, images, tables, calendars, events, links to other pages (which then behave as sub-pages), horizontal rules, and additional content elements as needed. If no target template is selected on the page these icons are ghosted. When the user clicks on a template added to the page they become active.
- **Right panel — layout templates** (25% of working-area width): Row-based layout templates. Selecting a template breaks the current content “row” into the corresponding column structure so authors can place content into the defined columns. The options are solid single panel, 50/50 panels, 25/75 panels, 75/25 panels, newspaper style columns.

The three panels together occupy the full working area beneath the top status bar. Content is persisted per tenant and tied to the school identity (WEB-01). Parent-facing notices (WEB-02) can be authored through the same editor and linked to relevant MIS data where appropriate. Module id `school-website` is enabled for every school phase. The published school website is the application home page: `/` is the welcome page and `/{slug}` is any other published page. Those published pages are Blazor static pages. Most elements are solid static markup. Dynamic elements are obtained with JavaScript from JSON API values, and a published page does not use an Interactive Server circuit. Authoring at `/edit` stays dynamic (status bar only). The MIS stays on its own host (today the MIS solution under `/mis`) until `www.{school domain}` and `mis.{school domain}` replace the path split. A signed-out visit to `/edit` presents the sign-in page (header toolbar only, SSO or email and password, no left navigation) instead of the editor.

Editor chrome rules:

- Insert tools are disabled until a layout row is selected.
- The welcome page cannot be deleted.
- On viewports at or below 720px the editor stacks its three panels.

### 5.2 Paths and hosts

| Surface | Path now (website project) | Later host |
| --- | --- | --- |
| School website (home page) | `/` welcome, `/{slug}` other published pages | `www.{school domain}` |
| Website authoring | `/edit` (status bar only) | `www.{school domain}` |
| MIS | MIS solution (`/mis/...`) | `mis.{school domain}` |

Sign-in stays at `/login`: a single page under the header toolbar that accepts SSO or email and password, with no left navigation. A signed-out visit to `/edit` presents that page and returns to the requested path after sign-in.

### 5.3 Content model

Page kinds:

| Kind | Role |
| --- | --- |
| `welcome` | Root page. Cannot be deleted. Published at `/`. |
| `page` | Ordinary page in the hierarchy. Published at `/{slug}`. |
| `notice` | Parent-facing notice (WEB-02). May set `AudienceYearGroup` and `AudienceGroupId` from MIS groups. |

Layout templates (right panel):

| Id | Columns |
| --- | --- |
| `single` | 1 (solid single panel) |
| `split-50` | 2 (50/50) |
| `split-25-75` | 2 (25/75) |
| `split-75-25` | 2 (75/25) |
| `newspaper` | 3 (newspaper style columns) |

Insertable block types (centre toolbar):

| Id | Element |
| --- | --- |
| `text` | Text block |
| `image` | Image (url + alt text) |
| `table` | Table |
| `calendar` | Calendar |
| `event` | Event |
| `page-link` | Link to another page (behaves as a sub-page) |
| `horizontal-rule` | Horizontal rule |
| `parent-notice` | Parent-facing notice linked to year group / class |

Calendars, events, and parent notices are **dynamic** on published pages: the first response has a static slot; JavaScript fills the slot from `GET /api/v1/website/public`.

### 5.4 DfE publication catalogue (WEB-01)

Statutory online publication items from DfE guidance “What maintained schools must publish online”. A null phase list applies to every school phase.

| Id | Title | Phases |
| --- | --- | --- |
| `contact-details` | Contact details | All |
| `admissions` | Admission arrangements | All |
| `ofsted` | Ofsted reports | All |
| `exam-assessment-results` | Exam and assessment results | All |
| `performance-tables` | Performance tables | All |
| `curriculum` | Curriculum | All |
| `behaviour-policy` | Behaviour policy | All |
| `complaints` | Complaints procedure | All |
| `pupil-premium` | Pupil premium | All |
| `pe-sport-premium` | PE and sport premium | Primary, all-through |
| `send` | SEND information | All |
| `careers` | Careers programme | Secondary, all-through |
| `equality` | Equality objectives | All |
| `governors` | Governors' information | All |
| `charging-remissions` | Charging and remissions | All |
| `values-ethos` | Values and ethos | All |
| `financial-information` | Financial information | All |
| `paper-copies` | Paper copies | All |

Each item is satisfied by a published page and/or an external URL. Contact details on the site are the school name, URN, address, phone, email, public query contact, and SENCO name.

### 5.5 Access

- Any school staff role may view the editor.
- Headteacher, SLT, school business manager, and platform operator may manage content (create/update/delete/publish).
- Public `GET /api/v1/website/public` does not require a session; it still requires a resolved tenant.
- Disabled `school-website` module: hide authoring and return API 403/404.

---

## 6. Module contract

```json
{
  "id": "school-website",
  "title": "School Website",
  "nav": [{ "label": "School website", "href": "/edit", "roles": ["teacher", "slt", "headteacher", "school_business_manager"] }],
  "apiPrefix": "/api/v1/website",
  "requiredRolesToEnable": ["school_business_manager", "headteacher"]
}
```

Rules:

- Website tables live in the **school database** (or school-scoped store) and may FK to stable pupil/staff/group UUIDs from the MIS.
- Disabled module: hide authoring + API 403/404.
- Seed `school-website` enabled for every school phase.

---

## 7. API conventions

Public surface under `/api/v1`; OpenAPI generated from code. JSON in/out. Errors: `{ "error": { "code": "...", "message": "..." } }` — `code` is a stable English identifier; `message` is localised.

```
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

Editor DTO (authenticated `GET /api/v1/website`) includes school identity, contact fields, page tree with rows/blocks, compliance items, and `canEdit`.

Public DTO (`GET /api/v1/website/public`) includes school identity, published pages, parent notices (title, slug, year group, group), and statutory item status. Dynamic slots on static pages read this resource.

---

## 8. Non-functional requirements

### Experience

- Published school pages (`/` and `/{slug}`) are static Blazor pages and use the top status bar only. Most of the page is static HTML. Dynamic elements on those pages are loaded with JavaScript from the JSON API.
- Website authoring at `/edit` stays dynamic Interactive Server Blazor with Fluent UI. Chrome is the fixed top status bar (heading, language, sign-in/out) only; the left navigation panel is omitted.
- Sign-in is a single page under the header toolbar at `/login`, and the same page is presented for a signed-out visit to `/edit`. That page accepts SSO or email and password.
- Include third-party JavaScript from **cdnjs** only.
- Usable from 360px; dates UTC ISO-8601 in storage.
- **Multi-language:** English, Welsh, Spanish, and Bulgarian; architecture allows additional languages without feature rewrites.
- **Accessibility:** WCAG 2.2 Level **AAA** for at least **80%** of the site (by documented page inventory); Level **AA** minimum elsewhere. Verify with open-source automated tests (axe-core, Pa11y/pa11y-ci) plus manual checks.

### Security

- TLS in non-local environments.
- Secrets from environment / secret store; never commit.
- Rate-limit login.
- Structured logs include `tenant_id` (or slug) and `request_id`. Never log passwords or tokens at info level.
- Public JSON contains no staff credentials, safeguarding notes, or other MIS-protected fields.

### Operability

- Website and API unit-test suites are part of the Definition of Done.
- Open-source WCAG 2.2 accessibility scans are part of the Definition of Done for website UI.
- Instances are interchangeable: no in-process-only session affinity; sessions live in Redis.

---

## 9. Accessibility inventory (website product)

| Route | Page | Target | Notes |
| --- | --- | --- | --- |
| `/` | Public school website | **AAA** | Static page. Status bar only. School identity, published page, statutory list. Notices, calendars, and events load from the JSON API |
| `/login` | Login | **AAA** | Single page under the header toolbar. Labels, error text, focus order. SSO and email/password on that page. No left sidebar |
| `/login/oidc/complete` | OIDC complete | **AAA** | Transient SSO callback; error text if session missing. Header toolbar only |
| `/edit` | School website editor | **AAA** | Dynamic. Status bar only; hierarchy, page editor, and layout templates |
| `/{slug}` | Public website page | **AAA** | Static published page. In-page links. Dynamic blocks load from the JSON API |

`/`, `/{slug}`, `/edit`, and `/login` keep the status bar and omit the left sidebar. On viewports at or below 720px the editor stacks its three panels.

---

## 10. Acceptance checklist

- [ ] DfE-compliant School Website per tenant (WEB-01, WEB-02)
- [ ] Website generator editor UI with hierarchy (≤15%), content editor (60%), and layout templates (25%) panels (WEB-03)
- [ ] Published site is the website home page (`/` and `/{slug}`) and is static Blazor: most elements are solid markup; dynamic elements come from JavaScript reading the JSON API
- [ ] Authoring at `/edit` is a dynamic page: top status bar only, then left hierarchy panel, centre page editor, right layout-templates panel
- [ ] Signed-out `/edit` presents the sign-in page (header toolbar only)
- [ ] Content is per tenant and tied to school identity
- [ ] Parent notices can link to year group / class from MIS data
- [ ] Module `school-website` enabled for every school phase
- [ ] Separate project from the MIS solution; later hosts `www.{school domain}` and `mis.{school domain}`

**Implementation order when the epic opens:** separate solution scaffold → tenant-bound site aggregate and DfE catalogue → JSON API (editor + public) → static published pages with first-party JS slots → dynamic three-panel editor at `/edit` → parent notices linked to MIS groups → a11y inventory and unit tests.

---

## 11. Open questions

- Parent role: read-only pages on this school website vs wait for Parent App?
- How the separate project authenticates against MIS Redis sessions and tenant resolution (shared IdP, token exchange, or BFF).
- Whether website content stays in the school PostgreSQL database or moves to its own store once the project is split.
- First live public hostnames and TLS for `www.{school domain}`.
