# Federation remaining work

Date: 2026-12-17

This file is the work list for federation. Several agents can take packages at the same time. Read this file before you change federation code.

The purpose of federation is in [ADR-001](decisions/001-why-polybucket-exists.md). Two sites that opt in can exchange public models. There is no central catalog.

## How to claim a package

1. Read the status table.
2. Choose one package whose status is `Ready` and whose dependencies are `Done` or `None`.
3. Change only that package status line to `In progress`, and add your name and the date.
4. Change only the files in that package.
5. When the done checks pass, set the status to `Done`.
6. Leave other package sections unchanged.

One package per agent. A second agent waits when the package they want is `In progress`.

## Words

Use these words. They match the code.

| Word | Meaning |
| --- | --- |
| Peer | The other PolyBucket site. Stored as `FederatedInstance`. |
| Sync | Pull the peer catalog into staged rows. |
| Staged model | One row in `FederatedModels` with `Direction = Incoming`. |
| Import | Copy a staged model into this site's library. |
| Local copy | One row in `Models` with `IsFederated = true`. |
| Shadow account | The local user `{remoteUsername}@{peer-host}`. This user cannot log in. The local copy uses this user as `AuthorId`. |

## What already works

Leave this path in place. Extend it. Do not replace it.

1. The operator turns federation on, sets an instance name, and keeps an invite code. The live switch is `SystemSetup` through `SiteFederationPolicy`. The public base URL comes from email settings, then `Instance:BaseUrl`, then the current request.
2. `GET /.well-known/polybucket` proves the remote site is PolyBucket and that federation is on.
3. `POST /api/federation/handshake/start` calls the peer. The peer checks the invite code. Both sites store encrypted tokens and set the peer to `Active`.
4. Peer HTTP uses the public paths under `/federation/...`. The Next.js app proxies those paths to `/api/federation/...`.
5. `POST /api/federation/instances/{id}/sync` reads `GET /federation/catalog` with the peer token. It writes or updates staged models. `FederationSyncWorker` repeats this for peers whose sync mode is `Automatic`.
6. The peer catalog returns public models that are not already local copies (`IsPublic` and `IsFederated == false`).
7. Import runs when the operator clicks Import, or when both of these are true: the peer has `AutoImportNewModels`, and the site setting **Enable model import (federation)** is on. `AutoImportNewModels` defaults to false. The site import switch defaults to off.
8. A successful import stores files at `models/{localModelId}/{fileName}` and inserts a public local copy. The staged row stores `LocalModelId`.
9. Recent Models on `/dashboard` loads `GET /api/models`. That query keeps public models. It includes local copies. A local copy shows a Remote stamp.

A sync with import left off stores staged models only. Those rows appear in **Admin → Federation → Catalog**. They do not appear on the dashboard. The sync result reports `DiscoveredCount` and `ImportedCount` separately.

## Status

| ID | Package | Status | Owner | Depends on |
| --- | --- | --- | --- | --- |
| WP-01 | Finish the local copy | Done | agent | None |
| WP-02 | Show a returned model again | Done | agent | None |
| WP-03 | Renew peer tokens | Done | agent | None |
| WP-04 | Remove local copies when a peer is deleted | Done | agent | None |
| WP-05 | Make the admin catalog explain sync and import | Done | agent | None |
| WP-06 | Publish deletions on the changes feed | Done | agent | None |
| WP-07 | Reject private-network peer URLs | Done | agent | None |
| WP-08 | Sync from the changes feed | Done | agent | WP-02, WP-06 |

## Rules for every package

