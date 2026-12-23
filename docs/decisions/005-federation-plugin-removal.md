# ADR-005: Remove unused federation plugin surface

## Status

Accepted

## Date

2026-12-23

## Context

Federation shipped as vertical slices: peer tokens, catalog endpoints, staged sync, and admin-mediated import. A parallel design introduced `IFederationPlugin` with many extension hooks and a `DefaultFederationPlugin` implementation, plus monolithic `IFederationService` and HTTP controllers for invite URLs and federation settings.

Those types lived only in `*.cs.advanced` files. The SDK compiles `*.cs` by default, so nothing in that draft tree was built, registered in DI, or reachable from the API. Live federation enablement and invite codes use `SystemSetup` via `ISiteFederationPolicy` and `RegenerateFederationInviteCode`. Model sharing is enforced in catalog repositories (`IsPublic` and not `IsFederated`), not through plugin hooks.

Keeping dead drafts implied a plugin extensibility path that did not exist at runtime and duplicated settings that the product already exposes elsewhere.

## Decision

1. **Delete** `IFederationPlugin`, `DefaultFederationPlugin`, and all federation `*.cs.advanced` service and controller drafts.
2. **Do not** add a compiled default federation plugin in this change.
3. **Keep** live federation behavior unchanged: catalog, handshake, sync, import, and site-level federation policy.
4. **Leave** `FederationSettings` entity columns in the database; they are unrelated to the removed draft API surface and are not wired into catalog filtering today.

Future share or accept policy (NSFW, categories, file size) should be implemented against current slices and settings, or behind a new plugin contract designed against real entities and DI, not by reviving the draft files.

## Alternatives considered

### Promote drafts to `.cs` and wire `IFederationPlugin` through catalog and import

Would require reconciling draft models (`SyncPublicOnly`, `IsTrusted` on instances, handshake fields that do not exist) with the current schema and reintroducing god-service endpoints superseded by site settings.

- Rejected for v1; cost and drift outweigh demo value.

### Enforce policy without a plugin interface

Could use `FederationSettings` fields directly in repositories.

- Deferred; separate product decision from removing dead code.

## Consequences

- No `*.cs.advanced` federation drafts remain in the tree.
- Operators continue to manage federation through admin site settings and federation admin UI slices.
- Tests document that the API assembly and loaded plugins do not expose a federation plugin.
- Catalog visibility rules remain the contract for what peers can discover.