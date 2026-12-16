# Frontend test gaps

This document records the frontend tests that PolyBucket still needs. It states the user behavior each test must protect, the layer that must own it, and the assertions that make the test done.

**Scope:** `frontend-next` (the PolyBucket web app) and its Playwright suite in `frontend-next/e2e`. Section 9 covers `marketplace/frontend`.

**Snapshot date:** 2026-12-16.

**Companion files**

| File | Purpose |
|------|---------|
| [`API_TEST_CHECKLIST.md`](API_TEST_CHECKLIST.md) | Backend controller and integration coverage. |
| [`frontend-next/e2e/helpers/README.md`](../frontend-next/e2e/helpers/README.md) | Fast lane versus integrated lane, credentials, and shared helpers. |

---

## 1. How to use this document

1. Take one gap id (for example `MDL-02`).
2. Add the test in the file named in that gap. Extend an existing test file when the gap says to extend it.
3. Follow Arrange, Act, Assert in every test.
4. Mock services in component tests. Do not call the real API from Vitest.
5. Keep a fast Playwright spec when one already exists. Add an integrated spec as a sibling file. Do not replace the fast spec.
6. When the gap is closed, change its status in the catalog from `open` to `done` and name the test.

A missing colocated `*.test.tsx` is not, by itself, a required test. Section 8 lists modules that do not need a dedicated test.

---

## 2. Test layers

| Layer | Location | What it must prove |
|-------|----------|--------------------|
| **Component** | `frontend-next/src/**/*.test.tsx` next to the component, Vitest | Rendered states, validation, and the service call that follows a user action. |
| **Service** | `frontend-next/src/**/*.test.ts` next to the module | Mapping, limits, tree updates, and storage rules with no page. |
| **Fast end-to-end** | `frontend-next/e2e/*.spec.ts` with tag `@fast` | The route, middleware, and BFF stay wired. Stub `**/api/polybucket/**` with `page.route`. Use `applyAuthenticatedProfileSession` when the test must not call login. |
| **Integrated end-to-end** | `frontend-next/e2e/*.integrated.spec.ts` with tag `@integrated` | A real session against the API. Call `skipWithoutIntegratedCreds()`. |

**Commands** (from `frontend-next/`):

```bash
npm run test:run
npx playwright test --grep "@fast"
npx playwright test --grep "@integrated"
npx playwright test --grep-invert "@integrated"
```

**CI limit:** `.github/workflows/frontend-e2e.yml` runs Playwright with `--grep-invert "@integrated"`. Integrated specs do not run on pull requests. A new integrated spec still has value for local and release checks. It does not protect `main` until a job runs that tag.

Playwright uses one project: Desktop Chrome. There is no mobile project.

---

## 3. Coverage snapshot

| Surface | Count | Notes |
|---------|------:|-------|
| Source modules under `frontend-next/src` | 408 | TypeScript and TSX, excluding tests. |
| Modules with a colocated test | 116 | About 28 percent. Many of the other files are UI primitives, skeletons, or one-line redirects (section 8). |
| Vitest files | 123 | |
| App routes (`page.tsx`) | 45 | 24 routes have a colocated page test. Several of those tests only assert a heading. |
| Playwright specs | 24 | 6 fast, 9 integrated, 9 untagged security or navigation specs. |
| BFF route handlers | 15 | Behavior lives in `src/lib/bff`, and that library is largely tested. Route files themselves have no tests. |

### 3.1 Routes with a page test

These files exist. Several are shallow. The catalog says when to extend them.

- Auth: login, register, forgot password, reset password, verify email.
- Admin: layout, dashboard, users, roles, models, system.
- Moderation: layout, models, reports, settings, banned users, audit logs.
- Account: my models; settings layout, profile, security, content, preferences, danger zone.

### 3.2 Behavior that is already proven

Do not add a second test for these cases.

| Area | Proven by |
|------|-----------|
| Login form, bad credentials, safe redirect, two-factor code and backup code | `app/(auth)/login/page.test.tsx`, `e2e/login.spec.ts` |
| Register closed, verify-email outcome, session after signup | `register/page.test.tsx` |
| Password reset mismatch, invalid token, invite wording | `reset-password/page.test.tsx` |
| Email verify confirm click, resend, missing token | `verify-email/page.test.tsx` |
| Forgot-password neutral message and rate limit | `forgot-password/page.test.tsx` |
| Admin and moderation route guards by role | `admin/layout.test.tsx`, `moderation/layout.test.tsx`, `lib/bff/middlewareAuth.test.ts`, `lib/auth/modelQueueAccess.test.ts` |
| Private-site redirect rules | `lib/auth/browseAccess.test.ts`, `lib/auth/privateSiteRedirect.test.ts`, `e2e/private-site.spec.ts` |
| Action-token query strip | `lib/bff/actionToken.test.ts`, `e2e/security-action-token.spec.ts` |
| Session seal, login and register cookie outcomes, impersonation flag | `lib/bff/session.test.ts`, `lib/bff/authOperations.test.ts` |
| Upload submit lock, single navigation after create | `model-upload-view.test.tsx`, `upload-wizard-footer.test.tsx`, `use-upload-wizard.test.ts` |
| Upload publish of `cube.stl` through review | `e2e/upload-publish.spec.ts`, `e2e/upload-publish.integrated.spec.ts` |
| Large multipart body through the BFF | `e2e/bff-large-model-upload.spec.ts`, `lib/bff/uploadProxyLimits.test.ts` |
| Edit sheet title save, unsaved close prompt, New version opens the publisher | `edit-model-sheet.test.tsx`, `e2e/edit-model-sheet.spec.ts` |
| Collection card, form avatar, detail password prompt | `collection-card.test.tsx`, `collection-form.test.tsx`, `collection-details-page.test.tsx` |
| Collection create, rename, delete, unlisted password | `e2e/collections-crud.integrated.spec.ts`, `e2e/unlisted-collection.spec.ts` |
| Comment list, post, like, reply, report, paging | `model-comments.test.tsx` |
| Model like toggle for a non-owner | `model-reactions.test.tsx`, `e2e/model-detail-engagement.integrated.spec.ts` |
| Add model to a collection | `add-to-collection-popover.test.tsx` and the engagement spec |
| Download policy (who may download) | `lib/auth/downloadAccess.test.ts` |
| Notification bell count, mark read, unsafe `actionUrl` | `notification-bell.test.tsx` |
| Danger zone export and delete confirmation | `settings/danger-zone/page.test.tsx` |
| Password change validation | `settings/security/page.test.tsx` |
| Active sessions list and revoke | `active-sessions-section.test.tsx` |
| Generated avatar save payload | `avatar-regenerate-section.test.tsx`, `e2e/settings-profile-avatar.spec.ts` |
| Follow button on a profile header | `profile-header.test.tsx` |
| Federation invite mask and handshake button lock | `federation-instance-section.test.tsx`, `federation-handshake-dialog.test.tsx`, `maskInviteCode.test.ts` |
| Federation peer path allowlist | `lib/bff/federationPeerProxy.test.ts` |
| Email settings and outbox | `email-settings-section.test.tsx`, `email-outbox-section.test.tsx` |
| User edit sheet and last-login display | `edit-user-sheet.test.tsx`, `users-tab.test.tsx` |
| Bulk delete confirmation phrase | `bulk-operations-tab.test.tsx` |

