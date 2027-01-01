# Connect an AI tool to the Education Portal (MCP)

This guide is for school administrators and staff who want an AI tool, such as Claude, to read a school's data
through the portal's MCP server. It covers what the tool can see, how to create a token, how to connect a client and
what each refusal means. The design is in [ADR-029](../docs/decisions/ADR-029-MCP-Server-Auth-And-Tool-Catalog.md)
and the tool list and personal-data rules are in [the v1 tool catalog](specs/mcp-v1-tool-catalog.md).

## Before you start

- The portal owner must switch AI tool access on for the whole portal, and the school's administrator must switch it on
  for the school. Until both are on, tokens do not work. The screen is **API tokens and MCP** (`/settings/api-tokens`).
- The modules a tool needs must be on for the school (for example Admissions for the enquiry summary).
- You need a staff account. A token acts as that account: it can never show more than the account can see.

## Create a token

1. Open **API tokens and MCP** and choose **New token**.
2. Give the token a name, a number of days until it expires (1 to 90), and optionally limit it to some campuses.
3. Tick only the extra permissions the tool needs:
   - **Let the tool read student records** (`mcp:students:read`): student search and overview, with phone numbers masked.
   - **Let the tool read fee totals** (`mcp:finance:read`): fee totals and the overdue summary, without student rows.
   - **Let the tool create admission enquiries** (`mcp:write:draft`): one tool that records a new enquiry. Leave it off
     unless you want the tool to write.
4. Enter your password to confirm, and choose **Create token**.
5. **Copy the token now.** It is shown once. The portal keeps only a hash, so a lost token must be revoked and replaced.

A token is limited to 5 live tokens per account and 50 per school. Revoke a token from the same screen when it is no
longer needed. A password change or a sign-out-everywhere ends every token of that account.

## Connect a client

The server is at `https://<your school's domain>/api/mcp`. Use the school's own domain, not the portal's master domain,
unless your school has no domain.

Any client that supports remote MCP servers over Streamable HTTP with a bearer token can connect. Give it:

- **Server URL:** `https://<your school's domain>/api/mcp`
- **Header:** `Authorization: Bearer <your token>`

The client asks the server for its tools and then calls them. Only the tools your token and your rights allow are listed.

## Client configuration examples

Keep the token out of any file you commit or share. Put it in an environment variable on your own computer, for
example `EDP_MCP_TOKEN`, and let the client read it from there. The snippets below use the placeholder
`${EDP_MCP_TOKEN}` and your school's domain in place of `<your school's domain>`.

```bash
export EDP_MCP_TOKEN="<the token you copied>"   # macOS, Linux; on Windows set it in the user environment
```

**Claude Code** (project file `.mcp.json`, or `claude mcp add` with the same values):

```json
{
  "mcpServers": {
    "education-portal": {
      "type": "http",
      "url": "https://<your school's domain>/api/mcp",
      "headers": {
        "Authorization": "Bearer ${EDP_MCP_TOKEN}"
      }
    }
  }
}
```

**Cursor** (`.cursor/mcp.json` in a project, or `~/.cursor/mcp.json` for all projects). Cursor writes its variable
syntax as `${env:NAME}`:

```json
{
  "mcpServers": {
    "education-portal": {
      "url": "https://<your school's domain>/api/mcp",
      "headers": {
        "Authorization": "Bearer ${env:EDP_MCP_TOKEN}"
      }
    }
  }
}
```

**Google Antigravity** (`~/.gemini/config/mcp_config.json`, or `.agents/mcp_config.json` in a workspace):

```json
{
  "mcpServers": {
    "education-portal": {
      "serverUrl": "https://<your school's domain>/api/mcp",
      "headers": {
        "Authorization": "Bearer ${EDP_MCP_TOKEN}"
      }
    }
  }
}
```

**Any other client** that supports remote MCP over Streamable HTTP: use the server URL and the `Authorization` header
from [Connect a client](#connect-a-client).

Check the client's version notes before you rely on the variable. Some versions do not expand a variable inside
`headers` for remote servers. Such a client sends the text `${EDP_MCP_TOKEN}` as it is, and the portal answers `401`.
If that happens, use the client's own secret or environment setting for the header, or update the client, and never
replace the placeholder with the token itself in a file that is saved or shared.

## What the tools can read

| Scope | Tools |
|---|---|
| Any token | Enabled modules, campuses, school summary, academic years and terms, admissions counts, class sections, attendance counts for one section and day, timetable, homework titles, exam terms |
| `mcp:students:read` | Student search and student overview (phone numbers masked, last two digits shown) |
| `mcp:finance:read` | Fee collection totals and the overdue summary |
| `mcp:write:draft` | Create one admission enquiry as New |

The tools never return a date of birth, gender, address, nationality, government id, health or discipline note, a
guardian's name, a staff member's personal data, or a per-student balance. Everything the tool reads is also sent to the AI
provider that the client connects to, so only connect a provider the school has agreed to use.

## When something is refused

| What you see | Meaning | What to do |
|---|---|---|
| `401` with `WWW-Authenticate: Bearer` | The token is missing, wrong, expired, revoked, or the account changed its password. | Check the token, or create a new one. |
| `403` `MCP_DISABLED` | AI tool access is off for the school, or the portal owner has blocked it. | Ask the school's administrator, or the portal owner. |
| `503` `MCP_UNAVAILABLE` | AI tool access is off for the whole portal. | Ask the portal owner. |
| `403` `FOREIGN_ORIGIN` | The request came from a web page on another site. | Call the server from the client, not from a browser page. |
| `429` with `Retry-After` | Too many calls in a minute, for this token, school, address or portal. | Wait for the time in `Retry-After`, then try again. |
| Tool error `FORBIDDEN` | Your account lacks the right, the token lacks the scope, or the campus is outside the token's limit. | Ask for the right or scope, or choose another campus. |
| Tool error `MODULE_NOT_ENABLED` | The module is off for the school. | Ask the portal owner to add the module. |
| Tool error `VALIDATION_FAILED` | An argument is missing, unknown or out of range. The `fields` list names it. | Fix the argument. |
| Tool error `NOT_FOUND` | The record is not there, or it belongs to another school or campus. | Check the id. |

Every tool call is recorded with the token, the tool name, the outcome and the time, never with its arguments or results.

## Revoke a token

Open **API tokens and MCP** and choose **Revoke** on the token. A revoked token stops working at once. Revoke a token
at once if a client or its computer is lost.
