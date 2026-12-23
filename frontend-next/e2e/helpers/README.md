# Playwright helpers

Specs live in `frontend-next/e2e/`. Shared setup lives in this folder and in `e2e/fixtures/`.

## Lanes

| Lane | Tag | Session | API |
|------|-----|---------|-----|
| Fast | `@fast` | `applyAuthenticatedProfileSession` plus `page.route` | Stub `**/api/polybucket/**` |
| Integrated | `@integrated` | `loginAsTestUser` | Real API behind the dev server |

Both lanes use one Playwright project. From `frontend-next/`:

```bash
npx playwright test --grep "@fast"
npx playwright test --grep "@integrated"
npx playwright test --grep-invert "@integrated"
```

Integrated specs call `skipWithoutIntegratedCreds()` so they skip when login env vars are missing. Do not replace a fast spec with an integrated-only spec. Add a sibling file, as `upload-publish.spec.ts` and `upload-publish.integrated.spec.ts` do.

## Environment

Integrated login (`hasE2ECredentials` / `loginAsTestUser`):

- `E2E_LOGIN_EMAIL`
- `E2E_LOGIN_PASSWORD`

Optional role accounts (`integratedCredentials.ts`):

- `E2E_MODERATOR_EMAIL` / `E2E_MODERATOR_PASSWORD`
- `E2E_ADMIN_EMAIL` / `E2E_ADMIN_PASSWORD`

`model-detail-engagement.integrated.spec.ts` uses the moderator account for the like toggle. The publishing user owns the model, and the detail page disables reactions for the owner. The moderator must be a different user. The like test skips when the moderator variables are unset.

These users are not created by the tests. The dev server started by Playwright sets `E2E_SITE_ACCESS_OVERRIDE=1` and `SESSION_SECRET=development-session-secret-min-32-chars!!`.

Use `applyAuthenticatedProfileSession` when the test must not call the real login API. Use `loginAsTestUser` when the test must prove a real session. `E2E_PROFILE_USER` (`e2eavatar`) is the sealed fast-lane profile, not the integrated login user.

## Import map

| Module | Use |
|--------|-----|
| `e2e/fixtures/paths.ts` | `E2E_CUBE_STL` |
| `e2e/loginTestUser.ts` | `hasE2ECredentials`, `loginAsTestUser` |
| `e2e/helpers/loginViaUi.ts` | Fill the login form without assuming credentials |
| `e2e/helpers/skipWithoutIntegratedCreds.ts` | Skip a test when login env vars are unset |
| `e2e/helpers/integratedCredentials.ts` | Moderator and admin logins |
| `e2e/helpers/adminAccess.ts` | `expectAdminDenied` checks that `/admin` landed on `/dashboard` without admin headings |
| `e2e/helpers/authenticatedProfile.ts` | Sealed session and profile API stubs. `installUserSettingsMutationCapture` records `PUT /api/users/settings` when called after `stubProfileSettingsApi`. |
| `e2e/helpers/uniqueName.ts` | `e2eName(prefix)` |
| `e2e/helpers/polybucketResponse.ts` | `waitForPolybucketMutation` for BFF status checks |
| `e2e/helpers/uploadWizard.ts` | Upload wizard actions shared by both upload specs. `publishDisposableModel` signs in, publishes `cube.stl`, and returns the model id, title, URL, and author username. |
| `e2e/helpers/siteAccess.ts` | `fetchSiteAccessPolicy` reads comment and collection access from the BFF after login. |
| `e2e/helpers/collections.ts` | `createDisposableCollection` opens `/collections/create`, submits a unique collection, and returns its id and name. Optional visibility and password create an unlisted collection. |
| `e2e/helpers/federationTwoSite.ts` | Env defaults and admin UI steps for the two-site `@federation` spec. |

`loginAndOpenUpload` signs in and opens `/models/upload`. Call it only from integrated specs. `publishDisposableModel` is integrated-only as well.

## Federation two-site (`@federation`)

Local only (not run in GitHub Actions). Exercises handshake, catalog sync, and import across two PolyBucket stacks.

1. From the repo root, generate trusted local TLS (requires [mkcert](https://github.com/FiloSottile/mkcert)), then start both sites:

   ```bash
   node dev/federation-e2e/setup-tls.mjs
   docker compose -f docker-compose.yml -f docker-compose.federation-e2e.yml up -d --build
   ```

   See [`dev/federation-e2e/README.md`](../../../dev/federation-e2e/README.md) for details.

2. Complete first-time setup in each site if prompted (`http://localhost:12001` for site A, `http://localhost:12003` for site B).

3. Export admin credentials (Development bootstrap defaults):

   ```bash
   export E2E_ADMIN_EMAIL=admin@polybucket.app
   export E2E_ADMIN_PASSWORD=Polybucket123
   ```

4. Optional overrides:

   | Variable | Default |
   | -------- | ------- |
   | `FED_E2E_SITE_A_BASE_URL` | `http://localhost:12001` |
   | `FED_E2E_SITE_B_HTTP_URL` | `http://localhost:12003` |
   | `FED_E2E_SITE_A_PUBLIC_URL` | `https://host.docker.internal:12443` |
   | `FED_E2E_SITE_B_PUBLIC_URL` | `https://host.docker.internal:12002` |
   | `FED_E2E_SKIP_PEER_PREP` | unset — site B is prepared automatically in `beforeAll` |
   | `FED_E2E_SITE_B_INVITE_CODE` | required when `FED_E2E_SKIP_PEER_PREP=1` (used to build an invite link when peer prep is skipped) |

5. Run Playwright against site A (reuse the running `client` container or point `POLYBUCKET_API_URL` at `http://localhost:11666`):

   ```bash
   cd frontend-next
   PLAYWRIGHT_PORT=12001 POLYBUCKET_API_URL=http://localhost:11666 \
     npx playwright test --grep "@federation"
   ```

Peer URLs use HTTPS with `Federation__AllowPrivatePeerUrls=true` on both APIs (see `docker-compose.federation-e2e.yml`). Caddy serves mkcert certificates on host ports `12443` (site A identity) and `12002` (site B identity). Playwright validates TLS when checking identity URLs; run `setup-tls.mjs` so the host trusts the mkcert CA.

Single-site federation admin smoke stays in `federation-smoke.spec.ts` (`@integrated` only).

Peer prep copies an **invite link** from site B (not only the raw invite code). The two-site spec pastes that link into site A’s handshake dialog and checks identity preview before initiating.
