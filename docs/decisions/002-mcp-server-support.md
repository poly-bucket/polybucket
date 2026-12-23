# ADR-002: MCP server support inside PolyBucket.Api

## Status

Accepted

## Date

2026-12-18

## Context

PolyBucket ships a full HTTP API for models, collections, comments, and related library operations. AI agents and automation tools increasingly consume self-hosted services through the Model Context Protocol (MCP). Issue tracking for this work: [Add MCP server support](https://git.codyfraker.dev/Frank/polybucket/issues/1).

The API already defines scoped API access permissions (`api.read.access`, `api.write.access`, and related ACL constants) and domain entities for API keys, but keys were not persisted or issuable before this change.

## Decision

1. **Transport:** Host a **stateless HTTP** MCP endpoint (default `/mcp`) inside `PolyBucket.Api` using the official `ModelContextProtocol.AspNetCore` package. Do not ship stdio MCP from the same process because Serilog writes to standard output.
2. **Authentication:** MCP clients authenticate with **API keys** (public key + secret). Secrets are stored as BCrypt hashes. HTTP requests use `Authorization: Bearer pb_<key>.<secret>` or `X-API-Key` with the same token shape.
3. **Authorization:** Effective permission for an MCP tool call is the **intersection** of permissions stored on the API key and permissions granted to the key owner through the ACL system (`IPermissionService`). For API-key principals, an empty key permission set always denies tools that require grants; owner ACL permissions alone are not sufficient.
4. **Files:** MCP tools return **presigned download URLs** for single-file models, or HTTP guidance for ZIP downloads and multipart uploads. Binary payloads are not embedded in MCP tool results. Agents use the same API key on `GET /api/models/{id}/download` and `POST /api/models`; those routes authenticate API keys and enforce the key’s scopes plus the owner’s ACL. Per-key rate limits and `ApiKeyUsage` auditing remain on `/mcp` only.
5. **OAuth readiness:** Register MCP protected-resource metadata support so OAuth 2.1 clients can be enabled later without relocating the server.
6. **Scope (v1):** Read tools for search, model metadata, categories, collections, and notifications; write tools for comments and model upload metadata. Federation, moderation, and marketplace packaging remain out of scope.

## Alternatives considered

### Standalone `PolyBucket.Mcp` service

Wraps the public HTTP API as an OpenAPI client.

- Pros: Loose coupling from the main API process.
- Cons: Extra deploy surface, duplicate auth configuration, another Compose service.
- Rejected for v1; the API already owns auth, rate limiting, and vertical-slice handlers.

### MCP as an integration plugin

Ship MCP through the existing plugin manifest system.

- Pros: Marketplace distribution.
- Cons: Plugin host does not expose MCP transport today; more moving parts before agents can connect.
- Rejected for v1.

## Consequences

- Operators can enable MCP with configuration (`Mcp__Enabled`) without changing the default-off Compose profile. After MCP is registered at startup, admins can turn the endpoint off from the portal without restart; see [ADR-003](003-mcp-admin-toggle.md).
- API key issuance uses the same CQRS feature layout as other API areas; each HTTP action has its own controller class and tests.
- Per-key rate limits and `ApiKeyUsage` auditing apply to MCP tool calls. Rate-limit counters are held in process memory (reset on restart, not shared across API replicas). Rejected daily-limit requests do not consume hourly quota. Client disconnects during a tool call are audited as HTTP 499, not 500.
- `Mcp:AllowedHosts` entries are normalized at startup to hostnames; `Mcp:CorsAllowedOrigins` registers an MCP-only CORS policy on `/mcp` when configured. API key `ExpiresAt` must be in the future at creation.
- Database migrations must add `ApiKeys` and `ApiKeyUsages` tables before MCP can run in production.
- Future OAuth clients must not use token passthrough to downstream services; scope elevation follows MCP spec guidance.