# ADR-006: Federation invite links and identity preview

## Status

Accepted

## Date

2026-12-23

## Context

Federation pairing requires an admin on one instance to share an invite code out-of-band and an admin on the other instance to type the peer HTTPS URL and the code into the handshake dialog. Codes can be regenerated. The product is invite-only by design, but the README and admin UI did not state that clearly.

Operators also had no preview of the remote instance identity before confirming a handshake. The API already validated peers through `/.well-known/polybucket`, but the admin UI did not surface that information.

## Decision

1. **Shareable invite links** encode the peer public base URL and invite code in a URL fragment (`#pbInvite=…`). The inviting admin copies the link from Admin → Federation. The receiving admin pastes the link into their own Initiate Handshake dialog on their instance.
2. **Identity preview** uses a new admin endpoint `POST /api/federation/handshake/preview` that fetches the peer well-known document server-side. The handshake dialog enables Initiate only after preview succeeds and an invite code is present.
3. **Trust model copy** in README and federation admin UI: federation is private and invite-only, not an open federated network.
4. **No public instance directory** in this change; that remains out of scope per ADR-001.

Handshake start behavior is unchanged: it still validates HTTPS URL policy, well-known document, and invite code at connect time.

## Alternatives considered

### Signed invite URLs in API responses (draft `*.cs.advanced` design)

Would couple pairing to removed draft services and `FederationSettings` columns not used by live slices.

- Rejected; site-level invite codes on `SystemSetup` remain the source of truth.

### Browser-side fetch of peer well-known documents

Would fail on CORS, mixed content, and private-network rules in many deployments.

- Rejected; preview runs on the API with the existing federation outbound HTTP client.

### Deep link that auto-starts the handshake

Would remove explicit admin confirmation.

- Rejected; paste fills fields and preview still requires clicking Initiate.

## Consequences

- Admins can pair instances by copying one link instead of transcribing a long code.
- Regenerating an invite code invalidates older links; operators must share a new link.
- Preview does not create handshake or peer records.
- E2E two-site coverage exercises paste-link pairing and identity preview before handshake.