---

## 4. Priority

| Priority | Meaning | Add first |
|----------|---------|-----------|
| **P0** | A wrong result loses data, publishes content, or exposes a private resource. | Model download and delete, comment delete, moderation approve and reject, privacy toggles, two-factor settings, upload file limits. |
| **P1** | A core visitor or author path has no behavioral test. | Search page, model detail page, dashboard, setup wizard, version publish, follow persistence. |
| **P2** | An administrator can change site policy with no UI test. | Roles, auth settings, file types, federation catalog, plugins, theme, storage, categories. |
| **P3** | A pure helper can drift without a page failure. | Comment tree helpers, settings mappers, notification time format. |

---

## 5. P0 gaps

### MDL-01 Model download from the detail page

**Status:** done. Tests: `disables each download button when the visitor cannot download` and `shows the downloading label on the active row and leaves the other row enabled` in `model-details-files.test.tsx`; `downloads the archive once and ignores a second click while the request is in flight` and `disables download for an anonymous visitor on a private model` in `model-details-download.test.tsx`; `downloads one file from a published model` in `e2e/model-download.integrated.spec.ts`. **Layer:** component, then one integrated end-to-end test.

**Why:** `downloadAccess` decides who may download. `ModelDetailsPage` is the code that calls `downloadModel_DownloadModel` and the per-file download. That page component has no test. `model-details-page.test.tsx` only covers `buildCarouselItems`. A policy bug or a double-download bug ships a file the visitor must not receive.

**Now:** `ModelDetailsFileList` is also untested. It disables the button when `canDownload` is false and while that file id is in `downloadingFileIds`.

**Files:**

- Extend `src/components/models/model-details/model-details-page.test.tsx` with tests of `ModelDetailsPage`, or add `model-details-download.test.tsx` beside it if the page test file becomes too large.
- Add `src/components/models/model-details/model-details-files.test.tsx`.
- Add `e2e/model-download.integrated.spec.ts`.

**Scenarios:**

1. Arrange a signed-in user and a model with two files. Act: click the archive download. Assert: the client is called once, the browser receives one object URL, and a second click while the request is in flight does not call the client again.
2. Arrange `canDownload === false`. Act: render the file list. Assert: each download button is disabled and the click handler is not called.
3. Arrange an anonymous visitor on a private model. Act: click download. Assert: the page shows the sign-in message and does not call the download client.
4. Arrange one file id already in `downloadingFileIds`. Act: render the row. Assert: that row shows the downloading label and the other row stays enabled.
5. Integrated: sign in, open a published model, download one file, and assert the response status is 200. Skip when credentials are missing.

### MDL-02 Delete model

**Status:** done. Tests: `does not render when closed` and `closes on Escape unless a delete is in progress` in `delete-model-dialog.test.tsx`; `deletes the model once and leaves the detail route` and `keeps the dialog open after a failed delete until the owner confirms again` in `model-details-download.test.tsx`; `owner confirms delete and leaves the detail route` in `e2e/delete-model.spec.ts`. **Layer:** component and fast end-to-end.

**Why:** Delete is permanent. `DeleteModelDialog` traps focus and blocks Escape while `isDeleting` is true. Nothing asserts that, and nothing asserts that confirm calls `deleteModel_DeleteModel` once.

**Files:** `src/components/models/model-details/delete-model-dialog.test.tsx`. Extend the model details page test for the confirm call. Add a fast case to `e2e/edit-model-sheet.spec.ts` or a sibling `e2e/delete-model.spec.ts` with a stubbed delete.

**Scenarios:**

1. Arrange a closed dialog. Act: render. Assert: the dialog is not in the document.
2. Arrange an open dialog. Act: press Escape. Assert: `onClose` runs. Arrange `isDeleting`. Act: press Escape. Assert: `onClose` does not run.
3. Arrange the owner on the model page. Act: confirm delete. Assert: the delete client is called once with the model id and the page leaves the detail route.
4. Arrange a failed delete. Act: confirm. Assert: the dialog stays open and an error is shown. The client is not called a second time until the user confirms again.

### MDL-03 Comment delete and read-only comments

**Status:** done. Tests: `deletes a top-level comment and its reply and drops the count by one`, `deletes a reply without dropping the top-level count`, `does not delete a comment when the user dismisses confirm`, `keeps the comment and shows an error when delete fails`, `hides the composer and the action row when comments are read-only`, `shows Report and hides Delete when the user cannot delete the comment`, and `dislikes a comment and shows the server dislike count` in `model-comments.test.tsx`. Service: `updates a nested reply and leaves the parent text unchanged`, `removes a nested reply and keeps sibling replies`, and `copies like and dislike flags from the server result` in `commentsService.test.ts`. **Layer:** component. Extend `model-comments.test.tsx`.

**Why:** Delete removes the comment from the tree and decrements the top-level count only. Report and delete are mutually exclusive (`canDelete`). `canWrite={false}` must hide the composer and the action row. The existing file covers post, like, reply, report, and paging. It does not cover delete, dislike, a cancelled confirm, or a hidden comments policy.

**Scenarios:**

1. Arrange a comment with `canDelete`. Act: accept `window.confirm` and delete. Assert: `deleteComment` is called once, the comment and a nested reply of that id disappear, and the top-level count drops by one. A deleted reply must not drop the top-level count.
2. Arrange the user dismisses confirm. Act: click Delete. Assert: `deleteComment` is not called.
3. Arrange a failed delete. Act: confirm. Assert: the comment remains and an error toast is shown.
4. Arrange `canWrite={false}`. Act: render. Assert: there is no composer, no Like, and no Delete.
5. Arrange a comment with `canDelete === false`. Act: render. Assert: Report is shown and Delete is not.
6. Service test in `src/lib/services/commentsService.test.ts` for `removeCommentFromTree` and `updateCommentInTree`: a reply id updates the nested reply and leaves the parent text unchanged. `applyReaction` copies like and dislike flags from the server result.

### MDL-04 Upload file admission

**Status:** done. Tests: `accepts files up to the site cap and names the skipped count`, `skips an extension that is already at its type limit and keeps the other extension`, `accepts a file with no dot under the empty extension`, `rejects a disabled extension`, and `rejects a file larger than the type limit and smaller than the site limit` in `fileTypeSettingsService.test.ts`. Component: `shows the site cap message and queues only the admitted files` in `model-upload-view.test.tsx`. The files step does not render the admission message. The upload view does. **Layer:** service, then component.

**Why:** `admitUploadFiles` and `isFileTypeAllowed` enforce the site file cap, the per-extension cap, and the size cap. The only service test today is `partitionUploadFilesByAllowance`. A wrong cap lets an author queue files the API will reject, or drops legal files.

**File:** extend `src/lib/services/fileTypeSettingsService.test.ts`. Add `src/components/models/upload/upload-files-step.test.tsx` only after the service cases exist, to assert the message is shown on the files step.

**Scenarios:**

