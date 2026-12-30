# ADR-029: MCP Server: Library, Token Auth, Tenancy, Switches and Limits

## Status

Accepted for building (EDP-101, subtask 1 of EDP-100). Switching MCP on outside Development is **not** approved by this
record: see "Conditions before MCP is enabled on real data". The v1 tools and the personal-data matrix are in
[mcp-v1-tool-catalog.md](../specs/mcp-v1-tool-catalog.md), which is part of this decision.

## Date

2026-12-30

## Context

EDP-100 asks for a read-first Model Context Protocol (MCP) server at `/api/mcp`, so that an AI client a school chooses can
query that school's data with no more access than the person who set it up. The product has no API tokens and no MCP
endpoint today. The ticket text says "MediatR"; MediatR was removed by
[ADR-025](ADR-025-Controllers-And-Application-Services-No-MediatR.md), so tools call use case handlers after
`IRequestRules.CheckAsync`, exactly as controllers do.

## Decision

### 1. Library

Use the official C# SDK, `ModelContextProtocol.AspNetCore` **2.5.0**, with Streamable HTTP and `Stateless = true` set
explicitly (no sessions, no server-to-client requests). Referenced only by `Web`; the version lives in
`Directory.Packages.props`.

| Check (SEC-DEP-04/05) | Result on 2026-12-30 |
|---|---|
| Licence | Apache-2.0 (nuspec of the package and of `ModelContextProtocol`, `ModelContextProtocol.Core`) |
| Maintainer | The Model Context Protocol organisation (`github.com/modelcontextprotocol/csharp-sdk`), with Microsoft |
| Release | 2.5.0, published 2026-12-18; 2.0.0 was 2026-07-28 |
| .NET 10 | `net10.0` target |
| Vulnerabilities | `dotnet list package --vulnerable --include-transitive` on a probe project: none |
| New transitive packages | `ModelContextProtocol`, `ModelContextProtocol.Core`, `Microsoft.Extensions.AI.Abstractions` 11.1.0 and `Microsoft.Extensions.*` 11.0.1 abstractions |
| Protocol | 2026-07-28, and it still accepts the older `initialize` handshake |

Rejected: a hand-written JSON-RPC handler. It avoids a dependency, but we would own protocol parsing, version negotiation
and header validation on an internet-facing, authenticated endpoint, and follow every specification revision ourselves.

### 2. v1 authentication: scoped personal access tokens

- **Format:** `ep_mcp_<school>_<prefix>_<secret>`. `school` is the school's public id as 32 hex characters; it only
  locates a school without a domain (section 4) and grants nothing. `prefix` is 12 lower-case hex characters (random, not secret, unique, indexed).
  `secret` is 64 lower-case hex characters (32 random bytes from `RandomNumberGenerator`). Hex keeps `_` unambiguous.
  It is an opaque random key: it encodes no claims, is not signed and uses no custom cryptography.
- **Storage:** only `SHA-256(secret)`; a high-entropy random secret needs no slow password hash. Compare with
  `CryptographicOperations.FixedTimeEquals`. The full token is returned once, by the create call, and is never logged.
- **Note on SEC-AUTHN-02** ("no custom token formats"): the format above is the one the ticket asks for. We read the rule
  as forbidding home-made signed or encrypted tokens, which this is not. The maintainer can overrule this reading.
- **Entity:** `ApiToken` (`ITenantOwned`, schema `integrations`, RLS as in ADR-026): name, prefix, hash, owner account,
  campuses (none means the owner's campuses), scopes, `ExpiresAt`, `LastUsedAt`, `RevokedAt`, and the owner's token
  version at creation. Tokens are revoked, not deleted. Retention of revoked rows is **TODO** (SEC-PII-06).
- **Lifetime:** required; default 30 days, maximum 90. At most 5 live tokens per account and 50 per school.
- **Who creates:** a signed-in staff account of the school, **for itself only** (never for another account). Students,
  parents, master-tenant accounts and accounts that must change their password cannot. Creation is refused while MCP is
  off for the school. The create call also takes the current password (step-up), so a borrowed browser session cannot
  mint a long-lived credential.
- **Who revokes:** the owner revokes their own; a school administrator lists and revokes every token of the school.
- **A token is never more than its owner.** Every request rebuilds the owner's principal with the current roles (no claims
  are stored in the token), so module entitlement, role rights and campus assignment are checked as they are now. The
  token then narrows that further by scope and campus. A token stops working when it expires, is revoked, the account is
  disabled or locked, or must change its password, or when the account's token version has changed.
