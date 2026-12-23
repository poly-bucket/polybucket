# Federation demo on real domains

Use this guide when both PolyBucket instances have **public HTTPS hostnames** (not the local `host.docker.internal` overlay).

## Requirements

- Two DNS names, for example `models-a.example.com` and `models-b.example.com`.
- TLS certificates on each public origin. A reverse proxy (Caddy, nginx, Traefik, Cloudflare, and similar) typically terminates TLS and forwards HTTP to the PolyBucket UI container.
- `Federation__AllowPrivatePeerUrls` **unset or `false`** on both APIs. Production peers must use public HTTPS URLs only.

## Per instance

1. Deploy PolyBucket (Compose or your orchestrator) with the UI reachable on port 443 at your hostname.
2. In **Admin → System → Email**, set **Public site URL** to `https://<your-hostname>` (no trailing path).
3. Enable federation and set an instance name in **Admin → Federation**.
4. Share an **invite link** with the other operator. They paste it into **Initiate Handshake**, confirm the identity preview, and complete the handshake.

## Reverse proxy

- Forward `/.well-known/polybucket` and UI routes to the Next.js client (or your BFF) so federation identity documents are served at the public origin.
- Keep WebSocket and upload size limits compatible with your model library.
- Renew certificates before expiry (ACME with Caddy or certbot is the usual approach).

## What not to use

- Do not point peer URLs at `localhost`, RFC1918 addresses, or `host.docker.internal`.
- Do not enable `Federation__AllowPrivatePeerUrls` on the public internet.
- The local overlay in `docker-compose.federation-e2e.yml` is for development and Playwright only.