1. Arrange a site cap of 2 and 3 incoming files. Act: admit. Assert: 2 files are accepted and the message contains the site maximum and the skipped count.
2. Arrange a `.stl` type limit of 1 and one `.stl` already queued. Act: admit another `.stl` and one `.3mf`. Assert: only the `.3mf` is accepted and the message names `.stl`.
3. Arrange an extension that is disabled. Act: `isFileTypeAllowed`. Assert: false.
4. Arrange an enabled type whose `maxFileSizeBytes` is below the site maximum. Act: pass a file larger than the type limit and smaller than the site limit. Assert: false.
5. Arrange a file with no dot in the name. Act: admit. Assert: it counts under the empty extension and does not throw.

### MOD-01 Approve and reject a queued model

**Status:** done. Tests: `approves one queued model and ignores a second click while the request is in flight`, `keeps the row and shows an error when approve fails`, `rejects with an empty reason as undefined and then with the entered reason`, and `does not reject when the dialog is cancelled` in `model-queue-tab.test.tsx`; `rejects a disposable model and the author sees Rejected` in `e2e/moderation-decisions.integrated.spec.ts`. **Layer:** component, then integrated end-to-end.

**Why:** Approve publishes a model. Reject stores a reason the author can see. `moderation/models/page.test.tsx` only switches the Queue, Approved, and Rejected tabs. `e2e/moderation-smoke.spec.ts` only checks that the queue route loads, and it skips without moderator credentials.

**Files:** `src/components/moderation/model-queue-tab.test.tsx`. Extend `e2e/moderation-smoke.spec.ts` with an integrated sibling `e2e/moderation-decisions.integrated.spec.ts` if the smoke file must stay a load check.

**Scenarios:**

1. Arrange one queued model. Act: click Approve. Assert: `approveModel` is called once with that id, the row leaves the queue, and the button is disabled while the request is in flight.
2. Arrange a failed approve. Act: click Approve. Assert: the row stays and the error "The model was not approved." is shown.
3. Arrange the reject dialog. Act: submit a blank reason. Assert: `rejectModel` is called with `undefined` (the UI trims an empty reason away). Act again with `"not printable"`. Assert: the reason string is passed and the dialog closes.
4. Arrange the reject dialog open. Act: close it. Assert: `rejectModel` is not called.
5. Integrated, with `E2E_MODERATOR_EMAIL`: publish a disposable model that needs moderation, reject it with a reason, and assert the author-facing status. Skip when the moderator account is unset. Do not approve a shared fixture model.

### MOD-02 Resolve a report

**Status:** done. Tests: `resolves a report with the trimmed notes`, `does not resolve a report when the notes are blank`, `keeps the dialog open when resolve fails`, and `hides resolve when the user cannot handle reports` in `reports-table.test.tsx`. **Layer:** component.

**Why:** `reports/page.test.tsx` asserts the heading "Reports Dashboard" only. `ReportsTable` submits a resolution through `resolveReport`. A wrong id or a double submit marks the wrong report done.

**File:** `src/components/moderation/reports/reports-table.test.tsx`.

**Scenarios:**

1. Arrange one open report. Act: open Resolve, enter a resolution, confirm. Assert: `resolveReport` receives that report id and the trimmed text, and `onResolved` runs.
2. Arrange an empty resolution. Act: confirm. Assert: the client is not called.
3. Arrange a failed resolve. Act: confirm. Assert: the dialog stays open and the report remains in the table.
4. Arrange `canHandleReports === false` on `ReportsDashboard`. Act: render. Assert: the resolve action is absent.

### MOD-03 Unban a user

**Status:** open. **Layer:** component.

**Why:** `banned-users/page.test.tsx` only checks that `getBannedUsers` runs on mount. `BannedUsersTab` can call `unbanUser`. An accidental unban restores a banned account.

**File:** `src/components/moderation/banned-users-tab.test.tsx`.

**Scenarios:**

1. Arrange one banned user. Act: confirm unban. Assert: `unbanUser` is called with that user id and the row disappears after refresh.
2. Arrange the user cancels the confirm. Act: start unban. Assert: `unbanUser` is not called.
3. Arrange a failed unban. Act: confirm. Assert: the row remains and an error is shown.

### SET-01 Privacy toggles roll back

**Status:** done. Tests: `saves a private profile and leaves the other privacy fields unchanged` and `restores show email when the save fails` in `privacy-settings-section.test.tsx`; `renders the privacy section on the Privacy tab` in `settings/profile/page.test.tsx`; `keeps public profile off after reload and turns it back on` in `e2e/settings-saves.integrated.spec.ts`. **Layer:** component and one integrated end-to-end test.

**Why:** `PrivacySettingsSection` writes `isProfilePublic`, `showEmail`, `showLastLogin`, and `showStatistics` immediately. On failure it must restore the previous value. A stuck "private" toggle hides a profile, or a failed save shows private while the server stays public. The profile page test only checks that the form loads. `e2e/profile-dashboard.integrated.spec.ts` skips a private moderator profile. It does not save privacy.

**Files:** `src/components/settings/privacy-settings-section.test.tsx`. Extend `settings/profile/page.test.tsx` so the Privacy tab renders this section. Add the save to `e2e/settings-saves.integrated.spec.ts`.

**Scenarios:**

1. Arrange a public profile. Act: turn off Public profile. Assert: `updateUserProfile` is called with `isProfilePublic: false` and the other privacy fields unchanged, and the private notice is visible.
2. Arrange the update rejects. Act: toggle Show email. Assert: the toggle returns to the previous value and the error toast is shown.
3. Integrated: turn off public profile, reload, and assert the toggle stays off. Turn it back on before the test ends so later profile specs can open the user. Skip when credentials are missing.

### SET-02 Two-factor settings

**Status:** done. Tests: `shows enable when two-factor is off and hides disable`, `shows the secret and the QR code when setup starts`, `enables two-factor with a six-digit code and lists backup codes`, `keeps two-factor off when enable is rejected`, `disables two-factor with no password argument`, `shows an error and does not reload status when disable fails`, and `does not disable two-factor when the dialog is cancelled` in `two-factor-auth.test.tsx`; `shows the two-factor section on the Two-factor tab` in `settings/security/page.test.tsx`. **Layer:** component.

**Why:** Login already tests the second step. `TwoFactorAuth` on `/settings/security` starts enrollment, confirms a six-digit code, shows backup codes, and disables two-factor after a confirm dialog. Disable sends no password. `security/page.test.tsx` only submits the password form. A broken enroll flow locks the user out, or leaves two-factor marked on when the server rejected the code.

**File:** `src/components/settings/two-factor-auth.test.tsx`. Extend `security/page.test.tsx` to open the Two-factor tab and show this section.

**Scenarios:**