- **Token version:** a per-account number, raised on password change or reset, account disable, MFA change and
  `RevokeSessionsOfPersonAsync`. The Identity security stamp is **not** used: sign-out rotates it, which would kill every
  token at the next sign-out. A role change needs no bump, because rights are read on every request.
- **Campus limit:** for a token request `ICampusAccess` returns the intersection of the owner's campuses and the token's
  campuses (a decorator over all four methods). A handler that does not consult `ICampusAccess` must be made to before a
  tool uses it (`GetCampusesQueryHandler` today). Asking to create a token with a campus the owner lacks is refused.
- **Scopes:** `mcp:read` (required on every token), `mcp:students:read`, `mcp:finance:read`, `mcp:write:draft` (opt-in, for the
  one draft write tool `create_draft_enquiry`, EDP-105; amended 2026-12-30, the earlier text refused it in v1). Enum `McpScope { Read = 1, StudentsRead = 2, FinanceRead = 3, WriteDraft = 4 }`, sent as the strings above.
  A scope never grants a right the owner does not have.

### 3. The `McpToken` scheme and the endpoint

- A dedicated authentication scheme `McpToken`, used only on `/api/mcp`, reading `Authorization: Bearer`. Tokens in a query
  string are not read.
- **Cookies are ignored on `/api/mcp`.** Today `Program.cs` authenticates the Identity cookie and runs
  `UseTenantSessionCheck` for every path, which can act as the cookie's school or grant the master bypass. So `/api/mcp`
  must skip cookie authentication (the default scheme is chosen by path), the **whole** of `UseTenantSessionCheck` and the
  antiforgery token cookie. No antiforgery token is needed because no ambient credential is accepted. A token is refused
  on every other endpoint. Tests send a valid token together with a cookie of the same school, another school and the
  master, and the cookie changes nothing.
- A request with an `Origin` header that is not the request's own origin gets 403 (required by the specification against
  DNS rebinding). No CORS policy is added. GET and DELETE get 405.
- A 401 carries `WWW-Authenticate: Bearer` and the same body whatever the reason (missing, unknown, wrong school, expired,
  revoked), so it tells nothing about tenants or tokens.

### 4. Tenant resolution

The host decides the school. Only on the master domain does the school id inside the token select a school, and only one
that has no domain. No header or argument names a school or tenant.

- **School with its own domain:** `UseTenantResolution` sets the school. The token is looked up inside that school
  (query filter and RLS), so a token of another school is simply not found: 401 (SEC-AUTHZ-06/10).
- **School without a domain (ADR-020):** its token is used on the master tenant's domain. The handler reads the school id
  from the token, requires `ResolveSchoolWithoutDomainAsync` to succeed for it (the school exists, is active and has no
  domain), calls `ActAsSchoolWithoutDomain`, the same path a hosted browser session takes, and only then looks the prefix
  up inside that school and verifies the hash. A wrong or forged school id finds no token: 401. No `ITenantSystemScope`
  and no master bypass is used. A school that later gets a domain stops being served here.
- **On a school's own domain** the school id in the token must equal the host's school, else 401.
- **Master tenant:** has no tokens. No token ever gets the master bypass.
- **Unknown host:** 404, before anything else.

### 5. Switches

MCP is a **setting, not a sellable module**: no plan, price or `ModuleCode` changes.

| Switch | Who | Stored in | Default |
|---|---|---|---|
| Platform (global kill switch) | Master administrator | `McpPlatformSetting`, one row, platform data | **off** |
| School blocked by the platform | Master administrator | `McpSchoolSetting.IsBlockedByPlatform` (tenant-owned) | not blocked |
| School enabled | That school's administrator | `McpSchoolSetting.IsEnabled` (tenant-owned) | **off** |

