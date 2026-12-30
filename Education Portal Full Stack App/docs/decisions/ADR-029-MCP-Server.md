# ADR-029: MCP Server at /api/mcp

## Status

Accepted on 2026-12-30. The user asked for EDP-100 to be built without further questions, so each open point takes the safest
option. Every choice here can be changed later.

## Date

2026-12-30

## Context

EDP-100 asks for a Model Context Protocol (MCP) server so external AI tools (Claude, ChatGPT, Cursor, Antigravity) can read
school data and, later, prepare drafts. The data includes minors' personal data and it leaves the portal for a third-party AI
service, so SEC-AI-05 and ENG-AGENT-13 need the maintainer's approval: the request to build EDP-100 is that approval for the
feature. Whether a given school may do it is that school's choice, so the feature is off until it is switched on.

The ticket was written before [ADR-025](ADR-025-Controllers-And-Application-Services-No-MediatR.md): there is no MediatR.
Tools call the same use case services as the controllers, after `IRequestRules.CheckAsync`.

## Decision

### 1. Library

Use the official C# SDK, `ModelContextProtocol.AspNetCore` 2.x, with stateless Streamable HTTP.

| Check | Result (2026-12-30) |
|---|---|
| Licence | Apache-2.0 (package metadata) |
| Maintainer | Model Context Protocol project (`modelcontextprotocol/csharp-sdk`) |
| .NET 10 | Targets `net10.0` |
| Vulnerabilities | None listed in NuGet's vulnerability data for the three packages; `NuGetAudit` checks every build |
| New transitive packages | `ModelContextProtocol`, `ModelContextProtocol.Core`, `Microsoft.Extensions.AI.Abstractions` |

A hand-written JSON-RPC handler was rejected: protocol negotiation and error mapping would be ours to keep correct.

### 2. Authentication

- **v1: scoped personal access tokens.** Format `ep_mcp_<school>_<prefix>_<secret>`: the school's public id (32 hex
  characters), a non-secret lookup prefix and a 256-bit random secret. Only the SHA-256 hash of the secret is stored (the
  secret is random, so a slow password hash adds nothing). The token is shown once.
- A token belongs to the person who created it, in one school, with scopes (`mcp:read`, optionally `mcp:write:draft`),
  an optional campus list and an expiry of at most **90 days**.
- Every request is checked as that person, live: module, role right, campus, account lockout and security stamp. A
  password change, a disabled account or a removed role therefore takes effect on the next call. A token campus list only
  narrows what the person may see.
- Creating a token needs the Users & Roles module with the Create right (school administrators pass). Students, parents and
  the master tenant cannot create tokens.
- `/api/mcp` accepts only this Bearer scheme. Session cookies are ignored there, and the scheme is valid nowhere else, so
  no antiforgery rule is weakened.
- **v2 (roadmap, not built): OAuth 2.1 with PKCE** and protected resource metadata, for hosted clients such as claude.ai
  and ChatGPT connectors.

### 3. Tenant and host

Tenant resolution from the host is unchanged (SEC-AUTHZ-10). A school with its own domain uses `https://<domain>/api/mcp`.
A school without a domain uses the master domain: the school id in the token selects it, only while that school has no domain
and is active. No system scope and no master bypass is used. Every authentication failure (unknown school, wrong host,
unknown prefix, wrong secret, expired, revoked, locked account) returns the same 401, so nothing reveals which schools exist.

### 4. Switches

All three must allow it, and all start closed:

| Switch | Who | Default |
|---|---|---|
| Global | Master administrator | Off |
| Per-school block | Master administrator | Not blocked |
| School | School administrator, or Users & Roles with Edit | Off |

They are read from the database on each request. A valid token for a school where MCP is off gets 403 `MCP_DISABLED`.
It is a setting, not a sellable module, so plans and billing do not change.

### 5. Personal data

| Data | Rule |
|---|---|
| Names of students, staff and guardians | Allowed |
| Public ids, class, section, campus, admission and roll numbers, status | Allowed |
| Date of birth | Age in years only |
| Phone numbers | Masked: last 3 digits |
| Email addresses | Masked: first character and domain |
| Home address, nationality, health notes | Never returned |
| National identity, passport and residence numbers | Never returned |
| Bank accounts, IBAN, salaries, payslips | Never returned |
| Passwords, tokens, secrets | Never returned |
| Fees | Aggregated totals and counts per campus and class; no per-family balances |
| Free text written by the public or students | Returned as a JSON string value, cut to 500 characters |

v1 has no unmask scope.

### 6. Tool catalogue v1

Read tools need `mcp:read` and the module and right of the use case they call. `tools/list` shows only the tools the token can
use. Lists take `limit` (default 25, at most 50; `search_students` at most 25) and `offset`, and say whether more exist.
Parameters are typed, ids are public `Guid`s, and unknown parameters are refused.

| Tool | Parameters | Use case |
|---|---|---|
| `list_campuses` | limit, offset | `GetCampuses` |
| `list_academic_years` | limit, offset | `GetAcademicYears` |
| `get_school_summary` | campusId? | `GetDashboardKpis` |
| `list_enabled_modules` | none | `GetEnabledModules` |
| `get_admissions_summary` | campusId? | `GetAdmissionEnquiries`, counted |
| `search_students` | search?, campusId?, status?, limit, offset | `GetStudentDirectory` |
| `get_student_overview` | studentId | `GetStudentProfile` |
| `get_attendance_summary` | sectionId?, from?, to? | `GetAttendanceRegisters`, counted |
| `list_timetable_slots` | campusId?, limit, offset | `GetTimetableSlots` |
| `list_homework_assignments` | limit, offset | `GetAssignments` |
| `list_exam_terms` | limit, offset | `GetExamTerms` |
| `get_fee_collection_summary` | campusId?, from?, to? | fee receipts, totalled |
| `list_overdue_fee_summary` | campusId? | `GetFeeAgingReport`, totalled |

Write tools (phase 2) need `mcp:write:draft` and only draft or preview: `create_draft_enquiry` (an enquiry in the first status,
with an idempotency key) and `preview_fee_reminder_batch` (counts only, sends nothing). `create_draft_announcement` waits
until broadcasts have a draft state. There are never tools that delete, move money, approve payroll, change roles or unlock a
period.

The output schema of each tool is generated from its typed result record, which is the single definition.

### 7. Limits

| Limit | Value | Answer |
|---|---|---|
| Requests per token | 60 per minute | 429 |
| Requests per school | 300 per minute | 429 |
| Requests to `/api/mcp` | 1200 per minute | 429 |
| Request body | 64 KB | 413 |

The values are configuration (`Mcp:*`). Counters are per API instance, like the existing rate limits.

### 8. Audit and telemetry

Security audit events record token creation and revocation, refused use (expired, revoked, MCP off), switch changes and every
tool call with the token id, school, user, campus, tool name, outcome, duration and trace id. Never the token, parameters,
results or prompt text. Metrics count calls and time them by tool and outcome.

## Consequences

- A school administrator can connect an AI tool without sharing a password or cookie, and cut it off at once.
- Data a tool returns is processed by the AI provider the user chose, under that provider's terms. The school decides whether
  to switch this on; a data processing agreement is a school and legal matter outside the code.
- Masked and missing fields limit what an assistant can do, on purpose.