1. Arrange status `{ enabled: false }`. Act: render. Assert: the enable action is available and the disable action is not.
2. Arrange `initialize` returns a secret and otpauth URL. Act: start setup. Assert: the secret is shown and the QR code is present.
3. Arrange a six-digit code. Act: confirm enable. Assert: `enable` receives that code. When the response includes `backupCodes`, those codes are listed. The enable button stays disabled until the code length is 6.
4. Arrange enable returns `{ success: false }`. Act: submit. Assert: the error text is shown, the code stays in the field, and two-factor stays off.
5. Arrange status `{ enabled: true }`. Act: open Disable and confirm. Assert: `disable` is called with no password argument. Arrange `disable` rejects. Assert: the error "Failed to disable 2FA" is shown and `loadStatus` is not called from the failure path. Act: cancel the dialog. Assert: `disable` is not called.

### SET-03 Notification preference save

**Status:** open. **Layer:** component. Fast end-to-end already covers one toggle.

**Why:** `/settings/notifications` has no page test. `e2e/settings-saves.spec.ts` stubs one notification toggle. The page disables the event toggles when email is off, and it must keep the stored event values. A bug that clears mentions when email is turned off changes mail the user still wants.

**File:** `src/app/(main)/settings/notifications/page.test.tsx`.

**Scenarios:**

1. Arrange settings still loading. Act: render. Assert: the skeleton is shown and `updateSettings` is not called.
2. Arrange email on. Act: turn off Mentions. Assert: `updateSettings` is called with `{ notifyOnMentions: false }` only.
3. Arrange email off. Act: render. Assert: Mentions, Follows, Likes, and Comments are disabled, and their stored booleans are still passed through if the master toggle is turned on again.
4. Arrange `updateSettings` returns false. Act: toggle. Assert: the error toast is shown.

---

## 6. P1 gaps

### MDL-05 Model detail page states

**Status:** done. Tests: `shows the page skeleton while the model is loading`, `shows the not-found copy and does not mount comments when the model has no name`, `shows the error state and hides download actions when the model request fails`, `records one view for the model id`, `does not record a view when the session key is already set`, `does not mount comments for a federated model`, `does not mount comments when the site hides the comments section`, `mounts comments as read-only when the visitor cannot write`, and `disables reactions for the owner` in `model-details-page.test.tsx`. **Layer:** component. Extend the model details page test.

**Why:** The page records a view, loads the model, and chooses the carousel, the sidebar, and comments. Visitors currently have no component test for the not-found, load-error, or loading states. `recordModelView` must run once per model id. A second effect run must not post a second view in the same session key (`modelViewsService` already tests the key helper, not the page).

**Scenarios:**

1. Arrange `fetchModelById` pending. Act: render. Assert: the page skeleton is shown.
2. Arrange a 404. Act: render. Assert: the not-found copy is shown and comments are not requested.
3. Arrange a network error. Act: render. Assert: the error state is shown and download actions are absent.
4. Arrange a successful model. Act: render. Assert: `recordModelView` is called once with the model id.
5. Arrange a federated model, or a site policy where `canShowCommentsSection` is false. Act: render. Assert: `ModelComments` is not mounted. Arrange a normal model with `canWriteComments` false. Act: render. Assert: `ModelComments` is mounted with `canWrite` false. That is a different case from a hidden section.
6. Arrange the owner. Act: render the reaction control. Assert: the owner cannot react. This is covered for `ModelReactions` in isolation. Keep one page-level assertion so the page still passes `canReact={false}` for the owner.

### MDL-06 Carousel picks the viewer

**Status:** open. **Layer:** component.

**Why:** `ModelDetailsCarousel` lazy-loads the 3D viewer, the PDF viewer, or the markdown viewer from the file name. A wrong branch shows a download-only card for an STL, or loads the 3D viewer for a PDF.

**File:** `src/components/models/model-details/model-details-carousel.test.tsx`.

**Scenarios:**

1. Arrange an `.stl` item. Act: select it. Assert: the model-viewer slot is rendered (mock the lazy import).
2. Arrange a `.pdf` item. Act: select it. Assert: the PDF viewer slot is rendered and the model viewer is not.
3. Arrange a `.md` item. Act: select it. Assert: the markdown viewer slot is rendered.
4. Arrange an image URL that is not https in production mode. Act: render. Assert: the image source is rejected by `trustedImageSrc`.

### MDL-07 Publish a new version

**Status:** open. **Layer:** component and integrated end-to-end.

**Why:** `e2e/edit-model-sheet.spec.ts` asserts that New version opens the publisher. It does not save a version. `VersionEditor` has no test. `versioningAccess` is tested as a pure rule. The editor can still submit when versioning is disabled.

**Files:** `src/components/models/edit-model/version-editor.test.tsx`. Add `e2e/model-version.integrated.spec.ts`.

**Scenarios:**

1. Arrange versioning disabled for a non-owner. Act: render the editor. Assert: the save action is absent. The owner may still view history. Match `canViewModelVersionHistory` and `canMutateModelVersions`.
2. Arrange an empty version name. Act: save. Assert: the client is not called and the name error is shown.
3. Arrange a valid name and one new file. Act: save. Assert: the create-version call includes that name and file once.
4. Integrated: publish `cube.stl`, add a second version, reload the model, and assert the new version label is visible. Skip when credentials are missing.

### SRCH-01 Search page filters

**Status:** done. Tests: `resets the query and aborts the in-flight search when the dialog closes`, `shows model, user, and collection groups and opens the user profile`, and `shows the empty state when quick search fails` in `search-command.test.tsx`; `links a user to their profile`, `links a collection to its page`, and `shows the empty state when there are no results` in `search-results.test.tsx`; `searches with the type, sort, page, and page size from the query string`, `falls back to all types when the type parameter is unknown`, and `does not search when the query is blank` in `search/page.test.tsx`; `sends the model type and downloads sort on the search request` in `e2e/search-nav.spec.ts`. **Layer:** component and fast end-to-end.

**Why:** `SearchCommand` and `SearchResults` have no component tests. `/search` has no page test. `e2e/search-nav.spec.ts` opens the command palette, shows an empty state, shows one model hit, and renders the results shell. It does not change type, sort, or page, and it does not render user or collection hits.

**Files:** `src/components/search/search-command.test.tsx`, `src/components/search/search-results.test.tsx`, `src/app/(main)/search/page.test.tsx`. Extend `e2e/search-nav.spec.ts`.

**Scenarios:**

1. Arrange the command palette closed, then open it with a previous query. Act: close. Assert: the query and results reset, and the in-flight request is aborted.
2. Arrange `quickSearch` returns models, users, and collections. Act: type a query and wait for debounce (the hook is already tested). Assert: three groups render and choosing a user navigates to `/profile/{username}`.
3. Arrange `quickSearch` rejects. Act: search. Assert: the empty state is shown and the error does not throw.
4. Arrange the search page with `?q=hook&type=Users&sortBy=downloads&page=2`. Act: render. Assert: `search` is called with that type, sort, page, and `pageSize` 20. An unknown `type` falls back to All.
5. Arrange an empty `q`. Act: render. Assert: `search` is not called.
6. Fast end-to-end: choose Models, then change sort to Downloads, and assert the stub sees `type` and `sortBy` on the request.

### SRCH-02 Search request shape

**Status:** open. **Layer:** service.

**Why:** `search` and `quickSearch` build the query string. A renamed parameter returns an empty page while the UI looks correct.

**File:** `src/lib/services/searchService.test.ts`.

