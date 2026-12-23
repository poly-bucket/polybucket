# ADR-007: mkcert TLS for local two-site federation demos

## Status

Accepted

## Date

2026-12-23

## Context

Federation peer URLs must use HTTPS. Local two-site development uses Docker, Caddy, and `Federation__AllowPrivatePeerUrls` so peers can target `host.docker.internal`. The prior overlay used Caddy `tls internal`, which browsers and operators did not trust without manual steps. API outbound calls use default TLS validation, so peers must present certificates the API container trusts.

Operators need a short path to browser-trusted HTTPS for demos and the `@federation` Playwright lane.

## Decision

1. **Local demo TLS** uses [mkcert](https://github.com/FiloSottile/mkcert): `dev/federation-e2e/setup-tls.mjs` installs the mkcert CA on the host and writes `site.pem`, `site-key.pem`, and `rootCA.pem` under `dev/federation-e2e/certs/` (gitignored).
2. **Caddy** serves those certificates for both site front doors in the federation-e2e overlay.
3. **API containers** copy `rootCA.pem` into the system trust store at startup when the federation overlay mounts it.
4. **Policy unchanged:** HTTPS-only peers; private hosts only when `Federation__AllowPrivatePeerUrls` is true, with a startup warning.
5. **Production guidance** lives in `dev/federation-e2e/REAL-DOMAIN.md` (public hostnames, ACME, flag off).

## Alternatives considered

### Keep Caddy `tls internal` and document exporting its CA

Fewer dependencies, but Caddy’s ephemeral internal CA and operator steps are harder than mkcert on Windows and macOS.

- Rejected for the documented 15-minute newcomer path.

### Disable TLS verification in the federation `HttpClient`

Would make handshakes work with untrusted certs but weakens SSRF protections tied to TLS identity.

- Rejected.

### Move admin UIs to HTTPS locally

Larger scope; peer identity URLs are the federation requirement.

- Out of scope for this change.

## Consequences

- Operators install mkcert once per machine running the demo stack.
- Missing `setup-tls.mjs` causes Caddy or peer HTTPS checks to fail until certificates exist.
- CI does not run the two-site overlay; no mkcert in GitHub Actions.
- Real deployments follow REAL-DOMAIN.md instead of this overlay.