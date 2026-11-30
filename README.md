# PolyBucket

<p align="center">
  <img src="frontend-next/public/brand/logo-mark-full.png" alt="PolyBucket" width="280">
</p>

<p align="center">
  <a href="https://discord.gg/EX94hH5RYt"><img src="https://img.shields.io/discord/785605975621107743" alt="Discord"></a>
  <img src="https://img.shields.io/badge/license-PolyForm%20Noncommercial-blue" alt="PolyForm Noncommercial">
  <img src="https://img.shields.io/badge/.NET-9-purple" alt=".NET 9">
  <img src="https://img.shields.io/badge/Next.js-16-black" alt="Next.js 16">
  <img src="https://img.shields.io/badge/TypeScript-5-3178c6" alt="TypeScript 5">
</p>

PolyBucket is a self-hosted library for 3D files. People upload models, find them, and download them. You run the site. You keep the database and the files.

The source is public under the [PolyForm Noncommercial License 1.0.0](LICENSE). That license permits noncommercial use.

The vector mark is [`frontend-next/public/brand/logo-mark-full.svg`](frontend-next/public/brand/logo-mark-full.svg).

## Contents

- [Status](#status)
- [Screenshots](#screenshots)
- [Features](#features)
- [Compare](#compare)
- [Quick start](#quick-start)
- [Installation](#installation)
- [Requirements](#requirements)
- [Stack](#stack)
- [Contributing](#contributing)
- [FAQ](#faq)
- [License](#license)

## Status

PolyBucket has been in development for many years. I work on it alone. It is my largest personal project, and the scope keeps growing.

I find many issues in the repository. A lot of the code came from heavy use of AI tools. That let the project grow. It also left a lot of work. I want pull requests, suggestions, and help. [Join the Discord](https://discord.gg/EX94hH5RYt).

## Screenshots

WIP

## Features

### Models

- Upload files in a wizard. The default types include STL, 3MF, OBJ, glTF, GLB, and other mesh files, plus images, PDF, Markdown, text, and ZIP. An admin can change the allowed types.
- Preview STL, 3MF, and glTF/GLB in the browser. The model page also shows images, Markdown, and PDF.
- Set a model to public, unlisted, or private.
- Add a title, description, categories, tags, and a license.
- Mark a model as a remix when the site allows remixes.
- Generate a thumbnail during upload.
- Download a model. The admin can require a sign-in.
- Keep more than one version when the admin turns versioning on.
- Comment on a model, like it, and add it to a collection.
- Record a bill of materials on a model you can edit.

### Find and follow

- Search models, people, and collections. Sort by relevance, date, downloads, or likes.
- Open search from the header with Ctrl+K, or Command+K on macOS.
- Open a profile to see models, collections, likes, followers, and following.
- Follow a person. Your own profile shows history charts for likes, followers, and following.
- Get a notification in the header. Choose which events also send email.

### Accounts

- Sign in with a username or email and a password.
- Turn registration on or off. When it is off, an admin creates accounts.
- Verify email, and reset a forgotten password, when email is configured.
- Protect an account with a time-based one-time password and backup codes.
- Review active sessions, and sign out other sessions.
- Add an outside sign-in provider only by installing an OAuth plugin.

### Moderation

Moderators and admins use the moderation panel.

- Review the model queue.
- Handle reports.
- Ban a user.
- Read the audit log.
- Change moderation settings.

### Administration

Admins use the admin panel.

- See a dashboard.
- Manage users, roles, and permissions.
- Set upload rules, file types, comments, and collections.
- Set the site name, description, contact email, language, public browsing, and registration.
- Set how long a sign-in session lasts.
- Choose a theme preset, or edit colors.
- See installed plugins, reload them, and open the marketplace tab. Sample plugins are in [`examples/plugins`](examples/plugins).
- Turn federation on, add another PolyBucket instance, check its health, and start a handshake.

## Compare

| | PolyBucket | Thingiverse | Printables | Cults3D |
| --- | --- | --- | --- | --- |
| You run the site | Yes | No | No | No |
| You keep the database and the files | Yes | No | No | No |
| Source you can read | Yes. Noncommercial license. | No | No | No |
| Browser preview for STL, 3MF, and glTF | Yes | Yes | Yes | Yes |
| Model versions | Yes | Yes | Yes | Limited |
| Comments, likes, follows, and collections | Yes | Yes | Yes | Yes |
| Queue, reports, bans, and an audit log | Yes | Basic | Basic | Basic |
| Plugins | Yes | No | No | No |
| Connect two instances | Yes | No | No | No |
| Your site name and theme | Yes | No | No | No |
| HTTP API | Yes | Limited | Limited | Limited |

## Quick start

Clone the repository.

```bash
git clone https://github.com/poly-bucket/polybucket.git
cd polybucket
```

Start the stack.

```bash
docker compose up -d
```

Open the site at [http://localhost:12001](http://localhost:12001).

Sign in and complete the setup wizard. The local admin password in `docker-compose.yml` is `Polybucket123`. Change it during setup.

## Installation

### What you need

- Docker and Docker Compose v2, for the supported install
- .NET 9 SDK, if you run the API on the host
- Node.js 20 or newer, if you run the UI on the host
- PostgreSQL 14 or newer, if you do not use the Compose database
- S3-compatible object storage, if you do not use the Compose Silo service

### Docker Compose

Compose starts the UI, the API, PostgreSQL, Silo, and a local Grafana stack for logs, metrics, and traces.

| Service | Address | Notes |
| --- | --- | --- |
| Site | [http://localhost:12001](http://localhost:12001) | Next.js UI |
| API | [http://localhost:11666](http://localhost:11666) | Health check at `/health` |
| PostgreSQL | `localhost:5433` | User `postgres`, password `postgres`, database `polybucket` |
| Silo API | [http://localhost:9000](http://localhost:9000) | S3-compatible storage |
| Silo console | [http://localhost:9001](http://localhost:9001) | Access key `minioadmin`, secret `minioadmin` |
| Grafana | [http://localhost:3100](http://localhost:3100) | Local observability stack |

```bash
docker compose up -d
docker compose logs -f
docker compose down
```

The API container needs these settings. Compose already sets them for local use.

| Variable | Purpose |
| --- | --- |
| `Database__Host`, `Database__Name`, `Database__Username`, `Database__Password` | PostgreSQL |
| `JWT_SECRET` | Signs tokens. Use at least 32 characters. |
| `FRONTEND_URL` | Browser origin for CORS |
| `Admin__Password` | First admin password |
| `ASPNETCORE_URLS` | Listen address inside the container |

In Development, the API serves Swagger UI.

### Setup wizard

The wizard has five steps.

1. Create the admin account.
2. Set site security.
3. Connect object storage.
4. Configure email, or skip it.
5. Set the site name and the other site essentials.

The wizard stores object storage settings in PostgreSQL. After you save storage, the API restarts once and connects with those settings.

For the Compose Silo service, choose **Silo** in the wizard. Set the endpoint to `silo`, the access key to `minioadmin`, the secret to `minioadmin`, and a bucket name such as `polybucket`. Use the hostname `silo`, because the API runs in another container.

You can also choose MinIO or SeaweedFS. SeaweedFS often listens on port **8333**. Turn on path-style URLs in the wizard when the gateway requires them.

Email is optional. To capture mail on your machine, start the Mailpit profile.

```bash
docker compose --profile mail up -d
```

Mailpit accepts SMTP on port **1025**. The inbox is at [http://localhost:8025](http://localhost:8025).

### Run the projects on the host

Docker Compose is the supported way to run the full stack. Use the host projects when you change code.

Start PostgreSQL and S3-compatible storage first. Then start the API.

```bash
dotnet run --project backend/PolyBucket.Api
```

Start the UI in another terminal.

```bash
cd frontend-next
npm install
npm run dev
```

Point the UI at the API with `NEXT_PUBLIC_API_URL`. Finish storage and email in the setup wizard.

## Requirements

### Minimum

- 2 CPU cores
- 4 GB RAM
- 20 GB disk, plus space for the model files
- Linux, Windows, or macOS

### For a larger library

- 4 CPU cores
- 8 GB RAM
- 100 GB SSD
- Linux with Docker

### Software

- Docker 20.10 or newer, and Docker Compose v2, for the container install
- PostgreSQL 14 or newer
- S3-compatible storage
- A current Chrome, Firefox, Safari, or Edge browser

## Stack

- API: C# and ASP.NET Core on .NET 9
- UI: Next.js 16, React 19, and TypeScript
- 3D preview: Three.js
- Database: PostgreSQL
- Files: S3-compatible storage. The local stack uses Silo.
- Accounts: passwords, TOTP, and optional OAuth plugins
- API description: OpenAPI, with Swagger UI in Development

## Contributing

Pull requests are welcome.

1. Fork the repository.
2. Create a branch for your change.
3. Follow the patterns already in that area of the code.
4. Open a pull request. Describe the change and why you made it.

Help is useful in these areas.

- Bug fixes
- Documentation, examples, and screenshots
- UI and interaction work in `frontend-next`
- Plugins. Start from [`examples/plugins`](examples/plugins).
- Performance
- Tests

## FAQ

### Does it work?

Yes. Expect bugs.

### What is the roadmap?

I am the roadmap.

### How can I help?

Write on [Discord](https://discord.gg/EX94hH5RYt), or use [Contributing](#contributing).

## Support

- [Discord](https://discord.gg/EX94hH5RYt)
- [Issues](https://github.com/poly-bucket/polybucket/issues)
- [Discussions](https://github.com/poly-bucket/polybucket/discussions)

If the project is useful to you, star the repository.

## License

PolyForm Noncommercial License 1.0.0.

**Copyright © Cody Fraker**

**Original repository:** https://github.com/poly-bucket/polybucket

This software is the original work of Cody Fraker. A distribution, fork, or derivative work must keep the attribution in the [LICENSE](LICENSE) file.