- Follow the feature-folder layout already used under `backend/PolyBucket.Api/Features/Federation/`.
- Add tests in the Arrange, Act, Assert pattern. Extend the test class that already covers the file you change.
- Document any HTTP endpoint you add or change. Put each new endpoint in its own class.
- Do not add a database migration. The columns you need already exist.
- Do not edit a file owned by another open package.
- `DependencyInjectionMapping.cs` is shared. WP-03 may add one registration line. WP-07 may change only the `federation-outbound` handler block. No other package edits that file.
- Do not read or write the unused `FederationSettings` columns listed under [Leave these unused](#leave-these-unused).

## WP-01 Finish the local copy

Status: Done

The dashboard can show a local copy. The copy is thin. Categories and tags stay as JSON on the staged row. Import writes no moderation record, so a site that reviews uploads still publishes the copy at once. The non-compressed download path holds the whole file in memory. A shadow account can hit `MaxModelsPerUser` and then block later imports from that author.

### Owned files

- `backend/PolyBucket.Api/Features/Federation/Services/FederationImportService.cs`
- `backend/PolyBucket.Api/Features/Federation/Services/IFederationImportService.cs`
- `backend/PolyBucket.Api.Tests/Features/Federation/Services/FederationImportServiceTests.cs`
- `backend/PolyBucket.Api.Tests/Features/Federation/ImportFederatedModel/`

### Work

1. On create and on refresh, attach categories and tags to the local copy.
2. Match an existing category or tag by name. Create the missing category or tag when the name is new.
3. Send the new local copy through the same moderation enqueue path that a normal upload uses. A site with review required keeps the copy off the dashboard until a moderator approves it. A site with review off keeps the copy public.
4. Honor the site-wide model limit. Skip the per-user limit for the shadow account.
5. Stream file bytes to storage. Keep the compression path. Remove the full-file `MemoryStream` buffer on the uncompressed path.
6. Keep `IsFederated`, `RemoteInstanceId`, `RemoteModelId`, and the shadow account.

### Done when

- An imported model has the peer's categories and tags on the `Models` row.
- With moderation required, the copy is absent from `GET /api/models` until approval.
- With moderation off, the copy is present on `GET /api/models`.
- A second import of the same remote id still returns the existing copy.
- Tests cover category attach, the moderation gate, and a failed download that deletes uploaded keys.

## WP-02 Show a returned model again

Status: Done

Sync hides a local copy when the peer catalog no longer lists it: `IsPublic` becomes false and the staged status becomes `Deleted`.

When that model returns with the same metadata hash, sync marks the staged row `Synced` and stops. It does not set `IsPublic` back to true, because refresh runs only when the hash changes. The model stays off the dashboard.

The deletion loop also skips a staged row that is already `Deleted`, including one that just reappeared in the same sync.

### Owned files

- `backend/PolyBucket.Api/Features/Federation/SyncFederatedInstance/Domain/FederationCatalogSyncService.cs`
- `backend/PolyBucket.Api.Tests/Features/Federation/SyncFederatedInstance/`

### Work

1. Keep the full-catalog pull in this package. WP-08 owns the changes feed.
2. When a previously hidden local copy is in the catalog again, set `IsPublic` back to true when site moderation allows a public model.
3. Apply that restore when the metadata hash is unchanged.
4. Keep the hide behavior when the model is absent from the catalog.
5. Leave file deletion to WP-04. This package only changes visibility.

### Done when

- A local copy that was hidden because the peer dropped it becomes public again when the peer lists it with the same hash.
- A local copy whose hash changed still refreshes through `RefreshImportedModelAsync`.
- A model that stays absent stays non-public.
- Tests cover hide, same-hash return, and changed-hash return.

## WP-03 Renew peer tokens

Status: Done

Handshake tokens last 90 days. `ValidateTokenAsync` rejects an expired token. `TokenRenewalMode` defaults to `Automatic`. No worker reads `OurTokenExpiry` or `TheirTokenExpiry`. After 90 days, catalog calls fail and sync stops.

### Owned files

- `backend/PolyBucket.Api/Features/Federation/Services/FederationSyncWorker.cs`
- A new class under `backend/PolyBucket.Api/Features/Federation/Services/` for renewal
- `backend/PolyBucket.Api/Features/Federation/DependencyInjectionMapping.cs` (one registration line)
- `backend/PolyBucket.Api.Tests/Features/Federation/Services/FederationSyncWorkerTests.cs`
- New tests beside that file for the renewal class

### Work

1. For an active enabled peer with `TokenRenewalMode.Automatic`, renew before expiry. Use a margin of at least one day.
2. Renewal issues a new token the same way handshake does: this site signs the token it will later validate, and the audience is this site's peer row id.
3. Store the new value in `OurToken` and `OurTokenExpiry` after encryption.
4. Deliver the new token to the peer through the existing exchange path, or add one endpoint in its own controller class when no existing call can rotate `TheirToken`.
5. On `TokenRenewalMode.Manual`, leave the token unchanged.
6. A failed renewal logs the peer id and leaves the old token in place.
7. Register the new class with one line in `DependencyInjectionMapping.cs`.

### Done when

- A peer token inside the renewal margin is replaced and the peer can still call `GET /api/federation/catalog`.
- Manual renewal mode does not change the token.
- Tests cover the margin, manual mode, and a peer that is not `Active`.

## WP-04 Remove local copies when a peer is deleted

Status: Done

`DeleteFederatedInstanceAsync` deletes the peer row. The database then deletes staged rows (`OnDelete` cascade). The local copy, its files, and the shadow account remain. `LocalModelId` is set to null by `OnDelete.SetNull` on the staged row, so the library model is left behind with `IsFederated` still true.

### Owned files

- `backend/PolyBucket.Api/Features/Federation/DeleteFederatedInstance/`
- `backend/PolyBucket.Api/Features/Federation/Repository/FederationRepository.cs` (the delete method only)
- `backend/PolyBucket.Api.Tests/Features/Federation/DeleteFederatedInstance/`

### Work

1. Before the peer row is deleted, load staged rows for that peer that have `LocalModelId`.
2. Delete stored object keys for those local copies.
3. Delete the local copy rows that this peer imported.
4. Delete a shadow account when it has no remaining models and `CanLogin` is false.
5. Then delete the peer row.
6. A missing peer still returns not found. An already-missing file in storage still allows the database delete to finish.

### Done when

- After delete, `GET /api/models` does not return that peer's local copies.
- Object keys for those copies are deleted.
- A shadow account that still owns a model from another peer remains.
- Tests cover the model delete, the storage delete, and a shared shadow account.

## WP-05 Make the admin catalog explain sync and import

Status: Done

The staged catalog is the only admin list of peer models. After import, the row says Imported and the Import button goes away. The screen does not link to the local copy. The empty state does not say that the dashboard lists local copies only.

`GET /api/federation/models` returns local copies. The admin screen does not call it.

### Owned files

- `frontend-next/src/components/admin/federation-tab.tsx`
- `frontend-next/src/components/admin/federation-tab.test.tsx`
- `frontend-next/src/lib/services/adminService.ts` (federation client functions only)

### Work

1. On the staged catalog, state that Sync stores staged models and Import creates the library copy that Recent Models can show.
2. When `localModelId` is set, link the row to `/models/{localModelId}`.
3. Add an Import all action for staged rows that have no local copy and are not deleted. Call the existing import endpoint once per row. Keep the in-flight guard that already blocks a second click on one row.
4. Show `syncError` as it is shown today.
5. Keep handshake, instance edit, and health check behavior.

### Done when

- The catalog empty state tells the operator to run Sync, then Import.
- An imported row links to the local model page.
- Import all calls import once per pending row and ignores a second click while the first pass is running.
- Component tests cover the link, the empty state, and the single-click guard.

## WP-06 Publish deletions on the changes feed

Status: Done

`GET /api/federation/catalog/changes` lists created and updated public models. `DeletedModels` is always 0. A peer that syncs from this feed cannot learn that a model was removed. The sync client does not call this feed yet. WP-08 will.

### Owned files

- `backend/PolyBucket.Api/Features/Federation/GetCatalogChanges/`
- `backend/PolyBucket.Api.Tests/Features/Federation/GetCatalogChanges/`

### Work

1. Include a `deleted` entry for a public, non-federated model whose `DeletedAt` is after `since`.
2. Keep created and updated entries for models that are still public and not federated.
3. Set `DeletedModels` to the deleted entry count.
4. Keep the peer-token check.

### Done when

- A model deleted after `since` appears once with action `deleted`.
- A federated local copy does not appear.
- A private model does not appear.
- Tests cover created, updated, and deleted.

## WP-07 Reject private-network peer URLs

Status: Done

Handshake accepts any HTTPS URL. Create and update accept any absolute URL. Catalog and file calls use that stored URL. A peer URL can target a loopback address, a link-local address, or a private address. The well-known check does not reject those hosts.

### Owned files

- A new `FederationRemoteUrlPolicy` under `backend/PolyBucket.Api/Features/Federation/Services/`
- `backend/PolyBucket.Api/Features/Federation/DependencyInjectionMapping.cs` (the `federation-outbound` handler block only)
- `backend/PolyBucket.Api/Features/Federation/StartHandshake/Domain/StartHandshakeService.cs`
- `backend/PolyBucket.Api/Features/Federation/CreateFederatedInstance/Domain/CreateFederatedInstanceService.cs`
- `backend/PolyBucket.Api/Features/Federation/UpdateFederatedInstance/Domain/UpdateFederatedInstanceService.cs`
- `backend/PolyBucket.Api/Features/Federation/Services/FederationWellKnownClient.cs`
- The test classes for those three features, plus a new policy test

### Work

1. Add one policy that rejects a URL whose host is loopback, link-local, a private IPv4 range, or a unique-local IPv6 range.
2. Require HTTPS on create and update, matching handshake.
3. Call the policy from handshake start, create, and update.
4. Attach the policy to the `federation-outbound` handler so a stored URL is checked again before the request is sent.
5. Return the existing validation status for a bad URL (`400` on create and update, `400` on handshake).

### Done when

- `http://` and a private host are rejected on create, update, and handshake start.
- A public HTTPS host is still accepted.
- Tests cover loopback, a private IPv4 host, and a public HTTPS host.

## WP-08 Sync from the changes feed

Status: Done

Depends on WP-02 and WP-06.

Sync downloads every catalog page on every run (page size 50, up to 1000 pages). `since` exists on the catalog API. The sync client does not send it. The changes feed can list deletions only after WP-06.

### Owned files

- `backend/PolyBucket.Api/Features/Federation/SyncFederatedInstance/Domain/FederationCatalogSyncService.cs`
- `backend/PolyBucket.Api.Tests/Features/Federation/SyncFederatedInstance/FederationCatalogSyncServiceTests.cs`

WP-02 owns this service until WP-02 is `Done`. Start WP-08 only after that.

### Work

1. When the peer has `LastSyncAt`, request changes since that time.
2. Fetch full catalog records for created and updated ids.
3. Hide local copies for deleted ids. Use the restore rules from WP-02 when an id is created or updated again.
4. When the changes call fails, fall back to the full catalog pull.
5. Keep the first sync as a full pull when `LastSyncAt` is null.

### Done when

- A second sync requests changes since `LastSyncAt`.
- A deleted id hides the local copy.
- A failed changes call still completes a full pull.
- Tests cover the first sync, the second sync, and the fallback.

## Leave these unused

`FederationSettings` is a second configuration row. The running site reads federation enablement, instance name, contact, and invite code from `SystemSetup`. These `FederationSettings` columns have no reader on the request path:

- Key pair and key rotation (`PrivateKey`, `PublicKey`, `KeyRotationIntervalDays`)
- Discovery (`EnableDiscovery`, `DiscoveryTags`, `FederationInviteUrl`)
- Share filters (`ShareFeaturedModelsOnly`, `AllowNSFWContent`, `BlockedCategories`, `AllowedFileTypes`, `SharePublicModelsOnly`)
- Rate and size caps (`MaxRequestsPerMinute`, `MaxDownloadsPerHour`, `MaxBandwidthPerDay`, `MaxModelsPerInstance`, `MaxModelFileSizeBytes`)
- Backup fields, protocol version, and the statistic counters

The catalog already shares every public model that is not a local copy. That includes NSFW models. A later change can add a site setting on `SystemSetup` and a screen to edit it. That change needs a migration, so it is outside this list.

Also leave these unused:

- `FederationAuditLog` and `FederationAction`. Nothing writes them.
- `FederatedInstance.PublicKey` and `SharedSecret`. Tokens are HMAC JWTs. Each site signs the token it will validate.
- `FederationDirection.Outgoing`. Sync writes `Incoming` only.
- Model versions, comments, reactions, and collections on a local copy. The model page already blocks comments, reactions, edit, delete, and add-to-collection for `IsFederated`.
- A central directory of sites. ADR-001 forbids it.

`CreatedById` on a scheduled sync is `Guid.Empty`. That column has no foreign key. Leave it until a package has a real actor id to store.

## Current data path

1. Peer A publishes public models that are not local copies.
2. Peer B sync writes one staged row per catalog model.
3. Import on B writes files and one local copy, owned by the shadow account.
4. Recent Models on B reads local copies that are public and allowed by moderation.
5. Peer A does not list B's local copies. A copy is not shared onward.