**Scenarios:**

1. Arrange a search with type, page, and sort. Act: call `search`. Assert: the client URL contains `query`, `page`, `pageSize`, `type`, `sortBy`, and `sortDescending=true` when sort is not relevance.
2. Arrange sort `relevance`. Act: call `search`. Assert: `sortDescending` is false.
3. Arrange `quickSearch("  hook  ")`. Act: call it. Assert: the request uses the trimmed query and a small page size.

### HOME-01 Dashboard recent models

**Status:** done. Tests: `shows one skeleton for each recent-model slot while loading`, `shows the empty state when there are no models`, `links each model card to the detail route`, and `shows the error state when the fetch fails` in `recent-models-section.test.tsx`; `follows the first recent model to the detail route` in `e2e/dashboard.spec.ts`. **Layer:** component and fast end-to-end.

**Why:** `/` redirects to `/dashboard`. The dashboard page, `DashboardContent`, and `RecentModelsSection` have no tests. `e2e/profile-dashboard.integrated.spec.ts` only checks that recent models or an empty state appear. It does not open a model from that list.

**Files:** `src/components/dashboard/recent-models-section.test.tsx`. Add a fast case to a new `e2e/dashboard.spec.ts`.

**Scenarios:**

1. Arrange `fetchRecentModels` pending. Act: render. Assert: the skeleton count matches the service constant used by the section.
2. Arrange an empty list. Act: render. Assert: the empty state is shown and there is no model link.
3. Arrange two models. Act: render. Assert: each card links to `/models/{id}`.
4. Arrange a failed fetch. Act: render. Assert: the error state is shown.
5. Fast end-to-end: stub two models, open `/dashboard` with public browsing, and follow the first card to the detail route.

### HOME-02 Collections bar

**Status:** open. **Layer:** component.

**Why:** The bar is on the dashboard and collection routes. Pin, unpin, and the empty state change which collections stay visible. `collectionsService.toggleFavorite` is tested at the service layer. The bar is not.

**File:** `src/components/collections/collections-bar.test.tsx` for `ConnectedCollectionsBar`.

**Scenarios:**

1. Arrange no favorite collections. Act: render. Assert: the empty hint is shown.
2. Arrange two favorites. Act: unpin the first. Assert: `toggleFavorite` is called for that id and the item leaves the bar after success.
3. Arrange a failed toggle. Act: unpin. Assert: the item stays.

### PROF-01 Profile collections tab and private profile

**Status:** open. **Layer:** component.

**Why:** Models, likes, and follow lists have component tests. `ProfileCollectionsTab` does not. The integrated profile spec loads the Collections tab but skips the private-profile case. Privacy (SET-01) must meet a visitor view: a private profile shows the private state and does not list models.

**Files:** `src/components/profile/profile-collections-tab.test.tsx`. Extend `profile-page-content.test.tsx`.

**Scenarios:**

1. Arrange the collections request pending, then empty, then two collections. Assert: skeleton, empty state, then two cards.
2. Arrange a private profile and a visitor. Act: render the page content. Assert: the private message is shown and the models tab does not fetch.
3. Arrange the owner of a private profile. Act: render. Assert: the owner still sees the tabs.

### AUTH-01 Setup wizard resume

**Status:** done. Tests: `sends a signed-out visitor to login`, `sends a non-admin to the home page`, `resumes on the email step when admin and storage are already configured`, `moves from storage to email after storage is saved`, and `completes setup once and leaves the setup route` in `setup/page.test.tsx`; `does not finish storage before a successful connection test` and `finishes storage after a successful test and a healthy API` in `StorageSetupStep.test.tsx`; `does not save a blank site name` and `saves a site name and contact email once` in `SiteEssentialsStep.test.tsx`; `continues with the security fields and does not call the API` in `SiteSecurityStep.test.tsx`; `skips the password change once` in `AdminAccountSetupStep.test.tsx`. **Layer:** component.

**Why:** First-time setup writes the admin, storage, email, and site records. `/setup` has no test. Login tests only assert that an admin is sent to `/setup`. `EmailSetupStep` is tested. The other steps and the resume rule are not. `resumeStepFromStatus` skips security (step 1) when storage is already configured. A wrong resume step can mark setup complete before storage exists.

**Files:** `src/app/(auth)/setup/page.test.tsx`, `src/setup/StorageSetupStep.test.tsx`, `src/setup/SiteEssentialsStep.test.tsx`, `src/setup/AdminAccountSetupStep.test.tsx`, `src/setup/SiteSecurityStep.test.tsx`.

**Scenarios:**

1. Arrange no user. Act: render setup. Assert: the router replaces `/login`.
2. Arrange a non-admin. Act: render. Assert: the router replaces `/`.
3. Arrange status with admin and storage done, email not done. Act: render. Assert: the email step is shown, not the admin step.
4. Arrange storage save success. Act: continue. Assert: the next step is email.
5. Arrange complete setup. Act: finish. Assert: the complete call runs once and the router leaves `/setup`.

### AUTH-02 Session context

**Status:** open. **Layer:** component.

**Why:** `AuthContext` loads `/api/auth/session`, logs in, and logs out. Page tests mock `useAuth`, so a session that never clears still passes those tests. Logout must clear the user even when the logout request fails, so a stale user is not shown as signed in.

**File:** `src/contexts/AuthContext.test.tsx`.

**Scenarios:**

1. Arrange `/api/auth/session` returns a user. Act: mount. Assert: `user` is that profile and `isLoading` becomes false.
2. Arrange the session endpoint returns 401. Act: mount. Assert: `user` is null.
3. Arrange login returns a user. Act: `login`. Assert: `user` updates.
4. Arrange the logout request fails. Act: `logout`. Assert: `user` is null. `clearSession` ignores the failed `POST /api/auth/logout` and still calls `persistUser(null)`.

### AUTH-03 Impersonation banner

**Status:** open. **Layer:** component and fast end-to-end.

**Why:** `lib/auth/impersonation.ts` and the BFF impersonation helpers are tested. `ImpersonationBanner` is the control an administrator uses to stop viewing another user. If stop fails, the UI must keep the banner so the administrator does not think they are themselves.

**File:** `src/components/auth/impersonation-banner.test.tsx`. Add a fast case in `e2e/security-rbac.spec.ts` or `e2e/admin-smoke.spec.ts` with a stubbed session that includes the impersonator.

**Scenarios:**

1. Arrange a session with no impersonator. Act: render. Assert: the banner is absent.
2. Arrange an impersonator. Act: render. Assert: the banner names the viewed user.
3. Arrange stop succeeds. Act: click Stop. Assert: `stopImpersonation` runs once.
4. Arrange stop fails. Act: click Stop. Assert: the banner remains.

### SET-04 Preferences and browse layout persist

**Status:** open. **Layer:** component. Fast end-to-end already saves one display preference.

**Why:** `preferences/page.test.tsx` renders sections and the mobile favorites control. It does not save. `BrowseLayoutSection` has no test. A bad merge can reset theme, measurement, or card size when the user changes one field.

**Files:** extend `settings/preferences/page.test.tsx`. Add `src/components/settings/browse-layout-section.test.tsx`.

