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

`loginAndOpenUpload` signs in and opens `/models/upload`. Call it only from integrated specs. `publishDisposableModel` is integrated-only as well.
