# ADR-004: API key creation policy and scopes

## Status

Accepted

## Date

2026-12-18

## Context

PolyBucket issues per-user API keys for MCP and HTTP access. Keys store ACL permission strings; MCP policies require both key grants and account permissions. Operators need to limit who may create keys and which MCP-oriented scopes each role may grant, without redeploying when policy changes.

## Decision

1. **Site policy** is stored as JSON in `SystemSettings` under `ApiKeys:Policy`. A missing row means every signed-in user may create keys within default role ceilings.
2. **Creation audience** is one of `Off`, `Admins`, `Moderators`, or `AllUsers`.
3. **Role tier** for ceilings is the highest system role on the account: Admin, else Moderator, else User (custom roles without Admin or Moderator use the User ceiling).
4. **Scopes** are named bundles that expand to existing ACL permissions and map to MCP tools. Keys store `Scopes` and expanded `Permissions`. Legacy keys with empty `Scopes` keep stored `Permissions`, filtered by the current ceiling at authentication time.
5. **Enforcement** happens at create time (audience, ceiling, account permissions) and at authenticate time (re-apply ceiling to scopes before emitting `api_key_permission` claims). `McpPermissionAuthorizationHandler` continues to require account permissions. When re-application yields zero effective grants, MCP tool policies deny even if the owner still holds the underlying ACL permissions.

## Alternatives considered

### Grant raw permissions on keys in the UI

Matches the first API key implementation but forces users to understand ACL strings and duplicates MCP policy mapping in the client.

- Rejected in favor of scope ids with server-side expansion.

### Encode policy only in role permissions

Would require editing roles to change key policy and would conflate site policy with ACL grants.

- Rejected; policy is a dedicated system setting.

## Consequences

- Admins configure creation audience and per-tier scope ceilings on the System MCP tab.
- Users manage keys at `/settings/api-keys` when policy allows; revoke remains available when creation is off.
- Tightening a ceiling immediately reduces effective key grants without rewriting key rows.