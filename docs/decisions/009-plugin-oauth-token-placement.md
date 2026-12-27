# ADR-009: Plugin OAuth token placement

## Status

Accepted

## Date

2026-12-26

## Context

PolyBucket's own user authentication keeps JWT access and refresh tokens out of browser JavaScript by sealing them in an HttpOnly session cookie inside the Next.js BFF.

Separately, the API exposes `/api/plugins/oauth/callback/{providerName}` and `/api/plugins/oauth/refresh/{providerName}` for third-party OAuth plugins. Those endpoints are stateless: the API exchanges an authorization code or refresh token with the registered plugin provider and returns the provider result directly without persisting provider tokens in the database.

`frontend-next` does not currently call `/api/plugins/oauth/*`. If browser UI later consumes these endpoints directly and stores returned third-party access or refresh tokens in JS-accessible state or storage, those tokens would be exposed to XSS.

## Decision

1. **API stays stateless for plugin OAuth tokens** — `HandleOAuthCallback` and `RefreshOAuthToken` continue to operate without server-side persistence of third-party provider tokens. Avoiding an unencrypted or centrally leaked third-party token store in PostgreSQL remains intentional.
2. **Browser rule (BFF sealing required)** — Browser JavaScript must never hold third-party plugin OAuth access or refresh tokens in `localStorage`, `sessionStorage`, or React state. Any future `frontend-next` UI that integrates `/api/plugins/oauth/*` must terminate the callback and refresh calls in a Next.js BFF route handler and seal the provider tokens in a separate `HttpOnly`, `SameSite=Lax`, `Secure` (in production) cookie using the existing session-sealing key.
3. **Non-browser callers** — Server-to-server, CLI, or desktop callers authenticating with a bearer token or API key may call `/api/plugins/oauth/*` directly and manage storage in their own credential store.
4. **OpenAPI contract** — Both controllers document this stateless boundary and browser sealing requirement in their XML remarks.

## Alternatives considered

- **Store plugin OAuth tokens in PostgreSQL now** — Rejected because no UI flow currently consumes plugin OAuth tokens and adding encrypted token persistence with rotation/revocation would introduce unused surface area and a new secret-management burden.
- **Add unused BFF cookie routes now** — Rejected because there are no frontend plugin OAuth pages yet; speculative BFF routes without consumers are easy to drift out of sync.

## Consequences

- Current API behavior and non-browser plugin integrations remain unchanged.
- Future browser plugin OAuth work has an explicit security boundary: BFF-sealed HttpOnly cookie, never JS-accessible storage.
