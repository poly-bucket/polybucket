# Federation local two-site stack

Overlay for `docker compose` that adds site B plus HTTPS front doors for federation peer calls.

## Start

```bash
docker compose -f docker-compose.yml -f docker-compose.federation-e2e.yml up -d
```

| Site | Admin UI (HTTP) | API | HTTPS public identity (peer URL) |
| ---- | ----------------- | --- | -------------------------------- |
| A | http://localhost:12001 | http://localhost:11666 | https://host.docker.internal:12443 |
| B | http://localhost:12003 | http://localhost:11667 | https://host.docker.internal:12002 |

Site A’s `api` and site B’s `api-b` set `Federation__AllowPrivatePeerUrls=true` so peer URLs may use loopback and Docker host names. URLs must still be HTTPS.

Caddy configs live in this directory (`Caddyfile.site-a`, `Caddyfile.site-b`) and use internal TLS (`tls internal`).

## Playwright

See [frontend-next/e2e/helpers/README.md](../../frontend-next/e2e/helpers/README.md) — section **Federation two-site (`@federation`)**.