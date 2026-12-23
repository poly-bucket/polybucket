# ADR-003: Admin portal MCP enable toggle

## Status

Accepted

## Date

2026-12-18

## Context

[MCP server support](002-mcp-server-support.md) is controlled at deploy time with `Mcp__Enabled`. Operators who enable MCP in configuration still need a safe way to turn the endpoint off without redeploying, for example during maintenance or while revoking agent access.

## Decision

1. **`Mcp__Enabled` remains the master switch.** When it is false at API startup, the MCP server is not registered and `/mcp` is not mapped. The admin portal shows a locked control and returns `409` on update attempts.
2. **When `Mcp__Enabled` is true at startup**, the API maps `/mcp`. A `SystemSettings` row `Mcp:Enabled` stores the portal choice. Each MCP request checks that value; `false` yields HTTP 404.
3. **Missing `Mcp:Enabled` row means on** when deployment already enabled MCP, so existing deployments keep current behavior until an admin disables MCP in the portal.
4. **Endpoint path, allowed hosts, and CORS** stay deployment-only (`McpSettings`); the portal does not edit them. `Mcp:CorsAllowedOrigins` is read at startup and applies the `McpCors` policy to `/mcp` when non-empty.

## Alternatives considered

### Portal replaces `Mcp__Enabled` entirely

Would require always registering MCP services and mapping the endpoint, which widens the attack surface when operators intend MCP to be absent from the process.

- Rejected in favor of the master switch model chosen in ADR-002.

### Require API restart when the portal toggles

Simpler runtime, but conflicts with the goal of quick incident response.

- Rejected for the portal layer; deploy-time registration still requires restart to add MCP to the process.

## Consequences

- Admins with `ADMIN_SYSTEM_SETTINGS` can enable or disable MCP at `/admin/system` (MCP tab) when deployment allows it.
- Multi-instance deployments stay consistent because every instance reads `Mcp:Enabled` from the database on each MCP request.
- Documentation for `Mcp__Enabled` must state that it registers the endpoint and that the portal can disable it afterward.