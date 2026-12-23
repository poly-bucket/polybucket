# Federation local two-site stack

Overlay for `docker compose` that adds site B plus **browser-trusted** HTTPS front doors for federation peer calls.

## Quick start (about 15 minutes)

1. **Install [mkcert](https://github.com/FiloSottile/mkcert)** (one-time on your machine).
2. From the **repository root**, generate TLS material and trust the local CA:

   ```bash
   node dev/federation-e2e/setup-tls.mjs
   ```

   Re-run with `--force` to regenerate certificates. Generated files live in `dev/federation-e2e/certs/` and are gitignored.

3. Start both sites (rebuild the API image if you have not since adding `ca-certificates` to the dev Dockerfile):

   ```bash
   docker compose -f docker-compose.yml -f docker-compose.federation-e2e.yml up -d --build
   ```

4. Open the admin UIs and complete setup if needed. Set each site **public site URL** (Admin → System → Email) to its HTTPS identity URL in the table below.

| Site | Admin UI (HTTP) | API | HTTPS public identity (peer URL) |
| ---- | ----------------- | --- | -------------------------------- |
| A | http://localhost:12001 | http://localhost:11666 | https://host.docker.internal:12443 |
| B | http://localhost:12003 | http://localhost:11667 | https://host.docker.internal:12002 |

## Security notes

- Site A’s `api` and site B’s `api-b` set `Federation__AllowPrivatePeerUrls=true` so peer URLs may use loopback and Docker host names. **Peer URLs must still be HTTPS.** Do not enable this flag in production unless you control the entire network.
- Caddy terminates TLS using mkcert-generated certificates mounted from `dev/federation-e2e/certs/`. API containers install the mkcert root CA at startup so outbound federation calls validate peer HTTPS.

## Public domains

For demos on real hostnames (Let's Encrypt, Caddy automatic HTTPS, and so on), see [REAL-DOMAIN.md](./REAL-DOMAIN.md).

## Playwright

See [frontend-next/e2e/helpers/README.md](../../frontend-next/e2e/helpers/README.md) — section **Federation two-site (`@federation`)**.