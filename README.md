# MPFT Clinic Space (SQL Server + EF Core migrations edition)

A small internal web application for requesting clinical space across MPFT sites and for administrators to accept or reject those requests. Built for the **Applications Developer (B6) practical exercise**.

This edition runs on **Microsoft SQL Server installed locally (LocalDB, Express or Developer), with no Docker**. The schema is managed **code-first with EF Core migrations**: `dotnet ef` (a pinned local tool) creates and evolves the database. In Development the API applies pending migrations on startup.

| | |
|---|---|
| **Back end** | .NET 10 (C#), ASP.NET Core Minimal APIs, EF Core 10, Microsoft SQL Server |
| **Database schema** | EF Core code-first **migrations** (`Persistence/Migrations`), applied with `dotnet ef database update`, on Development startup, or via an idempotent script or bundle for releases |
| **Front end** | React 19, TypeScript, Vite, Tailwind CSS v4, TanStack Query, React Hook Form + Zod |
| **Tests** | xUnit (unit tests including a migrations-in-sync check; integration tests with `WebApplicationFactory` against a real, throwaway SQL Server database created by the migrations), Vitest + React Testing Library |
| **Dev tooling** | SQL Server LocalDB, `dotnet-ef` local tool + helper scripts in `scripts/`, smtp4dev (.NET tool, optional), GitHub Actions CI (LocalDB on Windows runner), `.http` request file |

These choices follow the Trust's core stack from the job profile: .NET/C#, SQL Server, React, TypeScript and Tailwind.

---

## Contents

1. [Quick start](#1-quick-start) (full step-by-step guide: [docs/RUNNING.md](docs/RUNNING.md))
2. [Database, EF Core migrations and seed data](#2-database-ef-core-migrations-and-seed-data)
3. [Demo accounts](#3-demo-accounts)
4. [Email notifications](#4-email-notifications)
5. [Running the tests](#5-running-the-tests)
6. [Architecture](#6-architecture)
7. [Data model](#7-data-model)
8. [API](#8-api)
9. [Security](#9-security)
10. [Accessibility and UX](#10-accessibility-and-ux)
11. [Assumptions](#11-assumptions)
12. [Design decisions and trade-offs](#12-design-decisions-and-trade-offs)
13. [What I would do next](#13-what-i-would-do-next)
14. [Use of AI tools](#14-use-of-ai-tools)
15. [Screenshots](#15-screenshots)

---

## 1. Quick start

> **Step-by-step instructions** (installing SQL Server LocalDB, configuration, `dotnet ef`, adding migrations, smtp4dev, deployment and troubleshooting) are in **[docs/RUNNING.md](docs/RUNNING.md)**.

**Prerequisites:** .NET 10 SDK, Node.js 22+, and SQL Server 2019+ installed locally. **LocalDB** is the simplest: it comes with Visual Studio, or with the SQL Server Express installer under *Download Media → LocalDB*. No Docker is needed.

**IDE:** Visual Studio 2026 (Visual Studio 2022 doesn't support .NET 10), VS Code with C# Dev Kit, or JetBrains Rider 2025.3+. See [docs/RUNNING.md](docs/RUNNING.md#which-ide).

> **Using the zip on Windows?** Unblock it before extracting (right-click → Properties → **Unblock**), or run `Get-ChildItem -Recurse -File | Unblock-File` in the extracted folder. Otherwise `dotnet tool restore` and the scripts refuse to run.

```powershell
# 0. Make sure LocalDB is running (Windows)
sqllocaldb start MSSQLLocalDB

# 1. Restore the EF Core CLI (pinned local tool) and build
cd backend
dotnet tool restore
dotnet build

# 2. One-time: generate the initial migration from the model (then commit the generated files)
dotnet ef migrations add InitialCreate --project src/ClinicSpace.Infrastructure --startup-project src/ClinicSpace.Api --output-dir Persistence/Migrations

# 3. Test, then create the database from the migrations
dotnet test
dotnet ef database update --project src/ClinicSpace.Infrastructure --startup-project src/ClinicSpace.Api

# 4. API on http://localhost:5080 (in Development it also applies any pending migrations, then seeds the exercise data)
dotnet run --project src/ClinicSpace.Api

# 5. Web app on http://localhost:5173 (new terminal; proxies /api to the API)
cd frontend
npm install
npm run dev
```

Open **http://localhost:5173** and sign in with one of the [demo accounts](#3-demo-accounts).

**Using SQL Server Express or Developer instead of LocalDB?** Set the connection string once with user secrets (it is never committed):

```powershell
cd backend
dotnet user-secrets set "ConnectionStrings:ClinicSpace" "Server=.\SQLEXPRESS;Database=MpftClinicSpace;Trusted_Connection=True;TrustServerCertificate=True" --project src/ClinicSpace.Api
```

**Single origin (production-like):** `cd frontend && npm run build:api`, then run the API and open http://localhost:5080.

---

## 2. Database, EF Core migrations and seed data

**SQL Server is the only database**, and the schema is **code-first**. The entities (`ClinicSpace.Domain`) and their mappings (`ClinicSpace.Infrastructure/Persistence/Configurations`) are the source of truth. EF Core migrations turn them into the database.

The initial migration is **generated with the official tool** (`dotnet ef migrations add InitialCreate`, see Quick start step 2) and committed:

```
backend/src/ClinicSpace.Infrastructure/Persistence/Migrations/
    <timestamp>_InitialCreate.cs            Up(): tables, keys, FKs, unique indexes, CHECK constraints · Down(): drop
    <timestamp>_InitialCreate.Designer.cs   target model for this migration
    ClinicSpaceDbContextModelSnapshot.cs    current model, used to work out the next migration
```

The folder is marked as generated code in `.editorconfig`, so the warnings-as-errors analyzers don't fail on EF's output.

| Task | Command (run in `backend/`) | Helper script |
|---|---|---|
| Install the EF CLI (pinned 10.0.0) | `dotnet tool restore` | – |
| Generate the initial migration (one-time) | `dotnet ef migrations add InitialCreate … --output-dir Persistence/Migrations` | `scripts/create-initial-migration.ps1` |
| Create or upgrade the database | `dotnet ef database update --project src/ClinicSpace.Infrastructure --startup-project src/ClinicSpace.Api` | `scripts/update-database.ps1` |
| Add a migration after a model change | `dotnet ef migrations add <Name> … --output-dir Persistence/Migrations` | `scripts/add-migration.ps1 -Name <Name>` |
| Idempotent SQL for DBA review | `dotnet ef migrations script --idempotent … -o ../database/ClinicSpace.migrations.sql` | `scripts/generate-sql-script.ps1` |
| Migration bundle for a pipeline | `dotnet ef migrations bundle --self-contained -r win-x64 …` | `scripts/build-migration-bundle.ps1` |
| Drop and recreate the local database | `dotnet ef database drop --force …` then `update` | `scripts/reset-database.ps1` |

(On macOS or Linux, use `scripts/ef.sh init | update | add <Name> | script | reset`.)

| Setting | Development | Production | Purpose |
|---|---|---|---|
| `Database:ApplyMigrationsOnStartup` | `true` | `false` | Calls `Database.MigrateAsync()` on startup. It creates the database if needed and applies pending migrations, recorded in `dbo.__EFMigrationsHistory` |
| `Seed:Enabled` | `true` | `false` | Seeds locations and demo users when their tables are empty (idempotent) |
| `Seed:IncludeSampleRequests` | `true` | `false` | Adds four example requests in mixed statuses |

**Guard rails.** `MigrationsTests` (a unit test, no database needed) fails if the model has changes that aren't in a migration (`HasPendingModelChanges()`). It also checks that the initial migration generates every table and CHECK constraint. The integration tests build their throwaway database by running the migrations, so every change is exercised against real SQL Server.

**Seed data.** The supplied spreadsheet (*Practical Exercise Data – Applications Developer B6.xlsx*) was converted into `backend/src/ClinicSpace.Application/Seeding/Data/locations.json` (44 buildings, 22 sites, 11 regions) and `users.json` (14 users). These are embedded resources. Passwords are **hashed at seed time** and plain text is never stored in the database.

---

## 3. Demo accounts

| Role | Email | Password |
|---|---|---|
| Administrator | `pat.jones@example.nhs.uk` (also Aman Singh, Sam Taylor, Jordan Brown) | `AdminPass!23` |
| Requester | `riley.green@example.nhs.uk` (also Alex Evans, Morgan Wood, Sara Khan, Jamie Clarke, Lee Wilson, Casey Hughes, Taylor Patel, Drew Cooper, Kai Morris) | `Password123!` |

Email addresses follow the pattern `firstname.lastname@example.nhs.uk` and are case-insensitive.

---

## 4. Email notifications

When an administrator accepts or rejects a request, the requester gets an email (plain text and HTML) with the outcome, the location and times in UK local time, any comment, and a link back to the request.

`Email:Mode` selects the sender:

| Mode | How it works | How to verify |
|---|---|---|
| **`File`** (default) | Writes a standard `.eml` file to `backend/src/ClinicSpace.Api/App_Data/emails/` **and** logs the message to the API console | Look at the API console output, or double-click the `.eml` file to open it in Outlook |
| **`Smtp`** | Sends through SMTP using MailKit | Install **smtp4dev** as a .NET tool (no Docker): `dotnet tool install --global Rnwood.Smtp4dev`, then `smtp4dev --smtpport=2525 --urls=http://localhost:5001`. Run the API with the *"SMTP via smtp4dev"* launch profile (or `Email__Mode=Smtp`) and open **http://localhost:5001** |

SMTP host, port, security mode (`None`, `StartTls`, `SslOnConnect`, `Auto`) and optional credentials are set under `Email:Smtp`. `Notifications:AppBaseUrl` sets the base URL used for links in emails.

The email is sent **after** the decision is committed. If sending fails, the error is logged but the decision stands: the status is the source of truth and the requester still sees it in *My requests*. Examples of generated emails and console output are in [`docs/sample-emails/`](docs/sample-emails).

---

## 5. Running the tests

```bash
# Back end
cd backend
dotnet test tests/ClinicSpace.UnitTests          # no database needed
dotnet test tests/ClinicSpace.IntegrationTests   # needs SQL Server (LocalDB by default)

# Front end: unit/component tests, type check and lint
cd frontend
npm test
npm run typecheck
npm run lint
```

| Suite | What it covers |
|---|---|
| `ClinicSpace.UnitTests` (58 cases) | Request status rules (submit, accept, reject, no double decisions, reject needs a reason), validation rules, access rules in `RequestService` (owners vs admins, 404 for other people's requests), sign-in (case-insensitive email, inactive users, wrong password), email content (HTML encoding, BST/GMT), seeding hierarchy, **migrations in sync with the model** and the initial migration's generated SQL |
| `ClinicSpace.IntegrationTests` | Boots the real API with `WebApplicationFactory` against a **throwaway SQL Server database** (`ClinicSpaceTests_<guid>`, created by `Database.MigrateAsync()` and dropped afterwards). Uses LocalDB by default; override with the `CLINICSPACE_TEST_SQLSERVER` environment variable. Covers `__EFMigrationsHistory`, a database CHECK constraint,  sign-in, 401/403 role enforcement, the anti-forgery header, seeded locations (11/22/44), validation problem details, create → My Requests, accept → email captured → requester sees the new status, reject needs a reason, 409 on a second decision, admin search/filter |
| Frontend (Vitest, 20 tests) | Zod form schema, UK date formatting, `RequireAuth` route guard, `NewRequestPage` (dependent Region → Site → Building selects reset correctly, error summary on empty submit, correct payload and headers sent) |

CI (`.github/workflows/ci.yml`) runs the back-end build and unit tests and front-end lint, type check, tests and build on Ubuntu. Integration tests run on a **Windows runner with SQL Server LocalDB**, so no container is needed.

---

## 6. Architecture

![Architecture overview](docs/architecture/00-architecture-overview.png)

More diagrams (Mermaid sources, plus rendered PNG/SVG in [`docs/architecture`](docs/architecture)):

| Diagram | File |
|---|---|
| Runtime architecture (detailed flowchart) | `01-system-architecture` |
| Project dependencies (layers) | `02-layers` |
| Request lifecycle: submit → decide → email (sequence) | `03-request-lifecycle` |
| Startup: migrate → seed | `04-startup` |
| Schema change workflow with EF Core migrations | `06-migrations-workflow` |
| Data model (ER) | `05-data-model` |

### Request lifecycle

```mermaid
sequenceDiagram
    autonumber
    actor R as Requester
    actor A as Administrator
    participant UI as React SPA
    participant API as ASP.NET Core API
    participant S as RequestService
    participant D as ClinicalSpaceRequest (domain)
    participant DB as SQL Server
    participant M as Email sender

    R->>UI: Complete form (cost code, budget holder, Region→Site→Building, times, sink/couch, T&Cs)
    UI->>UI: Zod validation + error summary
    UI->>API: POST /api/requests (cookie + X-Requested-With)
    API->>API: Authenticate cookie · RequesterOnly policy
    API->>S: CreateAsync(currentUser, command)
    S->>S: Server-side validation (source of truth)
    S->>D: Submit(...) → Status = Submitted, history entry
    S->>DB: INSERT request + status change (one transaction)
    API-->>UI: 201 Created + RequestDetail
    UI-->>R: "Request submitted" in My requests

    A->>UI: Open All requests → request
    UI->>API: GET /api/admin/requests, GET /api/requests/{id}
    A->>UI: Accept (optional comment) / Reject (reason required)
    UI->>API: POST /api/admin/requests/{id}/accept|reject
    API->>S: DecideAsync(admin, id, decision)
    S->>D: Accept/Reject → status, decided by/at, new Version, history
    S->>DB: UPDATE ... WHERE Id = @id AND Version = @original
    alt another admin decided first
        DB-->>S: 0 rows → concurrency conflict
        API-->>UI: 409 Conflict (page refreshes)
    else success
        S->>M: Send decision email to requester (after commit)
        M-->>S: .eml written / SMTP sent (failure logged, decision kept)
        API-->>UI: 200 OK + updated request
        UI-->>A: "Request accepted — email sent"
        R->>UI: My requests shows Accepted / Rejected
    end
```

### Startup and database initialisation

```mermaid
flowchart TB
    start(["dotnet run (Development)"]) --> cfg["Load appsettings.json + appsettings.Development.json<br/>+ user secrets / environment variables"]
    cfg --> q1{"Database:<br/>ApplyMigrationsOnStartup?"}
    q1 -- yes --> mig["Database.MigrateAsync()"]
    mig --> exists{"Database exists?"}
    exists -- no --> create["Create database MpftClinicSpace"]
    create --> hist
    exists -- yes --> hist["Read dbo.__EFMigrationsHistory"]
    hist --> pend{"Pending migrations?"}
    pend -- yes --> apply["Apply each migration in order<br/>(own transaction) and record it in __EFMigrationsHistory"]
    apply --> q2
    pend -- no --> q2
    q1 -- "no (production)" --> ext["Schema already applied by pipeline:<br/>idempotent SQL script or efbundle"]
    ext --> q2{"Seed:Enabled?"}
    q2 -- yes --> seed["Seed 11 regions / 22 sites / 44 buildings<br/>14 users (passwords hashed)<br/>+ sample requests (optional) — only into empty tables"]
    q2 -- no --> run
    seed --> run(["Listening on http://localhost:5080"])
    style run fill:#cce5d8,stroke:#007f3b
    style ext fill:#f0f4f5,stroke:#768692,stroke-dasharray: 4 3
```

### Schema change workflow

```mermaid
flowchart LR
    a["1. Change an entity or<br/>Persistence/Configurations"] --> b["2. dotnet ef migrations add &lt;Name&gt;<br/>(scripts/add-migration.ps1)"]
    b --> c["3. Review generated files<br/>Persistence/Migrations/<br/>&lt;timestamp&gt;_&lt;Name&gt;.cs + Designer + Snapshot"]
    c --> d["4. dotnet test<br/>MigrationsTests: no pending model changes<br/>Integration tests: migrate a throwaway DB"]
    d --> e["5. Local: dotnet ef database update<br/>or just run the API (Development)"]
    e --> f["6. Commit code + migration together"]
    f --> g{"Deploy"}
    g --> h["Idempotent SQL script for DBA review<br/>dotnet ef migrations script --idempotent"]
    g --> i["Migration bundle in the pipeline<br/>efbundle.exe --connection ..."]
    style d fill:#e6f4ea,stroke:#007f3b
    style h fill:#fff9c4,stroke:#b39b00
    style i fill:#fff9c4,stroke:#b39b00
```

### Code structure

```
backend/
  src/
    ClinicSpace.Domain          Entities and business rules (no dependencies)
    ClinicSpace.Application     Use cases (services), validation, DTOs, repository/email abstractions, seeding
    ClinicSpace.Infrastructure  EF Core (SQL Server), repositories, migrations, email senders, password hashing
    ClinicSpace.Api             Minimal API endpoints, cookie auth, policies, problem details, security middleware
  tests/
    ClinicSpace.UnitTests
    ClinicSpace.IntegrationTests
frontend/
  src/
    api/        fetch wrapper (problem details → ApiError), typed TanStack Query hooks
    auth/       route guard
    components/ layout, accessible form fields, error summary, tables, status tags
    features/   request form schema and dependent location selector
    pages/      one component per screen
```

- **Layered "clean" structure.** Business rules live in the domain (`ClinicalSpaceRequest.Accept/Reject`), and the application layer orchestrates. The Application project has no NuGet dependencies, so the logic can be unit-tested without a database.
- **Thin endpoints.** Each endpoint maps HTTP to a service call. Errors are application exceptions that one `IExceptionHandler` turns into RFC 9457 problem details (400 validation, 401, 403, 404, 409, 500).
- **One deployable.** In development, Vite proxies `/api` so the browser sees a single origin. In production, the SPA is built into the API's `wwwroot` and served by the same app, a good fit for IIS or Azure App Service.

---

## 7. Data model

```mermaid
erDiagram
    Regions ||--o{ Sites : contains
    Sites ||--o{ Buildings : contains
    Users ||--o{ ClinicalSpaceRequests : "requests (RequesterId)"
    Users |o--o{ ClinicalSpaceRequests : "decides (DecidedById)"
    Buildings ||--o{ ClinicalSpaceRequests : "is requested in"
    ClinicalSpaceRequests ||--|{ RequestStatusChanges : "audit trail"
    Users ||--o{ RequestStatusChanges : "changed by"

    Users {
        int Id PK
        nvarchar(100) FullName
        nvarchar(254) Email
        nvarchar(254) NormalisedEmail UK
        nvarchar(500) PasswordHash
        nvarchar(20) Role "Requester | Administrator"
        bit IsActive
        datetime2 CreatedAtUtc
    }
    Regions {
        int Id PK
        nvarchar(100) Name UK
    }
    Sites {
        int Id PK
        int RegionId FK
        nvarchar(150) Name "unique per region"
    }
    Buildings {
        int Id PK
        int SiteId FK
        nvarchar(150) Name "unique per site"
    }
    ClinicalSpaceRequests {
        int Id PK
        int RequesterId FK
        nvarchar(20) CostCode
        nvarchar(100) BudgetHolderName
        nvarchar(254) BudgetHolderEmail
        int BuildingId FK
        datetime2 StartUtc
        datetime2 EndUtc "CHECK EndUtc > StartUtc"
        bit SinkRequired
        bit ClinicalCouchRequired
        nvarchar(1000) AdditionalRequirements "nullable"
        datetime2 TermsAcceptedAtUtc
        nvarchar(20) Status "Submitted | Accepted | Rejected"
        int DecidedById FK "nullable"
        datetime2 DecidedAtUtc "nullable"
        nvarchar(500) DecisionComment "required when Rejected"
        datetime2 CreatedAtUtc
        datetime2 UpdatedAtUtc
        uniqueidentifier Version "concurrency token"
    }
    RequestStatusChanges {
        int Id PK
        int RequestId FK "cascade delete"
        nvarchar(20) FromStatus "nullable"
        nvarchar(20) ToStatus
        int ChangedById FK
        datetime2 ChangedAtUtc
        nvarchar(500) Comment "nullable"
    }
    __EFMigrationsHistory {
        nvarchar(150) MigrationId PK
        nvarchar(32) ProductVersion
    }
```

- **Location hierarchy is normalised** (Region → Site → Building) with unique names per parent. A request references only the **building**; site and region are derived from it, so an inconsistent combination can't be stored.
- **The database enforces the business rules too.** CHECK constraints require that end is after start, that decision fields are set if and only if the request has been decided, and that a rejection has a reason. This protects the data even if it is changed outside the API.
- **Statuses are stored as strings with a CHECK constraint.** They stay readable in SQL and reports, and the database itself rejects invalid values. With a fixed set of three, a lookup table would add a join without adding much value.
- **Sink and couch are explicit `bit` columns**, as the brief asked for those two, plus an optional free-text column. If the list of facilities grew, I'd move to a `Requirement` lookup table with a many-to-many link.
- **Audit:** `CreatedAtUtc`/`UpdatedAtUtc`, the decision fields, `TermsAcceptedAtUtc`, and an append-only `RequestStatusChanges` table recording who changed what and when. The history is shown on the request page.
- **All timestamps are UTC** in the database and displayed in **Europe/London** time, so GMT/BST are handled correctly.
- **Indexes** support the main queries: `(RequesterId, CreatedAtUtc)` for My Requests, `(Status, CreatedAtUtc)` for the admin list, and a unique index on `NormalisedEmail` for sign-in.
- **Deletes are restricted** (no cascading deletes of users or locations). Status history cascades with its request.

---

## 8. API

All endpoints are under `/api` and return JSON. Errors use problem details. Calls that change state must send `X-Requested-With: XMLHttpRequest` (see [Security](#9-security)). See `backend/src/ClinicSpace.Api/ClinicSpace.Api.http` for runnable examples.

| Method | Route | Who | Notes |
|---|---|---|---|
| POST | `/api/auth/login` | anyone | `{ email, password }` → profile and auth cookie. Rate-limited to 10/min per IP |
| POST | `/api/auth/logout` | anyone | clears the cookie |
| GET | `/api/auth/me` | signed in | current profile |
| GET | `/api/locations` | signed in | full Region → Site → Building tree (small and cacheable) |
| POST | `/api/requests` | Requester | creates a request → `201` with `Location` header |
| GET | `/api/requests/mine` | Requester | the caller's requests, newest first |
| GET | `/api/requests/{id}` | owner or Administrator | other users get `404` so they can't tell the request exists |
| GET | `/api/admin/requests` | Administrator | `status`, `search` (reference, requester, cost code, location), `sortBy` (`Submitted`/`Start`/`Requester`/`Status`), `descending`, `page`, `pageSize` (max 100) |
| POST | `/api/admin/requests/{id}/accept` | Administrator | `{ comment? }` |
| POST | `/api/admin/requests/{id}/reject` | Administrator | `{ comment }` (reason required) |
| GET | `/health` | anyone | liveness |

---

## 9. Security

- **Passwords** are hashed with ASP.NET Core Identity's `PasswordHasher` (PBKDF2-HMAC-SHA512, random salt, 100k iterations, versioned so hashes upgrade transparently on sign-in). I didn't take on the full Identity user store, to keep this lightweight as the brief asked.
- **Sign-in** gives a generic failure message and spends the same hashing effort for unknown emails, so timing doesn't reveal which accounts exist. It is rate-limited per IP and inactive accounts are refused.
- **Session:** an HttpOnly, `SameSite=Strict` cookie (`Secure` outside Development) with an 8-hour sliding expiry. There are no tokens in browser storage.
- **Authorisation is enforced on the server.** There is a secure-by-default fallback policy (every endpoint needs a signed-in user unless marked anonymous), role policies (`AdministratorOnly`, `RequesterOnly`), and ownership checks in the service layer. The React route guards are for user experience only.
- **CSRF defence in depth:** `SameSite=Strict`, plus a required custom header on state-changing calls. Browsers can't add that header cross-origin without a CORS preflight, and the API allows none.
- **Headers:** CSP, `X-Frame-Options: DENY`, `nosniff`, `Referrer-Policy`, `Cache-Control: no-store` on API responses, and HSTS/HTTPS redirection outside Development.
- **Input handling:** all input is validated on the server. EF Core parameterises queries, and LIKE wildcards in search terms are escaped. User text in emails is HTML-encoded and React escapes output.
- **Errors** never return stack traces. Unexpected exceptions are logged with a trace id.
- **Production:** sign-in would move to **Microsoft Entra ID** (OpenID Connect via `Microsoft.Identity.Web`), with app roles mapped to `Requester`/`Administrator`. The `Users` table would then be keyed on the Entra object id and the password column would go. Only `AuthEndpoints` and the cookie setup in `Program.cs` would change, because everything else works from the `CurrentUser` claims.
- **Dependency vulnerabilities:** NuGet audit runs on every restore, and because warnings are errors, a package with a known vulnerability fails the build. When it flagged MailKit/MimeKit (GHSA-9j88-vvj5-vhgr, GHSA-g7hc-96xr-gvvx) and System.Security.Cryptography.Pkcs (GHSA-846f-f764-76mx), I upgraded MailKit to 4.18.2 and pinned Pkcs to the patched 10.0.13. Check with `dotnet list package --vulnerable --include-transitive` (backend) and `npm audit` (frontend).

---

## 10. Accessibility and UX

The design follows NHS design system patterns (colours, focus style, error summary, form layout) and aims for WCAG 2.2 AA:

- Every field has a visible label, a hint and an error message, linked with `aria-describedby`. Yes/No questions are radio groups in a `fieldset` with a `legend`.
- An **error summary** appears at the top of the form and takes focus on submit. Each item links to its field.
- Requester details are read-only, filled from the account. The Region → Site → Building selects are dependent: a child is disabled until its parent is chosen and resets when the parent changes.
- Sink and couch radios have **no default**, so the requester has to make an explicit choice.
- Status is shown as text **and** colour, never colour alone. A skip link, landmarks, page titles, a high-visibility focus indicator and live regions for outcomes (submitted/accepted/rejected) are included.
- Times are always shown in UK local time. Admin filters are kept in the URL, so views can be bookmarked and survive refresh or back.
- The layout is responsive (see the mobile screenshot).

---

## 11. Assumptions

- Only **Requesters** create requests. Administrators process them and do not create their own.
- **Rejection needs a reason**, which is included in the requester's email. A comment is optional when accepting.
- A decision is **final**: there is no re-opening or changing it in this scope. A second decision returns `409 Conflict`.
- Requests must **start in the future**, **end after they start**, and start **within the next 12 months**. Multi-day requests are allowed.
- **Cost code format** is 3–20 letters, numbers or hyphens, stored in upper case. I would confirm the real format with Finance.
- Request references use the format **`CSR-000123`**, derived from the id.
- **Room availability and clash detection are out of scope**: the brief describes a request/approval workflow, not a booking engine. An administrator checks availability before accepting.
- **Requester name and email aren't copied onto the request.** They come from the user record. With Entra as the source of truth this stays current, but it could be copied if a historical snapshot were needed.
- The **terms and conditions** are placeholder text. The time they were accepted is recorded on the request.
- **Demo passwords** come from the supplied spreadsheet and are seeded only when `Seed:Enabled` is true (Development).

---

## 12. Design decisions and trade-offs

| Decision | Why | Trade-off |
|---|---|---|
| **Minimal APIs** grouped by feature rather than MVC controllers | Less ceremony and fast; route groups give one place for auth policies | Teams used to controllers may prefer them. Swapping is mechanical because endpoints are thin. |
| **Repository interfaces** in front of EF Core | Lets the application layer be unit-tested without a database. Query shape (includes, LIKE search, paging) stays in one place | A thin extra layer over `DbContext`. Kept to the few methods actually needed. |
| **Hand-rolled validation** instead of FluentValidation | Keeps the Application project dependency-free. The rules are simple and fully tested | FluentValidation would scale better for many forms. |
| **EF Core code-first migrations** | One source of truth (the C# model). Schema changes are generated, reviewed and versioned with the code. Idempotent scripts and bundles suit DBA review and pipelines. A unit test catches a forgotten migration | Generated SQL must still be reviewed for data loss. Hand-written data fixes go in `migrationBuilder.Sql(...)`. DBAs review generated rather than hand-written T-SQL. |
| **Migrate on startup only in Development** | Zero-step local setup | In production, several instances could race and the app would need DDL rights, so schema changes are applied by the pipeline instead |
| **App-managed GUID concurrency token** rather than `rowversion` | Changes are explicit in the domain and unit-testable. Stops two admins deciding the same request at the same time | A few more bytes per row. `rowversion` would be an equally valid choice. |
| **LocalDB for development and CI** instead of containers | No Docker needed. Matches the Windows/IIS estate. Integration tests run against real SQL Server | LocalDB is Windows-only. Linux and macOS developers point the connection string at another SQL Server. |
| **Email sent after commit**, failures logged | A mail outage never blocks or rolls back a decision | A failed email isn't retried automatically. The next step would be an outbox table with a background sender. |
| **Cookie session** instead of JWT | Simplest secure option for a same-origin SPA: HttpOnly, no token handling in JavaScript | Not designed for third-party API clients (Entra would cover those). |
| **Whole location tree in one call** | 44 rows: one cached request is simpler and faster than three cascading calls | If there were thousands of buildings, I'd switch to per-level endpoints. |
| **TanStack Query + React Hook Form + Zod** | Loading/error/cache handling and accessible form state with little code. The Zod schema mirrors the server rules | Client rules are duplicated from the server. The server remains authoritative and its errors are mapped back onto the fields. |

---

## 13. What I would do next

- Microsoft Entra ID sign-in with app roles, and Microsoft Graph or the Trust relay for email.
- Run the migration bundle as a gated pipeline step, with the idempotent script attached to the change request for DBA sign-off.
- An outbox for emails, with retries and a record of what was sent on each request.
- Room-level resources, availability and clash detection, plus calendar invites (.ics) when a request is accepted.
- Requesters cancelling pending requests, and admins reassigning or reopening.
- Application Insights / OpenTelemetry, health checks for the database and SMTP, and structured audit logs.
- Playwright end-to-end tests and automated accessibility checks (axe) in CI.
- An OpenAPI document (`Microsoft.AspNetCore.OpenApi`) and generated TypeScript client types.

---

## 14. Use of AI tools

> _Review and edit this section so it accurately reflects how you used AI before submitting._

I used an AI coding assistant (Anthropic's Claude) to speed up scaffolding and implementation, in line with the exercise guidance. Specifically:

- **Where it helped:** generating the initial project structure, boilerplate (EF configurations, endpoint wiring, React form components), first drafts of tests, and this README.
- **How I validated it:** I reviewed every file and made the design decisions (layering, data model, auth approach, trade-offs above). I ran the build with .NET analyzers set to treat warnings as errors, the unit test suite, the frontend type check, lint and tests, and a full browser walkthrough of both user journeys (which produced the screenshots below). I checked behaviour such as role enforcement, 404 for other users' requests, 409 on double decisions and the email output by hand against the running API.
- **What I changed or corrected:** for example, an EF Core tracking problem in the sample-data seeder, ICU-dependent date formatting that produced different output across environments, and Tailwind v4 `@apply` syntax. For this edition an AI-written initial migration failed the `MigrationsTests` check (a navigation configured before its relationship), so I replaced it with one generated by `dotnet ef migrations add`. The test caught exactly the kind of model and migration drift it was written for. Running `dotnet restore` also flagged known vulnerabilities in MailKit, MimeKit and System.Security.Cryptography.Pkcs. I upgraded MailKit and pinned the patched crypto package.

---

## 15. Screenshots

All screenshots are in [`docs/screenshots`](docs/screenshots). They show the same UI as this edition; only the database setup differs.

| # | Screen |
|---|---|
| 01–02 | Sign in, and a failed sign-in |
| 03 | My requests (requester) |
| 04 | New request – validation error summary |
| 05 | New request – completed form (dependent location selects, Yes/No requirements, terms) |
| 06 | Request submitted – confirmation banner in My requests |
| 07 | Request details and history (Submitted) |
| 08 | Requester blocked from the admin area |
| 09–11 | Admin: all requests, status filter, search |
| 12 | Admin: reviewing a request |
| 13 | Admin: rejecting without a reason is blocked |
| 14–15 | Admin: request accepted / rejected, with email confirmation |
| 16 | Admin list after decisions |
| 17–18 | Requester sees updated statuses and the decision details |
| 19–20 | Email notifications (development `.eml` output, rendered) |
| 21 | Mobile layout |