**Scenarios:**

1. Arrange loaded settings. Act: change measurement to imperial and save. Assert: `updateSettings` receives the measurement change and does not clear unrelated keys.
2. Arrange a failed save. Act: save. Assert: the error toast is shown and the form stays dirty.
3. Arrange the layout tab. Act: choose list view and a large card. Assert: the settings payload uses those enum values. Invalid stored values still render as the defaults from `resolveModelBrowseLayout` (that helper is already tested).

### SET-05 Content defaults in local storage

**Status:** open. **Layer:** service. The content page test already saves upload defaults through the page.

**Why:** `getUploadDefaults` and `getCollectionDefaults` read `localStorage`. Corrupt JSON must fall back to the defaults (public upload, MIT license, private collection). A throw here breaks the upload form on load.

**File:** `src/lib/services/contentDefaultsService.test.ts`.

**Scenarios:**

1. Arrange no storage. Act: get upload defaults. Assert: privacy is Public and license is MIT.
2. Arrange a stored partial object. Act: get. Assert: missing fields use the defaults.
3. Arrange the string `not-json`. Act: get. Assert: the defaults return and the function does not throw.
4. Arrange `window` undefined (call the function with the storage branch skipped, or mock `window` absent). Act: get. Assert: the in-memory defaults return.
5. Act: `setCollectionDefaults({ visibility: "Unlisted" })`, then get. Assert: visibility is Unlisted.

### PROF-02 Follow failure

**Status:** open. **Layer:** component. Extend `profile-header.test.tsx`.

**Why:** The header test covers a successful follow. It does not cover unfollow or a failed follow. The button must stay on Follow when the request fails, so the count does not lie.

**Scenarios:**

1. Arrange the viewer already follows the user. Act: click Following. Assert: `unfollowUser` is called and the label returns to Follow.
2. Arrange `followUser` rejects. Act: click Follow. Assert: the label stays Follow.

Add one integrated case to `e2e/profile-dashboard.integrated.spec.ts`: follow another user, reload, and assert Following. Unfollow before the test ends. Skip when a second account is not configured. The moderator account is the second user when `E2E_MODERATOR_EMAIL` is set.

---

## 7. P2 gaps

These are administrator screens. The page tests that exist stop at the heading or the first fetch. Put the behavior on the tab component, not on another heading assertion.

### ADM-01 Roles

**Status:** done. **Layer:** component. Tests: `does not create a role when the name is blank`, `assigns the selected permission names`, `duplicates a role with the copied permissions`, `deletes a role only after confirm`, `hides delete when the role cannot be deleted`, `keeps the edit sheet open when the update fails`.

**Why:** `admin/roles/page.test.tsx` renders the heading and calls `getRoles`. `RolesTab` creates, updates, duplicates, and deletes roles and assigns permissions. Delete of a system role, or a save that drops permissions, changes who can moderate.

**File:** `src/components/admin/roles-tab.test.tsx`.

**Scenarios:**

1. Arrange a blank name. Act: create. Assert: the sheet **Create Role** button stays disabled and `createRole` is not called.
2. Arrange an existing role and two permissions. Act: save permissions. Assert: `assignPermissionsToRole` receives the role id and those permission names. The create sheet has no permission picker. `createRole` sends copied permissions as `initialPermissions`.
3. Arrange an existing role. Act: duplicate. Assert: the create form opens with the copied permissions and a new name, and delete is not called. Act: submit. Assert: `createRole` receives that name and the copied `initialPermissions`.
4. Arrange delete confirm. Act: confirm. Assert: `deleteRole` is called once. Act: cancel. Assert: it is not called. A role with `canBeDeleted: false` has no **Delete** item.
5. Arrange a failed update. Act: save. Assert: the sheet stays open.

### ADM-02 Users ban

**Status:** done. **Layer:** component. Tests: `bans a user with a reason`, `does not ban a user when the reason is empty`, `unbans a banned user`. Extend `users-tab.test.tsx`.

**Why:** The users tab test covers last-login text. Ban and unban from the admin users table are untested. Moderation unban is MOD-03. This gap is the admin users action, which also collects a ban reason.

**Scenarios:**

1. Arrange a user. Act: ban with a reason. Assert: `banUser` receives the user id and the reason.
2. Arrange an empty reason where the form requires one. Act: submit. Assert: `banUser` is not called.
3. Arrange a banned user. Act: unban. Assert: `unbanUser` receives that id.

### ADM-03 Authentication settings

**Status:** done. **Layer:** component. Tests: `saves a password policy change and keeps the other settings`, `shows the empty OAuth state when no providers are installed`, `shows an OAuth provider name when the plugin name is missing`, `keeps the password form dirty when the save fails`.

**Why:** `AuthTab` saves login method, lockout, and password policy, and lists OAuth providers. **Allow user registration** is on Site Settings. ADM-11 owns that save. Email verification on this screen is a link to System, Email.

**File:** `src/components/admin/auth-tab.test.tsx`. The route is `admin/auth/page.tsx` and has no page test. A page test that only renders `AuthTab` is optional if the tab test mounts the tab.

**Scenarios:**

1. Arrange loaded settings with strong passwords on. Act: turn **Require strong passwords** off and save the Password Policy section. Assert: `updateAuthenticationSettings` receives `requireStrongPasswords: false` and the other loaded fields unchanged.
2. Arrange no OAuth providers. Act: render. Assert: the empty state names the need for an OAuth plugin.
3. Arrange one provider. Act: render. Assert: its name is shown and a missing plugin does not throw.
4. Arrange a failed save. Act: save. Assert: the error is shown and the form stays dirty.

### ADM-04 File types and upload limits

**Status:** done. **Layer:** component. Tests: `saves a max size in bytes for the edited extension`, `does not save a non-numeric max size`, `disables the last enabled type in its category`.

**Why:** `FileTypesSection` and `AllowedFileTypesTable` change the limits that MDL-04 enforces. `admin/models/page.test.tsx` checks that settings load. It does not save a per-type size or a max-files value.

**File:** `src/components/admin/file-types-section.test.tsx`.

**Scenarios:**

1. Arrange one enabled `.stl` row. Act: set max size and save. Assert: the update payload contains that extension and byte value.
2. Arrange a non-numeric size. Act: save. Assert: the client is not called.
3. Arrange disable of the last enabled type. Act: save. Assert: the request sends `enabled: false` for that row only.

### ADM-05 Model configuration save

**Status:** done. **Layer:** component. Tests: `saves hidden comments and keeps download access`, `shows an error and keeps model configuration dirty when the save fails`.

**Why:** Comments, downloads, collections, and versioning flags on this screen are the policies the rest of the app reads. The models admin page test does not save them.

**File:** `src/components/admin/models-tab.test.tsx` or a test for `model-configuration-advanced-section.tsx`, matching where the save button lives.

**Scenarios:**

1. Arrange comments hidden. Act: save. Assert: the update payload sets the comments access value and does not reset download access.
2. Arrange a failed save. Act: save. Assert: the error is shown.

### ADM-06 Federation catalog actions

