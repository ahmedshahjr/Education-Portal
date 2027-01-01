# Education Portal

A multi-tenant education portal for schools, built as an MVP.

- **Master tenant** (the platform owner) oversees every school and manages the module catalogue it sells: core modules every school gets, and paid modules a school gets only when it buys them.
- **School owners** manage their own school, its campuses, roles and staff. Each school is reached on its own domain, such as `school1.com`.
- **Campuses** hold the day-to-day data: students, teachers, parents, courses, enrolments and grades.
- Staff access = modules enabled for their school ∩ their roles' rights per module (View/Create/Edit/Delete/Approve/Export) ∩ the campuses assigned to them.

> **Status (2026-11-30):** step 1 (baseline) and most of step 2 (schools, subscriptions, campuses, roles and staff accounts) are built. Step 3 (academics) has its API and screens in progress. Multi-factor sign-in and production hosting are still open. See the [roadmap](#roadmap).

## Contents

- [Tech stack](#tech-stack) and [repository layout](#repository-layout)
- [Run it locally](#run-it-locally)
- [User guide](docs/user-guide/README.md) for school staff: sign in, schools, campuses, users and roles
- [User flows](#user-flows): who signs in where, what each person sees, and how access is decided
- [Architecture overview](#architecture-overview), starting with the end-to-end [architecture flow diagram](#architecture-flow-diagram) and its step-by-step walkthrough, then a [flow diagram for each technology](#technology-flows) (all listed in the [diagram index](#diagram-index), kept current by [CI](#keeping-the-diagrams-current))
- [Development process](#development-process), including the [security and compliance rules](#security-and-compliance-rules) and the [engineering rules](#engineering-rules)
- [Configuration and ports](#configuration-and-ports)
- [Troubleshooting](#troubleshooting)
- [Data sources and licences](#data-sources-and-licences)

## Tech stack

Every technology the portal uses, what it does here, and where its flow diagram is. Versions come from `global.json`, `Directory.Packages.props`, `src/Web/ClientApp/package.json` and `src/AppHost`.

| Area | Technology | Version | What it does in the portal | Flow |
|---|---|---|---|---|
| Runtime | .NET SDK and C# | 10.0.405+ | Runtime and language for every backend project. `Nullable` on, warnings are errors | [Clean Architecture layers](#clean-architecture-layers) |
| Orchestration | .NET Aspire (AppHost), `Aspire.Hosting.Dotnet` 17.0.1 | 13.6 | Starts PostgreSQL, Vault, the observability stack, the API and Angular together, in the right order, and wires their settings | [Aspire](#aspire-orchestration-flow) |
| API host | ASP.NET Core MVC controllers | 10 | The `webapi` host: middleware, one controller per feature in `Web/Controllers`, global filters in `Web/Filters`, serves the built Angular app in production | [Middleware pipeline](#aspnet-core-middleware-pipeline) |
| API docs | OpenAPI + Scalar | Scalar 2.19 | OpenAPI document at `/openapi/v1.json` and the Scalar UI at `/scalar`, Development only | [NSwag client](#nswag-api-client-generation-flow) |
| Use cases | Plain services, no mediator library (ADR-025) | n/a | Each controller action runs the request rules (sign-in, module, role, rights, campus, validation), then calls the use case service | [How a request flows](#how-a-request-flows), [authorization](#authorization-and-module-check-flow) |
| Validation | FluentValidation | 12 | One validator per request, run by the request rules (`IRequestRules`); failures become 400 | [How a request flows](#how-a-request-flows) |
| Mapping | Hand-written mapping in handlers | n/a | No mapping library: DTOs are built by hand in the Application layer | [How a request flows](#how-a-request-flows) |
| Guards | Ardalis.GuardClauses | 5 | Argument and lookup checks in handlers and start-up code; `Guard.Against.NotFound` becomes 404 | [How a request flows](#how-a-request-flows) |
| Scheduling | Quartz.NET (`Quartz`) | 4.7 | Runs the daily subscription lifecycle job inside the API, on a UTC cron schedule kept in memory | [Subscription lifecycle job](#subscription-lifecycle-job-flow) |
| Email | MailKit | 5.1.1 | Sends the outbox's email over SMTP (`src/Infrastructure/Email/`); with no `Email:Smtp:Host` nothing is sent and each attempt is recorded as failed | [Outgoing email flow](#outgoing-email-outbox-flow) |
| Data access | EF Core with Npgsql | EF Core 10, Npgsql provider 10 | `ApplicationDbContext`, entity configurations, query filters for tenants and soft delete, save interceptors | [EF Core](#ef-core-and-postgresql-flow) |
| Development data | Bogus | Bogus 35.6.5 | `Infrastructure/Data/DevelopmentData/DevelopmentDataGenerator.cs`, Development only | [Development data](#repository-layout) |
| Excel import | ClosedXML | 0.105.1 | Reads and writes the `.xlsx` files of the bulk student import (EDP-32), `Infrastructure/StudentImport/`, MIT licence | [Repository layout](#repository-layout) |
| Excel check in the browser | read-excel-file | 9.3.29 | Reads the chosen `.xlsx` file in the Angular import page, so each row is checked before the file is sent (EDP-32), `features/student-import/`, MIT licence | [Repository layout](#repository-layout) |
| PDF export in the browser | jspdf | 4.2.1 | Builds the dashboard KPI table as a PDF in the browser from the figures on screen (EDP-50), `features/home/dashboard-kpis/kpi-pdf.ts`, MIT licence, no data sent to a server | [Repository layout](#repository-layout) |
| Report card PDF with Arabic and Urdu | SkiaSharp, HarfBuzzSharp and the Noto Naskh Arabic and Noto Sans fonts | 4.159.0, 15.0.0.100 | Draws the report cards (EDP-10, EDP-64, EDP-65) with the school's logo. HarfBuzzSharp shapes Arabic and Urdu (joined letters), SkiaSharp writes the PDF, `Infrastructure/Documents/Typesetting/`. Both libraries MIT licence; the fonts are SIL Open Font License 1.1 (`Infrastructure/Documents/Fonts/`) | [Repository layout](#repository-layout) |
| Fee invoice PDF | SkiaSharp, HarfBuzzSharp and Net.Codecrete.QrCodeGenerator | 4.159.0, 15.0.0.100, 3.2.1 | Draws fee invoices in the layout of the invoice's country pack (EDP-41): UAE Tax Invoice, Saudi Simplified Tax Invoice with the ZATCA Phase-1 QR code, Pakistani three-part bank challan and a term invoice, in English, Arabic or Urdu, `Infrastructure/Documents/FeeInvoiceRenderer.cs` and `Documents/FeeInvoices/`. The QR package is MIT licence with no dependencies | [Repository layout](#repository-layout) |
| Database | PostgreSQL | Aspire container (Azure Database for PostgreSQL on publish) | One shared database, `EducationPortalDb`, for every school | [EF Core](#ef-core-and-postgresql-flow) |
| Sign-in | ASP.NET Core Identity with cookies | 10 | Accounts, password check, lockout, `SchoolId` claim, 15 minute sliding and 12 hour absolute session | [Sign-in](#sign-in-flow-aspnet-core-identity) |
| Multi-tenancy | Host-based tenant resolution (own code) | n/a | Maps the request host to a school before any endpoint runs; unknown hosts get 404 | [Tenant resolution](#tenant-resolution-flow) |
| Web hardening | Antiforgery, rate limiting, security headers, HSTS | ASP.NET Core 10 | CSRF tokens on unsafe requests, sign-in rate limit, security headers on every answer | [Middleware pipeline](#aspnet-core-middleware-pipeline) |
| AI client access (MCP) | ModelContextProtocol.AspNetCore | 2.5.0 | The official MCP SDK: serves `/api/mcp` to AI clients that hold an access token | [Middleware pipeline](#aspnet-core-middleware-pipeline) |
| Languages | ASP.NET Core request localization + `.resx` | 10 | Answers each request in one of the school's languages | [Localization](#localization-flow) |
| Secrets | `ISecretProvider` over HashiCorp Vault (VaultSharp), Azure Key Vault, AWS Secrets Manager or Google Secret Manager | Vault 2.2.1 locally | One cloud-agnostic secret layer chosen by `Secrets:Provider`, with a memory cache and Polly retries | [Secrets](#secrets-flow) |
| Resilience | Polly (`Microsoft.Extensions.Resilience`, `Http.Resilience`) | 10.11 | Retries around the secret stores and outgoing `HttpClient` calls | [Secrets](#secrets-flow) |
| Telemetry | OpenTelemetry .NET SDK | 1.20 | Logs, metrics and traces (ASP.NET Core, HttpClient, Npgsql, runtime, the app's own sources) sent over OTLP | [Observability](#observability-flow-opentelemetry) |
| Telemetry backends | OpenTelemetry Collector, Prometheus, Loki, Jaeger, Grafana | 0.165.0, v3.16.0, 3.7.9, 2.20.0, 13.3.1 | Local stack started by Aspire: the Collector forwards metrics, logs and traces; Grafana shows them | [Observability](#observability-flow-opentelemetry) |
| Health and discovery | ServiceDefaults (health checks, service discovery) | Aspire 13.6 | `/health` and `/alive` endpoints, service discovery for `HttpClient` | [Middleware pipeline](#aspnet-core-middleware-pipeline) |
| Frontend | Angular (standalone, zoneless, signals) with TypeScript | 22, TypeScript 6 | The `webfrontend` app in `src/Web/ClientApp` | [Angular start-up](#angular-start-up-flow) |
| UI | Angular Material + CDK, the maintainer's theme in `Theme Angular/`, Lucide icons | 22 | Every screen and component (ENG-UI-17) | [Angular start-up](#angular-start-up-flow) |
| Frontend languages | `@angular/localize` with runtime translations | 22 | English, Arabic and Urdu, loaded before bootstrap; right to left for Arabic and Urdu | [Angular start-up](#angular-start-up-flow), [localization](#localization-flow) |
| API client | NSwag | latest (npm) | Generates the typed TypeScript client from the OpenAPI document | [NSwag client](#nswag-api-client-generation-flow) |
| Backend tests | NUnit, Shouldly, Respawn, `Aspire.Hosting.Testing` | NUnit 5, Respawn 7, Aspire 13.6 | Integration and functional tests against a real PostgreSQL (no unit tests) | [Tests](#test-flow) |
| Acceptance tests | Playwright + Reqnroll | Playwright 1.64, Reqnroll 3.3 | Browser tests from `.feature` files against the whole app | [Tests](#test-flow) |
| Frontend tests | Vitest with jsdom | Vitest 5 | Angular integration tests (real services, HTTP boundary stubbed), including the translation coverage check; functional scenarios in Web.AcceptanceTests | [Tests](#test-flow) |
| Compliance guards | Git pre-commit hook, GitHub Actions, Python 3.9+ scripts | n/a | Secure-coding checks on every commit and PR; twice-monthly review of the official sources behind the rules | [Compliance guards](#compliance-guards-flow) |
| Cloud publish | Aspire Azure Container Apps + Azure PostgreSQL packages | 13.6 | The AppHost can publish to Azure Container Apps; actual hosting and CI/CD are still open (AGENTS.md section 9) | [Aspire](#aspire-orchestration-flow) |

## Repository layout

```
AGENTS.md                         Project guide for AI assistants (decisions, rules, plan)
CLAUDE.md, GEMINI.md, .github/,   Pointers to AGENTS.md and the AI skills for each AI tool
  .claude/, .cursor/              (generated by docs/ai/sync-ai-wrappers.py; keep AI content tool-agnostic)
.githooks/, .github/workflows/    Compliance guards: pre-commit hook and CI checks on every PR
Education Portal Full Stack App/scripts/update-classes-erd.py
                                  Keeps src/Domain/ClassesErdDiagram.cd in step with the Domain types (hook and CI)
docs/ai/readme-guard.py           CI check that a PR changing technologies, flows, setup or config also updates this README
docs/ai/architecture-diagram-guard.py
                                  CI check that a PR changing wired-up code also updates the README diagram that draws it
docs/ai/review-checklist-guard.py CI check that every PR answers and ticks the six review questions (REVIEW-01..06)
docs/user-guide/                  End-user guide: one page per task, English for now (see its README)
docs/ai/secure-compliance/        Mandatory security and compliance rules: overview, one skill per topic and per standard
docs/ai/engineering/              Mandatory engineering rules: SOLID/KISS/DRY/YAGNI, code quality and process, C# entities,
                                    EF Core, Angular with Material Design, AI agents and swarms
.github/workflows/                Compliance sources review (1st and 16th of each month, every standard skill)
Theme Angular/                    The maintainer's Angular Material theme: the reference for every screen and
                                    component (ENG-UI-17). Not built or deployed; copy what a change needs
Education Portal Full Stack App/  The .NET solution
  EducationPortal.slnx
  src/AppHost/                    Aspire startup project
  src/Domain, Application, Infrastructure, Web, Shared, ServiceDefaults
  src/Web/ClientApp/              Angular app
  tests/                          Integration, functional and acceptance tests
  docs/decisions/                 Architecture decision records (ADRs)
```

## Run it locally

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0), **10.0.405 or newer** (pinned in `global.json`).
- [Node.js](https://nodejs.org/) **22.22.3+ or 24.15+**. Older versions make the Angular CLI exit with code 3.
- [Docker Desktop](https://www.docker.com/products/docker-desktop/) (or Podman), **running**, because Aspire starts PostgreSQL in a container.
- A trusted HTTPS development certificate. Run `dotnet dev-certs https --trust` once (Visual Studio usually does this for you).
- Optional: the [Aspire CLI](https://aspire.dev/get-started/install-cli/).

Check your versions:

```cmd
dotnet --version
node --version
docker info
```

### Start the app

Windows Command Prompt (from the repository root):

```cmd
cd "Education Portal Full Stack App\src\Web\ClientApp"
npm install

cd ..\..\..
dotnet run --project src\AppHost
```

Or, from the `Education Portal Full Stack App` folder, run `aspire run`. In Visual Studio, open `EducationPortal.slnx`, set **AppHost** as the startup project and press **F5**.

Then:

1. The **Aspire dashboard** opens in your browser (the console also prints its login URL).
2. Click the **webfrontend** URL to open the Angular app.
3. Sign in. The address picks the school, so the login page already shows that school's name, logo and colours:
   - `http://localhost:<port>` is the **master tenant** (the platform owner). Account: `administrator@localhost`.
   - Schools are not seeded any more. Create them through the API, or generate fake ones with `POST /api/DevelopmentData/generate` (Development only, master administrator, Bogus-based; limits in the endpoint description: at most 500 schools, 50 campuses per school, 5000 people per campus and 1,000,000 people per call).

   All use the Development-only password `Local-Dev-Only-2026!`. They exist only in your local database, and only in Development. `*.localhost` names point to your own machine in every current browser, so no hosts-file change is needed. An account only works on its own school's address.
4. API docs (Scalar) are at `/scalar` on the **webapi** URL.

In Development the database is migrated on every start (nothing is dropped), and the start-up seed (modules, plans, price books and the master tenant) is idempotent. Schools and people you create locally stay in the database until you delete them or reset the `dbserver` container.

### Run the tests

```cmd
cd "Education Portal Full Stack App"
dotnet test
```

Functional and acceptance tests start PostgreSQL through Aspire, so Docker must be running. Acceptance tests also need the Playwright browsers, installed once (see the [command cheat sheet](#command-cheat-sheet)).

## Architecture overview

Leave allowances and the leave balance (EDP-63) are served by `LeaveController` (`/api/Leave/allowance`, `/api/Leave/balance`) on the HR and payroll module, with the same campus and tenant checks as the leave applications.

Hostel buildings, rooms and out-passes (EDP-72) are served by `HostelController` (`/api/Hostel`), with the same module, right, campus and tenant checks as the other campus-scoped features. The teacher's day (EDP-18) is served by `TeacherPortalController` (`/api/TeacherPortal/my-day`): the signed-in teacher's own lessons for one day, from the account's linked person. My Teaching Day has a day input (sent as `yyyy-MM-dd`) and a campus filter. The campus list comes from `GET /api/TeacherPortal/my-campuses`, the signed-in person's own campus assignments with their names (Timetable module only, no Campus right), and the filter narrows the lessons the server already limited to the teacher's campuses. The student's day (EDP-64) is served read-only by `StudentPortalController` (`/api/StudentPortal/my-day`): the lessons of the classes the student is enrolled in. The student's timetable screen also shows the current Monday-to-Sunday week, reading one day at a time from that endpoint through `StudentTimetableApi` (the date is sent as a plain `yyyy-MM-dd`). The fee ledger of one student (EDP-42, View Ledger) is served read-only by `FeeStudentLedgerController` (`/api/FeeStudentLedger/{studentId}`), for the Fees module, View right and the campuses the user may see; a row of the aging report opens it at `/fees/aging/students/:studentId`. The portal is a **modular monolith**: one API, one Angular app and one PostgreSQL database, organised by Clean Architecture layers and by feature. That keeps the MVP simple to build, test and deploy. Each feature has its own folders (`Application/<Feature>/`, `Web/Controllers/<Feature>Controller.cs`), so one could move into its own service later if it ever needs to.

### Architecture flow diagram

This is the whole system on one page: how a browser request reaches the database and comes back, which part of the code handles each step, and where the supporting services (secrets, telemetry) plug in. Each numbered step is explained below, with a link to the detailed diagram for that step; the [diagram index](#diagram-index) lists every diagram in this README and the code it is drawn from.

```mermaid
flowchart TB
    browser(["Browser on school1.com<br/>(or the master portal domain)"])

    subgraph client["Angular app, src/Web/ClientApp"]
        boot["1. Start-up<br/>branding, language, signed-in user"]
        ui["2. Component calls the<br/>generated NSwag API client"]
    end

    subgraph host["ASP.NET Core host, src/Web/Program.cs"]
        mw["3. Middleware<br/>HTTPS, exception handler, security headers"]
        tenant["4. Tenant resolution<br/>host -> school, unknown host = 404"]
        authn["5. Authentication + tenant session check<br/>cookie must belong to this school"]
        culture["6. Request culture<br/>one of the school's languages"]
        authz["7. Antiforgery + authorization"]
        controller["8. Controller, Web/Controllers/FeatureController.cs<br/>maps HTTP to a request, then runs the request rules"]
        mcp["MCP endpoint /api/mcp<br/>access token, no cookie; one class per tool"]
    end

    subgraph app["Application layer, src/Application"]
        rules["9. Request rules, IRequestRules.CheckAsync<br/>sign-in, password, master, module, role, rights, campus, validation"]
        handler["10. Use case service, Handle(request)<br/>use case logic"]
    end

    subgraph infra["Infrastructure layer, src/Infrastructure"]
        ctx["11. ApplicationDbContext<br/>query filters: TenantId, SchoolId, CampusId, soft delete"]
        save["12. Save interceptors<br/>audit fields, change audit"]
        secrets["ISecretProvider<br/>Vault / Key Vault / AWS / GCP"]
        otel["OpenTelemetry<br/>logs, metrics, traces"]
    end

    db[("PostgreSQL<br/>one shared database")]
    collector["OTLP endpoint<br/>Collector, Prometheus, Loki, Jaeger, Grafana"]

    browser --> boot --> ui
    ui -->|"HTTP /api/... + session cookie<br/>+ X-XSRF-TOKEN"| mw
    mw --> tenant --> authn --> culture --> authz --> controller
    tenant -->|"AI client + Bearer token"| mcp
    mcp -->|"the same request rules"| rules
    mcp -->|"Handle(request)"| handler
    controller -->|"1. CheckAsync(request)"| rules
    controller -->|"2. Handle(request)"| handler
    handler -->|"LINQ / SaveChangesAsync"| ctx
    ctx --> save
    ctx <-->|"Npgsql"| db
    secrets -.->|"connection string at start-up"| ctx
    handler -.-> otel
    host -.-> otel
    otel -.->|"OTLP"| collector
    handler -->|"DTO or result"| controller
    controller -->|"JSON, or ProblemDetails 400/401/403/404"| ui
```

**Walkthrough, step by step**

1. **Start-up.** Before the app's code is imported, `main.ts` asks the API which language to use for this address (`GET /api/Localization`) and loads its translations. The app then loads the school's branding (`GET /api/Branding`) and asks who is signed in (`GET /api/Users/me`) at the same time, so even the login page shows in the school's theme. See [Angular start-up flow](#angular-start-up-flow).
2. **API call.** Components never build URLs by hand. They call the TypeScript client that NSwag generates from the API's OpenAPI document, which sends the session cookie and, for unsafe methods, the antiforgery header. See [NSwag API client generation flow](#nswag-api-client-generation-flow).
3. **Middleware.** HTTPS redirection, the ProblemDetails exception handler and the security headers run first, so every answer, even an error, carries them. See [ASP.NET Core middleware pipeline](#aspnet-core-middleware-pipeline).
4. **Tenant resolution.** `TenantResolution` looks up the request's `Host` in the domain table and sets the current school. An unknown or inactive host gets 404 and nothing else runs. The school is never taken from the body, query string or a header. See [Tenant resolution flow](#tenant-resolution-flow).
5. **Authentication and session check.** Identity reads the host-only session cookie, then `UseTenantSessionCheck` makes sure the signed-in user belongs to the school of this host. A session from `school1.com` is refused on `school2.com` and the attempt is audited. See [Sign-in flow](#sign-in-flow-aspnet-core-identity).
6. **Request culture.** `TenantRequestLocalization` picks one of the school's languages (the visitor's cookie, then the browser, then the country default), so validation and error messages come back in that language. See [Localization flow](#localization-flow).
7. **Antiforgery and authorization.** Unsafe actions carry the antiforgery token (`[ValidateAntiforgeryToken]`); controller authorization requires a signed-in user unless the action is explicitly anonymous.
8. **Controller.** One thin controller per feature (`Web/Controllers/<Feature>Controller.cs`) turns the HTTP request into a request, builds the final request (route ids included) and calls the request rules. No business logic lives here. An AI client skips steps 5 to 8: `/api/mcp` signs it in by access token and each tool runs the same request rules and use case service.
9. **Request rules.** `IRequestRules.CheckAsync` checks the sign-in, the password change, the master tenant, the module switch for the school (403 when the module is off), the role, the right and the campus, then runs the request's FluentValidation validators (400 with errors per field). The global filters in `Web/Filters` log each request, warn about a slow one and turn unhandled exceptions into ProblemDetails. See [How a request flows](#how-a-request-flows) and [Authorization and module check flow](#authorization-and-module-check-flow).
10. **Use case service.** The use case itself, a `...Handler` class with one `Handle` method. It turns public `Guid` ids into internal `int` ids first (`ResolveIdAsync`), so another school's id is simply not found (404).
11. **Database access.** `ApplicationDbContext` (EF Core + Npgsql) applies the global query filters, so every query is limited to the current tenant and school (and campus) and hides soft-deleted rows. Only a signed-in master-tenant session bypasses them, and PostgreSQL row-level security repeats the tenant check on every connection. See [EF Core and PostgreSQL flow](#ef-core-and-postgresql-flow).
12. **Saving.** Interceptors fill the audit fields (`Created`, `CreatedBy`, `LastModified`, `LastModifiedBy`) and record old and new values of commercial rows in `ChangeAuditEntries` on `SaveChangesAsync`, all in one transaction.

Alongside the request path, the database connection string and other platform secrets come from `ISecretProvider` at start-up ([Secrets flow](#secrets-flow)), and every step reports logs, metrics and traces, tagged with `tenant.id`, to one OTLP endpoint ([Observability flow](#observability-flow-opentelemetry)). Locally, the Aspire AppHost starts all of it ([The system at runtime](#the-system-at-runtime), [Aspire orchestration flow](#aspire-orchestration-flow)).

#### Diagram index

Every diagram in this README, what it shows, and the code it is drawn from. When that code changes, the diagram changes in the same pull request: [`docs/ai/architecture-diagram-guard.py`](docs/ai/architecture-diagram-guard.py) checks this on every pull request (see [Keeping the diagrams current](#keeping-the-diagrams-current)). Paths are relative to `Education Portal Full Stack App/` unless they start with `.github/`, `.githooks/` or `docs/ai/`.

| Diagram | Shows | Updated when these change |
|---|---|---|
| [Architecture flow diagram](#architecture-flow-diagram) | The end-to-end request path above | `src/AppHost/`, middleware calls in `src/Web/Program.cs`, request rules or global filters added or removed, projects added or removed |
| [The system at runtime](#the-system-at-runtime) | Aspire resources, containers and how they connect | `src/AppHost/` |
| [Clean Architecture layers](#clean-architecture-layers) | Projects and which references which | a `.csproj` added or removed, or its `<ProjectReference>` lines |
| [How a request flows](#how-a-request-flows) | Controller to request rules to use case service to database | request rules or their authorizer added or removed, global filters added, removed or reordered in `src/Web/Filters/` |
| [Multi-tenancy and permissions](#multi-tenancy-and-permissions-step-2-in-progress) | Master, schools and campuses, and the checks on every request | `TenantResolution.cs`, `TenantResolver.cs`, query filters in `ApplicationDbContext.cs`, module/role/campus checks in `src/Application/Common/Security/RequestRules.cs` and `RequestAuthorizer.cs` |
| [User map](#user-map) | Who uses the portal (master, school administrator, school users, students and parents), what each sees and changes | `src/Web/Controllers/OverviewController.cs`, `src/Application/Overview/`, role and right checks in `src/Application/Common/Security/RequestAuthorizer.cs` |
| [Aspire orchestration flow](#aspire-orchestration-flow) | Run mode and publish mode, start order | `src/AppHost/` |
| [ASP.NET Core middleware pipeline](#aspnet-core-middleware-pipeline) | Middleware order | `app.Use…` / `app.Map…` / `builder.…` lines in `src/Web/Program.cs` |
| [Tenant resolution flow](#tenant-resolution-flow) | Host to school, unknown host 404, session check | `src/Web/Infrastructure/TenantResolution.cs`, `src/Infrastructure/Identity/TenantResolver.cs` |
| [Sign-in flow](#sign-in-flow-aspnet-core-identity) | Login, cookie, lockout, `me` | routes in `src/Web/Controllers/UsersController.cs`; sign-in, claim, cookie, session or lockout code in `IdentityService.cs`, `ApplicationUserClaimsPrincipalFactory.cs`, `SessionLifetime.cs` |
| [Authorization and module check flow](#authorization-and-module-check-flow) | `[Authorize]`, roles, module switch | request rules or their authorizer added or removed, module/role/policy checks in `RequestAuthorizer.cs` |
| [EF Core and PostgreSQL flow](#ef-core-and-postgresql-flow) | Query filters, interceptors, Npgsql | query filters in `ApplicationDbContext.cs`, interceptors added or removed |
| [Secrets flow](#secrets-flow) | Secret providers, cache and retries | files added or removed in `src/Infrastructure/Secrets/` |
| [Observability flow](#observability-flow-opentelemetry) | OTLP export and the local stack | `src/AppHost/`, files added or removed in `src/Infrastructure/Observability/` |
| [Localization flow](#localization-flow) | Request culture per school | culture providers in `src/Web/Infrastructure/TenantRequestLocalization.cs` |
| [Angular start-up flow](#angular-start-up-flow) | Branding, language and user before first render | providers and start-up calls in `src/main.ts` and `src/app/app.config.ts` |
| [NSwag API client generation flow](#nswag-api-client-generation-flow) | OpenAPI document to TypeScript client | `src/Web/ClientApp/nswag.json` |
| [Subscription lifecycle job flow](#subscription-lifecycle-job-flow) | The daily Quartz job, its rules and their order | `src/Web/Jobs/`, `src/Application/Subscriptions/Lifecycle/` |
| [Test flow](#test-flow) | Test projects and the test AppHost | `tests/TestAppHost/`, test projects added or removed |
| [Compliance guards flow](#compliance-guards-flow) | Pre-commit hook, CI guards, sources review | workflows, git hooks or `docs/ai/*-guard.py` added or removed |
| Any diagram section | | a new ADR in `docs/decisions/` |

#### Keeping the diagrams current

The diagrams are drawn by hand in Mermaid, so they only stay true if they change together with the code. Two automatic triggers make sure they do, on every pull request:

1. **README guard** (`docs/ai/readme-guard.py`): fails when a technology, flow, setup or configuration change leaves `README.md` untouched.
2. **Architecture diagram guard** (`docs/ai/architecture-diagram-guard.py`): stricter. It knows which README section draws which code (the table above, kept in its `RULES` list) and fails when a change to that code does not touch the matching section. For example, adding `app.UseSomething()` to `Program.cs` without editing [ASP.NET Core middleware pipeline](#aspnet-core-middleware-pipeline) or this page's diagram fails the pull request, and the message names the section to update. On every push it also checks that every section it names still exists, so a renamed heading cannot silently switch the guard off.

Run both before pushing:

```bash
python3 docs/ai/readme-guard.py --base origin/development
python3 docs/ai/architecture-diagram-guard.py --base origin/development
```

If a flagged change really leaves every diagram correct (a bug fix inside `TenantResolution.cs`, say), write `Diagrams: not needed - <reason>` on its own line in the pull request description; a reviewer checks the reason. When you add a new diagram, add a row to the table above and a rule to the guard in the same pull request.

### The system at runtime

The Aspire AppHost (`src/AppHost`) starts everything for local development and shows it in the Aspire dashboard.

```mermaid
flowchart LR
    browser(["Browser"])
    subgraph apphost["Aspire AppHost"]
        frontend["webfrontend<br/>Angular dev server"]
        api["webapi<br/>ASP.NET Core API"]
        db[("dbserver<br/>PostgreSQL<br/>EducationPortalDb")]
        vault[("vault<br/>HashiCorp Vault<br/>dev mode")]
        collector["otel-collector<br/>OpenTelemetry Collector"]
        obs[("prometheus, loki, jaeger<br/>metrics, logs, traces")]
        grafana["grafana<br/>dashboards"]
    end
    dashboard["Aspire dashboard<br/>logs, traces, metrics"]
    browser --> frontend
    frontend -->|"proxies /api, /openapi, /scalar"| api
    api -->|"EF Core"| db
    api -->|"ISecretProvider"| vault
    api -.->|"OTLP"| collector
    collector -.-> obs
    collector -.-> dashboard
    grafana --> obs
```

| Resource | Source | What it does |
|---|---|---|
| `webfrontend` | `src/Web/ClientApp` | Runs `npm start` (`ng serve`); open it on `http://localhost:14200`. Development only. |
| `webapi` | `src/Web` | The API. Also serves the Scalar API reference at `/scalar` and, in production, the built Angular app. |
| `dbserver` | Container | PostgreSQL with the `EducationPortalDb` database, on host port `15432`. The container is persistent: it keeps running after you stop the app, until you stop it in Docker Desktop. |
| `vault` | Container | HashiCorp Vault in dev mode on `http://localhost:8200`, the local secret store ([secrets](#secrets)). Persistent like `dbserver`, but its data lives in memory. Development only. |
| `otel-collector` | Container | OpenTelemetry Collector on `localhost:4317` (gRPC) and `4318` (HTTP). The API's only telemetry endpoint; forwards to Prometheus, Loki, Jaeger and the Aspire dashboard ([observability](#observability)). Development only. |
| `prometheus`, `loki`, `jaeger` | Containers | Metrics on `http://localhost:9090`, logs on `http://localhost:3100`, traces on `http://localhost:16686` (Jaeger's own OTLP port on `14317`). Persistent, with named volumes and 7 days of data. Development only. |
| `clamav` | Container | ClamAV virus scanner (`clamav/clamav` 1.4) on `tcp://localhost:13310`, which the API scans homework files with (EDP-61). Refuses uploads while it is down. Persistent; the first start downloads the signatures and takes a few minutes. Development only.
| `grafana` | Container | Dashboards on `http://localhost:13000` (anonymous admin, local only), with the three data sources and the **Education Portal overview** dashboard provisioned. Development only. |

Every local container is declared in the AppHost as an Aspire resource. The project has no docker-compose files (AGENTS.md section 6).

In production there is no separate Angular server. `dotnet publish` builds the Angular app into the API's `wwwroot`, so one container serves both the pages and the API. The AppHost is already set up to publish to Azure Container Apps with Azure Database for PostgreSQL, but hosting and CI/CD are still open decisions (AGENTS.md, section 9).

### Clean Architecture layers

Dependencies point inwards. `Web` and `Infrastructure` depend on `Application`, which depends on `Domain`. `Domain` and `Application` never reference `Infrastructure` or `Web`: `Application` declares interfaces, such as `IApplicationDbContext` and `IUser`, and the outer layers implement them.

```mermaid
flowchart TB
    web["Web<br/>controllers, filters, current user, error handling"]
    infra["Infrastructure<br/>EF Core, Identity, interceptors, seeding"]
    app["Application<br/>use cases, validators, DTOs, interfaces"]
    domain["Domain<br/>entities, value objects, enums, events"]
    web --> app
    web --> infra
    infra --> app
    app --> domain
```

| Project | Contains | References |
|---|---|---|
| `Domain` | Entities, value objects, enums, domain events, constants | nothing |
| `Application` | Use cases as plain services with `Handle` (no mediator library, ADR-025), request rules, FluentValidation validators, DTOs (mapped by hand), interfaces | `Domain` |
| `Infrastructure` | `ApplicationDbContext` (EF Core + Identity), entity configurations, save interceptors, `IdentityService`, database initialiser and seed data, the secrets layer, OpenTelemetry setup (`AddObservability`) | `Application`, `Shared` |
| `Web` | The ASP.NET Core host: MVC controllers in `Controllers/`, global filters in `Filters/`, `CurrentUser`, `ProblemDetailsExceptionHandler`, OpenAPI and Scalar, the Angular app | `Application`, `Infrastructure`, `ServiceDefaults` |
| `ServiceDefaults` | Health checks, HTTP resilience, service discovery | nothing |
| `Shared` | Aspire resource names used by the AppHost, `Infrastructure` and the tests | nothing |
| `AppHost` | Aspire orchestration (the startup project) | `Web`, `Shared` |

The test projects under `tests/` sit outside these layers. `Application.FunctionalTests` and `Infrastructure.IntegrationTests` run the real pipeline and database, and the project has no unit test projects (project rule, 2026-11-23).

Use cases query the database through `IApplicationDbContext` with EF Core directly. There is no repository layer ([ADR-001](Education%20Portal%20Full%20Stack%20App/docs/decisions/ADR-001-Use-EFCore-In-Application-Layer.md)).

### How a request flows

Every API call takes the same path. Controllers stay thin: they turn the HTTP request into a request, run the request rules on it and call the use case service (ADR-025, no mediator library).

```mermaid
sequenceDiagram
    autonumber
    participant UI as Angular component
    participant Client as Generated API client
    participant Controller as Web controller
    participant Rules as Request rules
    participant Handler as Use case service
    participant Db as ApplicationDbContext
    UI->>Client: call a typed method
    Client->>Controller: HTTP /api/... with the sign-in cookie
    Controller->>Rules: CheckAsync(request)
    Rules->>Rules: sign-in, password, master, module, role, rights, campus, validate
    Rules-->>Controller: passed, or 401, 403 or 400
    Controller->>Handler: Handle(request)
    Handler->>Db: LINQ query or SaveChangesAsync
    Db-->>Handler: rows (auditing and change audit run on save)
    Handler-->>Controller: result or DTO
    Controller-->>Client: JSON, or ProblemDetails on error
```

Each controller action calls `IRequestRules.CheckAsync` with the request it is about to run (`src/Application/Common/Security/RequestRules.cs`). The global MVC filters (`src/Web/Filters/`, order in `FilterOrder.cs`) wrap every action, in this order:

| # | Step | What it does |
|---|---|---|
| 1 | `LoggingFilter` | Logs the request name and the user. It also logs the whole request today, which is a known gap to fix (SEC-LOG-02). |
| 2 | `UnhandledExceptionFilter` | Logs any unhandled exception, then lets it reach the ProblemDetails handler. |
| 3 | Request rules: authorization | `RequestAuthorizer` enforces the `[Authorize]` declared on the request type: sign-in, password change, master tenant, module, roles, policy and rights. |
| 4 | Request rules: validation | Runs the request's FluentValidation validators; failures are 400 with the errors per field. |
| 5 | `PerformanceFilter` | Logs a warning when a request takes longer than 500 ms. |

Step 2 adds a permission check after authorization: the module is switched on for the school, the user's role allows the action, and the user is assigned to the campus.

`ProblemDetailsExceptionHandler` turns exceptions into standard error responses:

| Exception | HTTP status |
|---|---|
| `ValidationException` (from validators) | 400, with the errors per field |
| `UnauthorizedAccessException` | 401 |
| `ForbiddenAccessException` | 403 |
| `NotFoundException` (from `Guard.Against.NotFound`) | 404 |
| Anything else | 500 |

### Frontend and the generated API client

- The Angular app lives in `src/Web/ClientApp`. In development, `npm start` runs `ng serve`, and `proxy.conf.js` forwards `/api`, `/openapi` and `/scalar` to the API, so the browser sees one site and the sign-in cookie just works.
- The TypeScript client `src/app/web-api-client.ts` is **generated, never edited by hand, and not committed**:
  1. Building `src/Web` writes the OpenAPI document to `src/Web/openapi/v1.json`.
  2. `npm start` and `npm run build` first run `npm run generate-api`, where NSwag (`nswag.json`) turns that document into one Angular service per controller, such as `UsersClient`.
- The app is standalone and zoneless (`bootstrapApplication` in `src/main.ts`, signals for state). Its layout (sidebar, top bar, display settings) and styles come from the maintainer's theme in [`Theme Angular/`](Theme%20Angular/), which every new screen uses as its guide ([ENG-UI-17](docs/ai/engineering/angular-material-ui/SKILL.md)). Folders: `core/` (auth, HTTP interceptors, branding, layout, i18n), `shared/` (theme components), `features/` (login, home, branding, schools, countries).
- Before the first screen renders, `BrandingService` loads `GET /api/Branding` for the current address and applies the school's accent colour, sidebar colour, logo, favicon and name. The sidebar text colour is picked for at least 4.5:1 contrast with any colour a school chooses.
- `AuthService` signs in with `POST /api/Users/login`, then asks `GET /api/Users/me` for the signed-in user. That answer also carries a fresh antiforgery token. `sessionInterceptor` sends the session cookie with every request and redirects to `/login` when the API answers 401, except for the answers from `/api/Users/me` and `/api/Users/login`. `antiforgeryInterceptor` copies the `__Host-XSRF-TOKEN` cookie into the `X-XSRF-TOKEN` header of every unsafe request.
- **Screens.** Every module with an API has its screens, behind the module's guard and menu item: School page (profile with publish, curricula, facilities, photos), Class offerings (with add, edit and delete), Events, Courses and enrolments, Admit a student, Exams (assessments with scores, grading scales, report cards) and Timetable (with a clash check). The Attendance register (`/attendance`) opens a section's daily roll. The top bar has a notification bell. Screens with campus data use the campus filter or the top-bar campus switcher when the school has more than one campus. Every list uses the shared table `app-data-table`: search, sortable columns, and a multi-select dropdown on the header of each column with a fixed set of values (`filter` in its column definition). Filters stay above a table only when they decide what the server loads ([guide](docs/user-guide/filter-a-list.md)).
- **Period data locks (EDP-6, API only).** Per campus and academic section, a cutoff date stops writes dated on or before it (`422 DATA_LOCK_VIOLATION`). Temporary unlocks need a reason and last 1 to 72 hours (24 by default) with the `Approve` right; every change is in the history and audited (`PeriodLockChanged`). The API is `/api/DataLocks`, the guard is `DataLockRules.EnsureOpenAsync`. The Angular screens and the calls from the other modules' date-sensitive writes come with the modules that own those sections. Approving a payroll run (EDP-59) closes the campus's HR payroll period by itself: the cutoff moves to the end of the billing month, or to today while the month is still running.
- **Languages.** Before the app's code is imported, `src/main.ts` asks `GET /api/Localization` which language to use, loads its translations (`src/locale/messages.<language>.json`, served at `/i18n/`) with `@angular/localize`'s `loadTranslations`, and sets `<html lang dir>`, so Arabic and Urdu are laid out right to left. Templates use `i18n` attributes and code uses `$localize`, each with a custom id; `npx ng extract-i18n` refreshes `src/locale/messages.json`, and `translations.spec.ts` fails when a translation is missing. The language dropdown (top bar and sign-in page) saves the choice with `PUT /api/Localization/language` and reloads. Dates and times on screen use the `localDate` pipe (`app/core/i18n/local-date.pipe.ts`), which formats the API's UTC instants in the page's culture and the user's time zone; Angular's `date` pipe only takes fixed offsets, so it is not used for that. Module names and descriptions, stored in English on the server, are translated by module code with the `moduleText` pipe. Why runtime loading and not one build per language: [ADR-005](Education%20Portal%20Full%20Stack%20App/docs/decisions/ADR-005-Localization-Per-Country.md).
- In production the API serves the built Angular files and falls back to `index.html` for app routes.

### Sign-in and accounts
- **Sign-in by email or phone** (EDP-51, migration `AddUserPhoneE164`). The sign-in identifier is an email or a phone number in international form (`+` then the digits, such as `+92 300 1234567`). Each person keeps a normalised `PhoneE164` (`ContactRules.NormalizeE164`), and a phone is matched only within the school whose domain the request came to. A phone that two people of the school share, or a national number without its country code, matches no account. Every refusal is the same generic answer as a wrong password. Password reset by email is a later ticket (T-011.1).
- **Accounts for people** (`feature/person-accounts`). Adding a person with `POST /api/UserDetails` can also create their login: an `email` and a `oneTimePassword` (the same account rules as the school administrator's account, with the password policy checked when the account is made). The person and the account are saved in one transaction, the account is marked to change its password on first sign-in, and it is linked to the person by `AspNetUsers.UserDetailsId`, unique per school (migration `AddPersonAccountLink`).
- **Parents, children and account roles** (migration `AddParentStudentsAndAccountRoles`). The user type `Parent` (5) is linked to its students with `schools.ParentStudents` (`GET/POST /api/UserDetails/{id}/children`, `DELETE /api/UserDetails/{id}/children/{studentId}`, Staff module). A parent sees only their own students at `GET /api/Parents/me/children` (Students module, one-time password changed). Every school starts with the built-in roles Principal, Teacher, Student and Parent (`POST /api/SchoolRoles/built-in`, idempotent), whose starting rights are a proposal in `BuiltInRoles.cs`. An account's roles are `access.AccountRoles`, set with `PUT /api/UserDetails/{id}/roles` and read with `GET` (Users & Roles module). **Role rights are checked** on each use case that names a right (`Authorize(Right = ...)`, [ADR-018](Education%20Portal%20Full%20Stack%20App/docs/decisions/ADR-018-Role-Rights-Checking.md)). Administrators and the master tenant are not checked. Existing endpoints are moved to the check one at a time.
- **Parent leave requests** (EDP-65, migration `AddStudentLeaveRequests`). A linked parent sends a leave request for one child (`POST /api/Parents/me/leave-requests`, child public id, first and last day, reason up to 500 characters, Parent communication module, Create right) and lists the child's requests (`GET /api/Parents/me/children/{studentId}/leave-requests`, View right). The request is recorded on the child's first campus, in `schools.StudentLeaveRequests`, starts pending and is never hard-deleted. A child with no campus, or a child not linked to the parent, is refused with 403. Staff approve or reject a pending request once, with a remark up to 500 characters (`GET /api/StudentLeaveRequests` for View right, `POST /api/StudentLeaveRequests/{id}/decision` for Approve right on the Parent communication module and the request's campus). The approval screen is at `/student-leave` (Communication menu item "Student leave", guarded by the Parent communication module and View; the approve and reject buttons need the Approve right). The decision keeps who decided and when (`DecidedByUserDetailsId`, `DecidedAt`, `DecisionRemarks`, migration `StudentLeaveDecision`). A decided request cannot be decided again. The parent who sent a request can cancel it while it is pending (`POST /api/Parents/me/leave-requests/{id}/cancel`, Create right; another parent's request is refused with 403); the status becomes `Cancelled` (migration `ParentLeaveCancel`, a new row in the `LeaveStatuses` lookup). The parent's list also shows the reviewer's remark and when the request was decided.
- **School notices for parents (EDP-65, T-011).** `GET /api/Parents/me/notices` (Parent communication module, View right) lists the school broadcasts sent to the signed-in parent, newest first, up to 100. A broadcast is one in-app copy per recipient in the outbox, so a parent reads only their own copies. The my-children page has a Notices tab.
- **Household header (EDP-65).** `GET /api/Parents/me/child-summaries` returns each child linked to the signed-in parent with the class level of the active enrolment and the first campus name (`GetMyChildSummaries`, Students module). Read only; a child not linked to the parent is never returned. The `my-children` screen shows the selected child's class and campus as a header above the child switcher.
- **Parent view of homework files (EDP-64).** A linked parent with academic notices on lists the files a child uploaded for a homework (`GET /api/Parents/me/children/{studentId}/homework/{assignmentId}/files`) and downloads one as an attachment (`GET .../files/{fileId}`, `nosniff`, no store). The child must be enrolled in the homework's class; another child or an unlinked one is refused with 403. Needs the LMS module and the View right; no campus check, because a parent holds no campus rows.
- **Campus access and role rights** (decided 2026-11-20, phase B of the entity spec, migration `UserCampusesAndRoleRights`). A role gets two more rights per module, **Approve** and **Export**, and a description; the built-in roles are marked as system roles (`IsSystem`), keep their names and cannot be deleted. A person's campuses are stored in `access.UserCampuses` and set with `GET`/`PUT /api/UserDetails/{id}/campuses` (Users & Roles module, recorded by the change audit). `ICampusAccess` limits campus data to those campuses for anyone who is not an administrator: another campus is refused with 403 and campus lists are filtered. The academic calendar's use cases now check role rights and campus access instead of requiring the Administrator role. In Angular, the Roles page edits a role's description and rights (including Approve and Export) and marks built-in roles; the user dialog chooses the person's campuses.
- **Academics, grading, timetable and calendar** ([ADR-019](Education%20Portal%20Full%20Stack%20App/docs/decisions/ADR-019-Academic-Grading-Timetable-And-Calendar.md), hand-written migrations `AddAcademicFoundations`, `AddGradingScales`, `AddCalendarAndNotifications`; not yet run with `dotnet ef migrations list`). Schema `academics`: courses (a class offering, a teacher, an optional campus), enrolments (a student in a class once), assessments (weight up to 100 per course, maximum score), scores (one per student and assessment), timetable slots, grading scales with their bands. Schema `communication`: school events (audience All, Staff, Parents or Students) and one notification per recipient. Endpoints: `/api/Courses`, `/api/Enrolments`, `/api/Assessments`, `/api/Scores/{assessmentId}/students/{studentId}`, `/api/GradingScales`, `/api/ReportCards/{studentId}`, `/api/TimetableSlots` (with `/conflicts` to preview a clash), `/api/SchoolEvents` and `/api/Notifications`. A teacher grades only their own courses; a report card shows a teacher only their own courses; a student or a linked parent sees all of theirs; a notification is shown to its recipient only.
- **Admission enquiries funnel** (EDP-28, T-006.1, Admissions module; the tables `admissions.AdmissionEnquiries`, `EnquiryFollowUps` and `CampusVisits` already exist). Staff record a phone or in-person enquiry (`POST /api/Admissions/enquiries`, Create right), list the enquiries on their campuses (`GET /api/Admissions/enquiries`, optional `status`, View right), move one forward through its status path (`PUT /api/Admissions/enquiries/{id}/status`, Edit right; it cannot go back), log a call, email, visit or note (`POST .../follow-ups`) and book a future campus visit (`POST .../visits`). Each use case checks the campus with `ICampusAccess`; another school's enquiry is a 404. Online enquiries come from the public microsite (EDP-73, below). Staff also book an entrance test or interview with its maximum marks (`POST .../assessments`, Create right), record its score and interviewer remarks (`POST /api/Admissions/assessments/{id}/result`, Edit right; the score must be between 0 and the maximum marks, and a result is recorded once) and list them (`GET .../assessments`, View right) in `admissions.EnquiryAssessments` (tenant-owned, with row-level security). Staff join a full class's waitlist from the enrol card (`POST .../waitlist`, Edit right; a child with a free seat is enrolled instead, and a closed or enrolled enquiry is refused), which stores the child's place in `admissions.ClassWaitlistEntries`. Moving a waitlisted child into a freed seat and a waitlist screen are still to do. The Angular screens for staff follow in a later PR. The school keeps its own admissions document checklist (EDP-29, provisional admission): staff list it (`GET /api/SchoolDocuments`, View right) and add a document with a flag for critical (`POST /api/SchoolDocuments`, Create right; a name is listed once per school), stored in `admissions.SchoolDocuments` (tenant-owned, with row-level security). Staff record which checklist documents an enquiry has received (`POST /api/Admissions/enquiries/{id}/documents`, Edit right; a document is recorded once) and read the checklist with what has come in (`GET .../documents`, View right), stored in `admissions.EnquiryDocuments` (tenant-owned, with row-level security). Approving an enquiry checks the school's checklist. A missing critical document refuses the enrolment. A missing non-critical one enrols the child as provisional until a deadline that staff set on the enrol card, which must be after today (`ProvisionalUntil` on the enrolment, the rule in `AdmissionDocumentRules`). The enrol card shows what is still missing and blocks the approval while a critical document is missing. On screen, an enquiry has its own page, `/admissions/:id` (EDP-124), with its overview, follow-ups, visits, assessments and documents, read with `GET /api/Admissions/enquiries/{id}` (View right on its campus).
- **Enquiry code, officer and date of birth** (EDP-28, migration `EnquiryCodeAndOfficer`). Each enquiry gets a code `ENQ-YYYY-NNNN` (year of submission, a sequence per school, unique per school by index). The child's date of birth is required on every new enquiry (the child must be 3 to 30 years old on the day it is sent); rows saved before it existed keep it empty and are not back-filled. A new enquiry is refused when the school already has an open one with the same child name and parent phone. `PUT /api/Admissions/enquiries/{id}/officer` gives an enquiry to a principal, teacher or staff member assigned to its campus (Admissions module, Edit right). A follow-up can carry `scheduledFor`, and the list shows the officer and the next scheduled follow-up. The public apply form sends the date of birth.
- **Public school microsite and apply-now form** (EDP-73, T-022.1, Admissions module for the form). Each school's published page is shown anonymously on its own domain at the root address. `GET /api/PublicSite` (`src/Web/Controllers/PublicSiteController.cs`, `src/Application/PublicSite/`) returns the host school's published text, campuses, curricula, facilities and open classes (fees only when the school shows them), and 404 for a draft, another school's page or an unknown host. `POST /api/PublicSite/enquiries` records an online enquiry with consent on a campus of the host school; it is rate limited per client address and hour (`RateLimiting:PublicEnquiryPermitLimit`, default 10), refused while the page is a draft and while the Admissions module is off. The Angular page (`features/public-site/`) is the root address for anonymous visitors: it shows the microsite, or sends them to sign-in when the school has not published. Signed-in users keep the app. The gallery and a fee overview switch are not part of this slice.
- **Student directory and overview** (EDP-30, T-006.3, first part, Students module). `GET /api/Students` lists the students enrolled on a campus the user may view, optionally by name (`search`) and campus (`campusId`, View right, `ICampusAccess`). `GET /api/Students/{id}` returns one student's admission form and enrolments on those campuses; another school's student, or one with no enrolment on a campus the user can view, is a 404. Withdrawal, suspension and the Transfer Certificate follow in a second PR.
- **Withdrawal clearance and Transfer Certificates** (EDP-30, third part, Students module; the Approve right to withdraw, campus-scoped; the `StudentsWithdrawals` period lock applies). A student cannot leave while they hold a library book, a school asset or owe fees (`StudentLeavingBlockers`, shared by the withdrawal and the clearance screen). `GET /api/Students/{id}/leaving-clearance` returns those counts and the fees owed, with `canLeave` (Approve right on each of the student's campuses). `GET /api/Students/{id}/transfer-certificates` lists the numbered certificates (`TC-YYYY-NNNN`, View right). `GET /api/Students/{id}/transfer-certificates/{number}/pdf` prints one as a one-page PDF (`PdfSharpTransferCertificateRenderer`; the layout is ours until the product spec gives one). A student of another school, or one on a campus the user is not assigned to, is refused as before. The directory page shows the clearance before a withdrawal and blocks it while anything is still owed.
- **Student directory listing and export** (EDP-30, listing part, Students module; View right to list, Export right to export, campus-scoped). `GET /api/Students` filters by `search` (name, admission number, roll number or guardian phone), `campusId`, `status`, `gender` and `academicYear`, and returns each student's admission number, campus, roll number and academic year from the latest enrolment on a campus the user may view. `GET /api/Students/export` returns the same list for one campus as CSV (`text/csv`, Export right on that campus), with cells that start with `=`, `+`, `-`, `@` escaped so a spreadsheet does not run them. Identity numbers are not in the file, and each export is audited as `StudentDirectoryExported` (lookup value 85, migration `AddStudentDirectoryExportAudit`). The directory page has the filters, the sortable columns and an Export CSV button. A row opens the student on its own page, `/students/:id` (EDP-124), with tabs for the overview, guardians, enrolments, documents, status and achievements.
- **Homeroom teachers decide student leave** (EDP-63, Attendance module, Edit right to decide, View right to list). `GET /api/StudentLeaveRequests/homeroom` lists the leave requests of the students on the rosters of the sections where the signed-in teacher is the homeroom teacher. `POST /api/StudentLeaveRequests/{id}/homeroom-decision` approves or rejects one pending request. Anyone else, administrators included, is refused, and a student off that roster is refused. Decisions use the same rules as the campus approver (`StudentLeaveDecisionWriter`), the attendance data lock for student leaves applies, and each decision is audited as `LeaveDecided`. My Teaching Day shows the card.
- **Examinations: terms, papers and mark sheets** (EDP-36, T-008.1, Exams module, paid; Create, View, Edit and Approve rights, campus-scoped). An exam term (`POST /api/ExamTerms`, `GET /api/ExamTerms`) belongs to a campus and academic year and is graded with one of the school's grading scales. A subject paper (`POST /api/ExamTerms/papers`) is an assessment of the course, so its marks are the course's scores: its maximum, weight and passing marks come with it, and a draft mark sheet is created with it. The teacher enters marks with the existing scores, then submits the sheet (`POST /api/MarkSheets/submit`). The principal approves it (`POST /api/MarkSheets/approve`) or returns it with required remarks (`POST /api/MarkSheets/return`). The person who submitted a sheet cannot approve or return it, and a score is refused while its sheet is Submitted or Approved. `GET /api/MarkSheets/{paperId}` shows the roster with the marks entered, the class average and the pass percentage. The principal publishes a term with `POST /api/ExamTerms/{termId}/publish` (EDP-37, Approve right) once every subject paper has an approved sheet; publishing is refused while the campus `ExamsPublishing` period lock is closed. A correction after that takes two audited steps, each with a required reason and the Approve right: `POST /api/ExamTerms/{termId}/unpublish` takes the results back, then `POST /api/MarkSheets/reopen` opens an approved sheet for the teacher again; the corrected term is published again and its guardians get a new notice. No paper is added to a published term or while the `ExamsMarkSheets` lock is closed. `GET /api/MarkSheets` lists the sheets of every term on the user's campuses. After publishing, `GET /api/ExamTerms/{termId}/results` shows each student's approved marks per subject, the total and the percentage; a draft or returned mark is never shown. The tables are in the `exams` schema, with row-level security. The Angular screens are at `/exam-terms` (list and new term), `/exam-terms/{termId}` (papers, adding a paper and publishing), `/exam-terms/{termId}/mark-sheets/{paperId}` (roster, submit, approve, send back or reopen), `/mark-sheets` (every sheet, filtered by campus, year, term, class and status) and `/exam-terms/{termId}/results`, with a side-menu item for the Exams module. The report cards and broadsheet screen at `/exam-reports` prints, from the browser, the report card of each student or the class broadsheet of a published term, with the school's name. A parent can download one published term of a linked child as a report card PDF (EDP-65): `GET /api/Parents/me/children/{studentId}/results/{examTermId}/pdf`, drawn by `ReportCardPdfRenderer` (SkiaSharp and HarfBuzzSharp, see the Tech stack table): Arabic and Urdu names and subjects are shaped and laid out right to left, and the school's logo is drawn when the school has one; a report that runs over one page continues on the next, and each page repeats the child's name, the term and the column headings, refused with 403 unless the parent is linked with academic notices on, and not found for a term that is not published. A student can download their own published term as a report card PDF too (EDP-64): `GET /api/StudentPortal/me/results/{examTermId}/pdf`, with the same renderer and logo; a draft term or a non-student account is not found. Not yet: the report card labels are English only (Arabic and Urdu show the names and subjects), and the other PDFs still write WinAnsi text only (they use PdfSharpCore until they move to `Typesetting/`), a server-generated PDF for the staff report card, and year-end promotions (EDP-38).
- **Year-end promotion** (EDP-38, Academic setup and Exams modules, Approve right, campus-scoped). `POST /api/Enrolments/promotions` promotes, repeats or graduates the listed students of a class into next-year classes and can close the source year. The screen at `/year-end-promotions` can narrow the students to one section and place them in a section of the next class (`GET /api/Sections/by-class/{classOfferingId}`); seats are counted per class, as sections have no capacity.
- **Examinations: terms, papers and mark sheets** (EDP-36, T-008.1, Exams module, paid; Create, View, Edit and Approve rights, campus-scoped). An exam term (`POST /api/ExamTerms`, `GET /api/ExamTerms`) belongs to a campus and academic year and is graded with one of the school's grading scales. A subject paper (`POST /api/ExamTerms/papers`) is an assessment of the course, so its marks are the course's scores: its maximum, weight and passing marks come with it, and a draft mark sheet is created with it. The teacher enters marks with the existing scores, then submits the sheet (`POST /api/MarkSheets/submit`). The principal approves it (`POST /api/MarkSheets/approve`) or returns it with required remarks (`POST /api/MarkSheets/return`). The person who submitted a sheet cannot approve or return it, and a score is refused while its sheet is Submitted or Approved. `GET /api/MarkSheets/{paperId}` shows the roster with the marks entered, the class average and the pass percentage. The principal publishes a term with `POST /api/ExamTerms/{termId}/publish` (EDP-37, Approve right) once every subject paper has an approved sheet; publishing is refused while the campus `ExamsPublishing` period lock is closed. A correction after that takes two audited steps, each with a required reason and the Approve right: `POST /api/ExamTerms/{termId}/unpublish` takes the results back, then `POST /api/MarkSheets/reopen` opens an approved sheet for the teacher again; the corrected term is published again and its guardians get a new notice. No paper is added to a published term or while the `ExamsMarkSheets` lock is closed. Every submit, approval, return and reopening is kept in `exams.MarkSheetEvents`; `GET /api/MarkSheets/{paperId}/history` (View right, campus-scoped) shows who took each step and when, on the mark sheet screen. `GET /api/MarkSheets` lists the sheets of every term on the user's campuses. After publishing, `GET /api/ExamTerms/{termId}/results` shows each student's approved marks per subject, the total and the percentage; a draft or returned mark is never shown. The tables are in the `exams` schema, with row-level security. The Angular screens are at `/exam-terms` (list and new term), `/exam-terms/{termId}` (papers, adding a paper and publishing), `/exam-terms/{termId}/mark-sheets/{paperId}` (roster, submit, approve, send back or reopen), `/mark-sheets` (every sheet, filtered by campus, year, term, class and status) and `/exam-terms/{termId}/results`, with a side-menu item for the Exams module. The report cards and broadsheet screen at `/exam-reports` prints, from the browser, the report card of each student or the class broadsheet of a published term, with the school's name. A parent can download one published term of a linked child as a report card PDF (EDP-65): `GET /api/Parents/me/children/{studentId}/results/{examTermId}/pdf`, drawn by `ReportCardPdfRenderer` (SkiaSharp and HarfBuzzSharp, see the Tech stack table): Arabic and Urdu names and subjects are shaped and laid out right to left, and the school's logo is drawn when the school has one; a report that runs over one page continues on the next, and each page repeats the child's name, the term and the column headings, refused with 403 unless the parent is linked with academic notices on, and not found for a term that is not published. A student can download their own published term as a report card PDF too (EDP-64): `GET /api/StudentPortal/me/results/{examTermId}/pdf`, with the same renderer and logo; a draft term or a non-student account is not found. Not yet: the report card labels are English only (Arabic and Urdu show the names and subjects), and the other PDFs still write WinAnsi text only (they use PdfSharpCore until they move to `Typesetting/`), and a server-generated PDF for the staff report card.
- **Daily attendance register** (EDP-33, T-007.1, Attendance module, paid; Create and View rights, Edit to change a saved register; campus-scoped and limited to the teachers assigned to the section). `GET /api/Sections` lists the sections a register can be taken for, by campus and name. `GET /api/AttendanceRegisters/daily?sectionId&date` opens the roll of a section for a day: every active student of its section roster starts as Present, and the saved statuses replace that default. `PUT /api/AttendanceRegisters/daily` saves the whole roll (statuses Present, Absent, Late, Excused or HalfDay, with optional remarks) as one register per section and day. A save is refused for a future date, a roll that does not match the section's roster (a student who is not on it, twice, or a missing one), and a day closed by the campus period lock (`AttendanceStudentDaily`). A student marked Absent queues one absence alert for each guardian with academic notices on, once per student, guardian and day; delivery is EDP-13. `GET /api/AttendanceRegisters` lists the saved registers with their counts and attendance percentage (Present and Late count as a day, HalfDay as half a day, and Excused days are left out). The tables are in the `attendance` schema, with row-level security. The Angular page is at `/attendance`. Corrections (EDP-34): a change of a saved mark needs a reason (`CorrectionReason` on the save) and is kept in `attendance.AttendanceCorrectionAudits` with the old and new status, the reason and who changed it; the list is `GET /api/AttendanceRegisters/corrections` (View). A principal with the Approve right locks a saved register with `PUT /api/AttendanceRegisters/lock` (`Locked` true or false); a locked register refuses every save until it is unlocked. The Attendance register page shows a reason field when a saved status changes, and a Lock or Unlock button for a principal. The correction log has its own page, Correction audit log (`/attendance/corrections`, Attendance module, View right, with its own menu item), filtered by campus, section, student, who changed it and dates. Every lock and unlock is kept in `attendance.AttendanceRegisterLockChanges` (append-only, row-level security) and writes a security audit event (`AttendanceRegisterLockChanged`). `GET /api/AttendanceRegisters/lock-history` lists them newest first, with the section, register date, who changed it and the unlock reason (View right, teachers see their own sections). The register page shows this history below the roll. An unlock needs a reason (`Reason`, max 500), which the page asks for before the Unlock button is enabled. Not yet: approved leave pre-filling (no leave entity exists yet), and biometric gates (EDP-35).
- **Homework and assignments, first slice** (EDP-61, T-015.2, LMS module, paid; Create and View rights). `POST /api/Assignments` publishes an assignment to a course (title up to 200 characters, instructions up to 4000, a due time not before the publish time, and the submission mode `PhysicalNotebook` or `DigitalUpload`); only the course's teacher or an administrator may publish, and only for a campus the user is assigned to. `GET /api/Assignments?courseId` lists the course's assignments, newest first. The table is `lms.Assignments`, with row-level security. Grading (slice 2): an assignment can carry `MaxMarks`; `PUT /api/Assignments/grade` records a student's score (0 up to the maximum) and optional feedback, one row per student and assignment in `lms.AssignmentSubmissions` (row-level security), for a student in the course's class and only by the course's teacher or an administrator (Edit right). The list is limited to the course's teacher or an administrator until the student portal (EDP-64) reads it. Angular screen at `/homework` (side menu Homework, LMS module, View right): a teacher sees the homework of their courses and publishes an assignment to one of them on its own page (`/homework/new`, Create right); the form checks the same rules as the server, and the publish uses the campus of the course's class. Grading on the same screen: a teacher opens an assignment, sees every student of the class with the saved score and feedback (`GET /api/Assignments/{id}/submissions`, View right, the course's teacher or an administrator only) and saves each student's grade (the Edit right). A score outside zero to the maximum marks and feedback over 1000 characters are refused on the screen before any request. Not yet: teacher-set completion marks (Completed, Incomplete, Missing), the upload rules (PDF, PNG, JPEG, WebP, 10 MB, 3 files) and student submissions.
- **Fee invoice PDF** (EDP-41, Fees module, View right, campus-scoped). `GET /api/FeeInvoices/{id}/pdf` returns one invoice as a PDF in the layout of the country pack it was issued under: a UAE Tax Invoice with the school's tax number, a Saudi Simplified Tax Invoice (always Arabic) with the ZATCA Phase-1 QR code when the school has a VAT number, a Pakistani challan with bank, school and student copies on one landscape page, or a term invoice. Labels follow the default language of the school's country. The batch print and the parent's download use the same layouts. Another campus is refused with 403; an unknown or other-school invoice is not found. The invoice detail has a Preview PDF button and a late fine log.
- **Bulk student import from Excel** (EDP-32, T-006.5, Students module; Create right to import, Export right to download the template; campus-scoped). `GET /api/StudentImports/template` returns the blank `.xlsx` (the column names and one example row). `POST /api/StudentImports/preview` checks an uploaded file for one campus and saves nothing: it returns the row counts and every error with its row and column. `POST /api/StudentImports` creates every student of the file in one transaction (the person, the admission form, campus membership and the enrolment in the class of that level on the campus); if any row is wrong, nothing is saved. A row is checked with the same validator as a hand-made admission and the same identity-number check. The file is limited to 5 MB and 1,000 rows. The Angular page is at `/student-import`. Every commit is kept as a `schools.StudentImportBatches` row (tenant-owned, with row-level security; a refused commit keeps its row errors as JSON). `GET /api/StudentImports/batches` lists the school's imports, newest first, with their counts and outcome (`Imported` or `Refused`), optionally for one campus (Students module, View right, campus-scoped). `GET /api/StudentImports/batches/{batchId}/errors` downloads the error report of a refused import as an `.xlsx` (row, column and message; Export right). A batch of another school is not found. The history is at `/student-import/history`. The page reads the file in the browser (`read-excel-file`) and checks every row against the school's rules before it sends the file: the same limits, the same order, and the class offerings and country documents of the school. A file with a wrong row is not sent. The server checks it again and decides the save. The Playwright whole-flow scenario follows in a later part, and households and guardian links wait for EDP-31's next slice.

- ASP.NET Core Identity from the template (kept on purpose), with users and roles in the same PostgreSQL database.
- Four endpoints under `/api/Users` (`login`, `logout`, `me` and `me/password`) replace the template's Identity API endpoints. Signing in sets a session cookie.
- `CurrentUser` (in `Web`) gives the Application layer the signed-in user's id, roles and whether they must change a one-time password through `IUser`.
- There is no public sign-up: staff create accounts. The template's register endpoint and page are removed. The master tenant creates each new school's first administrator with a **one-time password** (Schools, Add school). Until that administrator chooses their own password (`POST /api/Users/me/password`, the Angular `/change-password` page), every request except `me`, `logout` and `me/password` is refused with 403 and the code `PASSWORD_CHANGE_REQUIRED` (`AspNetUsers.MustChangePassword`, checked in `RequestAuthorizer`). Changing the password checks the current one and the password policy, ends the user's other sessions and is audited.
- The security rules ask for more than the template defaults: a stronger password policy, account lockout, secure host-only cookies, session timeouts, and MFA for master users, school owners and staff who can change data ([authentication skill](docs/ai/secure-compliance/authentication/SKILL.md)). Step 2a adds the stronger password policy, lockout, secure host-only cookies, session timeouts and sign-in rate limits. The decisions are in [ADR-004](Education%20Portal%20Full%20Stack%20App/docs/decisions/ADR-004-Security-Baseline.md). MFA is not built yet.

### Multi-tenancy and permissions (step 2, in progress)

- **Households and guardian authority** (EDP-31, migration `HouseholdsAndGuardianAuthority`). A family is a tenant-owned `schools.Households` row with a code unique within its school; a student's profile carries `HouseholdId` (at most one household). Each parent-student link (`schools.ParentStudents`) has four authority flags: legal custody, campus pickup, academic notices and financial notices. `PUT /api/UserDetails/{id}/children/{studentId}/authority` sets them (Students module, Administrator role). It refuses a change that would leave a student without a guardian with legal custody or one who receives financial notices. Existing links start with all four flags off. Staff create a household with `POST /api/Households` (a code unique within the school) and place a student in it with `PUT /api/Households/{id}/students/{studentId}`, which takes a required reason and is recorded by the change audit; the student must have an admission form (Students module, Create and Edit rights). A household of another school is not found. `GET /api/Households` lists the school's households with the primary guardian (the first with legal custody), that guardian's phone, the student count and the campuses of the students (only those the user may see), filtered by `search` (code, guardian, phone or a student's name), `multiSiblingsOnly` and `campusId` (households with a student on that campus, which the user must be assigned to); `GET /api/Households/{id}` returns the profile, with each guardian's four authority flags for each student and the students, each with its current class level, its section from the class roster, status and campuses (Students module, View right).
- **Household profile actions** (EDP-31, Angular, `/households/:id`). Staff add a student to the household with a reason (`PUT /api/Households/{id}/students/{studentId}`), remove one with a reason (`POST .../unlink`), and find a student's sibling household by the guardian phone (`POST /api/Households/students/{studentId}/auto-link`, linked only when exactly one household matches). The regional-ID match is not built: it waits for the Country Pack's regional field schemas (EDP-27).
- **Fee concessions, scholarships and sibling rank** (EDP-40, migration `FeeConcessions`, `fees.FeeConcessions`). An accountant proposes a concession (`Sibling`, `Merit`, `Need`, `StaffChild` or `Waiver`) for a student as a percentage (at most 100) or an amount, with valid dates, a reason and optionally the fee heads it applies to (`fees.FeeConcessionFeeHeads`, the same school's heads only; none means every fee head). It stays `Pending` until another account approves or rejects it with a reason; the proposer cannot decide it (403). An approved concession is revoked from an effective date, never deleted. `GET/POST /api/FeeConcessions`, `POST /api/FeeConcessions/{id}/decision`, `POST /api/FeeConcessions/{id}/revoke`, and `GET /api/FeeConcessions/siblings/{studentId}` (the student's rank among the active students of its household, oldest admission first). Fees module; Create, Approve and View rights; campus access; the FeesConcessions period lock applies. Billing that applies these concessions comes in EDP-41. Screens: `/fees/concessions` lists them, and approving, rejecting or revoking one asks for its reason in a dialog; `/fees/concessions/new` proposes one.
- **Fee heads and grade fee schedules** (EDP-39, migration `FeeHeadsAndSchedules`, `fees` schema). A fee head (`fees.FeeHeads`) is a kind of fee with a tax classification from the country pack (`ZeroRated`, `StandardRated`, `Exempt`), unique by code within its school, and is deactivated, never deleted. A fee schedule (`fees.FeeSchedules`) sets the amount of one fee head for one grade, campus and academic year, with the due day, late fines and sibling discount. Currency comes from the school's country (no currency is hard-coded). Endpoints: `GET/POST /api/FeeHeads`, `PUT /api/FeeHeads/{id}`, `GET/POST /api/FeeSchedules`, `PUT /api/FeeSchedules/{id}` (Fees module; View, Create and Edit rights; campus access on schedules; changes are refused in a closed FeesBilling period). Both tables get row-level security and the tenant trigger in the same migration. Screens: `/fees/heads` adds and edits a head in a dialog; `/fees/schedules` lists the schedules, and setting or editing one is a page (`/fees/schedules/new`, `/fees/schedules/:scheduleId/edit`).
- **Bulk fee billing, installments and late fines** (EDP-41, migration `FeeInvoicing`, `fees` schema). `POST /api/FeeInvoices/bill` issues one invoice per active student of a campus and grade for a billing period (`yyyy-MM`), one line per fee schedule, with the sibling discount from the second sibling in a household, and approved concessions valid in the period. It is idempotent: a student with an invoice for the period and year is skipped. Invoices (`fees.FeeInvoices`, lines in `fees.FeeInvoiceLine`) are immutable once issued. `POST /api/FeeInvoices/{id}/installments` splits an issued invoice into 2 to 6 installments (`fees.FeeInstallments`), the first taking the remainder, one month apart. `POST /api/FeeInvoices/late-fines` is the overdue sweep: unpaid invoices past due become `Overdue` and each line accrues its daily fine, capped by its schedule. `GET /api/FeeInvoices` lists them. Fees module; Create, Edit and View rights; campus access; the FeesBilling period lock applies. Approved concessions (EDP-40) valid in the period are applied too, per line: a concession applies only to the fee heads it names (or to every head when it names none); percentages add to the sibling discount, amounts are spread over the lines they apply to. Not yet: the daily job that runs the sweep, and tax amounts. Counter payments are in EDP-42.
- **Campus-to-cloud sync of offline payments, first slice** (EDP-69, T-020.1, Fees module; Create right on each campus of the batch; migration `SyncBatchIdempotency`, `sync` schema, row-level security). `POST /api/Sync/batches` applies the counter payments a campus took offline. Each operation carries a client-generated `ClientOperationId` (UUIDv7) and is applied once per school and campus: `sync.SyncOperations` is the append-only idempotency ledger, so a replay returns the stored outcome and takes no money twice. Operations are applied oldest receipt first, then by id, so the result does not depend on the order the client sent them. A payment above the invoice's balance is kept: the invoice takes what it owed, the excess is posted to `2150 Advance fee credit` (cash or bank as the method) and a `sync.DualPaymentConflicts` row is raised for the accountant (both receipts kept). A payment in a closed FeesCollection period, or on a voided invoice, is refused and recorded with its reason code (`PERIOD_LOCKED`, `INVOICE_VOIDED`). A campus the user can not act on refuses the whole batch with 403 before anything is written. A batch holds 1 to 100 operations. Every call writes a line to `sync.SyncBatchLogs` (append-only, counts and ids only): one per campus of a push, with the operation, applied, conflict and rejected counts. The pull `GET /api/Sync/changes?campusId=&since=` returns the campus's fee invoices changed strictly after the watermark (oldest change first, at most 500, with the balance and status an offline counter needs), and the response watermark is the time of the last change. It needs the Fees module with the View right, carries no student names, and writes a pull line. Profile edits made offline go to `POST /api/Sync/profiles` (Staff module, Edit right on the campus): a person's names and phone are changed only by an edit newer than the server's last change to that person, and an older edit is refused with `SERVER_VERSION_NEWER`. A person not on the campus is refused. Each decided edit writes an audit line with its outcome and the field names only, never the values. Not yet: the ES256 lease gate of the `OfflineSync` module (EDP-21), the Angular status screen. The batch itself still needs the Fees module; moving it to `OfflineSync` is a later decision.
- **Offline sync module and read-only conflict inbox** (EDP-22, slice of T-020). The paid `OfflineSync` module (`ModuleCode.OfflineSync`, number 22, migration `AddOfflineSyncModule`, lookup row only) is in the catalogue. `GET /api/Sync/conflicts?campusId=` lists the dual-payment conflicts a campus raised, newest first, with the invoice and receipt numbers and the excess (`GetSyncConflictsQueryHandler`). It needs the OfflineSync module with the View right and the campus (403 otherwise); another school's campus is not found (404). Not built: the pull direction, recording a resolution (needs a new table and migration), and the Angular inbox.
- **Staff clearances for gated duties (EDP-53).** A staff member's driving licence, police clearance, good-conduct certificate, teaching permit, medical fitness certificate or work permit is a `schools.StaffClearances` row (one per person and type, recorded on a campus), with a status (pending, verified or failed) and an expiry date. Only a verified clearance whose expiry is after today clears a gated duty; the list shows the standing on the day (pending, verified, expiring soon within 30 days, expired or failed). `GET /api/StaffClearances` lists a campus's clearances, filtered by type and standing (HR and payroll module, View right); `POST /api/StaffClearances` records one as pending (Create right); `PUT /api/StaffClearances/{id}/status` sets the status, and verifying needs the Approve right and an expiry date after today (Edit right). Every change is audited as `StaffClearanceChanged`. The gate `StaffClearanceRules.EnsureClearedAsync` refuses with `422 CLEARANCE_REQUIRED`, and the transport and hostel duties call it. A verified clearance within 30 days of expiry alerts the school's administrators and the campus staff who hold the Edit or Approve right for it, by inbox and email. The master tenant enters the clearances each country pack requires, on the pack's page (`/country-packs/{code}/{version}`), for all staff, one track or one non-teaching department; an empty list requires nothing.
- **Staff leave applications (EDP-57, API only, HR and payroll module, paid).** `LeaveApplication` (table `schools.LeaveApplications`, migration `LeaveApplications`) records a leave per staff member on a campus. Its billable days come from the country's weekend days and the campus's holidays, with the weekend sandwich rule (`Domain/Leave/LeaveDayCounter`). A new application may not overlap leave that is not rejected. The Principal approves or rejects a pending application once (Approve right). Endpoints: `GET/POST /api/Leave` and `POST /api/Leave/{id}/decision`. Leave balances and the Timetable alert are not built yet. The Timetable cover for approved leave is in the substitute teachers entry below.
- **Staff attendance register (EDP-56, HR and payroll module, paid).** The register lists each person's day across every campus the user can see, with track, department, campus and shift, filters for status, track and department, and a monthly calendar grid per person. The school sets the hours of each shift on each campus (`StaffShiftHours`, table `schools.StaffShiftHours`, row-level security, no default hours): `GET/PUT /api/StaffAttendance/shift-hours`. `POST /api/StaffAttendance/times` records a day's check-in and check-out (a day with no attendance is recorded as Present; a check-out cannot be before the check-in). A check-in after the shift start on the campus is marked Late, with no grace period; a campus with no hours for the shift marks nothing. With no campus chosen the register covers every campus the user can see.
- **Employee loans and salary advances (EDP-58, HR and payroll module, paid).** `EmployeeLoan` (table `schools.EmployeeLoans`) with its `EmployeeLoanInstallment` rows (`schools.EmployeeLoanInstallment`) records a loan per staff member on a campus. A second person approves or rejects a pending loan (Approve right); the requester cannot decide it. On approval the instalments are built remainder-first: the first instalment takes the rounding remainder, so they add up to the exact principal in the school's currency decimals. One open loan (pending or active) per staff member. Payroll deducts the due instalment, and the loan becomes Settled once all are recovered. The balance of an active loan can also be settled early or deducted at the final exit (`EmployeeLoanAdjustment`, table `schools.EmployeeLoanAdjustment`): Approve right, never by the requester or the borrower, not dated in the future or in a locked payroll period, refused while a draft payroll run deducts one of its instalments, and a final-exit deduction needs an exit clearance. It records the repayment only; no money is posted to payroll or the ledger. Endpoints: `GET/POST /api/EmployeeLoans`, `GET /api/EmployeeLoans/my`, `POST /api/EmployeeLoans/{id}/decision` and `POST /api/EmployeeLoans/{id}/settlement`; screens `/employee-loans` and `/my-loans`.
- **Monthly payroll (EDP-59, HR and payroll module, paid).** One run per campus and billing month (`PayrollRun` with its lines and loan recoveries). HR prepares a draft and a second person approves it, which makes it final. A draft can be recalculated after a salary, loan or leave changed (`POST /api/PayrollRuns/{id}/recalculate`, Create right); the person who recalculates becomes its preparer and cannot approve it. Screen `/payroll-runs`.
- **Staff leave applications (EDP-57, API only, HR and payroll module, paid).** `LeaveApplication` (table `schools.LeaveApplications`, migration `LeaveApplications`) records a leave per staff member on a campus. Its billable days come from the country's weekend days and the campus's holidays, with the weekend sandwich rule (`Domain/Leave/LeaveDayCounter`). A new application may not overlap leave that is not rejected. The Principal approves or rejects a pending application once (Approve right). Endpoints: `GET/POST /api/Leave` and `POST /api/Leave/{id}/decision`. Leave balances (EDP-63) are set by HR per person: `LeaveAllowance` (table `schools.LeaveAllowances`, one row per school, staff member, leave type and year) holds the days allowed. The balance is the allowance minus the approved billable days that start in that year (`GET /api/Leave/balance`, View right; `PUT /api/Leave/allowance`, Edit right). A signed-in person reads only their own balance with `GET /api/Leave/my-balance` (HR and payroll module, no right beyond sign-in; the staff member comes from the account, never a parameter). The same signed-in person also reads their own attendance days with `GET /api/StaffAttendance/my?from=&to=` (at most 62 days) and their own leave applications with `GET /api/Leave/my-applications` (HR and payroll module, the same rule). My Teaching Day shows these in a Self-Service card, with a link to the payslips screen. The teacher's homework queue is `GET /api/Assignments/my-queue` (LMS module, the same rule: the teacher comes from the account, and only their own courses are listed, ungraded work first, with submitted and total counts); My Teaching Day shows it under the Self-Service card. The Leave page shows the balance for the staff member picked and lets HR set the allowance. The Timetable cover for approved leave is in the substitute teachers entry below.
 The same person asks for their own leave with `POST /api/Leave/my-applications` (HR and payroll module, no right beyond sign-in): the campus is the first one the person is assigned to (`UserCampus`), the dates are read as calendar days, and the request is pending until the HR office decides it. The overlap and billable-day rules are shared in `HrPayroll/Common/LeaveRequestRules`.- **Substitute teachers (EDP-60, Timetable module, paid).** When a teacher's leave is approved, their lessons show as uncovered for each day of the leave (`GET /api/Substitutes/periods`, View right). A substitute is a substitute-eligible teacher (`StaffProfile.SubstituteEligible`) on the lesson's campus who is free at that time (`GET /api/Substitutes/candidates`, fewest weekly lessons first). `POST /api/Substitutes` covers one lesson for one date (Create right) and is refused when the teacher has no approved leave that day, the date is not the lesson's weekday, the substitute is on leave or already teaches or covers at that time, or the lesson is covered twice. `POST /api/Substitutes/{id}/cancel` cancels a cover with a reason and keeps the row (Edit right). Table `academics.SubstituteAssignments` (migration `SubstituteAssignments`, row-level security), with one active cover per lesson and day enforced by a unique index. Angular screen at `/timetable/substitutes`. Not built yet: the time-bounded Attendance and Homework access, the uncovered-period alert, subject matching, and listing cancelled covers.
- **AI tool access tokens (EDP-102, [ADR-029](Education%20Portal%20Full%20Stack%20App/docs/decisions/ADR-029-MCP-Server-Auth-And-Tool-Catalog.md)).** A staff account makes a token for itself (`GET/POST /api/McpTokens`, `POST /api/McpTokens/{id}/revoke`, screen `/settings/api-tokens`), confirming its password. The token is shown once and only its hash is stored; it lasts 30 days by default and 90 at most, with at most 5 live per account and 50 per school. It is off until the master tenant switches the platform on (`PUT /api/McpSettings/platform`, screen `/settings/ai-access`) and the school's administrator switches the school on (`PUT /api/McpSettings`); the master tenant can block one school (`PUT /api/Schools/{id}/mcp`). 
- **MCP server (EDP-103, [ADR-029](Education%20Portal%20Full%20Stack%20App/docs/decisions/ADR-029-MCP-Server-Auth-And-Tool-Catalog.md)).** AI clients connect to `POST /api/mcp` (stateless Streamable HTTP) with an access token as `Authorization: Bearer`. A token acts as its owner, on its school's address only (a school without a domain uses the master tenant's), and never with a cookie. Refusals: another method 405, a foreign `Origin` 403, platform off 503, a body over 64 KiB 413, a bad token 401, access off for the school 403 and too many calls 429 (`Mcp:Limits`: 120 a minute per address, 60 per token, 300 per school, 1000 in all). Every tool call is audited without its arguments or result. The first tool is `list_enabled_modules`.
- **Read tools (EDP-104).** Fourteen tools cover modules, campuses, school summary, academic terms, admissions counts, students (scope `mcp:students:read`, phone numbers masked), sections, attendance counts, timetable, homework, exam terms and fee totals (scope `mcp:finance:read`). Each runs the app's own use case with the same module, right and campus rules; inputs, outputs and the personal data each may return are fixed in the [tool catalog](Education%20Portal%20Full%20Stack%20App/docs/specs/mcp-v1-tool-catalog.md).
- **Write tool (EDP-105).** `create_draft_enquiry` records a phone or in-person admission enquiry as New. It needs a token with the opt-in `mcp:write:draft` scope and the owner's Admissions Create right, runs the enquiry use case (data locks and campus rules included), and is retry safe by an idempotency key. Read-only tokens never see it.
- **Prompt-injection tests (EDP-106).** `McpPromptInjectionTests` (Application.FunctionalTests) store instruction-like text in a student's name and an enquiry's child name, then check that the text comes back only as data, that the tool list and masking do not change, that search text is never read as a filter or an instruction, and that the text grants no extra write. The tests are deterministic and call no model.

Built so far: schools with their own domains, exactly one master tenant, tenant resolution from the host, sign-in scoped to the school, per-school branding, the sellable module catalogue (core and paid modules with dependencies), plans, price books, subscriptions with their modules, invoices and manual payments, campuses with contact and registration details (their principal chosen from the school's people, UserDetails, with a user type), school roles with rights per module, staff accounts with campus assignment, and self-service school registration (ADR-020). A school request approved by the master tenant registers the school with a 30-day free trial of the Full plan and the modules that are on by default (ADR-017). Open items: multi-factor sign-in and production provisioning.

The rules live in [AGENTS.md, section 2](AGENTS.md#2-multi-tenancy-and-permissions). This is how they fit together. The dashboard chart endpoints (`GET /api/Overview/school` and `/trends`) follow the same rules: the school comes from the host, another school's campus is a 404 and a campus the user may not view is a 403.

```mermaid
flowchart TB
    master["Master tenant<br/>platform owner, own domain"]
    tenantA["Tenant A<br/>a customer, one or more schools"]
    school1["School 1<br/>school1.com"]
    school2["School 2<br/>school2.com"]
    campus1["Main campus"]
    campus2["North campus"]
    campus3["City campus"]
    tenantA --> school1
    tenantA --> school2
    school1 --> campus1
    school1 --> campus2
    school2 --> campus3
```

- **One shared database, three layers of isolation** (decided 2026-11-23, [ADR-026](Education%20Portal%20Full%20Stack%20App/docs/decisions/ADR-026-Row-Level-Security-And-Tenant-Column.md)). A tenant (the customer) owns one or more schools, and a school has one or more campuses. Every tenant-owned row has a `TenantId`, filled by a database trigger from its school (so no code chooses it), a `SchoolId`, and a `CampusId`. Every row belongs to one campus: a whole-school holiday, event or photo is stored once per campus, the copies sharing a `WholeSchoolKey`, and class offerings, courses, timetable slots, admission enquiries and school reviews name their campus ([ADR-027](Education%20Portal%20Full%20Stack%20App/docs/decisions/ADR-027-Campus-Required-Whole-School-Rows.md)). (1) EF Core global query filters match the request's tenant and school on every `ITenantOwned` entity, so handlers never filter by tenant by hand. (2) PostgreSQL row-level security (`FORCE`d, policy `TenantIsolation`) reads the tenant that `TenantSessionInterceptor` sets on each connection, so a query that forgets the filter still sees nothing of another tenant. (3) The trigger `TenantFromSchool` refuses a row that moves to another school. Only a signed-in master-tenant session on the master domain bypasses the filters and row-level security; every API call under it is audited as `MasterTenantAccess`. Row-level security binds only a database role that is not a superuser, so production connects with such a role.
- **The domain picks the school.** Each school has its own domain. Before any endpoint runs, the API looks up the request's host in a domain table, and an unknown domain gets 404 with nothing served. The master portal has its own domain. The school is never taken from the request body, query string or a header. For local development, `localhost` is the master tenant; other schools are created through the API or the development data endpoint.
- **The user must belong to that school.** The school in the user's sign-in must match the domain's school on every request; a mismatch is rejected and audited. Sign-in cookies are host-only, so a session from `school1.com` is never sent to `school2.com`.
- **The campus is picked inside the app.** Campuses never get their own domain. Staff, students and parents can belong to several campuses and switch between them in the app, with the campus in the route (for example `/campuses/12/students`). The server checks that campus against the user on every request.
- **Languages come from the school's country.** The master tenant manages countries (languages offered, default language, time zone, currency) on the **Countries and languages** page and assigns each school to one on the **Schools** page. ASP.NET Core request localization, with a culture provider that knows the school, answers each request in one of that school's languages only: the visitor's choice, then the browser's, then the country's default. Server messages come from `.resx` files: error titles in `src/Web/Resources`, validation messages and the property names inside them in `src/Application/Common/Localization` (Arabic and Urdu next to English; FluentValidation's built-in messages ship in Arabic, and the portal adds Urdu) ([ADR-005](Education%20Portal%20Full%20Stack%20App/docs/decisions/ADR-005-Localization-Per-Country.md)).
- **Location data for address dropdowns.** Countries, states and cities for Saudi Arabia, the UAE, Qatar, Kuwait, Bahrain, Oman, the United States, Japan and Pakistan come from the [Countries States Cities Database](https://github.com/dr5hn/countries-states-cities-database) (see [Data sources and licences](#data-sources-and-licences)). A filtered copy is committed as `src/Infrastructure/Data/Locations/locations.json` and `LocationDataImporter` loads it on every start-up, in every environment. It is safe to run again: countries match on their ISO 3166-1 code, states on their ISO 3166-2 code (or name in the country), cities on their name in the state, and rows administrators add (`IsCustom`) are never changed. A country the master tenant already has keeps its own name, languages, time zone and currency; only `Iso3`, `PhoneCode` and `NativeName` come from the data. Two Pakistan names are overridden by ISO code: `PK-IS` is "Islamabad Capital Territory" and `PK-JK` is "Azad Jammu and Kashmir". The three US military postal regions are left out. Any signed-in user reads the cascading dropdowns: `GET /api/Locations/countries`, `GET /api/Locations/countries/{countryId}/states` and `GET /api/Locations/states/{stateId}/cities` (active rows only, by name; `State.Type` travels by name, e.g. `"Province"`). To update the data, run `dotnet run scripts/update-location-data.cs -- <commit-sha>` from `Education Portal Full Stack App` and open a PR with the diff. Responses are not cached yet.
- **Permissions are checked on the server.** Effective access = modules the master switched on for the school ∩ the rights the user's role gives per module (View, Create, Edit, Delete) ∩ the user's campuses. The check runs in the request rules that every controller action calls, so hiding a button in Angular is never the only protection.

Every request to a school's domain passes these checks:

```mermaid
flowchart TB
    request["Request to school1.com"] --> known{"Known domain?"}
    known -- no --> notFound["404"]
    known -- yes --> signedIn{"Signed in?"}
    signedIn -- no --> unauthorized["401"]
    signedIn -- yes --> sameSchool{"User's school<br/>is this school?"}
    sameSchool -- no --> rejected["Rejected and audited"]
    sameSchool -- yes --> rights{"Module on and<br/>role allows it?"}
    rights -- no --> forbidden["403"]
    rights -- yes --> campus{"Campus assigned<br/>to the user?"}
    campus -- no --> hidden["403"]
    campus -- yes --> handler["Handler runs, and query filters<br/>limit rows to the school and campuses"]
```

A record from another school returns 404, because the tenant filter hides it, so ids can't be used to probe other tenants. A campus the user is not assigned to is refused with 403 (`ICampusAccess.EnsureCampusAsync`).

**Ids on the API** (decided 2026-11-11, [ADR-008](Education%20Portal%20Full%20Stack%20App/docs/decisions/ADR-008-Guid-Public-Ids-And-Numeric-Enums.md), [identifiers-enums skill](docs/ai/engineering/identifiers-enums/SKILL.md)). Every entity has an internal `int Id` (PostgreSQL `integer`) for keys, joins and query filters, and a `Guid PublicId` (version 7, an alternate key). The API only ever shows the `Guid`: routes are `{id:guid}`, DTOs carry `Guid` ids, and an internal number in a route or query string is refused. Handlers turn the `Guid` into the `int` before any business logic (`ResolveIdAsync`), through the tenant query filters, so another school's id is simply not found. Enums travel by name (`"Logo"`, never `2`), are stored as their number, and each enum column has a seeded lookup table (for example `SchoolRequestStatuses`, `SecurityAuditEventTypes`) so SQL reports can read the names.

- **Self-service registration** (decided 2026-11-21, [ADR-020](Education%20Portal%20Full%20Stack%20App/docs/decisions/ADR-020-Self-Service-School-Registration.md)). The login page's "Register school" button opens `/register-school`: the school's name and country and the administrator's email, password and the password again. `POST /api/SchoolRegistrations` (open without sign-in, master tenant's domain only, rate-limited per address) creates the school, its default modules, a 3-month (90-day) trial of the Full plan and the administrator, who chose the password and is not asked to change it, in one transaction. `GET /api/SchoolRegistrations/countries` lists the countries that have a price book. The school has no domain at first, so it signs in on the master tenant's domain and acts as its own school there; the master tenant's school list shows each school's plan (Trial with the days left, Paid, overdue, suspended). A school with its own domain shows a trial banner above its sign-in form (`GET /api/Subscriptions/trial-notice`, a flag and a day count only); a school without a domain sees the banner in the app after it signs in.
- **School requests** (decided 2026-11-10). The login page links to a public "Request a school" form (`POST /api/SchoolRequests`, rate-limited per address). It creates a pending request only. The master tenant approves it; nothing else is created. Soft-deleted and inactive schools are hidden or refused (see below).
- **Soft delete and active switch.** Schools and countries inherit `BaseSoftDeletableEntity`: deleted rows are hidden everywhere by a global query filter, and an inactive school's host is refused at tenant resolution. The master tenant cannot be switched off.
- **Exactly one master tenant.** A unique index on the `Schools` table allows only one row with `IsMaster`, and the master is created only by seeding. Every other school is a school-owner tenant.
- **Branding per school.** Each school has an accent colour (a colour picker, stored as #rrggbb, default cyan), an optional sidebar colour, a logo and a favicon. `GET /api/Branding` and `GET /api/Branding/images/{Logo|Favicon}` are public, because the login page needs them before sign-in, and only ever return the school of the request's address. A school's administrator changes its own branding with `PUT /api/Branding` (Settings, Branding); the master tenant's administrator adds a school with `POST /api/Schools` (name, a domain no other school uses, optional country and data region, and the first administrator's email and one-time password, saved in one transaction; the Schools page's **Add school** form, which can generate the password), lists schools with `GET /api/Schools` (the Schools page searches them by name with `search`, ignoring case, and limits them to one country with `countryId`; both filter on the server, so paging stays right) changes any school's branding with `GET`/`PUT /api/Schools/{id}/branding`, and views any school's logo and favicon with `GET /api/Schools/{id}/branding/images/{Logo|Favicon}`. Uploads are checked by their bytes: logo PNG, JPEG or WebP up to 512 KB, favicon PNG or ICO up to 100 KB, never SVG. They are stored in the database and served as attachments with `nosniff`. Every change is audited.

- **Module catalogue** (decided 2026-11-13, [ADR-009](Education%20Portal%20Full%20Stack%20App/docs/decisions/ADR-009-Sellable-Module-Catalogue.md)). The master tenant manages what the platform sells: each module has a stable code (`FEES`), a name, a description, a sort order, an **Active** switch, and is **core** (in every subscription, always on, never sold alone) or **paid** (on for a school only when it gets it). Modules can require others (`ModuleDependencies`, for example FEES requires STUDENTS); a loop, a module requiring itself and a core module requiring a paid one are refused. The catalogue API is `GET/POST /api/Modules`, `GET/PUT/DELETE /api/Modules/{code}` and `POST /api/Modules/{code}/dependencies`, `DELETE /api/Modules/{code}/dependencies/{requiresCode}`; delete is a soft delete and refused for core modules, modules others require and modules a plan or price book uses. A school gets paid modules only through its subscription (see below); the master sees what a school has under Schools, Modules (`GET /api/Schools/{id}/modules`, read only); core modules cannot be switched off. Every change is audited. Signed-in users get their school's modules from `GET /api/Modules/enabled`, and the menu hides the rest; the server refuses a request to a module that is off with 403 and the error code `MODULE_NOT_ENABLED` (`[Authorize(Module = ...)]`). AGENTS.md has the module table. Schools, the catalogue and the cross-school overview are for the master tenant only.

- **Plans and price books** (decided 2026-11-13, [ADR-010](Education%20Portal%20Full%20Stack%20App/docs/decisions/ADR-010-Plans-And-Regional-Price-Books.md)). The master tenant sells **plans** (named bundles of paid modules; core modules are in every plan) and single add-on modules, priced in a **price book** per country: one currency (ISO 4217), a price per billing cycle (Monthly or Yearly) for each plan and each paid module, as `numeric(18,2)`. In Development the seed adds the plans Starter, Standard and Full and price books for PK (PKR), SA (SAR), AE (AED) and US (USD) with placeholder prices to edit. API, master tenant only and audited: `GET/POST /api/Plans`, `GET/PUT/DELETE /api/Plans/{id}`, `GET/POST /api/PriceBooks`, `GET/PUT/DELETE /api/PriceBooks/{id}`, `PUT/DELETE /api/PriceBooks/{id}/prices` (a plan or module code, a billing cycle and a price). Subscriptions and invoices use the prices from the next phases.

- **Subscriptions** (decided 2026-11-13, [ADR-011](Education%20Portal%20Full%20Stack%20App/docs/decisions/ADR-011-Subscriptions-And-Tenant-Modules.md)). The master tenant starts a school's subscription from a plan and/or add-on modules, one billing cycle and an optional trial. The school gets the plan's paid modules, the add-ons, the modules they require and every core module (`TenantModules`), priced from its country's price book; the price and currency are copied onto the subscription (`Subscriptions`), so later price edits do not change it. The subscription and its modules are saved in one transaction. A school has one subscription that is not cancelled. `Campuses` is a minimal tenant-owned table and `School.DataRegion` (SouthAsia, MiddleEast, NorthAmerica) a new nullable column. API, master tenant only and audited: `GET/POST /api/Schools/{id}/subscription`, `PUT /api/Schools/{id}/data-region`. 

- **Module enforcement and school roles** (decided 2026-11-13, [ADR-012](Education%20Portal%20Full%20Stack%20App/docs/decisions/ADR-012-Module-Enforcement-And-School-Roles.md)). A school can use a paid module only while an Active `TenantModule` of its subscription covers the current time (core modules are always on); a grant limited to a campus counts for that campus only. Answers are cached per school for five minutes in memory and dropped when a subscription or the catalogue changes (other server instances catch up within the five minutes). The old per-school switch table `SchoolModules` and `PUT /api/Schools/{id}/modules/{code}` are removed. Each school administrator manages the school's roles with View/Create/Edit/Delete/Approve/Export rights per module and an optional description: `GET/POST /api/SchoolRoles`, `PUT/DELETE /api/SchoolRoles/{id}` (tables `SchoolRoles` and `RolePermissions`). Rights in a module the school does not have are not shown and cannot be set; they are kept and come back with the module. The built-in roles are system roles: they keep their name and cannot be deleted.

- **Invoices and manual payments** (decided 2026-11-13, [ADR-013](Education%20Portal%20Full%20Stack%20App/docs/decisions/ADR-013-Invoices-And-Manual-Payments.md)). The master tenant issues an invoice for a school's subscription period (`Invoices`, `InvoiceLines`): the amount, currency and the tax rate (the school's own `Schools.TaxRateOverride` if set, else the country's `PriceBooks.TaxRate`, percent) are copied onto it, it is due in 30 days and numbered `INV-000123` from a database sequence. A subscription has one open invoice at a time and a period is invoiced once; the first paid period of a trial is invoiced with `nextPeriod`. The master records a manual payment (`Payments`: bank transfer, cash, cheque or wallet, with a reference) for the whole total through `IPaymentProvider` (only the manual provider exists; no card gateway, so no card data touches our servers). Paying marks the invoice Paid and activates or extends the school's subscription and its modules in one transaction. API, master tenant only and audited: `GET/POST /api/Invoices`, `GET /api/Invoices/{id}`, `POST /api/Invoices/{id}/payments`, `POST /api/Invoices/{id}/void`; the country's tax rate is set with `PUT /api/PriceBooks/{id}` and a school's own with `PUT /api/Schools/{id}/tax-rate`. Part payments, refunds and credit notes are not supported.
- **Broadcasts and delivery log** (EDP-13, T-011.1, first step). A school's administrator with the Parent communication module and the Create right sends a broadcast (`POST /api/Broadcasts`, title, optional body, audience). It is queued as one outbox message per account that has an email address, in the same save. A Quartz job runs every minute as the master tenant (`OutboxDispatch:Enabled`) and sends due messages by email. A failed attempt is retried after 2 minutes, then 4, and the third failure makes a dead letter. The delivery log (`GET /api/DeliveryLogs`, optionally by status) shows status, attempts and the error type only, never an address or a body; a dead letter can be retried (`POST /api/DeliveryLogs/{id}/retry`). The Communication screen (`/communication`, Parent communication module) shows the delivery log, filtered by status, with a retry for each failed message. Its New message button (Create right) opens the send page (`/communication/new`). Each broadcast also lands in the recipients' in-app inbox (the notification bell), as an In app row in the log. Each broadcast ends with the school's localized footer. WhatsApp and SMS (EDP-49, T-011.2) are two more outbox channels. A WhatsApp message goes out by the WhatsApp Business Cloud API as an approved template (`Messaging:WhatsApp` for the phone number id, template name and language; the access token is the platform secret `whatsapp-access-token`). When WhatsApp throttles (HTTP 429), or fails on its last attempt, the message fails over to SMS in the same run. An SMS that cannot be sent falls back to the recipient's inbox. The delivery log shows the channel that carried each sent message (`deliveredVia`). The phone number is read from the person's record when the message is sent and is never stored in the outbox. The SMS provider per country is not chosen yet: until it is, SMS fails closed and falls back to the inbox. Each provider's subprocessor review is still open (ticket EDP-49).
- **Subscription lifecycle job** (decided 2026-11-13, [ADR-015](Education%20Portal%20Full%20Stack%20App/docs/decisions/ADR-015-Subscription-Lifecycle-Job.md)). Every day at 01:00 UTC (Quartz.NET, `SubscriptionLifecycle:Schedule`) the API runs the lifecycle as the master tenant: trials past their end become past due, open invoices past their due date are marked overdue (`OverdueSince`, still payable) and their subscription past due, active subscriptions past their end become past due, past-due subscriptions are suspended after the grace period (`GracePeriodDays`, 30; modules off, no data deleted) and renewal reminders are queued (`RenewalReminders`, for the nearest of `ReminderDays` 30, 7 and 1; texts in `NotificationMessages` in English, Arabic and Urdu; the outbox job emails them to the school's administrators in the school's language, see [outgoing email](#outgoing-email-outbox-flow)). Running it twice on the same day changes nothing. Paying an invoice brings a suspended school back at once; a renewal of a subscription whose end has passed starts on the invoice date, so lapsed days are not billed. See the [flow](#subscription-lifecycle-job-flow).
- **Change audit** (decided 2026-11-13, [ADR-016](Education%20Portal%20Full%20Stack%20App/docs/decisions/ADR-016-Change-Audit-For-Commercial-Records.md)). Every change to a subscription, its modules, an invoice, a payment, an add-on request, the module catalogue, a plan or a price is recorded in `ChangeAuditEntries` with who made it (or the system, for the lifecycle job), when, and each old and new value, in the same save as the change. A school can only ever see entries about its own rows; no screen reads them yet. Student fee invoices are audited too (EDP-41); the late fine log in the invoice detail is read from these entries, and the text of a waiver reason is never stored in them.

- **Subscription management and add-on requests** (decided 2026-11-13, [ADR-014](Education%20Portal%20Full%20Stack%20App/docs/decisions/ADR-014-Subscription-Management-And-Add-On-Requests.md)). The master tenant suspends, reactivates and extends a school's subscription, changes its plan and adds or removes add-on modules (`/api/Schools/{id}/subscription/suspend`, `reactivate`, `extend`, `plan`, `modules`). Plan, add and remove share one engine that re-quotes from the subscription's price book; changes take effect at once with no credit or charge for the current period, and modules that leave expire but keep their data. A school administrator sees its own subscription, the add-ons it could take with prices and its requests on **My subscription** (`GET /api/Subscriptions/mine`) and asks for a module with `POST /api/AddOnRequests`; the master approves (the module is added in the same save) or rejects on the **Add-on requests** page. The Schools page gets a Subscription panel for the master (start, actions, invoices, record payment, void).

- **Academic calendar and regional details** (decided 2026-11-20, phase A of the entity spec). A school keeps its **academic years** (`AcademicYears`: a name such as `2026-2027`, start and end dates, at most two years long, Planned, Active or Closed; years never overlap, exactly one is current and a closed year can no longer be changed) and their **terms** (`Terms`: order 1 to 12, inside the year, never overlapping), the **shifts** of each campus (`Shifts`: name and start and end time, unique per campus), and a calendar of **holidays** (`Holidays`: a date range of at most 120 days, type, whether it applies to students, staff or both, and a tentative flag) and **events** (`CalendarEvents`: a date with optional times, type and audience); a holiday or an event is for one campus, and a whole-school one is stored once per campus under a shared `WholeSchoolKey` ([ADR-027](Education%20Portal%20Full%20Stack%20App/docs/decisions/ADR-027-Campus-Required-Whole-School-Rows.md)). They live in the `academics` schema, all `ITenantOwned` with soft delete, and need the Academic setup module: `/api/AcademicYears` (with `{id}/current` and `{id}/terms`), `/api/Shifts`, `GET /api/SchoolCalendar?from=&to=&campusId=&includeSchoolEvents=` (at most 400 days; the answer also lists the school's timed events from the Calendar feature, read-only here, which a campus filter never hides and `includeSchoolEvents=false` leaves out) and `/api/SchoolCalendar/holidays`, `/api/SchoolCalendar/events`. The school's own registration and contact details (local name, registration and tax numbers, head-office address and city, phone, email, website, the month its academic year usually starts) are read and saved with `GET`/`PUT /api/SchoolDetails` (School module); a campus gets a local name and a gender policy (boys only, girls only or co-education); the master tenant sets a country's currency decimals, phone pattern, first day of the week and weekend days with `PUT /api/Countries/{id}/regional-settings`. The Angular **Academic calendar** page (tabs Calendar, Academic years, Shifts) uses Angular Material's calendar and date pickers drawn with the theme's `--mm-*` tokens, because the theme in `Theme Angular/` has no calendar of its own; calendar dates are shown with the `calendarDate` pipe, which never shifts a day by time zone.
- **Counter collection and receipts** (EDP-42, migration `CollectFeePayments`, `fees.FeeReceipts`). `POST /api/FeeReceipts` takes a cash, bank transfer, cheque, mobile wallet or other payment against an invoice's balance and returns the receipt number. A payment above the balance, with more than two decimal places, or against a voided invoice is refused. The idempotency key makes a retry return the first receipt without taking the money twice. Receipts are not edited. Fees module; Create right; campus access; the FeesCollection period lock applies. Row-level security and the tenant trigger apply as to every tenant-owned table. The counter screen is at `/fees/counter` (menu item Fee counter, Create right). A receipt is reversed with `POST /api/FeeReceipts/{id}/reversal` (`fees.FeeReceiptReversals`, migration `FeeReceiptReversals`): an approver other than the collector gives a reason, the invoice balance goes back up, and a receipt is reversed once (Fees module, Approve right, campus access, FeesCollection lock). Receipt numbers are `RCP-{campus code}-{yyyyMM}-{sequence}` (EDP-69): `fees.ReceiptSequences` keeps the last number per school, campus and month, and the function `fees.next_receipt_sequence` raises it in one statement, so two counters never take the same number and the count restarts each month. A failed save leaves a gap in the sequence. Not yet: POS as a payment mode, `GET /api/FeeReceipts` lists a campus's receipts with whether each was reversed (Fees module, View right). The receipts screen at `/fees/receipts` (menu item Fee receipts) shows them and reverses an active one with a reason (Approve right is enforced by the server). The defaulter aging report (EDP-42, no migration): `GET /api/FeeAgingReport` lists the overdue balances of the campuses the user may see, in four buckets by days past due (1 to 30, 31 to 60, 61 to 90, over 90) with the invoices behind them. An invoice counts when it is not voided, still has a balance, and is past its due date. It carries no student names. `GET /api/FeeAgingReport/export` downloads the same rows as CSV, with values that a spreadsheet would run as formulas written as text. Fees module; View right for the report, Export right for the CSV; campus access applies to both. The screen is at `/fees/aging` (menu item Overdue fees, View right), with an export link. Its filters are the section, the bucket, the due-date window and the payment mode of the student's latest receipt (students without a receipt show only when no mode is picked); each row shows that mode and opens the student's ledger. The general ledger cash outbox (EDP-42, migration `FeeReceiptPostings`, `fees.FeeReceiptPostings`): taking a counter payment queues its receipt in the same save. The ledger job posts each receipt once as a balanced cash receipt, debit Cash 1101 and credit Student fees receivable 1201, and keeps a receipt failed with its reason when the chart lacks those accounts. A reversed receipt is reversed in the ledger too: `PostFeeReversalPostingsCommandHandler` posts a reversing journal entry (debits and credits swapped) once per reversal, in the same run.
- **Chart of accounts** (EDP-44, the Accounting paid module). A school's `LedgerAccounts` (schema `accounting`, `ITenantOwned`, with the row-level security of ADR-026) form a tree of up to four tiers: a standard 17-account chart (Assets to Expenses, with protected system control accounts such as Cash `1101` and Student fees receivable `1201`) is added once with `POST /api/Accounting/accounts/default`. Numbers are 4 to 8 digits and unique in the school, a sub-account takes its parent's type, and a system control account cannot be deactivated. `GET /api/Accounting/accounts` lists them with `isPostingLeaf` (only leaf accounts take postings, from EDP-45); `POST` adds one, `PUT /api/Accounting/accounts/{id}` renames it or switches it on or off. The change audit records every change.
- **Manual journal vouchers** (EDP-45). Schema `accounting`: `JournalEntries` (campus required, a voucher type CPV, CRV, BPV, BRV or JV, a number such as `JV-2026-0001` unique per school, a date, a narration, a source, Posted or Reversed) and their `JournalLines` (a leaf account, a debit or a credit, never both). A voucher posts only when it has at least two lines and the debits equal the credits, on active posting accounts, in an open campus period (`AccountingVouchers`, EDP-6). A posted voucher is never edited or deleted: `POST /api/JournalVouchers/{id}/reverse` posts a reversing voucher dated today, with a reason, and marks the original reversed; a voucher is reversed once, and the person who posted it cannot approve its reversal. `POST /api/JournalVouchers/{id}/approve` (EDP-90) records a second person's approval of a posted voucher: it needs the Approve right on the campus, the poster is refused, and a voucher is approved once. Approval is a sign-off and does not change the books. Support documents (EDP-90, table `JournalEntryAttachments`) are PDF, PNG, JPEG or WebP files of up to 10 MB, at most five per voucher, virus scanned and never deleted: `GET/POST /api/JournalVouchers/{id}/attachments` and `GET .../attachments/{attachmentId}` need the view right to read and the create right to add, on the voucher's campus. `GET /api/JournalVouchers` (optional `campusId`), `GET /api/JournalVouchers/{id}` and `POST /api/JournalVouchers` need the Accounting module and the matching right on the campus. The change audit records each entry and line. Screens: `/journal-vouchers` lists, approves and reverses vouchers, and `/journal-vouchers/new` posts one.
- **Fee postings** (EDP-46). Schema `fees`: `FeePostings`, the fees outbox for the general ledger, one row per fee invoice (unique per school and invoice), with its status (Pending, Posted or Failed), attempts, the last error, and the journal entry it produced. Written by bulk billing; posted by the [fee posting job](#subscription-lifecycle-job-flow). Row-level security and the tenant trigger apply as to every tenant-owned table.
- **Financial statements** (EDP-47). `GET /api/FinancialStatements?kind=TrialBalance|ProfitAndLoss|BalanceSheet&from&to` (optional `campusId`; without it, every campus the user may view) reads posted journal lines only. The trial balance shows debits equal to credits; the profit and loss shows income, expense and net profit; the balance sheet adds the period's profit to equity and shows whether assets equal liabilities plus equity. `GET /api/FinancialStatements/accounts/{id}/ledger` gives an account's opening balance, lines and running balance for the period. Both need the Accounting module and the view right. `GET /api/FinancialStatements/export?kind&from&to` (optional `campusId`) downloads the same statement as CSV (`Export` right). `GET /api/FinancialStatements/export/pdf` and `/export/excel` give the PDF (PdfSharpCore) and the .xlsx workbook (ClosedXML) with the same rows and totals. The reports screen has an Export button for each format. Bank and gateway reconciliation is not built yet: it needs the payout data from EDP-11.
- **Sub-ledger posting queue** (EDP-46). `GET /api/PostingQueue` lists the fee postings to the general ledger (fee invoices and fee receipts), newest first, with their status (Pending, Posted or Failed), retry count, last error and linked voucher; it filters by campus, status and queued date and reads at most 500 of each kind. `POST /api/PostingQueue/retry-failed` posts the failed postings the user may act on now, with the same handlers as the job, so each posts at most once. Both need the Accounting module; the queue needs the view right and the retry the edit right. Postings of a deleted campus are not listed. Other sources (payroll) are not queued yet.

### User map

Who uses the portal, what each one sees and what each one can change. The rules behind it are in [AGENTS.md, section 2](AGENTS.md#2-multi-tenancy-and-permissions); the checks run on the server for every request.

```mermaid
flowchart LR
    master["Master administrator<br/>administrator@localhost<br/>the software seller, owns no school"]
    sadmin["School administrator<br/>administrator@&lt;school&gt;.localhost"]
    staff["School users<br/>principals, teachers, other staff"]
    campus["Campuses of one school<br/>chosen in the top bar when there are several"]
    family["Students and parents<br/>read only"]

    master -->|"adds and approves schools, sets modules, prices, invoices"| sadmin
    master -->|"dashboard: every school, its campuses and charts"| campus
    sadmin -->|"campuses, campus codes, branding, roles"| campus
    sadmin -->|"adds, edits and deletes users"| staff
    staff -->|"campus data, within the role's rights"| campus
    family -.->|"read only, own children only"| campus
```

| User | Sees | Changes | Limited by |
|---|---|---|---|
| Master administrator | Every school and its campuses (the dashboard), the master portal menus | Schools, modules per school, plans and prices, invoices, approvals | Nothing in a school's modules; it has no school menus of its own |
| School administrator | Its own school only, on its own domain | Its campuses, campus codes, users, roles, branding | The school's modules and the campuses it is assigned to |
| School user (principal, teacher, staff) | Its school's data for the modules its role allows | Within its role's View, Create, Edit, Delete, Approve and Export rights | Role rights per module; the campuses assigned to them |
| Student and parent | Their own record and, for a parent, their children | Read only | Fixed rules: parents see only their children (AGENTS.md section 2) |

The home page of a school shows live KPI cards from `GET /api/Dashboard/kpis` (`src/Web/Controllers/DashboardController.cs`, `src/Application/Dashboard/`). Each card is left out, not shown as zero, when its module is off or the user has no View right in it. The first card is active students, per campus the user may view. The card sets are All, Principal (students and staff), Accountant (fees collected, fees over 60 days overdue, fees billed, the cash and bank position from the posted ledger in accounts 1101 and 1102 at the period's end, and the profit for the period, income less expenses, from the Accounting module), HR manager (active staff, teaching and non-teaching staff counted apart, and the leave requests waiting for a decision, from the Staff and HR and payroll modules) Academic coordinator (active enrolments from the Academic setup module and today's absences from the Attendance module, UTC day) and Admissions (enquiries still open, not yet enrolled or closed, from the Admissions module). Each card is still checked against its module and View right, so a set never shows more than the user may see. Below the cards, staff who may view campuses see charts (`features/overview/school-overview/`, EDP-85): students, staff and active enrolments per campus from `GET /api/Overview/school`, and new enrolments and the attendance rate per month for the last six months from `GET /api/Overview/school/trends` (`src/Application/Overview/`). Both need the Campus module and its View right; each series is left out when its module is off or the user has no View right there, and parents and students see none. The master dashboard draws schools by status, by subscription (a school with only cancelled subscriptions shows as Cancelled) and campuses per school.

A campus switcher in the top bar appears to a school administrator when the school has more than one campus. It narrows the campus list to the chosen campus. Other users see only the campuses assigned to them (`ICampusAccess`).

### User flows

The routes below are the real Angular routes in `src/Web/ClientApp/src/app/app.routes.ts`. The server makes every access decision again, so these diagrams show what each person is offered, not what they are allowed to call.

**1. Sign-in: which address, then which account.** The address picks the school before the login page shows, so each school signs in with its own name, logo and colours. A school without its own domain signs in on the master domain.

```mermaid
flowchart TB
    open(["Open the address"]) --> which{"Which address?"}
    which -- "localhost (master domain)" --> login["/login, master look"]
    which -- "school1.com (own domain)" --> slogin["/login, school's own look<br/>(logo, colours, name)"]
    which -- "school without a domain" --> mlogin["/login on the master domain<br/>with the school's email"]
    which -- "unknown address" --> nf["404, nothing is served"]
    login --> cred{"Email and password correct,<br/>not locked out?"}
    slogin --> cred
    mlogin --> cred
    cred -- "no" --> fail["Same message for every failure<br/>(lockout after repeated tries)"]
    cred -- yes --> otp{"Still on the one-time<br/>password?"}
    otp -- yes --> change["/change-password<br/>choose own password"]
    otp -- no --> role{"Which account?"}
    change --> role
    role -- "master administrator" --> mhome["/schools: every school and its campuses,<br/>plans, invoices, approvals, audit"]
    role -- "school administrator" --> shome["Home: school settings, campuses,<br/>users and roles, subscription"]
    role -- "principal, teacher, other staff" --> thome["Home: only the modules the role allows"]
    role -- "student or parent" --> fhome["Home: own record; parents also<br/>/my-children"]
```

**2. Getting a school onto the portal.** Both forms are on the master domain and create nothing until they are approved (the request form) or create the school at once (the registration form).

```mermaid
flowchart LR
    visitor(["Visitor on the master domain"]) --> reg["/register-school<br/>school name, country, admin email and password"]
    visitor --> req["/request-school<br/>submit a request for a school"]
    reg --> made["School created at once<br/>90-day trial of the Full plan,<br/>administrator signs in on the master domain"]
    req --> pending["Pending request<br/>no account, no domain"]
    pending --> review["Master reviews it on /school-requests"]
    review -- approve --> approved["School created with the domain the<br/>master sets; master adds the first administrator<br/>(one-time password, must change it)"]
    review -- reject --> closed["Request closed"]
```

**3. Administrator, teacher and staff.** A school administrator sets up the school, then gives people accounts and roles. Staff then work inside the modules and campuses their roles allow.

```mermaid
flowchart TB
    sadmin(["School administrator"]) --> settings["Settings: school details, branding,<br/>campus codes"]
    sadmin --> campuses["/campuses and /campuses/new<br/>add campuses"]
    sadmin --> people["/people: add a person and their account,<br/>assign campuses"]
    sadmin --> roles["/roles and /roles/new: rights per module"]
    sadmin --> sub["/subscription: plan, modules,<br/>add-on requests"]
    people --> assign["Give the person roles and campuses"]
    roles --> assign
    assign --> staff(["Teacher or other staff signs in"])
    staff --> menu{"For each menu item:<br/>module on, role right, campus?"}
    menu -- yes --> work["Screen: academics, admissions,<br/>exams, timetable, events, calendar"]
    menu -- no --> hidden["Item not shown; a direct call<br/>still gets 403 from the server"]
```

**4. Student and parent (several campuses).** Students and parents are read only. A parent sees only their own children, and a person who belongs to several campuses picks one in the app.

```mermaid
flowchart LR
    staffer(["Staff with the Staff module"]) --> add["People: add a student or parent,<br/>with a one-time password"]
    add --> link{"Parent?"}
    link -- yes --> kids["Link the parent to each child<br/>(People, children)"]
    link -- no --> own["Own record only"]
    kids --> login(["Student or parent signs in"])
    own --> login
    login --> camp{"Belongs to several campuses?"}
    camp -- yes --> pick["Campus picked in the app,<br/>carried in the route"]
    camp -- no --> single["Its one campus is used"]
    pick --> view["Read only; parents see only<br/>their own children (/my-children)"]
    single --> view
```

**5. Branch and module permissions for one request.** The three rules multiply: a module must be on for the school, a role must give the right, and the record must be in a campus the user has. This is the same check as in [Every request to a school's domain](#multi-tenancy-and-permissions-step-2-in-progress), shown per action.

```mermaid
flowchart LR
    req(["One request to a module"]) --> mod{"Module on for this school?<br/>core always; paid by subscription"}
    mod -- no --> e1["403 MODULE_NOT_ENABLED"]
    mod -- yes --> right{"A role gives the right<br/>(View, Create, Edit, Delete,<br/>Approve, Export)?"}
    right -- no --> e2["403"]
    right -- yes --> camp{"Campus assigned to the user?"}
    camp -- no --> e3["403"]
    camp -- yes --> ok["Allowed; query filters limit rows<br/>to the school and campuses"]
```

The same diagrams are in [docs/user-flow-diagram.md](docs/user-flow-diagram.md) as a standalone file.

### Data and database

- `ApplicationDbContext` (in `Infrastructure`) is the EF Core context for both Identity and the app's own tables. Entity mappings are `IEntityTypeConfiguration<T>` classes in `src/Infrastructure/Data/Configurations/`, picked up automatically.
- Keys are `int` internally and every entity also has a unique `Guid PublicId`, the only id the API exposes (ENG-ID-01..03). Enum columns are integers with a foreign key to a lookup table seeded from the enum (`Infrastructure/Data/Lookups`, ENG-ENUM-03/04).
- `AuditableEntityInterceptor` fills `Created`, `CreatedBy`, `LastModified` and `LastModifiedBy` on entities that inherit `BaseAuditableEntity`.
- Entities do not call services and raise no domain events: MediatR and the interceptor that published them were removed (ADR-025), so nothing reacts to an event.
- `ChangeAuditInterceptor` runs last and adds a `ChangeAuditEntry` to the same save for every added, changed or removed subscription, tenant module, invoice, invoice line, payment, add-on request, module, module dependency, plan, plan module, price book and price: who (or the system), when, which row, and each changed value before and after, as jsonb ([ADR-016](Education%20Portal%20Full%20Stack%20App/docs/decisions/ADR-016-Change-Audit-For-Commercial-Records.md)). The table is append-only and filtered by school. Student fee invoices are audited too (EDP-41); the late fine log in the invoice detail is read from these entries, and the text of a waiver reason is never stored in them.
- Aspire passes the owner connection (`ConnectionStrings__EducationPortalMigrations`) and a generated password for the restricted runtime role (`Database__RuntimePassword`, kept in the AppHost's user-secrets) to the API. The API connects as the restricted role `education_portal_app` (not a superuser, no `BYPASSRLS`), so row-level security applies to every request. The owner runs only the migrations, the role provisioning and the development seed (SEC-CFG-04, ADR-026), so there is nothing to configure locally.
- In Development the EF Core migrations are applied on every start (`MigrateAsync`, nothing is dropped), then the location data is imported and the start-up data is seeded (`DevelopmentDataSeeder`, idempotent: modules, plans, price books, the master tenant and its administrator; no schools or people). The first migration is `InitialCreate`. Tables live in one PostgreSQL schema per feature (`identity`, `access`, `schools`, `modules`, `billing`, `audit`, `lookups`, `admissions`, `academics`, `integrations`; see `Data/DatabaseSchemas.cs`). Every school-owned entity implements `ITenantOwned`, and `ApplicationDbContext` gives all of them the tenant filter in one loop; two tests fail the build when an entity has a `SchoolId` without it. Modules are the fixed `ModuleCode` enum, so the master edits modules but cannot create or delete one. Outside Development the schema must be migrated by a reviewed migration script before the app starts.
- Country packs (EDP-26, Phase 1) are platform reference data in the `schools` schema: `CountryPacks` holds one row per pack code and version (`AE`, `SA`, `PK`, `GLOBAL_DEFAULT`, version 1). Only the identity is seeded; the regional field schemas, terminology, tax and gateway settings are TODO until the product specification is in the repository. The master tenant lists them at `GET /api/CountryPacks` (`CountryPacksController`, `CountryPackDto`); apart from the required staff clearances they are read only. A school is bound to the active pack of its country when the country is assigned or the school is registered (`CountryPackBinder`), and to `GLOBAL_DEFAULT` when the country has no active pack; the binding is `Schools.CountryPackCode` and `CountryPackVersion`, nullable until bound. On every start-up, in every environment, `CountryPackSeeder` adds any missing pack and binds each unbound school the same way (idempotent; each backfilled binding is audited as `SchoolCountryChanged`, EDP-5). The development seed no longer seeds packs itself.
- AI tool access (EDP-102) adds the `integrations` schema: `ApiTokens` and `McpSchoolSettings` are tenant-owned with row-level security, `McpPlatformSettings` is platform data, and `identity.AspNetUsers` gains `ApiTokenVersion`, raised when something must end an account's tokens.
- Location reference data (`Countries`, `States`, `Cities`, and the `StateTypes` lookup) has no `SchoolId`: it is shared by every school. `States` and `Cities` have `IsActive` and `IsCustom` flags; the ISO codes (`Countries.Code`, `Countries.Iso3`, `States.IsoCode`) are unique, and a city name is unique within its state.
- Staff shift hours (EDP-56) adds `schools.StaffShiftHours` (`StaffShiftHours`, one row per shift and campus, with the `ShiftRosters` lookup), and `StaffAttendances` gains `CheckInTime` and `CheckOutTime`. The migration `StaffShiftHours` applies row-level security and the tenant trigger to the new table.
- Examinations (EDP-36) adds `exams.ExamTerms`, `exams.ExamPapers` and `exams.MarkSheets`, with the `MarkSheetStatuses` lookup. The migration `ExamTermsAndMarkSheets` applies row-level security and the tenant trigger to all three. `AddMarkSheetHistory` adds `exams.MarkSheetEvents` and the `MarkSheetActions` lookup, with the same row-level security.
- Class waitlist (EDP-29) adds `admissions.ClassWaitlistEntries` (`ClassWaitlistEntry`, one row per child and class, with a position in the line for that class). The migration `ClassWaitlist` applies row-level security and the tenant trigger to it.
- Leave allowances (EDP-63) add `schools.LeaveAllowances` (`LeaveAllowance`, unique per school, staff member, leave type and year). The migration `LeaveAllowances` applies row-level security and the tenant trigger to it, as ADR-026 requires.
- School document checklist (EDP-29) adds `admissions.SchoolDocuments` (`SchoolDocument`, one row per document name and school, critical or not). The migration `SchoolDocuments` applies row-level security and the tenant trigger to it.
- Enquiry documents (EDP-29) adds `admissions.EnquiryDocuments` (`EnquiryDocument`, one row per enquiry and checklist document, with the day it was received). The migration `EnquiryDocuments` applies row-level security and the tenant trigger to it.
- Provisional admission (EDP-29) adds `ProvisionalUntil` to the enrolment (`Enrolment`, a date, set only when a non-critical checklist document is missing). The migration `EnrolmentProvisionalUntil` adds the column.
- Provisional children (EDP-29): `GET /api/Admissions/provisional?campusId=` lists the children of a campus enrolled as provisional, with the deadline for their documents and whether it has passed (Admissions module, View right, campus-checked). The admissions page shows the list. The outbox job queues an in-app reminder to each school administrator for a provisional child whose deadline is within 7 days or has passed, once per child and deadline (`QueueProvisionalDeadlineReminders`, the subject names no child; the body names the child). It goes through the outbox like the renewal and clearance alerts, and needs no email.
- Attendance (EDP-33) adds `attendance.AttendanceRegisters` (one per section and day; registers saved before sections keep their course, and the `AttendanceRegisterSections` migration matches each one to a section of its course's class on the same campus where there is one), `attendance.AttendanceMarks` (one per student in a register) and `attendance.AttendanceAbsenceAlerts` (one per student, guardian and day). The migration `AttendanceRegister` applies row-level security and the tenant trigger to all three, as ADR-026 requires.
- Register lock history (EDP-34) adds `attendance.AttendanceRegisterLockChanges`, one row per lock or unlock with the unlock reason. The migration `AttendanceRegisterLockChanges` applies row-level security and the tenant trigger, as ADR-026 requires.
- Households (EDP-31) are tenant-owned rows in `schools.Households`, unique by code within their school. A student profile links to at most one household through `HouseholdId`, and each parent-student link stores four authority flags. The `HouseholdsAndGuardianAuthority` migration adds row-level security and the tenant trigger to the new table, as ADR-026 requires.
- Staff clearances (EDP-53) are tenant-owned rows in `schools.StaffClearances`, unique per person and type within their school. The `StaffClearances` migration adds row-level security and the tenant trigger to the new table, as ADR-026 requires, and registers the audit event `StaffClearanceChanged` (67). Each country pack's required clearances are platform reference rows in `schools.CountryClearanceRequirements` (no `SchoolId`, one per pack code, type, track and department), managed by the master tenant only at `GET/POST /api/CountryPacks/{code}/clearance-requirements` and `DELETE /api/CountryPacks/{code}/clearance-requirements/{id}` and audited as `ClearanceRequirementChanged` (96). A requirement binds everyone, one track, or one non-teaching department, and a person without a staff profile must meet all of them. No requirement is seeded.
- The library (EDP-67) is tenant-owned rows in `schools.LibraryBooks` (titles), `schools.LibraryBookCopies` (one per barcode, unique per campus) and `schools.LibraryLoans` (one per loan, open while `ReturnDate` is empty, with the capped overdue fine). The `LibraryCirculation` migration adds row-level security and the tenant trigger to all three. `/api/Library` lists the catalogue and open loans, adds titles, lends and returns copies, and writes off lost or damaged ones. Loan limits, loan days and the fine are per school: `schools.LibrarySettings` (one row per school, unique on `SchoolId`) holds them, defaults come from `LibraryRules`. `GET /api/Library/settings` (View right) and `PUT /api/Library/settings` (Edit right, antiforgery) read and change them, and the issue, return and catalogue use cases read the school's row. Fines are settled per loan with `POST /api/Library/loans/fine/settle`, which sets `FinePaidOn` on `schools.LibraryLoans`. Posting the fine to Fees is not built yet. The staff exit's Library department cannot clear while its person still has a book on loan. On screen, a title is added on its own page, `/library/books/new`; lending, returning, settling a fine, writing a copy off and the circulation rules are dialogs opened from the toolbar and the lists, each shown by its right.
- Serialized assets (EDP-68) are tenant-owned rows in `schools.InventoryUnits` (one per asset, unique serial number per campus, the Inventory paid module) and `schools.AssetCustodyLogs` (one row per custody period, open while `ReturnedOn` is empty). The `InventoryAndAssetCustody` migration adds row-level security and the tenant trigger to both. `/api/Inventory` lists, registers, hands over and takes back assets; the staff exit's Inventory department cannot clear while its person still holds one. On screen, an asset has its own page, `/inventory/:id` (EDP-124), with its profile and custody timeline, read with `GET /api/Inventory/units/{id}` (View right on its campus). An asset is registered at `/inventory/new`; handing over, taking back and retiring or writing off are dialogs opened from the asset's row, each shown by its right.
- Homework files (EDP-61). A student uploads one PDF, Word document (.docx), PNG, JPEG or WebP of at most 10 MB for a DigitalUpload assignment with `POST /api/StudentPortal/me/homework/{assignmentId}/file`, and downloads their own with `GET` on the same path. The type is read from the file's first bytes. The file is scanned before it is kept: `Scanning:ClamAv:Host` (and `Port`, default 3310) turns on the ClamAV daemon, and without it every upload is refused (fail closed). The file is kept in `lms.AssignmentSubmissionFiles` (one current file per submission, with row-level security and the tenant trigger, added by the `AddHomeworkFileUploads` migration). Downloads are attachments with `nosniff`. The student's page has the upload control and the download button. The teacher's download endpoint is `GET /api/Assignments/{assignmentId}/submissions/{studentId}/file` (course teacher or administrator). The ClamAV container runs in AppHost (`clamav`, port 13310). The grading screen does not show the download link yet.
- Teacher worksheets (EDP-64). A teacher attaches up to three worksheets to a homework of their own course with `POST /api/Assignments/{assignmentId}/worksheets` (LMS module, Edit right, the course's teacher or an administrator, the campus checked). The files use the homework file rules (PDF, Word .docx, PNG, JPEG, WebP, 10 MB) and the ClamAV scan, and the bytes are kept in `lms.AssignmentWorksheets` (one entity, tenant-owned, with row-level security and the tenant trigger, added by the `AssignmentWorksheets` migration). `GET /api/Assignments/{assignmentId}/worksheets` lists them for the teacher (View right). Students of the class list and download them with `GET /api/StudentPortal/me/homework/{assignmentId}/worksheets` and `.../worksheets/{worksheetId}` (LMS module, View right, enrolment required). Parents get no access. The homework detail view shows the download buttons.
- Student homework hand-in (EDP-64). `POST /api/StudentPortal/me/homework/{assignmentId}/submit` lets the signed-in student mark one of their own class's assignments as handed in (LMS module, View right, the campus checked). It stores `SubmittedAt` on the `lms.AssignmentSubmissions` row, the first time only, added by the `AddHomeworkSubmittedAt` migration. Uploading files is not built yet: it needs a storage and malware-scanning decision first.
- Student clubs (EDP-64, the Clubs paid module, which requires Students) are tenant-owned rows in `academics.Clubs` (a name, an optional description and a campus) and `academics.ClubMemberships` (one per student and club). `GET /api/StudentPortal/me/clubs` lists the clubs the signed-in student belongs to, on the campuses the user may view in the Clubs module. Both tables have row-level security and the tenant trigger, as the `AddClubs` migration adds them. Creating clubs and enrolling students in them is not built yet, and the clubs tab uses the Clubs module, not the Students module.
- Student achievements (EDP-64). `GET /api/StudentPortal/me/achievements` returns the signed-in student's own achievements (title, category, date, remarks), most recent first, on campuses they may view in the Clubs module. Read only; shown on the My clubs screen with the clubs they belong to.
- Staff exits (EDP-54) are tenant-owned rows in `schools.ExitClearances`, one per exit of a principal, teacher or staff member, with a campus. Each exit has a Library, an Inventory and a Loans sign-off, and the principal completes it only after all three clear, once. `POST /api/ExitClearances` starts an exit (HR & Payroll module, Create right on the campus), `POST /api/ExitClearances/{id}/departments` signs off a department (Approve right), `POST /api/ExitClearances/{id}/complete` is the principal's sign-off (Approve right) and `GET /api/ExitClearances` lists the exits on the campuses the user may view (View right). The `ExitClearances` migration adds row-level security and the tenant trigger to the table, as ADR-026 requires. Completion is also refused while the person still teaches a course, because a course always needs a teacher; the courses are given to another teacher first. Completing an exit ends the person's sessions and respects the payroll period lock. The Angular screens and the No-Dues certificate are not built yet.
- **Payroll runs** (EDP-59, EDP-124, HR and payroll module, paid). The list at `/payroll-runs` prepares and filters the runs of a campus; each run has its own page, `/payroll-runs/:id`, with the pay of each staff member, the ledger posting and the payslips. Payslip PDFs are printed in the request's language (English, Arabic or Urdu), right to left for Arabic and Urdu, with Arabic and Urdu names shaped correctly.
- **Staff directory and onboarding** (EDP-52, table `schools.StaffProfiles`, migration `StaffProfiles`). A teacher, principal or other staff member (a `UserDetails` row) gets one staff profile on exactly one track: `Teaching` (highest qualification, weekly period cap 1 to 45, substitute flag) or `NonTeaching` (department, designation, shift roster). The employee code is `EMP-<campus code>-<sequence>`. The person must be at least 18 and have no profile yet; students and parents are refused. `POST /api/StaffProfiles` onboards a person (HR & Payroll module, Create right on the campus), `GET /api/StaffProfiles` lists the directory with `track` and `campusId` filters, and `GET /api/StaffProfiles/{id}` returns one profile (View right). The track enums and the four lookup tables follow ADR-008. The Angular screens are at `/staff` (directory, filtered by track; HR & Payroll module, View right), `/staff/onboard` (onboarding form; Create right) and `/staff/{id}` (profile). The bank, salary and regional staff id fields, dual control and the exit workflow are not built yet (EDP-52 follow-ups).
- **Staff directory and onboarding** (EDP-52, table `schools.StaffProfiles`, migration `StaffProfiles`). A teacher, principal or other staff member (a `UserDetails` row) gets one staff profile on exactly one track: `Teaching` (highest qualification, weekly period cap 1 to 45, substitute flag) or `NonTeaching` (department, designation, shift roster). The employee code is `EMP-<campus code>-<sequence>`. The person must be at least 18 and have no profile yet; students and parents are refused. `POST /api/StaffProfiles` onboards a person (HR & Payroll module, Create right on the campus), `GET /api/StaffProfiles` lists the directory with `track` and `campusId` filters, and `GET /api/StaffProfiles/{id}` returns one profile (View right). The track enums and the four lookup tables follow ADR-008. The regional staff id and the bank account (IBAN) are stored encrypted (AES-256-GCM through `IFieldEncryptor`, columns `RegionalStaffIdEncrypted` and `IbanEncrypted`). `PUT /api/StaffProfiles/{id}/secure-details` sets them (HR & Payroll module, Edit right on the member's campus). An IBAN is checked with the ISO 13616 mod-97 rule, and no two staff members of one school can share it: a blind index (`IbanBlindIndex`) with a unique index per school enforces that. Each change writes a `StaffSecureDetailsChanged` security audit record without the values. A new IBAN is not used until a second person approves it: the request is stored in `schools.StaffIbanChanges` (one pending per staff member, row-level security and tenant trigger), listed with `GET /api/StaffProfiles/{id}/iban-changes` and decided with `POST /api/StaffProfiles/iban-changes/{changeId}/decision` (Approve right; the requester cannot decide it). The regional staff id is unique within a school. `POST /api/StaffProfiles/{id}/unmask` returns one of the two values to a user with the Unmask right and records the reveal. The directory and profile return only the last four characters (`RegionalStaffIdLast4`, `IbanLast4`). A salary change is requested with `POST /api/StaffProfiles/{id}/salary-changes` (Edit right on the member's campus) and takes effect only when a second person with the Approve right approves it at `POST /api/StaffProfiles/salary-changes/{changeId}/decision`. The person who requested it can never decide it, and only one request may be pending per staff member. The table `schools.StaffSalaryChanges` has row-level security and the tenant trigger, as ADR-026 requires. Approval sets `MonthlySalary` on the profile. `GET /api/StaffProfiles/{id}/salary-changes` lists the history (View right). Each request and decision writes a `StaffSalaryChanged` security audit record without the amount. The bank account and reveal controls are on the staff profile screen. Onboarding and editing also take an optional biometric PIN (digits, one person per school) and, for teachers, certifications; the profile lists the sections the teacher is homeroom teacher of. Onboarding can also send the regional staff id, IBAN and salary right after the profile is created (migration `StaffOnboardingAndPhotos`). A staff member can have a photo (PNG, JPEG or WebP up to 2 MB, table `schools.StaffPhotos`), shown in the directory and set from the profile through `/api/StaffProfiles/{id}/photo`.
- Student status (EDP-30) is stored in `schools.StudentStatusChanges`, one row per move (from, to, reason, effective date), and transfer certificates in `schools.TransferCertificates`, numbered `TC-YYYY-NNNN` and unique within their school. The `StudentStatusAndTransferCertificates` migration adds row-level security and the tenant trigger to both tables, as ADR-026 requires.
- Sections (EDP-33 prep, table `academics.Sections`) are tenant-owned rows: one section per class offering and name, on the offering's campus. `academics.TeacherSectionAssignments` links a teacher to a section once. The `SectionsAndTeacherAssignments` migration adds row-level security and the tenant trigger to both tables, as ADR-026 requires. Endpoints: `POST /api/Sections` and `POST /api/Sections/teachers` (Academic setup module, Create right). `academics.SectionStudents` holds a section's roster: each student must be an active enrolment in the section's class. `PUT /api/Sections/{id}/students` replaces the roster and `GET /api/Sections/{id}/students` reads it (Academic setup module, Create and View rights). The `SectionStudents` migration applies the same row-level security and tenant trigger.
- **Clubs and activities** (EDP-62, Academic setup module, campus-scoped). `academics.Clubs` (a club of one campus with a faculty advisor, a seat capacity and an active flag; names unique per campus), `academics.ClubMemberships` (one row per student on a roster, unique per club) and `academics.StudentAchievements` (logged by staff, optionally from a club, never edited). `/api/Clubs` lists, creates, changes and deactivates clubs, reads one with its roster and achievements, and adds or removes members; `/api/StudentAchievements` logs an achievement. A student joins only from a campus the student is assigned to, and a full club refuses more members. The `ClubsAndRosters` migration adds row-level security and the tenant trigger to the three tables and registers the lookups `ClubCategories` and `AchievementCategories`. The Angular page is at `/clubs`. Students ask to join from My clubs (`GET /api/StudentPortal/me/available-clubs`, `POST /api/StudentPortal/me/clubs/{id}/join-requests`); the coordinator lists and decides requests on `/api/Clubs/join-requests` (approve adds the roster row in the same transaction). `academics.ClubJoinRequests` holds one row per request, with at most one pending per student and club; the `AddClubJoinRequests` migration adds its row-level security and tenant trigger. The Angular page is at `/clubs/join-requests`. On screen, a club has its own page, `/clubs/:id` (EDP-124), with tabs for the roster, join requests and achievements. A club is added at `/clubs/new` and edited at `/clubs/:id/edit`; adding a student to the roster and logging an achievement are dialogs.
- **School transport, fleet and routes** (EDP-71 step 1, Transport paid module, campus-scoped). `transport.Vehicles` (a plate unique per campus, a seat count from 1 to 200, fitness and insurance expiry dates) and `transport.TransportRoutes` (a name unique per campus). `/api/Transport/vehicles` and `/api/Transport/routes` list and add them (View and Create rights on the Transport module, campus checks through `ICampusAccess`). Both tables have row-level security and the tenant trigger, as the `AddTransportFleetAndRoutes` migration adds them. Stops, student allocations, the driver gate, Fees sync, delay alerts and the Angular screens are not built yet.
- **Route stops and student seats** (EDP-71 step 2). `transport.RouteStops` (an ordered pickup stop per route, sequence unique per route) and `transport.StudentTransportAllocations` (a student's seat at a stop, open until `EndedOn`; one open seat per student). A route takes its vehicle with `PUT /api/Transport/routes/{id}/vehicle` (Edit right), and its seats are the vehicle's seat count. `POST /api/Transport/routes/{id}/stops` adds a stop and `POST /api/Transport/routes/{id}/allocations` seats a student (Create rights, campus check, and the student must be on the route's campus). The seat check counts the open seats in the same save; it is not locked against two requests at once, which is a known gap to close with a row lock. The migration `AddRouteStopsAndAllocations` adds row-level security and the tenant trigger to both tables.
- **Driver gate for transport** (EDP-71 step 3). `transport.Vehicles` gains a driver (`DriverUserDetailsId`), set with `PUT /api/Transport/vehicles/{id}/driver` (Edit right). The driver needs a verified, unexpired driving licence and police clearance from HR (the `StaffClearanceRules` gate, ENG rules), otherwise the request is refused with `CLEARANCE_REQUIRED`. Seating a student on a route re-checks the driver's clearances and refuses while one has lapsed. The migration `AddVehicleDriver` adds the column. Fees sync and the Angular screens are not built yet.
- **Edit a vehicle with its driver and conductor.** `PUT /api/Transport/vehicles/{id}` (Edit right) changes the plate, seats, expiry dates, driver and conductor in one save, and `POST /api/Transport/vehicles` takes an optional driver and conductor too. A driver or conductor who is new to the vehicle needs the HR clearances of the driver gate; a refusal is `CLEARANCE_REQUIRED` with the `field` (`DriverId` or `ConductorId`), and nothing is saved. Leaving either out of an edit removes them. The vehicle keeps its campus, and its seats cannot drop below the ones students hold: the check and a new seat take the same row lock. The vehicle list returns the ids and names of both. In the app a vehicle has its own page (`/transport/vehicles/new` and `/transport/vehicles/{id}/edit`) with the vehicle, its documents, the driver and the conductor. Forms share `shared/components/entity-form`: `app-form-dialog` for a small form, `app-form-page` with `app-form-section` for a longer one, and a guard that asks before typed changes are lost.
- **Route delay alerts** (EDP-71 step 4). `transport.RouteDelays` records a delay on a route (1 to 240 minutes, optional reason). `POST /api/Transport/routes/{id}/delays` (Create right) saves it and queues one in-app message and, where the guardian has an email address, one email to each guardian with academic notices of a student with an open seat on the route, in the school's language. The notice names the route and the minutes, never a student. The migration `AddRouteDelays` adds row-level security and the tenant trigger.
- **Boarding and drop-off log** (EDP-71 step 5). `transport.StudentBoardingEvents` records that a student with an open seat got on (`Boarded`) or off (`Dropped`) a route, with the seat it was logged against and the time (kind in the `BoardingKinds` lookup table). `POST /api/Transport/routes/{id}/boardings` logs one (Create right, campus check) and `GET /api/Transport/routes/{id}/boardings?date=` lists a UTC day, oldest first (View right). The migration `AddStudentBoardingEvents` adds row-level security and the tenant trigger. A duplicate refusal for the same seat and day, parent notices and the conductor screen are not built yet.
- **Route change approval** (EDP-90). Creating or renaming a route, adding a stop (with its fee) and putting a vehicle on it apply at once, and the route then waits for approval. `POST /api/Transport/routes/{id}/approve` needs the Approve right on Transport for the route's campus; whoever made a waiting change is refused, and the approval must name the change number the approver saw. Routes that existed before are not waiting.
- **Hostel out-passes** (EDP-72, EDP-89, Hostel paid module, campus-scoped). `hostel.HostelOutPasses` holds a boarder's pass with the guardian who collects them, the consent recorded and by whom, and the return. A pass is requested only when the guardian's link allows collecting the student (`CanCollectStudent`, refused otherwise), and authorized only after the consent and a fresh check of that right (fail closed). Authorizing queues an in-app notice to the guardian in the school's language, with no student name. Passes are never hard-deleted; the change audit records each write. Served by `GET/POST /api/Hostel/outpasses` and `POST /api/Hostel/outpasses/{id}/authorize` and `/return`. Retention and the staff screen are still to come (EDP-89). The daily retention purge (`HostelOutPassRetentionJob`, `HostelOutPassRetention:RetentionMonths`, default 12) deletes a boarder's passes 12 months after they leave the school, never while they are enrolled (ADR-028). Refused attempts are recorded as `HostelOutPassRefused` security events (ADR-028 and SEC-LOG-03), and the change audit hides the reason text.
- **MCP server for AI clients** (EDP-100, built). A Model Context Protocol endpoint at `/api/mcp`, off by default, with personal access tokens: [ADR-029](Education%20Portal%20Full%20Stack%20App/docs/decisions/ADR-029-MCP-Server-Auth-And-Tool-Catalog.md) and the [v1 tool catalog](Education%20Portal%20Full%20Stack%20App/docs/specs/mcp-v1-tool-catalog.md). To connect a client, see [Connect an AI tool (MCP)](Education%20Portal%20Full%20Stack%20App/docs/mcp-client-setup.md).
- **Hostel buildings and rooms** (EDP-72 slice 1, Hostel paid module, campus-scoped). `hostel.HostelBuildings` (a name unique per campus, a gender policy stored as a value) and `hostel.HostelRooms` (a room number unique per building, a bed capacity of at least one; the campus is the building's). `/api/Hostel/buildings` and `/api/Hostel/rooms` list and add them (View and Create rights on the Hostel module, campus checks through `ICampusAccess`), served by `HostelController`. The migration `AddHostelBuildingsAndRooms` adds row-level security and the tenant trigger to both tables. The minor-data parts (gender matching against students, out-passes with guardian collection) are not built: the Pre-Dev Privacy Review for minor data has not been done. Bed allocation (EDP-72 slice 2): `hostel.HostelBedAllocations` holds one row per bed a student holds, with a filtered unique index so a student has at most one open bed. `/api/Hostel/allocations` lists beds and gives a student a bed (the room needs a free bed, the student must be active and enrolled on the room's campus); `/api/Hostel/students/{studentId}/transfer` closes the old bed and opens one in another room in one transaction. Withdrawing a student (`ChangeStudentStatus`) closes the open bed on the effective date. Wardens (`hostel.HostelBuildingWardens`): `/api/Hostel/buildings/{id}/wardens` names a staff member with a verified police clearance (EDP-53) as warden. The migration `AddHostelBedsAndWardens` adds row-level security and the tenant trigger to both new tables. The nightly roll call (EDP-72): `hostel.HostelRollCallEntries` holds one mark per open bed per day (a unique index on school, bed and date). `GET /api/Hostel/rooms/{id}/roll-call` lists the room's open beds with today's mark, and `POST /api/Hostel/rooms/{id}/roll-call` records the day's marks once, with the Hostel module and the Create right on the room's campus. The migration `AddHostelRollCall` adds row-level security and the tenant trigger. Not built: the Fees fee-head sync (the Fees API exists, but the hostel charge tiers are not decided), the Angular screens, and the Edit and Delete use cases for buildings and rooms.
- Student data is treated with the most care: personal fields are labelled by data class, never logged, and only ever synthetic in development and tests ([student-data-privacy skill](docs/ai/secure-compliance/student-data-privacy/SKILL.md)).

### Secrets

Secrets go through one cloud-agnostic layer ([ADR-006](Education%20Portal%20Full%20Stack%20App/docs/decisions/ADR-006-Cloud-Agnostic-Secrets.md)). Code uses logical keys only: `platform/{name}` through `ISecretProvider`, and the current school's `tenants/{schoolId}/{name}` through `ITenantSecretProvider`, which takes the school from the request's host. Values are cached in memory for 10 minutes, transient failures are retried, and values are never stored in the database, logged or put in exception messages. A `secrets` health check is added when a store is configured.

**Local Vault.** `aspire run` starts the `vault` container, generates its root token (kept in the AppHost's user-secrets as `Parameters:vault-dev-token`) and gives the API `Secrets__Provider=HashiCorp`, the address and the token. Dev mode keeps data in memory, so seed it after the container starts for the first time or is recreated. From `Education Portal Full Stack App`, with the app running:

```bash
./scripts/vault-seed.sh      # macOS, Linux, Git Bash
./scripts/vault-seed.ps1     # Windows PowerShell
```

The scripts read the token from the AppHost's user-secrets (or `VAULT_TOKEN`) and write placeholder values to `platform/sample-api-key`, `tenants/1/sms-api-key` and `tenants/2/sms-api-key`. To browse Vault, open `http://localhost:8200` and sign in with that token. `platform/db-connection` is not seeded locally because Aspire already provides the database; when the store has it, it wins over other configuration.

**Switching store.** Set these settings (as environment variables, for example `Secrets__Provider`) on the deployed app. Nothing else changes:

| `Secrets:Provider` | Also set | Identity |
|---|---|---|
| `HashiCorp` | `Secrets:HashiCorp:Address`, `MountPoint` (default `secret`, KV v2), `AuthMethod` = `Token` (`Secrets__HashiCorp__Token`) or `AppRole` (`Secrets__HashiCorp__RoleId`, `Secrets__HashiCorp__SecretId`) | Token or AppRole, from environment variables or user-secrets only |
| `AzureKeyVault` | `Secrets:AzureKeyVault:VaultUri` | `DefaultAzureCredential` (managed identity) |
| `Aws` | `Secrets:Aws:Region` | Default credential chain (IAM role) |
| `Gcp` | `Secrets:Gcp:ProjectId` | Application default credentials |

`Secrets:CacheTtlMinutes` (1 to 1440, default 10) sets the cache time. With `Secrets:Provider` empty the app runs on normal configuration and any secret use fails with a clear message. Missing settings for the chosen store stop startup with a message naming the missing key.

### Observability

The API sends OpenTelemetry logs, metrics and traces over OTLP to one endpoint, `Observability:OtlpEndpoint` ([ADR-007](Education%20Portal%20Full%20Stack%20App/docs/decisions/ADR-007-OpenTelemetry-Observability.md)), so the backend can change by configuration alone. Locally that is the `otel-collector` container, which forwards metrics to Prometheus, logs to Loki, traces to Jaeger and a copy of everything to the Aspire dashboard. Grafana (`http://localhost:13000`) links a trace to its logs and back by trace id, and its **Education Portal overview** dashboard shows request rate, error rate, p95 latency, the slowest endpoints and the vault cache hit ratio. Every request span and log line carries `tenant.id` (the SchoolId); EF Core and PostgreSQL calls show up in the traces. How to start it, the walkthrough, what must never be recorded and how to add a span or metric are in [docs/observability.md](Education%20Portal%20Full%20Stack%20App/docs/observability.md). `ServiceDefaults` adds resilience and service discovery to `HttpClient` and maps the health endpoints `/health` and `/alive` (Development only). Security-relevant actions, such as sign-ins, role and module changes and cross-tenant attempts, will also write audit events.

### Tests

| Project | What it covers | Needs |
|---|---|---|
| `tests/Infrastructure.IntegrationTests` | EF Core configuration, Identity, data, secrets and observability wiring against the real provider | Docker |
| `tests/Application.FunctionalTests` | Use cases end to end through the API (validators, handlers, rules, tenancy, modules, rights), against a real PostgreSQL started by `tests/TestAppHost`. Respawn clears the data between tests. Also the architecture guard for tenant-owned entities. | Docker |
| `tests/Web.AcceptanceTests` | Browser tests written as Reqnroll `.feature` files and run by Playwright against the whole app started by the AppHost | Docker and the Playwright browsers |
| `src/Web/ClientApp` | Angular integration specs with Vitest (real components and services, with the HTTP boundary stubbed by `HttpTestingController`); no unit specs (project rule, 2026-11-23) | Node.js |

Every new use case gets functional tests proving that an unauthenticated call gets 401, another school 404, another campus 404, a switched-off module 403 and a missing role right 403.

## Technology flows

One diagram per technology or major flow, drawn from the code. The end-to-end picture is the [architecture flow diagram](#architecture-flow-diagram); the runtime picture, the layers, the request path (controllers and request rules) and the tenant checks are in the [architecture overview](#architecture-overview); this section adds the rest. Each diagram names the file that implements it.

### Aspire orchestration flow

`src/AppHost/Program.cs` and `src/AppHost/ObservabilityStack.cs`. In run mode (F5 or `aspire run`) the AppHost starts the containers first and the API only once its dependencies are healthy. In publish mode only the API and the database are described, for Azure Container Apps. The API is added from its project path (`AddDotnetProject(..., "../Web/Web.csproj")`, the non-obsolete form of `AddProject<Projects.Web>`), so the AppHost builds without the obsolete API warning.

```mermaid
flowchart TB
    start(["aspire run / F5 on AppHost"]) --> mode{"Run mode?"}
    mode -- "no (publish)" --> publish["aca-env: Azure Container Apps<br/>Azure Database for PostgreSQL<br/>webapi container"]
    mode -- yes --> db[("dbserver: PostgreSQL container<br/>persistent, EducationPortalDb")]
    mode -- yes --> token["vault-dev-token parameter<br/>generated once, kept in user-secrets"]
    token --> vault[("vault: hashicorp/vault 2.2.1<br/>dev mode, port 8200")]
    mode -- yes --> obs["AddObservabilityStack:<br/>prometheus, loki, jaeger, grafana, otel-collector"]
    db -->|"WaitFor + ConnectionStrings__EducationPortalMigrations + Database__RuntimePassword"| api["webapi: ASP.NET Core API"]
    vault -->|"WaitFor + Secrets__Provider=HashiCorp, address, token"| api
    obs -.->|"Observability__OtlpEndpoint, no WaitFor"| api
    api -->|"WaitFor + service reference"| fe["webfrontend: npm start (ng serve)"]
```

The API does not wait for the Collector on purpose: the app must run when telemetry is down, and export retries in the background.

### ASP.NET Core middleware pipeline

`src/Web/Program.cs`. Every request passes these steps in this order before an endpoint runs.

```mermaid
flowchart TB
    req(["HTTP request"]) --> hsts["HSTS (not in Development)<br/>HTTPS redirection"]
    hsts --> exc["Exception handler<br/>ProblemDetailsExceptionHandler"]
    exc --> headers["Security headers"]
    headers --> tenant["UseTenantResolution<br/>host to school, unknown host = 404"]
    tenant --> tel["UseTenantTelemetry<br/>tenant.id on span and log scope"]
    tel --> rate["Rate limiter"]
    rate --> files["Static files (Angular build)"]
    files --> gate["UseMcpRequestGate, /api/mcp only<br/>method, origin, platform switch, body size"]
    gate --> authn["Authentication (Identity cookie, or the<br/>access token on /api/mcp)"]
    authn --> session["UseTenantSessionCheck<br/>cookie school must equal host school"]
    session --> loc["UseTenantRequestLocalization<br/>culture from the school's languages<br/>and the user's saved language"]
    loc --> xsrf["Antiforgery token cookie"]
    xsrf --> authz["Authorization"]
    authz --> mcpgate["UseMcpAccessGate, /api/mcp only<br/>school switches and call limits"]
    mcpgate --> anti["Antiforgery validation"]
    anti --> ep["Endpoints: /api/*, /health, /alive,<br/>/openapi and /scalar in Development,<br/>fallback to index.html"]
```

### Tenant resolution flow

`src/Web/Infrastructure/TenantResolution.cs` and `src/Infrastructure/Identity/TenantResolver.cs`. The school always comes from the host, never from the body, query string or a header.

```mermaid
sequenceDiagram
    autonumber
    participant B as Browser (demo.localhost)
    participant M as TenantResolution middleware
    participant R as TenantResolver
    participant Db as PostgreSQL (Schools)
    participant T as CurrentTenant
    participant S as TenantSessionCheck
    B->>M: GET /api/... Host: demo.localhost
    alt path is /health or /alive
        M-->>B: passes through without a tenant
    else any other path
        M->>R: ResolveAsync(host)
        R->>Db: lower-case host, trailing dot removed,<br/>Domain = host AND IsActive
        Db-->>R: SchoolId, TenantId, IsMaster (or nothing)
        alt no active school for the host
            R-->>M: null
            M-->>B: 404, nothing else
        else school found
            R-->>M: ResolvedTenant
            M->>T: Set(tenant)
            M->>S: next middlewares
            opt signed in and SchoolId claim differs from the host's school
                S->>S: TenantMismatch audit event, request treated as anonymous
            end
            opt signed in on the master host, session still matches the master
                S->>T: GrantMasterBypass (only here, after the session check)
                S->>S: MasterTenantAccess audit event for each /api call
            end
        end
    end
```

### Sign-in flow (ASP.NET Core Identity)

`src/Web/Controllers/UsersController.cs`, the `SignIn` use case in `src/Application/Users`, `src/Infrastructure/Identity/IdentityService.cs` and `ApplicationUserClaimsPrincipalFactory.cs`.

The identifier is an email (it contains `@`) or an E.164 phone. `IdentityService.FindSignInAccountAsync` looks the phone up among the school's people, and then checks the password of the account linked to that person.

**Forgotten password (EDP-51).** `POST /api/Users/password-reset` takes the same identifier, finds the account of this school (`IdentityService.FindPasswordResetAccountAsync`) and emails a single-use link to `/reset-password#userId=…&token=…` on the address the request came to (`IRequestOrigin`). It always answers `202`, so the response never shows whether an account exists. The link is valid for 30 minutes (`DataProtectionTokenProviderOptions`), and changing the password ends it and every session. `POST /api/Users/password-reset/complete` checks the token and the password policy, then sets the new password. Both are anonymous, rate limited and antiforgery protected, and both are audited (`PasswordResetRequested`, `PasswordReset`). The emailed text is English for now.

```mermaid
sequenceDiagram
    autonumber
    participant UI as Angular AuthService
    participant E as POST /api/Users/login
    participant H as SignInCommandHandler
    participant I as IdentityService
    participant SM as Identity SignInManager
    participant A as SecurityAuditLog
    UI->>E: email, password (rate limited per address)
    E->>H: CheckAsync(SignInCommand), then Handle(SignInCommand)
    H->>H: SchoolId from the host (CurrentTenant)
    H->>I: PasswordSignInAsync(schoolId, hostIsMaster, email, password)
    alt no user, or user belongs to another school<br/>(unless it is a school without a domain on the master domain)
        I-->>H: Failed or WrongSchool
    else user of this school
        I->>SM: PasswordSignInAsync(lockoutOnFailure: true)
        SM-->>I: Succeeded, LockedOut, NotAllowed or Failed
    else user of a school without a domain, on the master domain
        I->>SM: CheckPasswordSignInAsync, then SignInWithClaimsAsync<br/>(hosted_on_master claim)
        SM-->>I: Succeeded, LockedOut, NotAllowed or Failed, with the hosted school's id
    end
    H->>A: SignInSucceeded, SignInFailed, SignInLockedOut or TenantMismatch
    alt succeeded
        SM-->>UI: host-only session cookie with the SchoolId claim<br/>(15 min sliding, 12 h absolute)
        E-->>UI: 200 with the school's enabled modules<br/>(a hosted school's own, not the master's)
        UI->>E: GET /api/Users/me
        E-->>UI: current user (with mustChangePassword) and a fresh antiforgery token
        opt account still has its one-time password
            UI->>E: /change-password page: POST /api/Users/me/password
            E-->>UI: 204, other sessions ended, this cookie renewed (the hosted_on_master claim kept), block lifted
        end
    else any failure
        E-->>UI: 401 "Invalid email or password." (same message for every failure)
    end
```

Ending sessions outside the sign-in (EDP-54): when the principal completes a staff exit, `IdentityService.RevokeSessionsOfPersonAsync` rotates the person's security stamp, so their signed-in cookies stop working on the next request. It runs before the exit is saved, so a failure leaves the exit open. A person with no account is skipped.

### Authorization and module check flow

`src/Application/Common/Security/RequestRules.cs`, `RequestAuthorizer.cs` and `src/Application/Modules/Common/ModuleAccess.cs`. This is the authorization step of the [request rules](#how-a-request-flows), driven by the `[Authorize]` attribute on each request type.

```mermaid
flowchart TB
    start(["Request type from a controller action"]) --> has{"Has [Authorize]?"}
    has -- no --> next["Next check (validation)"]
    has -- yes --> user{"Signed-in user?"}
    user -- no --> e401["401"]
    user -- yes --> otp{"One-time password not yet replaced<br/>and request not marked<br/>AllowWhilePasswordChangeRequired?"}
    otp -- yes --> e403p["403 PASSWORD_CHANGE_REQUIRED"]
    otp -- no --> master{"MasterTenant use case<br/>on a school's domain?"}
    master -- yes --> e403a["403"]
    master -- no --> mod{"Module named and<br/>host is not the master?"}
    mod -- no --> roles
    mod -- yes --> enabled{"Module enabled for the school?<br/>IsActive AND (IsCore<br/>OR school switch on)"}
    enabled -- no --> e403b["403"]
    enabled -- yes --> roles{"Roles required and<br/>user has none of them?"}
    roles -- yes --> e403c["403"]
    roles -- no --> policy{"Policy required and<br/>not satisfied?"}
    policy -- yes --> e403d["403"]
    policy -- no --> rights{"Right named on the request and user is not<br/>an administrator and not the master tenant?"}
    rights -- no --> next
    rights -- yes --> hasRight{"A school role of the user gives<br/>the right (View, Create, Edit, Delete)<br/>in the module?"}
    hasRight -- no --> e403e["403"]
    hasRight -- yes --> family{"Student or parent account, and the use case<br/>is not under Parents or StudentPortal?"}
    family -- yes --> e403f["403"]
    family -- no --> next
```

A student or parent account holds View rights so that its own portal works, so `FamilyAccountRule` keeps those accounts out of every other use case that names a right.

Role rights are checked here ([ADR-018](Education%20Portal%20Full%20Stack%20App/docs/decisions/ADR-018-Role-Rights-Checking.md)). Campus checks run in the use case, through `ICampusAccess`, because they need the record's campus.

### EF Core and PostgreSQL flow

`src/Infrastructure/Data/ApplicationDbContext.cs`, `Data/Interceptors/`, `Data/DatabaseSchemas.cs` (one PostgreSQL schema per feature), `Data/DatabaseStartup.cs` (migrations at start-up in Development) and `Data/DevelopmentDataSeeder.cs`.

```mermaid
flowchart TB
    subgraph read["Reading"]
        guid["Request Guid id"] --> resolve["Handler resolves Guid PublicId<br/>to the int Id (ResolveIdAsync)"]
        resolve --> q
        q["Use case LINQ query on IApplicationDbContext"] --> filters["Global query filters<br/>TenantId and SchoolId = host's (master session sees all)<br/>IsDeleted = false"]
        filters --> npgsqlR["Npgsql: SQL to PostgreSQL<br/>(traced as Npgsql spans)"]
        session["TenantSessionInterceptor<br/>sets app.tenant_id and app.tenant_bypass<br/>on every physical connection"] -.-> npgsqlR
    end
    subgraph write["Saving"]
        s["Use case SaveChangesAsync"] --> audit["AuditableEntityInterceptor<br/>Created, CreatedBy, LastModified, LastModifiedBy"]
        audit --> changes["ChangeAuditInterceptor<br/>adds a ChangeAuditEntry with old and new values<br/>for each changed commercial row"]
        changes --> npgsqlW["Npgsql: INSERT / UPDATE in one transaction"]
    end
    npgsqlR --> pg[("PostgreSQL<br/>EducationPortalDb<br/>row-level security: policy TenantIsolation,<br/>trigger TenantFromSchool")]
    npgsqlW --> pg
    init["Development start-up:<br/>apply migrations, import locations, seed (nothing dropped)"] --> pg
```

Every `ITenantOwned` entity gets a `TenantId` column (a foreign key to `Tenants`, filled from its school by the trigger), the tenant and school query filter, and a row-level security policy in the same migration (`TenantRowLevelSecurity`, [ADR-026](Education%20Portal%20Full%20Stack%20App/docs/decisions/ADR-026-Row-Level-Security-And-Tenant-Column.md)). The exemptions are `ApplicationUser` (sign-in must find the user before a tenant is known) and `ChangeAuditEntry` (its school is nullable), each named with its reason in `TenantIsolationModelTests`. Tests prove that another tenant reads and writes nothing, including at database level with a non-superuser role (`TenantRowLevelSecurityTests`). A new tenant-owned entity follows AGENTS.md section 2.

### Secrets flow

`src/Infrastructure/Secrets/` ([ADR-006](Education%20Portal%20Full%20Stack%20App/docs/decisions/ADR-006-Cloud-Agnostic-Secrets.md)). Platform secrets such as the database connection are read once at start-up; everything else goes through a decorated provider at run time.

```mermaid
flowchart TB
    subgraph startup["At start-up (AddPlatformSecretsAsync)"]
        cfg["Secrets:Provider and its settings<br/>(validated, missing key stops start-up)"] --> load["Read platform/db-connection<br/>through the resilient store"]
        load --> mem["In-memory configuration<br/>wins over the Aspire connection string"]
    end
    subgraph runtime["At run time"]
        code["Use case"] --> tsp["ITenantSecretProvider<br/>adds tenants/{schoolId}/ from the host"]
        code --> isp["ISecretProvider<br/>platform/{name}"]
        tsp --> isp
        isp --> inst["InstrumentedSecretProvider<br/>span and metrics, never the value"]
        inst --> cache["CachedSecretProvider<br/>memory cache, 10 min default"]
        cache -->|"cache miss"| res["ResilientSecretProvider<br/>Polly retries"]
    end
    load --> store
    res --> store{"Secrets:Provider"}
    store --> hv[("HashiCorp Vault<br/>VaultSharp, KV v2")]
    store --> akv[("Azure Key Vault")]
    store --> aws[("AWS Secrets Manager")]
    store --> gcp[("Google Secret Manager")]
    store -->|"empty"| none["NotConfiguredSecretProvider<br/>clear error on use"]
```

### Observability flow (OpenTelemetry)

`src/Infrastructure/Observability/`, `src/AppHost/ObservabilityStack.cs` and `src/AppHost/observability/` ([ADR-007](Education%20Portal%20Full%20Stack%20App/docs/decisions/ADR-007-OpenTelemetry-Observability.md)).

```mermaid
flowchart LR
    subgraph api["webapi"]
        aspnet["ASP.NET Core<br/>requests"]
        http["HttpClient"]
        npg["Npgsql<br/>(EF Core queries)"]
        rt["Runtime metrics"]
        own["App sources and meters<br/>(TelemetryNames, secrets)"]
        logs["ILogger logs"]
    end
    api -->|"OTLP gRPC<br/>Observability:OtlpEndpoint<br/>tenant.id on spans and logs"| col["otel-collector 0.165.0<br/>memory_limiter, batch"]
    col -->|"metrics, OTLP HTTP"| prom[("Prometheus v3.16.0")]
    col -->|"logs, OTLP HTTP"| loki[("Loki 3.7.9")]
    col -->|"traces, OTLP"| jaeger[("Jaeger 2.20.0")]
    col -->|"everything"| dash["Aspire dashboard"]
    grafana["Grafana 13.3.1<br/>Education Portal overview"] --> prom
    grafana --> loki
    grafana --> jaeger
```

Traces are sampled at 100% in Development and 10% elsewhere. Jaeger stays on 2.20.0 because later versions removed the API that Grafana's Jaeger data source uses.

### Localization flow

`src/Web/Infrastructure/TenantRequestLocalization.cs` ([ADR-005](Education%20Portal%20Full%20Stack%20App/docs/decisions/ADR-005-Localization-Per-Country.md)).

```mermaid
flowchart TB
    req(["Request, after tenant resolution<br/>and authentication"]) --> langs["School's languages<br/>from its country (none = English only)"]
    langs --> saved{"Signed in, and the account's<br/>saved language (locale claim)<br/>in the school's languages?"}
    saved -- yes --> pick
    saved -- no --> cookie{"__Host-Culture cookie<br/>in the school's languages?"}
    cookie -- yes --> pick["Use it"]
    cookie -- no --> accept{"Accept-Language<br/>in the school's languages?"}
    accept -- yes --> pick
    accept -- no --> def["Country's default language"]
    def --> pick
    pick --> culture["Culture = language + country, e.g. ur-PK<br/>server messages from .resx in src/Web/Resources"]
```

- **The language follows the user.** Changing the language while signed in also saves it on the account (`AspNetUsers.PreferredLanguage`), so it applies on every device after sign-in; when it differs, sign-in loads the next page afresh in that language, once. Before sign-in, the browser's cookie and languages decide.
- **Time zones.** Dates are stored and sent as UTC. The Angular app sends the device's IANA time zone in an `X-Time-Zone` header with every request to its own server (`timeZoneInterceptor`, and `main.ts` for the first call). `IRequestTimeZone` gives handlers that zone, else the school's country zone, else UTC, for anything the server turns into text or a calendar day. `GET /api/Localization` returns it as `userTimeZone`, and screens show dates in it.

### Angular start-up flow

`src/Web/ClientApp/src/main.ts`, `app/app.config.ts` and `app/core/`.

```mermaid
sequenceDiagram
    autonumber
    participant Br as Browser
    participant Main as main.ts
    participant Api as webapi
    participant App as Angular app
    Br->>Main: load index.html and main.js
    Main->>Api: GET /api/Localization (which language?)<br/>X-Time-Zone: device time zone
    Api-->>Main: language for this school and visitor,<br/>school and user time zones
    Main->>Main: load /i18n/messages.{lang}.json,<br/>loadTranslations, set html lang and dir
    Main->>App: import App and bootstrapApplication (zoneless)
    par app initializer
        App->>Api: BrandingService: GET /api/Branding
        Api-->>App: name, colours, logo and favicon of this host's school
    and
        App->>Api: AuthService: GET /api/Users/me
        Api-->>App: user and antiforgery token, or 401
    end
    App->>Br: first screen in the school's theme<br/>(login page when not signed in)
    Note over App,Api: Later requests send the session cookie (sessionInterceptor),<br/>X-XSRF-TOKEN on unsafe methods (antiforgeryInterceptor)<br/>and X-Time-Zone (timeZoneInterceptor)
```

### NSwag API client generation flow

`src/Web/ClientApp/nswag.json` and `package.json`. The client is generated, never edited by hand and not committed.

```mermaid
flowchart LR
    build["dotnet build src/Web"] --> doc["src/Web/openapi/v1.json<br/>(OpenAPI document)"]
    doc --> gen["npm run generate-api<br/>(runs before npm start and npm run build)"]
    gen --> client["src/app/web-api-client.ts<br/>one service per controller,<br/>e.g. UsersClient, SchoolsClient"]
    client --> comp["Angular components and services"]
```

### Subscription lifecycle job flow

`src/Web/Jobs/SubscriptionLifecycleJob.cs` and `src/Application/Subscriptions/Lifecycle/SubscriptionLifecycle.cs` ([ADR-015](Education%20Portal%20Full%20Stack%20App/docs/decisions/ADR-015-Subscription-Lifecycle-Job.md)).

```mermaid
flowchart TB
    cron(["Quartz cron, UTC<br/>SubscriptionLifecycle:Schedule"]) --> scope["New DI scope<br/>master tenant (TenantId and SchoolId) set on it,<br/>master bypass granted for this run only"]
    scope --> trials["1. Trial past TrialEndDate → PastDue"]
    trials --> invoices["2. Open invoice past DueDate → OverdueSince<br/>its Active subscription → PastDue"]
    invoices --> ended["3. Active past EndDate → PastDue"]
    ended --> suspend["4. PastDue + GracePeriodDays (default 30) passed → Suspended<br/>modules suspended, data kept"]
    suspend --> remind["5. Trial or Active ending soon →<br/>RenewalReminder for the nearest ReminderDays"]
    remind --> save[("One SaveChanges<br/>nothing saved on error")]
    save --> after["Drop cached entitlements of changed schools<br/>audit as system:subscription-lifecycle"]
```

- The job runs as the master tenant, so the same row-level security and query filters apply to it as to a signed-in master session; it reads across schools only through that explicit master set-up.
- Each rule checks the state first, so a second run on the same day, or a run on another API instance, changes nothing.
- Tests switch the schedule off (`SubscriptionLifecycle:Enabled` false) and call `SubscriptionLifecycleJob.RunAsMasterAsync` with a chosen time.

The outbox job (`src/Web/Jobs/OutboxDispatchJob.cs`, every minute) follows the same pattern: its own master-tenant scope, idempotent rules, and it first queues the renewal reminders from this job's `RenewalReminder` rows (`QueueRenewalRemindersCommandHandler`) the staff clearance expiry alerts (`QueueStaffClearanceAlertsCommandHandler`, EDP-53) and the provisional admission deadline reminders (`QueueProvisionalDeadlineRemindersCommandHandler`, EDP-29, in-app, once per child and deadline), then dispatches the outbox (`DispatchOutboxCommandHandler`). See the [outgoing email flow](#outgoing-email-outbox-flow).

A second daily job, `StaffClearanceAlertJob` (EDP-53, `src/Web/Jobs/StaffClearanceAlertJob.cs`), runs at 01:30 UTC in its own master-tenant scope. It queues one `StaffClearanceAlert` for each verified clearance expiring within 30 days, once per expiry date, and does not send anything yet. Like the lifecycle job, it is idempotent.

The club achievement retention job (EDP-62, `src/Web/Jobs/StudentAchievementRetentionJob.cs`, `StudentAchievementRetention:Schedule`, 02:30 UTC) runs in its own master-tenant scope. It deletes the student achievements whose date falls in a closed academic year that ended more than `RetentionYears` (default 5) ago, and keeps everything else. It is idempotent, like the other jobs.

The fee posting job (EDP-46, `src/Web/Jobs/FeePostingJob.cs`, every five minutes, `FeePosting:Enabled`) runs in its own master-tenant scope. It first gives the standard chart of accounts to any active school that has the Accounting module and no account yet (EDP-44). A posting that has failed 10 times is no longer tried by the job; the retry on the posting queue still posts it. It takes up to 200 queued `FeePostings` (the fees outbox, written by bulk billing in the same save as each invoice) and posts each invoice's net amount as one balanced journal entry: debit `1201 Student fees receivable`, credit `4101 Tuition fee income`, dated the run's UTC day, with the source `Fees`. The entry and the posting's link are saved together, so a fee is posted once; a school without those accounts keeps its posting failed with the reason until the chart is fixed. The same job then runs `PostFeeReceiptPostingsCommandHandler` (EDP-42): it takes up to 200 `FeeReceiptPostings`, the receipt outbox written by counter collection in the same save as each receipt, and posts each receipt once as a balanced cash receipt, debit `1101 Cash`, credit `1201 Student fees receivable`, voucher `CashReceipt`. A missing account keeps the receipt failed with the reason. Each reversed receipt is then reversed once in the ledger by `PostFeeReversalPostingsCommandHandler`, and the fee head income mapping (T-009.1) is not built, so every fee posts to 4101.

### Outgoing email outbox flow

Written by `POST /api/Broadcasts` in the same save as the message rows, and sent by `src/Web/Jobs/OutboxDispatchJob.cs` (`src/Application/Communication/`, `src/Infrastructure/Email/`).

```mermaid
flowchart TD
    broadcast(["POST /api/Broadcasts<br/>Parent communication, Create"]) --> rules["IRequestRules: sign-in, module, right"]
    rules --> audience["AudienceRecipients: accounts the audience reaches"]
    audience --> queue["OutboxMessage per account (InApp), and per account with an email address (Email)<br/>one save, status Queued"]
    cron(["Quartz, every minute<br/>OutboxDispatch:Enabled"]) --> scope["New DI scope as the master tenant<br/>master bypass for this run only"]
    scope --> renewals["Unsent renewal reminders and unsent staff clearance alerts become OutboxMessages (admins, InApp and Email)<br/>one save, each marked sent"]
    renewals --> due["Due messages: Queued or Retrying, NextAttemptAt passed, 50 at most"]
    due --> channel{"Channel?"}
    channel -- InApp --> inbox["Notification in the recipient's inbox, Sent"]
    channel -- Email --> address{"Email address of the account?"}
    address -- no --> dead["DeadLetter, NoEmailAddress"]
    address -- yes --> send["IEmailSender (SMTP, MailKit)"]
    send -- sent --> sent["Sent, SentAt"]
    send -- failed --> retry{"Attempt 3?"}
    retry -- no --> backoff["Retrying, next attempt after 2 or 4 minutes"]
    retry -- yes --> dead
    channel -- WhatsApp --> waPhone{"Phone number of the person?"}
    waPhone -- no --> dead
    waPhone -- yes --> wa["IWhatsAppSender (Cloud API, approved template)"]
    wa -- sent --> sentWa["Sent, DeliveredVia WhatsApp"]
    wa -- "throttled (429), or failed on attempt 3" --> sms
    wa -- "other failure" --> backoff
    channel -- Sms --> smsPhone{"Phone number of the person?"}
    smsPhone -- no --> dead
    smsPhone -- yes --> sms["ISmsSender (no provider yet: fails closed)"]
    sms -- sent --> sentSms["Sent, DeliveredVia Sms"]
    sms -- failed --> fallback["Notification in the inbox, Sent, DeliveredVia InApp"]
    dead --> retryApi(["POST /api/DeliveryLogs/{id}/retry<br/>Edit right"]) --> queued["Queued again, attempts reset"]
```

- A message is sent once per successful attempt and saved after each attempt. The error kept is the exception type (for example `InvalidOperationException` when no SMTP host is set), never its message, an address or a body.
- The log is append-only: nothing deletes an outbox row. Tests dispatch by calling `OutboxDispatchJob.RunAsMasterAsync` at a chosen time (`OutboxDispatch:Enabled` false).
- Renewal reminders are queued by the same job before the dispatch: each unsent `RenewalReminders` row becomes one email per school administrator with an address, in the school's country language (en, ar or ur; English otherwise), and the reminder is marked sent in the same save. The message key is the reminder, so a second run queues nothing new.
- WhatsApp and SMS (EDP-49, T-011.2): a WhatsApp message is sent as an approved template, looked up by the person's phone number when it is sent (the outbox never stores it). A throttled send fails over to SMS at once; any other failure is retried with the same backoff, and the last allowed attempt fails over to SMS. An SMS that cannot be sent falls back to the inbox. `DeliveredVia` records the channel that carried the message. No SMS provider is chosen yet, so SMS currently falls back to the inbox.
- The in-app channel writes a `Notification` for the recipient (the bell and `/api/Notifications`) and is sent at once, so it never fails. A broadcast reaches each account once in the inbox and, if it has an address, once by email. A renewal reminder does the same for each school administrator. The notification's source key keeps one row per message and recipient.
- Broadcasts add a localized footer in the school's language (`NotificationMessages` `BroadcastFooter`, en, ar or ur; English when the school has no country). The composer's title and body are unchanged and its body is limited to 1800 characters so the footer fits. Known gap: the account's email is looked up one account at a time.
- Known gaps for the next steps: broadcasts send their own text (no template), and the account's email is looked up one account at a time.

### Test flow

`tests/` and `src/Web/ClientApp`. `dotnet test` runs every .NET project; Docker must be running for the functional and acceptance tests.

```mermaid
flowchart TB
    run(["dotnet test"]) --> integ["Infrastructure.IntegrationTests<br/>NUnit, Shouldly, a real database"]
    run --> func["Application.FunctionalTests"]
    func --> tah["TestAppHost (Aspire.Hosting.Testing)<br/>starts a PostgreSQL container"]
    tah --> web["Web host creates the schema"]
    web --> cases["Use cases called from the controllers"]
    cases --> respawn["Respawn resets the data between tests"]
    run --> acc["Web.AcceptanceTests"]
    acc --> ah["AppHost starts the whole app"]
    ah --> pw["Reqnroll .feature steps drive<br/>Playwright browsers"]
    ng(["npx ng test --watch=false"]) --> vitest["Vitest + jsdom<br/>integration specs: components, services, translation coverage"]
```

### Compliance guards flow

`.githooks/pre-commit`, `.github/workflows/compliance-guards.yml`, `.github/workflows/compliance-sources-review.yml` and `.github/workflows/ai-review.yml`. The AI review runs three advisory lenses (security, tests, database) in parallel on every pull request from this repo; it comments only, never fails a pull request, and skips until the `ANTHROPIC_API_KEY` secret is set. The compliance guards run on every pull request, whatever branch it targets, and on pushes to `master`, `development` and `main`. Pull requests opened by Dependabot skip only the PR-description checklist checks (review questions, security and engineering checklists); every other check runs (SEC-CHG-05). The functional tests run in three shards side by side (`Functional tests (shard N)` jobs, each with its own PostgreSQL through Aspire); the filters are exhaustive, so a new test folder runs without any change to the workflow. Integration tests, the build and the audits run in the `Dependency audit, build and tests` job. The country-pack browser scenarios (`StudentAdmission`, `PeopleIdentity`, `MasterPortal`) and the layout checks (`LayoutSmoke`: no horizontal overflow at 360×800 and 1440×900 on the dashboard, add person and fee invoices pages, and plain clicks on the identity document list and the shortcuts menu) run in the `Acceptance tests (country packs and layout)` job against the whole app; the other features are not run in CI yet. The Angular specs (`ng test`) run in their own `Angular specs (ng test)` job beside them: it builds the API, generates the TypeScript client, and runs the specs on the Node version the Angular CLI needs, with the Node archive checksum verified. A run is green only when every job is green.

```mermaid
flowchart TB
    commit(["git commit"]) --> hook[".githooks/pre-commit<br/>compliance-guard.py --staged"]
    hook -->|"rule broken"| stop["Commit refused with the rule id"]
    hook -->|"clean"| pushed["Push and pull request"]
    pushed --> ci["Compliance guards workflow, every PR<br/>compliance-guard.py, sync-ai-wrappers.py --check,<br/>readme-guard.py, architecture-diagram-guard.py,<br/>review-checklist-guard.py"]
    pushed --> aireview["AI review workflow, every PR from this repo<br/>ai_review.py, one job per lens, advisory"]
    aireview -->|"comment only"| review
    ci -->|"red"| fix["Fix before merge"]
    ci -->|"green"| review["Human review, merge into development"]
    cron(["1st and 16th of each month"]) --> sources["Compliance sources review workflow<br/>checks every official source"]
    sources -->|"a source changed"| issue["compliance-review issue<br/>with a link to the upstream diff"]
```

## Development process

### Security and compliance rules

Every change, by a person or an AI assistant, follows [docs/ai/secure-compliance/SKILL.md](docs/ai/secure-compliance/SKILL.md), an overview that links to one skill per topic and one per standard (FedRAMP, GovRAMP, SOC 2, ISO 27001, OWASP, EU, PCI DSS), plus a checklist of the third-party reports and certificates to request from suppliers ([standard-third-party-assurance](docs/ai/secure-compliance/standard-third-party-assurance/SKILL.md)). Together they hold numbered rules (such as `SEC-AUTHZ-03`) mapped to FedRAMP 20x Class C (Moderate) / NIST SP 800-53, GovRAMP, SOC 2, ISO/IEC 27001:2022 and the OWASP Top 10, plus EU rules (GDPR and related law) and PCI DSS v4.0.1 rules for card payments (when fees are added). CI guards on every pull request enforce the rules that can be checked automatically. If a request would break a rule, stop and name the rule. The ones that shape everyday work:

- Every endpoint needs a signed-in user, and every use case request declares the module and right it needs, and its controller action runs the request rules (deny by default).
- The school comes only from the domain. A campus id from the route is always checked against the user.
- Records from another school or campus return 404; a switched-off module or missing right returns 403.
- No secrets and no real personal data in code, tests, logs, commits or pull requests. Test and demo data is synthetic.
- Never log personal data such as names, emails or grades; log ids instead.
- Every pull request fills in the security checklist from the pull request template.

The rules help the product support those frameworks' controls; they do not make it certified or authorized, so never describe it as compliant. Section 8 of the overview lists where the template code doesn't meet them yet (and `docs/ai/compliance-guard-baseline.json` allows only those); those gaps are being fixed in dedicated pull requests.

<!-- BEGIN GENERATED: compliance skills (docs/ai/sync-ai-wrappers.py) -->
#### Compliance skills and update checks

All compliance skills in the repository (generated from `docs/ai/secure-compliance/` and its `sources.json` by `docs/ai/sync-ai-wrappers.py`, so this list is always current). Every source is checked for updates on the 1st and 16th of each month by `.github/workflows/compliance-sources-review.yml`, which opens a `compliance-review` issue.

| Skill | Kind | Sources and versions tracked |
|---|---|---|
| [secure-compliance](docs/ai/secure-compliance/SKILL.md) | Overview | (rules only; see the standard skills) |
| [authentication](docs/ai/secure-compliance/authentication/SKILL.md) | Topic | SP 800-63-4 (Rev 4) |
| [authorization-tenant-isolation](docs/ai/secure-compliance/authorization-tenant-isolation/SKILL.md) | Topic | (rules only; see the standard skills) |
| [change-management](docs/ai/secure-compliance/change-management/SKILL.md) | Topic | (rules only; see the standard skills) |
| [configuration-environments](docs/ai/secure-compliance/configuration-environments/SKILL.md) | Topic | (rules only; see the standard skills) |
| [cryptography-secrets](docs/ai/secure-compliance/cryptography-secrets/SKILL.md) | Topic | (rules only; see the standard skills) |
| [dependencies-supply-chain](docs/ai/secure-compliance/dependencies-supply-chain/SKILL.md) | Topic | (rules only; see the standard skills) |
| [error-handling](docs/ai/secure-compliance/error-handling/SKILL.md) | Topic | (rules only; see the standard skills) |
| [input-validation](docs/ai/secure-compliance/input-validation/SKILL.md) | Topic | (rules only; see the standard skills) |
| [logging-audit](docs/ai/secure-compliance/logging-audit/SKILL.md) | Topic | OMB M-26-14 (22 May 2026), rescinds OMB M-21-31 (2021) |
| [security-testing](docs/ai/secure-compliance/security-testing/SKILL.md) | Topic | (rules only; see the standard skills) |
| [standard-eu](docs/ai/secure-compliance/standard-eu/SKILL.md) | Standard | Regulation (EU) 2016/679 and current EDPB guidelines<br>Regulation (EU) 2024/1689, as amended by the AI Omnibus (in force 27 July 2026)<br>Directive (EU) 2022/2555<br>Regulation (EU) 2024/2847 |
| [standard-fedramp-moderate](docs/ai/secure-compliance/standard-fedramp-moderate/SKILL.md) | Standard | SP 800-53 Rev 5.2.0 (released 27 Aug 2025; OSCAL catalog 5.2.0, last changed 2026-10-22)<br>FedRAMP Consolidated Rules 2026, version 2026.11.02.01 (20x Class C)<br>SP 800-63-4 (Rev 4)<br>OMB M-26-14 (22 May 2026), rescinds OMB M-21-31 (2021) |
| [standard-govramp](docs/ai/secure-compliance/standard-govramp/SKILL.md) | Standard | SP 800-53 Rev 5.2.0 (released 27 Aug 2025; OSCAL catalog 5.2.0, last changed 2026-10-22)<br>GovRAMP program and security baselines (NIST SP 800-53 Rev 5 based) |
| [standard-iso27001](docs/ai/secure-compliance/standard-iso27001/SKILL.md) | Standard | ISO/IEC 27001:2022 (with Amd 1:2024) |
| [standard-owasp-top10](docs/ai/secure-compliance/standard-owasp-top10/SKILL.md) | Standard | OWASP Top 10:2025 |
| [standard-pci-dss](docs/ai/secure-compliance/standard-pci-dss/SKILL.md) | Standard | PCI DSS v4.0.1 (June 2024); SAQ A v4.0.1 (January 2025 revision) |
| [standard-soc2](docs/ai/secure-compliance/standard-soc2/SKILL.md) | Standard | 2017 Trust Services Criteria with revised points of focus (2022) |
| [standard-third-party-assurance](docs/ai/secure-compliance/standard-third-party-assurance/SKILL.md) | Standard | Report to request; date and scope of the supplier's current report not recorded<br>Report to request; period of the supplier's current report not recorded<br>Certificate to request (only if qualified trust services are used)<br>PCI DSS v4.0.1 (June 2024); AoC to request, annual<br>Report to request; date of the supplier's latest test not recorded<br>Report to request; tested against ISO/IEC 30107-3:2023<br>Report to request; tested against ISO/IEC 30107-3:2023<br>Report to request; tested against ISO/IEC 30107-3:2023<br>ISO/IEC 27001:2022 (with Amd 1:2024); supplier certificate to request<br>ISO 22301:2019; a revision is at committee draft stage (not yet published)<br>ISO/IEC 27017:2015; a 2026 edition is reported in search results, not confirmed<br>ISO/IEC 27018:2019; a 2025 edition is reported in search results, not confirmed<br>ISO 31000:2018; not verified online<br>ISO 9001:2015; revision ISO 9001:2026 reported as published, not confirmed<br>ISO/IEC 29115:2013; amendment ISO/IEC 29115:2013/DAmd 1 at draft stage<br>ISO/IEC 29003:2018; not verified online |
| [student-data-privacy](docs/ai/secure-compliance/student-data-privacy/SKILL.md) | Topic | Regulation (EU) 2016/679 and current EDPB guidelines |
| [web-api-hardening](docs/ai/secure-compliance/web-api-hardening/SKILL.md) | Topic | (rules only; see the standard skills) |
<!-- END GENERATED: compliance skills -->

### Engineering rules

Every change also follows [docs/ai/engineering/SKILL.md](docs/ai/engineering/SKILL.md), an overview that links to one skill per topic, with numbered rules such as `ENG-EF-03`. Security and compliance rules win when the two disagree.

- **Design:** SOLID, KISS, DRY and YAGNI as strict rules, applied the way the ADRs already do (for example, handlers use `IApplicationDbContext` directly, no repository layer).
- **Code and process:** readable over clever, tests that describe behaviour, fail fast and loud, surgical changes, small PRs, a shared definition of done, bug fixes separate from refactoring, and dependencies treated as code you don't control.
- **Backend:** C# entities follow Microsoft's domain model guidance (private setters, guard clauses, value objects, `TimeProvider`; no domain events are dispatched, ADR-025), keys are `int` inside and `Guid` on the API, enums go over the API by name and into the database as explicit numbers with lookup tables, and EF Core follows Microsoft's performance and modelling docs (projections, no N+1, paging, async with cancellation, Fluent API, tenant query filters, migrations).
- **Frontend:** Angular follows the Angular team's best practices (standalone, signals, native control flow, Signal Forms) and Google's Material Design 3 through Angular Material, with WCAG 2.2 AA accessibility.
- **AI agents and swarms (including Ruflo):** human approval for high-stakes or irreversible actions, only the context a task needs, a failing test first as the target, small single-purpose tools, and strict validation, retries and fallbacks around anything an agent produces.

The PR template has an engineering checklist next to the security one, and the CI guard also blocks empty `catch` blocks, blocking on async code, `DateTime.Now`, enum members without an explicit number, enums stored as strings and `{id:int}` routes, new `NgModule`s and the old `*ngIf`/`*ngFor` syntax. Every skill names the official guidance it follows (Angular team, Angular Material, Material Design 3, Microsoft .NET and EF Core docs, the official `angular/skills` and `dotnet/skills` collections, Google engineering practices, OWASP), and the same twice-monthly check that watches the compliance standards opens an issue with a link to the exact upstream diff when one of them changes. Rules are never overwritten automatically; a reviewed PR applies each change.

<!-- BEGIN GENERATED: engineering skills (docs/ai/sync-ai-wrappers.py) -->
#### Engineering skills and update checks

All engineering skills in the repository (generated from `docs/ai/engineering/` and its `sources.json` by `docs/ai/sync-ai-wrappers.py`, so this list is always current). Every source is checked for updates on the 1st and 16th of each month by `.github/workflows/compliance-sources-review.yml`, which opens a `compliance-review` issue.

| Skill | Kind | Sources and versions tracked |
|---|---|---|
| [engineering-standards](docs/ai/engineering/SKILL.md) | Overview | (index; see the topic skills) |
| [ai-agents](docs/ai/engineering/ai-agents/SKILL.md) | Topic | OWASP GenAI LLM Top 10 2026 (published 2026-08-04)<br>AI RMF 1.0 (NIST AI 100-1) and Generative AI Profile (NIST AI 600-1)<br>github/awesome-copilot agent-safety instructions (main) |
| [angular-material-ui](docs/ai/engineering/angular-material-ui/SKILL.md) | Topic | Angular v22 guidelines (adev/src/context)<br>angular/skills, built 2026-11-16 from angular/angular 567ae3e<br>angular.dev best practices for Angular v22<br>Angular Material 22 (Material 3 theming with mat.theme and system tokens)<br>Material Design 3<br>WCAG 2.2 Level AA |
| [aspire-observability](docs/ai/engineering/aspire-observability/SKILL.md) | Topic | Aspire 13.6<br>OpenTelemetry .NET docs as read on 2026-11-22 |
| [code-quality-process](docs/ai/engineering/code-quality-process/SKILL.md) | Topic | C# 14 / .NET 10 coding conventions<br>dotnet/skills plugins/dotnet-test (main)<br>google/eng-practices (main) |
| [csharp-entities](docs/ai/engineering/csharp-entities/SKILL.md) | Topic | EF Core 10<br>.NET Microservices: Architecture for Containerized .NET Applications (current edition on Learn)<br>.NET design guidelines (current on Learn)<br>C# 14 / .NET 10 coding conventions |
| [design-principles](docs/ai/engineering/design-principles/SKILL.md) | Topic | .NET design guidelines (current on Learn)<br>Architect Modern Web Applications with ASP.NET Core and Azure (current edition on Learn) |
| [domain-modules-billing](docs/ai/engineering/domain-modules-billing/SKILL.md) | Topic | ADR-009 to ADR-021 as of 2026-11-22 |
| [efcore](docs/ai/engineering/efcore/SKILL.md) | Topic | EF Core 10<br>Npgsql.EntityFrameworkCore.PostgreSQL 10<br>dotnet/skills plugins/dotnet-data (main) |
| [identifiers-enums](docs/ai/engineering/identifiers-enums/SKILL.md) | Topic | EF Core 10<br>.NET design guidelines (current on Learn)<br>ASP.NET Core 10<br>Azure Architecture Center API design guidance (current on Learn) |
| [localization-i18n](docs/ai/engineering/localization-i18n/SKILL.md) | Topic | Microsoft Learn Globalization docs (current on Learn)<br>Engineering playbook (main)<br>.NET 10<br>ASP.NET Core 10<br>Angular v22 guide (adev/src/content/guide/i18n)<br>Article as read on 2026-11-12 |
| [postgres-queries](docs/ai/engineering/postgres-queries/SKILL.md) | Topic | PostgreSQL current (18)<br>Npgsql EF Core 10 |
| [testing](docs/ai/engineering/testing/SKILL.md) | Topic | NUnit 4<br>Playwright for .NET, docs as read on 2026-11-22<br>Reqnroll docs as read on 2026-11-22<br>Aspire 13.6 |
| [ticket-to-merge](docs/ai/engineering/ticket-to-merge/SKILL.md) | Topic | GitHub docs as read on 2026-11-22 |
| [user-documentation](docs/ai/engineering/user-documentation/SKILL.md) | Topic | Diataxis as read on 2026-11-22 |
<!-- END GENERATED: engineering skills -->

### AI delivery automation

The instructions for the AI agents that work the EDP board live in [docs/ai/automation](docs/ai/automation/README.md), as plain Markdown that any AI tool can read: planner, grooming, developer, pull request reviewer and security reviewer (both with fresh context), review solver and QA tester. An hourly [scheduled run](docs/ai/automation/scheduled-run.md) acts as the queen: it picks up every ticket in AI Grooming, builds those that do not overlap at the same time, and takes them through development, review and merge into `development`, and moves each ticket to QA as soon as its pull request is merged. It runs on the Claude plan and needs no API key. The CI review in [.github/workflows/ai-review.yml](.github/workflows/ai-review.yml) is optional and needs the `ANTHROPIC_API_KEY` repository secret with API credit.

### Roadmap

| Step | Scope | Status |
|---|---|---|
| 1. Baseline | Turn the template into the `EducationPortal` solution: Angular and PostgreSQL only, samples removed, build and tests green | Done (PR #1) |
| 2. Schools, campuses and permissions | Schools and their domains, module switches and subscriptions in the master portal, campuses, roles, staff accounts and campus assignment, plus tests that schools and campuses can't see each other's data | Built, with open items: multi-factor sign-in (AGENTS.md section 9) and production provisioning |
| 3. Academics | Students, teachers, parents, courses, enrolments, grades (several scored assessments per enrolment), timetable and academic calendar, all respecting modules and campuses | In progress: API and screens exist, more screens and tests to come |
| 4. Master overview and polish | Cross-school dashboard, demo data, smoke tests per role | Planned |

Out of scope for the MVP: card or gateway billing, microservices and database-per-school. Manual invoices and payments exist (ADR-013); fees, attendance and HR are not built.

### Campuses and pull requests

Work reaches the released code in three steps: `development`, then `staging`, then `main`. Each step only moves forward, and nobody commits straight to `staging` or `main`.

```mermaid
flowchart LR
    feature["Work branch<br/>named after the change"] -->|"pull request"| development["development<br/>integration branch"]
    development -->|"after QA"| staging["staging<br/>pre-release checks"]
    staging -->|"after checks pass"| main["main<br/>released work (default branch)"]
```

1. Start from the latest `development` and create a branch named after the change, in lower-case words joined by hyphens, for example `self-service-school-registration` or `fix-password-change-session`. Do not use generated names.
2. Build the change in layers (see [Adding a feature](#adding-a-feature)). One roadmap step is one reviewable pull request, or a few if the step is big.
3. Run the checks in the [definition of done](#definition-of-done), including updating this README for any change to technologies, flows, features, setup or configuration. The compliance guards also run in CI on every pull request, and the README guard fails a pull request that changes those without touching `README.md` (see `AGENTS.md` section 7, rule 8). The review checklist guard fails a pull request whose description does not answer and tick the six review questions (see `AGENTS.md` section 7, rule 9).
4. Open a pull request into `development`. Someone other than the author reviews and approves it. Changes to sign-in, permissions, tenant resolution, query filters, cryptography, logging and audit, or CI need the maintainer's review.
5. When `development` has passed QA, promote it to `staging`; when `staging` has passed its pre-release checks, promote it to `main`. Each promotion is a fast-forward or a reviewed merge, and a branch is deleted once its work is merged.

Record new or changed decisions in `AGENTS.md` in the same pull request, and write an ADR in `docs/decisions/` for security-relevant design decisions.

### Adding a feature

Work from the inside out. Using a `Courses` feature as the example:

1. **Domain:** add `src/Domain/Entities/Course.cs`, inheriting `BaseAuditableEntity` (which brings the `int Id` and the `Guid PublicId`). Give tenant-owned entities an `int SchoolId` and implement `ITenantOwned`, which turns on the tenant filter and the `TenantId` column. Campus-scoped rows also get a required `int CampusId`. Label personal data fields with their data class.
2. **Application:** add the use case by hand under `src/Application/Courses/`, copying an existing one such as `Academics/Commands/CreateCourse` (ADR-025 removed MediatR; the `ca-usecase` template was written for that design and is not used, not checked against the installed template). Put the request, its validator and the service class (a `...Handler` class with one `Handle(request, ct)` method) under `Courses/Commands/` or `Courses/Queries/`. Validate every input in the validator. Mark the request with `[Authorize]` and, from step 2, the module and right it needs. Requests are explicit DTOs and never carry a `SchoolId`. Ids in requests and DTOs are the `Guid` public id; the service resolves them to the `int` key.
3. **Infrastructure:** add `DbSet<Course>` to `IApplicationDbContext` and `ApplicationDbContext`, and a `CourseConfiguration` in `Data/Configurations/`. Check that the tenant query filter covers the new entity.
4. **Web:** add a controller, `src/Web/Controllers/CoursesController.cs`, derived from `ApiControllerBase`. It is served under `/api/Courses`. Each action builds the final request, calls `IRequestRules.CheckAsync` on it, then calls the use case service. An excerpt of the real `CoursesController.cs`:

   ```csharp
   [Route("api/Courses")]
   [Authorize]
   public class CoursesController(IRequestRules rules, GetCoursesQueryHandler getCourses) : ApiControllerBase
   {
       [HttpGet]
       public async Task<ActionResult<IReadOnlyList<CourseDto>>> GetCourses(Guid? classOfferingId, CancellationToken cancellationToken)
       {
           var query = new GetCoursesQuery { ClassOfferingId = classOfferingId };
           await rules.CheckAsync(query, cancellationToken);
           return Ok(await getCourses.Handle(query, cancellationToken));
       }
   }
   ```

5. **Angular:** run `dotnet build`, then restart the app (or run `npm run generate-api`) so `web-api-client.ts` gets a `CoursesClient`. Then add the component and its route.
6. **Tests:** functional tests for each use case with the five denial cases (401, other school 404, other campus 404, switched-off module 403, missing right 403), validator tests with boundary and malicious input through the functional tests, integration tests for each new entity or configuration (the project has no unit tests, 2026-11-23), and an acceptance test for important screens.

### Definition of done

Before you open a pull request:

- [ ] `dotnet build` passes (warnings are errors).
- [ ] `dotnet test` passes, with Docker running.
- [ ] If you changed the Angular app, `npm run build`, `npx ng test --watch=false` and `npm audit --audit-level=high` are clean in `src/Web/ClientApp`.
- [ ] The six review questions in the pull request's Review checklist are answered and ticked (AGENTS.md section 7, rule 9; `python3 docs/ai/review-checklist-guard.py --pr-body-file body.md` runs the same check as CI).
- [ ] The security checklist in the pull request is filled in ([overview, section 5](docs/ai/secure-compliance/SKILL.md#5-pr-security-checklist)).
- [ ] New use cases have the five denial tests, and new school or campus data has `SchoolId`/`CampusId` and query filters.
- [ ] Any new NuGet or npm package is justified in the pull request (why, licence, maintenance). NuGet versions live only in `Directory.Packages.props`.
- [ ] No secrets, real personal data, `artifacts/`, `bin/`, `obj/` or `node_modules/` are committed.
- [ ] `README.md` is updated in the same pull request for any change to technologies, flows and their diagrams, features, setup or configuration, so it stays an accurate overview (`python3 docs/ai/sync-ai-wrappers.py` refreshes the skills tables). `python3 docs/ai/readme-guard.py --base origin/development` runs the same check as CI.
- [ ] Every README diagram that draws code you changed is updated, with its walkthrough ([diagram index](#diagram-index)). `python3 docs/ai/architecture-diagram-guard.py --base origin/development` runs the same check as CI.
- [ ] `AGENTS.md` is updated if a decision changed, with an ADR for security-relevant design decisions.

### Command cheat sheet

Run these from the `Education Portal Full Stack App` folder unless the row says otherwise. Commands are shown for the Windows Command Prompt.

| Task | Command |
|---|---|
| Build | `dotnet build` |
| Run everything | `dotnet run --project src\AppHost` or `aspire run` |
| All tests | `dotnet test` |
| One test project | `dotnet test tests\Application.FunctionalTests` |
| Tests whose name contains a word | `dotnet test --filter "FullyQualifiedName~Schools"` |
| Check NuGet packages for known vulnerabilities | `dotnet list package --vulnerable --include-transitive` |
| Install the Angular packages | `npm install` in `src\Web\ClientApp` |
| Regenerate the Angular API client | `npm run generate-api` in `src\Web\ClientApp`, after `dotnet build` |
| Build the Angular app | `npm run build` in `src\Web\ClientApp` |
| Angular specs | `npx ng test --watch=false` in `src\Web\ClientApp` |
| Check npm packages for known vulnerabilities | `npm audit --audit-level=high` in `src\Web\ClientApp` |
| Install the scaffolding template (once) | `dotnet new install Clean.Architecture.Solution.Template` |
| Add a use case | Copy an existing one by hand, see [Adding a feature](#adding-a-feature); do not use `dotnet new ca-usecase` (written for the removed MediatR design) |
| Install the Playwright browsers (once, after a build) | `pwsh artifacts\bin\Web.AcceptanceTests\debug\playwright.ps1 install` |
| Trust the HTTPS development certificate (once) | `dotnet dev-certs https --trust` |

## Configuration and ports

| What | Value |
|---|---|
| Aspire dashboard | `https://educationportal.dev.localhost:17080` (the console prints a sign-in link) |
| API (`webapi`) | `https://localhost:7052` and `http://localhost:5132` |
| API reference and health (in Development) | Scalar at `/scalar`, the OpenAPI document at `/openapi/v1.json`, health at `/health` and `/alive` |
| Angular app (`webfrontend`) | `http://localhost:14200` (master tenant) |
| Database connections | Owner (migrations only) as `ConnectionStrings__EducationPortalMigrations`; the API's requests use the restricted role `education_portal_app`, derived from it with `Database__RuntimePassword` in Development, or `ConnectionStrings__EducationPortalDb` when deployed |
| Development seed account | `administrator@localhost` (master tenant, on `localhost`), password `Local-Dev-Only-2026!` (local database, Development only) |
| Allowed hosts | `localhost` and `*.localhost` in Development (`AllowedHosts`); each school's domain is added when it is deployed |
| Observability | `Observability:OtlpEndpoint` (set to the local Collector by Aspire), `TraceSampleRatio` (1.0 in Development, 0.1 elsewhere), `TenantIdAsMetricLabel` (off), `Enabled`. Grafana `http://localhost:13000`, Prometheus `http://localhost:9090`, Jaeger `http://localhost:16686`, Loki `http://localhost:3100`, Collector `localhost:4317`/`4318` ([docs/observability.md](Education%20Portal%20Full%20Stack%20App/docs/observability.md)) |
| Rate limits | Per client address: `RateLimiting:SignInPermitLimit` (5 sign-in attempts a minute) and `RateLimiting:SchoolRequestPermitLimit` (5 school requests an hour). The functional tests raise both to 1000 so tests that share one address are not refused |
| Outbox dispatch | `OutboxDispatch:Enabled` (true): runs the dispatch job every minute. `Email:Smtp` (`Host`, `Port` 587, `UseTls` true, `UserName`, `FromAddress`): the SMTP server; its password is the platform secret `smtp-password`. Leaving `Host` empty sends nothing |
| Subscription lifecycle | `SubscriptionLifecycle:Enabled` (true), `Schedule` (Quartz cron in UTC, `0 0 1 * * ?`), `GracePeriodDays` (30, 0 to 90), `ReminderDays` (`[30, 7, 1]`, each 1 to 365). Checked at start-up; bad values stop the app |
| Fixed local ports | Every resource keeps the same port on every restart; all of them live in `src/AppHost/LocalPorts.cs` (no two share a port). `webfrontend` 14200, `webapi` 7052 (https) and 5132 (http), `dbserver` 15432, `vault` 8200, `clamav` 13310, `otel-collector` 4317 (gRPC), 4318 (HTTP) and 13133 (health), `prometheus` 9090, `loki` 3100, `jaeger` 16686 (UI) and 14317 (OTLP), `grafana` 13000. Defaults that other tools often hold (3000, 4200, 5432) have 10000 added. |
| Secrets | `Secrets:Provider` selects the store ([secrets](#secrets)). Locally Aspire runs HashiCorp Vault on `http://localhost:8200` and sets it up for you. Store credentials come from environment variables or user-secrets; never put secrets in `appsettings*.json` or any other file in the repository. |

## Troubleshooting

| Problem | Fix |
|---|---|
| `webfrontend` exits with code 3 | Upgrade Node.js to 22.22.3+ or 24.15+, then run `npm install` again. |
| `dbserver` never becomes healthy | Start Docker Desktop and wait until it says it is running. |
| A container shows **Failed to start** in the dashboard | Its host port is probably taken by another program. On Windows run `netstat -ano | findstr :<port>` to find it; stop that program or change the port in `src/AppHost/LocalPorts.cs`. |
| Build fails on a warning | Warnings are errors in this solution; fix the warning. |
| "A compatible .NET SDK was not found" | Install .NET SDK 10.0.405 or newer (see `global.json`), or update Visual Studio. |
| Certificate warning in the browser, or the dashboard won't open | Run `dotnet dev-certs https --trust` once and restart the app. |
| Angular can't find `web-api-client`, or a new endpoint has no client method | Run `dotnet build` (it writes `openapi/v1.json` in `src/Web`), then restart the app or run `npm run generate-api`. |
| Acceptance tests fail with "Executable doesn't exist" | Install the Playwright browsers (see the [command cheat sheet](#command-cheat-sheet)). |
| Data is gone after a restart | Development migrates the database on every start and never drops it, so data should survive a restart. If it is missing, the `dbserver` container was probably removed or recreated in Docker. |
| `npm install` reports vulnerabilities | Run `npm audit --audit-level=high`. High and critical findings must be fixed before merging, or documented as an approved exception. Use `npm audit fix` without `--force`, which could move Angular to another major version. |

## Data sources and licences

- Countries, states and cities: Data by Countries States Cities Database, https://github.com/dr5hn/countries-states-cities-database, ODbL v1.0. The commit used is recorded in the `source` block of `Education Portal Full Stack App/src/Infrastructure/Data/Locations/locations.json`.
- Common passwords list for the password policy: see `Education Portal Full Stack App/src/Infrastructure/Identity/CommonPasswords.LICENSE.txt`.

## More

- [AGENTS.md](AGENTS.md): product decisions, multi-tenancy rules, conventions and the MVP plan. It is the source of truth when a decision changes.
- [docs/ai/secure-compliance/SKILL.md](docs/ai/secure-compliance/SKILL.md): the mandatory security and compliance rules.
- [Architecture decision records](Education%20Portal%20Full%20Stack%20App/docs/decisions/README.md)
- [Solution README](Education%20Portal%20Full%20Stack%20App/README.md): code style and scaffolding.
- [Clean Architecture template docs](https://cleanarchitecture.jasontaylor.dev) and [Aspire docs](https://aspire.dev)
