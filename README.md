# Polybucket

<p align="center">
  <img src="frontend-next/public/brand/logo-mark-full.png" alt="Polybucket" width="280">
</p>

<p align="center">
  <strong>Your 3D Model Repository</strong>
</p>

<p align="center">
  <img src="https://img.shields.io/badge/release-v1.0-22c55e?style=for-the-badge" alt="v1.0">
  <a href="https://discord.gg/EX94hH5RYt"><img src="https://img.shields.io/discord/785605975621107743?style=for-the-badge&logo=discord&logoColor=white" alt="Discord"></a>
  <img src="https://img.shields.io/badge/license-PolyForm%20Noncommercial-blue?style=for-the-badge" alt="PolyForm Noncommercial">
</p>

<p align="center">
  <img src="https://img.shields.io/badge/.NET-9-purple" alt=".NET 9">
  <img src="https://img.shields.io/badge/Next.js-16-black" alt="Next.js 16">
  <img src="https://img.shields.io/badge/TypeScript-5-3178c6" alt="TypeScript 5">
</p>

---

## V1 is here (December 12th, 2026)

**Polybucket 1.0** is the first stable release of a self-hosted platform for 3D files—upload, preview, search, and share models without handing your community to a walled garden.

After years of solo development, this milestone means: Docker Compose install, setup wizard, browser previews (STL, 3MF, glTF/GLB), accounts and moderation, plugins, federation between instances, and a full HTTP API are all part of the supported baseline. V1 is the line where “try it on your own hardware” is the honest recommendation, not a gamble (We're looking for testers! Check the discord for more information.).

Source is public under the [PolyForm Noncommercial License 1.0.0](LICENSE). You run the site. You own the database and the files.

**[Get running in five minutes →](#quick-start)** · **[Join Discord](https://discord.gg/EX94hH5RYt)** · **[Report issues](https://github.com/poly-bucket/polybucket/issues)**

<h6>I've spent the past 6 years creating this application after growing incredibly frustrated with Thingiverse. while building this, I started to understand how they have their problems at scale (which mostly seem to be solved now). It was and continues to be a learning experience. A special thanks to my friends who were there to be a rubber duck for me and help challenge my ways of thinking. I built this specifically for myself and a few friends but figured there wasn't anything like this in the self-hosted community.</h6>

## Why Polybucket?

| You get | Hosted marketplaces do not |
| --- | --- |
| Full source you can read and extend | Closed platforms |
| Your branding, themes, and upload rules | Their product, their terms |
| Moderation queue, reports, bans, audit log | Limited admin tooling |
| **Plugins** and **federation** between instances | No escape hatch |
| S3-backed storage you control | Files on someone else’s CDN |

## Quick start

Clone, compose, open the wizard.

```bash
git clone https://github.com/poly-bucket/polybucket.git
cd polybucket
docker compose up -d
```

Open **[http://localhost:12001](http://localhost:12001)**. Sign in and finish the setup wizard. The default admin password in `docker-compose.yml` is `Polybucket123`—change it in the wizard.

That is the whole happy path for V1 on a laptop.

## Contents

- [Screenshots](#screenshots)
- [Features](#features)
- [Compare](#compare)
- [Installation](#installation)
- [Requirements](#requirements)
- [Stack](#stack)
- [Contributing](#contributing)
- [FAQ](#faq)
- [Support](#support)
- [License](#license)

## Screenshots

WIP — contributions welcome in [Contributing](#contributing).

## Features

### Models

- Upload through a wizard: STL, 3MF, OBJ, glTF, GLB, meshes, images, PDF, Markdown, text, ZIP—admins can extend allowed types.
- Preview STL, 3MF, and glTF/GLB in the browser; model pages also surface images, Markdown, and PDF.
- Visibility: public, unlisted, or private.
- Metadata: title, description, categories, tags, license, remix links when enabled.
- Thumbnails on upload; optional versioning; bill of materials on editable models.
- Download controls (sign-in optional per admin policy).
- Social layer: comments, likes, collections.

### Find and follow

- Search models, people, and collections; sort by relevance, date, downloads, or likes.
- **Ctrl+K** / **⌘K** command palette from the header.
- Profiles with models, collections, likes, followers, following—and history charts on your own profile.
- In-app notifications with configurable email for events.

### Accounts

- Username or email + password; registration on/off (admins can provision users).
- Email verify and password reset when SMTP is configured.
- TOTP and backup codes; session review and remote sign-out.
- OAuth via optional plugins only.

### Moderation

Moderators and admins: model queue, reports, user bans, audit log, moderation settings.

### Administration

Admins: dashboard, users/roles/permissions, upload and site policy, session TTL, theme presets or custom colors, plugin reload and marketplace (see [`examples/plugins`](examples/plugins)), **federation**—private, invite-only peering between specific instances (share an invite link, preview the remote site, handshake). This is not an open federated network like the Fediverse. For a **local two-site demo** with trusted HTTPS, see [`dev/federation-e2e/README.md`](dev/federation-e2e/README.md); for public hostnames, see [`dev/federation-e2e/REAL-DOMAIN.md`](dev/federation-e2e/REAL-DOMAIN.md).

## Compare

| | Polybucket | Thingiverse | Printables | Cults3D |
| --- | --- | --- | --- | --- |
| You run the site | **Yes** | No | No | No |
| You keep the database and files | **Yes** | No | No | No |
| Readable source (noncommercial) | **Yes** | No | No | No |
| STL / 3MF / glTF browser preview | Yes | Yes | Yes | Yes |
| Model versions | Yes | Yes | Yes | Limited |
| Comments, likes, follows, collections | Yes | Yes | Yes | Yes |
| Queue, reports, bans, audit log | Yes | Basic | Basic | Basic |
| Plugins | **Yes** | No | No | No |
| Connect two instances | **Yes** | No | No | No |
| Your site name and theme | **Yes** | No | No | No |
| HTTP API | **Yes** | Limited | Limited | Limited |

## Installation

### What you need

- **Docker** and **Docker Compose v2** — supported full-stack install
- **.NET 9 SDK** — API on the host
- **Node.js 20+** — UI on the host
- **PostgreSQL 14+** — if not using Compose Postgres
- **S3-compatible storage** — if not using Compose Silo

### Docker Compose

Compose runs the UI, API, PostgreSQL, Silo, and a local Grafana stack (logs, metrics, traces).

| Service | Address | Notes |
| --- | --- | --- |
| Site | [http://localhost:12001](http://localhost:12001) | Next.js UI |
| API | [http://localhost:11666](http://localhost:11666) | Health at `/health` |
| PostgreSQL | `localhost:5433` | `postgres` / `postgres`, DB `polybucket` |
| Silo API | [http://localhost:9000](http://localhost:9000) | S3-compatible |
| Silo console | [http://localhost:9001](http://localhost:9001) | `minioadmin` / `minioadmin` |
| Grafana | [http://localhost:3100](http://localhost:3100) | Local observability |

```bash
docker compose up -d
docker compose logs -f
docker compose down
```

API environment (Compose sets these locally):

| Variable | Purpose |
| --- | --- |
| `Database__Host`, `Database__Name`, `Database__Username`, `Database__Password` | PostgreSQL |
| `JWT_SECRET` | Signing secret when `AppSettings__Security__JwtSecret` is unset (≥ 32 characters). Used for JWT validation, access-token issuance, and federation. |
| `FRONTEND_URL` | CORS browser origin |
| `Admin__Password` | First admin password |
| `ASPNETCORE_URLS` | Listen URL inside container |
| `Mcp__Enabled` | Set to `true` to register the MCP HTTP endpoint at API startup (default `false` in Compose). After that, admins can turn MCP off or on in **Admin → System → MCP** without restart. |
| `Mcp__EndpointPath` | MCP path (default `/mcp`) |
| `Mcp__AllowedHosts__0` | Trusted hostname for MCP DNS-rebinding protection (bare host, `host:port`, or `https://host` entries normalize to the hostname) |
| `Mcp__CorsAllowedOrigins__0` | Optional dedicated CORS origin for browser MCP clients on `/mcp` only |

### MCP (Model Context Protocol)

PolyBucket can expose a **stateless HTTP MCP server** on the API (off by default). Agents authenticate with scoped **API keys** issued over the normal JWT session:

1. `POST /api/api-keys` with a JWT — returns `Bearer pb_<key>.<secret>` once.  
2. Point an MCP HTTP client at `http://<api-host>:11666/mcp` with header `Authorization: Bearer pb_<key>.<secret>` or `X-API-Key: pb_<key>.<secret>`.

Per-key **hourly** and **daily** limits from the API key record apply to every `/mcp` request once the key is authenticated (defaults 1000/hour and 10000/day). Exceeding a limit returns HTTP 429 with a `Retry-After` header. Admins with `api.rate_limit.override` may set custom limits when creating keys. Counters live in the API process memory: they reset on restart and are not shared across API replicas (plan for a single API instance or accept per-replica budgets until distributed limits exist).

API keys with an optional expiration must set `expiresAt` in the future at creation time.

Enable in Compose:

```yaml
environment:
  - Mcp__Enabled=true
  - Mcp__AllowedHosts__0=localhost
```

**First-cut tools:** `search_models`, `get_model`, `list_categories`, `list_collections`, `get_notifications`, `download_model` (presigned URL metadata), `add_comment`, `upload_model` (HTTP multipart guidance). Tool access requires both permissions on the API key and matching ACL grants for the key owner; if policy filtering leaves the key with no effective grants, MCP tools deny the call.

For multi-file ZIP downloads and model uploads, MCP tools point agents at `GET /api/models/{id}/download` and `POST /api/models` with the same API key (`Authorization: Bearer pb_<key>.<secret>` or `X-API-Key`). Per-key rate limits and usage audit apply to `/mcp` requests, not those HTTP file transfers. See [ADR-002](docs/decisions/002-mcp-server-support.md).

Swagger UI is available in Development.

### Setup wizard

1. Admin account  
2. Site security  
3. Object storage  
4. Email (optional)  
5. Site name and essentials  

Storage settings persist in PostgreSQL; after save, the API restarts once with the new config.

For Compose **Silo**: endpoint `silo`, keys `minioadmin` / `minioadmin`, bucket e.g. `polybucket` (hostname `silo` from the API container). MinIO and SeaweedFS (often port **8333**) are supported; enable path-style URLs when the gateway requires them.

Optional local mail capture:

```bash
docker compose --profile mail up -d
```

Mailpit SMTP **1025**, inbox [http://localhost:8025](http://localhost:8025).

### Run on the host

Use Compose for production-like runs; use host projects when hacking on code.

```bash
dotnet run --project backend/Polybucket.Api
```

```bash
cd frontend-next
npm install
npm run dev
```

Set `NEXT_PUBLIC_API_URL` to the API. Finish storage and email in the wizard.

## Requirements

**Minimum:** 2 CPU cores, 4 GB RAM, 20 GB disk (+ model storage), Linux / Windows / macOS.

**Larger libraries:** 4 cores, 8 GB RAM, 100 GB SSD, Linux with Docker.

**Software:** Docker 20.10+ and Compose v2, PostgreSQL 14+, S3-compatible storage, current Chrome / Firefox / Safari / Edge.

## Stack

- **API:** C#, ASP.NET Core, .NET 9  
- **UI:** Next.js 16, React 19, TypeScript  
- **3D:** Three.js  
- **Data:** PostgreSQL  
- **Files:** S3-compatible (Silo in local Compose)  
- **Auth:** Passwords, TOTP, optional OAuth plugins  
- **API docs:** OpenAPI; Swagger UI in Development  

## Contributing

Pull requests welcome.

1. Fork the repo.  
2. Branch for your change.  
3. Match existing patterns in that area.  
4. Open a PR with what changed and why.

High-impact areas: bug fixes, docs and **screenshots**, UI in `frontend-next`, plugins ([`examples/plugins`](examples/plugins)), performance, tests.

## FAQ

### Is V1 production-ready?

V1 is the supported self-host baseline: install, operate, and extend with plugins and federation. Real deployments will still surface edge cases—[Discord](https://discord.gg/EX94hH5RYt) and [issues](https://github.com/poly-bucket/polybucket/issues) are the fastest way to get unstuck.

### What is the roadmap?

Community input plus maintenance on the V1 surface; larger features ship when they are ready, not on a corporate calendar.

### How can I help?

Discord, issues, PRs—see [Contributing](#contributing). Stars help others find the project.

## Support

- [Discord](https://discord.gg/EX94hH5RYt)
- [Issues](https://github.com/poly-bucket/polybucket/issues)
- [Discussions](https://github.com/poly-bucket/polybucket/discussions)

## License

PolyForm Noncommercial License 1.0.0.

**Copyright © Cody Fraker**

**Original repository:** https://github.com/poly-bucket/polybucket

Forks and derivatives must keep attribution per the [LICENSE](LICENSE) file.