**Status:** done. **Layer:** component. Tests: `shows an empty state when there are no instances`, `creates an instance from a remote URL and ignores a blank URL`, `deletes an instance after confirm`, `imports a staged model once while the request is in flight`, `runs a health check once during the cooldown`.

**Why:** Handshake start and invite masking are tested. `FederationTab` also creates an instance, deletes it, syncs it, and imports a staged model. Import copies another instance's model into this site.

**File:** `src/components/admin/federation-tab.test.tsx`.

**Scenarios:**

1. Arrange an empty instance list. Act: render. Assert: the empty state is shown.
2. Arrange a valid remote URL. Act: create. Assert: `createFederatedInstance` receives that URL. Arrange a blank URL. Assert: the client is not called.
3. Arrange delete confirm. Act: confirm. Assert: `deleteFederatedInstance` is called once.
4. Arrange one staged model. Act: import. Assert: `importFederatedModel` receives that model id once. A second click while the request is in flight does not call it again.
5. Arrange health check. Act: run it twice inside the cooldown. Assert: the client runs once.

### ADM-07 Plugins reload and install

**Status:** open. **Layer:** component.

**Why:** `MarketplacePluginsSection` tests catalog search. `PluginsTab` calls `reloadPlugins`. Install is `installMarketplacePlugin`. A reload that ignores failure leaves the admin believing new plugins are live.

**Files:** `src/components/admin/plugins-tab.test.tsx`. Extend `marketplace-plugins-section.test.tsx` for install.

**Scenarios:**

1. Arrange installed plugins. Act: reload success. Assert: `reloadPlugins` is called once and the list reloads.
2. Arrange reload failure. Act: reload. Assert: the error is shown and the previous list remains.
3. Arrange a catalog row. Act: install. Assert: `installMarketplacePlugin` receives that plugin id. Arrange failure. Assert: the row is not marked installed.

### ADM-08 Theme save

**Status:** open. **Layer:** component.

**Why:** `/admin/theme` has no test. `ThemeTab` activates a preset and writes theme configuration. A partial save can blank the site name color or reset to the wrong preset.

**File:** `src/components/admin/theme-tab.test.tsx`.

**Scenarios:**

1. Arrange two presets. Act: activate the second. Assert: `activatePresetTheme` receives that id.
2. Arrange a configuration form. Act: save. Assert: the update payload includes the edited fields.
3. Arrange reset. Act: confirm. Assert: `resetThemeToDefault` is called once.

### ADM-09 Storage settings

**Status:** open. **Layer:** service and component.

**Why:** `formFromStorageSettings` and `formFromProviderDefaults` map secrets and endpoints. `getStorageApiErrorMessage` must not surface a raw stack. The setup storage step and the admin storage section both use these functions. A mapper that sends the placeholder password overwrites the stored secret.

**Files:** `src/lib/services/storageService.test.ts`. `src/components/admin/storage-settings-section.test.tsx`.

**Scenarios:**

1. Arrange stored settings with a secret. Act: map to the form. Assert: the password field is empty and the endpoint is kept.
2. Arrange stored settings and a blank secret field. Act: `formFromStorageSettings`. Assert: `secretKey` is `""` and `clearSecretKey` is false. A blank field must not set `clearSecretKey` to true.
3. Arrange provider defaults. Act: map. Assert: the endpoint and region match that provider.
4. Arrange an axios error with a response message. Act: `getStorageApiErrorMessage`. Assert: the message is the response text. Arrange a non-axios throw. Assert: the fallback string is returned.

### ADM-10 Categories

**Status:** open. **Layer:** component.

**Why:** `CategoriesSection` creates, renames, and deletes categories. Model upload and the detail sidebar show those names. Delete is blocked or confirmed in the UI. Nothing tests that confirm.

**File:** `src/components/admin/categories-section.test.tsx`.

**Scenarios:**

1. Arrange a blank name. Act: create. Assert: `createCategory` is not called.
2. Arrange a name and a color. Act: create. Assert: the payload contains both.
3. Arrange delete confirm. Act: confirm. Assert: `deleteCategory` is called once.

### ADM-11 Site settings merge

**Status:** open. **Layer:** service and component.

**Why:** `siteSettingsToCommand` fills null site fields with empty strings and default booleans (`allowPublicBrowsing` defaults to true, `allowUserRegistration` defaults to false). `mergeSiteSettingsPatch` is a shallow merge. A patch that replaces the whole object will turn public browsing off by accident. `SiteSettingsSection` has no test.

**Files:** `src/lib/services/siteSettingsForm.test.ts`. `src/components/admin/site-settings-section.test.tsx`.

**Scenarios:**

1. Arrange a settings object with null `siteName` and null `allowUserRegistration`. Act: convert to the command. Assert: `siteName` is `""` and `allowUserRegistration` is false.
2. Arrange a base with `allowPublicBrowsing: true`. Act: merge a patch of `{ siteName: "Bench" }`. Assert: browsing stays true and the name changes.
3. Arrange the section. Act: save a new site name. Assert: the update service receives the merged command.

### ADM-12 Moderation settings save

**Status:** open. **Layer:** component.

**Why:** `moderation/settings/page.test.tsx` renders the section. It does not save. The section controls whether new models wait for review.

**File:** `src/components/moderation/moderation-settings-section.test.tsx`.

**Scenarios:**

1. Arrange settings loaded. Act: require moderation and save. Assert: `updateModerationSettings` receives that flag.
2. Arrange a failed save. Act: save. Assert: the error is shown and the toggle returns to the loaded value if the component rolls back. If it does not roll back, assert the current behavior and record that as the expected contract in the test name.

### MOD-04 Audit log filters

**Status:** open. **Layer:** component.

**Why:** The audit page test only checks the first fetch. `AuditLogsTab` filters by action. A filter that forgets to pass the query shows another moderator's actions as if they were unfiltered.

**File:** `src/components/moderation/audit-logs-tab.test.tsx`.

**Scenarios:**

1. Arrange three log rows. Act: render. Assert: each action label is shown.
2. Arrange a filter control. Act: choose one action. Assert: the fetch is called with that action and the table drops the other rows after the response.

### AUTH-04 BFF route edges

**Status:** open. **Layer:** service or route test. Low volume. Do these after the P0 UI gaps.

**Why:** `src/app/api/**/route.ts` and `src/app/federation/**/route.ts` delegate to `lib/bff`. Those libraries are tested. Two route behaviors are not in the library tests:

1. `api/auth/login/route.ts` returns 400 when the body is not JSON.
2. `api/auth/impersonation/stop/route.ts` must clear the impersonation cookie even when the API stop call fails. Read the route before writing the assertion.

**File:** `src/lib/bff/authOperations.test.ts` if you move the JSON check into the helper. Otherwise a small route test next to the route is acceptable. Prefer the helper so the route stays a thin wrapper.

`middleware.ts` composes `browseAccess`, the end-to-end browsing override, session unseal, and `modelQueueAccess`. Those parts have unit tests. Add a middleware test only if a bug crosses two of those parts. Do not re-test each rule.

---

## 8. P3 gaps

Add these when you touch the module. They are pure functions. A component test is the wrong layer.