MCP works for a school only when the platform is on, the school is not blocked and the school is enabled. The settings are
read on every request without caching, so a switch takes effect at once on every instance. Turning a switch off does not
revoke tokens.

API (controllers as usual): `GET/PUT /api/McpSettings` (school administrator, own school), `PUT /api/McpSettings/platform`
and `PUT /api/Schools/{id}/mcp` (master only), `GET/POST /api/McpTokens`, `POST /api/McpTokens/{id}/revoke`.

### 6. Responses, in order

| Check | Response |
|---|---|
| Unknown host | 404 |
| Foreign `Origin` | 403 |
| Over the per-address limit | 429 |
| Platform switch off (before any token is read) | 503, code `MCP_UNAVAILABLE` |
| Body over 64 KiB | 413 |
| Missing or invalid token | 401 |
| School off or blocked (after the token is verified) | 403, code `MCP_DISABLED` |
| Over a token, school or global limit | 429 with `Retry-After` |
| Tool that the token cannot use (scope, module, right) | not listed; a call gets the tool error `FORBIDDEN` or `MODULE_NOT_ENABLED` |
| Another school's record | tool error `NOT_FOUND` |
| A campus the owner or token may not use | tool error `FORBIDDEN`, or rows of that campus are simply absent |
| Invalid arguments | tool error `VALIDATION_FAILED` with field names |
| Anything else | tool error or ProblemDetails with a trace id only (SEC-WEB-06) |

### 7. Limits

Per instance, in memory, configurable under `Mcp:Limits`: 120 requests a minute per client address, 60 per token, 300 per
school, 1000 global. Request body 64 KiB. A tool call is cancelled after 30 seconds. Lists return at most 50 rows
(`search_students` at most 25) and each string at most 200 characters.

### 8. Audit and telemetry

`SecurityAuditLog` (next free event numbers) records: token created, token revoked, token rejected (expired or revoked,
with the token's id when known), call refused because MCP is off, setting changed, and every tool call: user, school,
token id, tool name, outcome, duration and trace id. It never records the token, the arguments or the result. Metrics
(tool calls and duration by tool and outcome) use names in `TelemetryNames`; `tenant.id` is not a label.

### 9. Output safety

Tools return typed JSON only, mapped by hand to DTOs that hold nothing outside the matrix. Tool names and descriptions are
fixed in code and never include school data. Text typed by users is data: control characters are removed and it is
truncated. Read tools are annotated read-only.

### 10. v2 roadmap: OAuth 2.1 (not built now)

For hosted connectors such as Claude.ai and ChatGPT, following the MCP authorization specification (2026-07-28):
protected resource metadata (RFC 9728) per school host, referenced from `WWW-Authenticate`; authorization server metadata
(RFC 8414) with the authorization code flow and PKCE S256; resource indicators (RFC 8707) so a token is bound to one
school's `/api/mcp`; `iss` in authorization responses (RFC 9207); Client ID Metadata Documents rather than dynamic client
registration; short-lived access tokens; the same scopes and the same checks. The choice of authorization server
(ASP.NET Core with a library, or an external identity provider) is **TODO** and needs its own ADR. v1 does not conform to
that specification's authorization section, which is optional; v1 clients set the token as a header.

## Conditions before MCP is enabled on real data

The platform switch stays off outside Development and test schools until the maintainer has:

1. approved sending school data to the AI services schools connect, with the data processing terms (SEC-PII-07, SEC-AI-05);
2. decided on MFA for the accounts that can create tokens (SEC-AUTHN-04 is an open gap: a token is a single factor);
3. set the retention period for token and audit rows (SEC-PII-06).

## Rationale

- Tokens before OAuth: command-line and IDE clients work with a header today; an authorization server is a large,
  security-critical build that the read-only v1 does not need.
- A setting, not a module: making MCP sellable is a pricing decision nobody has made.
- Owner-bound tokens: no service accounts and no tokens made for someone else, so every audit row names a real person.

## Consequences

- **Easier:** the existing tenant, module, right and campus checks apply unchanged; switching MCP off needs no deploy.
- **Harder:** a new package to track; the token handler is new security code with its own denial tests; rate limits are per
  instance, so a scaled-out deployment multiplies them; changing a password or role invalidates the owner's tokens.