| Id | Module | What the test must assert |
|----|--------|---------------------------|
| LIB-01 | `lib/services/commentsService.ts` | Covered with MDL-03. `updateCommentInTree` updates a nested reply. `removeCommentFromTree` removes a nested reply and keeps siblings. |
| LIB-02 | `lib/services/notificationsService.ts` `formatNotificationTime` | `just now` under 60 seconds, `5m ago`, `3h ago`, `6d ago`, and a short calendar date at 7 days. A future timestamp yields `just now` because seconds are clamped at 0. |
| LIB-03 | `lib/services/userSettingsService.ts` `getDefaultSettings` | The default object includes email notifications on and the browse-layout defaults the preferences page expects. |
| LIB-04 | `lib/services/accountEmailService.ts` | `takeTokenFromUrl` reads `token` once and the caller can clear it. `resolvePasswordResetLinkUrl` uses the app origin for a relative path and rejects a protocol-relative path. `isEmailUnverifiedError` matches `email_unverified` only. |
| LIB-05 | `lib/services/registrationService.ts` `getRegisterApiErrorMessage` | A 409 returns the server message. An unknown error returns the fallback. |
| LIB-06 | `lib/utils/markdownParser.ts` | Unsafe HTML and `javascript:` links are stripped. Plain markdown still renders. Read the parser and assert its real output. |
| LIB-07 | `lib/utils/zipExtractor.ts` | A zip with one STL yields that file. A path that escapes the archive (`../`) is dropped. |
| LIB-08 | `services/twoFactorAuthService.ts` | Request paths for status, initialize, enable, and disable match the methods `TwoFactorAuth` calls. Mock the client. |

---

## 9. End-to-end gaps that are not a new page

These flows cross routes. Component tests do not prove the middleware and the BFF together.

| Id | Priority | Spec | What it must do |
|----|----------|------|-----------------|
| E2E-01 | P1 | `e2e/auth-recovery.spec.ts` with `@fast` | Forgot password shows the neutral confirmation. Reset password with a stubbed token shows success. Verify email removes the token from the URL. The unit pages and `security-action-token.spec.ts` cover pieces. This spec must walk the three screens in one file so the routes stay registered. |
| E2E-02 | P1 | `e2e/register.spec.ts` with `@fast` | Public registration shows the form. Closed registration shows the closed message. Stub `fetchRegistrationStatus`. |
| E2E-03 | P0 | `e2e/model-download.integrated.spec.ts` | See MDL-01. |
| E2E-04 | P1 | `e2e/model-version.integrated.spec.ts` | See MDL-07. |
| E2E-05 | P0 | `e2e/moderation-decisions.integrated.spec.ts` | Done. Test: `rejects a disposable model and the author sees Rejected`. See MOD-01. |
| E2E-06 | P1 | Extend `e2e/search-nav.spec.ts` | See SRCH-01 scenario 6. |
| E2E-07 | P1 | `e2e/dashboard.spec.ts` with `@fast` | See HOME-01. |
| E2E-08 | P1 | Extend `e2e/settings-saves.integrated.spec.ts` | Done. Test: `keeps public profile off after reload and turns it back on`. See SET-01. |
| E2E-09 | P2 | `e2e/admin-settings.integrated.spec.ts` | An admin opens Authentication, turns a harmless display setting (site name is safer than closing registration), saves, and sees the value after reload. Restore the original value. Skip without `E2E_ADMIN_EMAIL`. |
| E2E-10 | P2 | Extend `e2e/upload-publish.spec.ts` | A disallowed extension shows the rejection message and Review stays disabled. |
| E2E-11 | P1 | Fast spec for the impersonation banner | See AUTH-03. |
| E2E-12 | P2 | Mobile project in `playwright.config.ts` | One fast spec for the header: search opens, and the user menu opens, at a 390px width. Do not duplicate the whole suite. Add a second Playwright project only for that spec. |

Do not add an end-to-end test that deletes the shared E2E user, closes public registration on a shared server, or bans the moderator account.

---

## 10. Marketplace frontend

`marketplace/frontend` is a separate app. It has one Cypress file, `cypress/e2e/plugin-browsing.cy.ts`. That file checks the homepage title, the search box, category checkboxes, and the sort control when plugins exist. It does not assert search results.

| Id | What to add |
|----|-------------|
| MKT-01 | A component or Cypress test that types a query and asserts the visible plugin list changes to the stubbed matches. |
| MKT-02 | A plugin detail test: the name, version, and install button render for one plugin. |
| MKT-03 | An empty catalog test: the empty state is shown when the API returns no plugins. |

Do this work in `marketplace/frontend`. Do not mix it into `frontend-next/e2e`.

---

## 11. Do not add tests for these

These modules have no colocated test. Leave them unless a bug is in that file.

| Kind | Examples |
|------|----------|
| Redirect-only routes | `app/(main)/page.tsx` (`/dashboard`), `settings/page.tsx`, `settings/privacy/page.tsx`, `settings/uploads/page.tsx`, `settings/collections/page.tsx`, `settings/layout-preferences/page.tsx`. Test the destination screen. |
| Client redirects | `admin/page.tsx` to `/admin/dashboard`, `moderation/page.tsx` to `/moderation/models`. |
| UI primitives | `components/ui/**`, `components/primitives/**`, `components/ui/glass/**`. |
| Skeletons | `components/ui/skeletons/**`. |
| Brand marks | `components/brand/**`, `components/auth/print-layers-mark.tsx`. |
| Loading and root shell files | `loading.tsx`, `app/layout.tsx`, `app/not-found.tsx`, `app/error.tsx`, unless you are changing the error copy. |
| Generated client | `lib/api/client.ts`. |
| Theme class wiring | `components/theme/**`, `lib/theme/apply-site-theme.ts`, unless a theme save (ADM-08) needs one assertion that the CSS variables change. |
| Re-export barrels | `index.ts` files. |

`components/viewers/markdown-viewer.tsx` and `pdf-viewer.tsx` need a test only as the mocked child of MDL-06. Do not start a WebGL or PDF.js suite.

---

## 12. Definition of done for a gap

| Check | Required |
|-------|----------|
| Layer | The test is in the layer named on the gap. |
| Arrange, Act, Assert | Each test has all three parts. |
| Failure path | A P0 gap includes the failed request, not only the happy path. |
| Isolation | Component tests mock the service. They do not read a developer `.env`. |
| End-to-end lane | Integrated specs call `skipWithoutIntegratedCreds()` or the moderator and admin helpers. Fast specs do not call `loginAsTestUser`. |
| Shared data | Integrated tests create disposable models and collections with `e2eName` and delete them when the scenario says to restore state. |
| Catalog | This file's status for that id is `done`, with the test name. |

---

## 13. Suggested order

1. MDL-01, MDL-02, MDL-03, MDL-04.
2. MOD-01, MOD-02, SET-01, SET-02.
3. MDL-05, SRCH-01, HOME-01, AUTH-01.
4. ADM-01 through ADM-06.
5. P3 helpers while you are in the matching feature.
6. E2E-12 after the fast specs above exist.

One gap per pull request. Do not boil the admin suite into a single change.
