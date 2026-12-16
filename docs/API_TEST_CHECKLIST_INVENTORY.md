# API test checklist — controller inventory

Companion to [`API_TEST_CHECKLIST.md`](API_TEST_CHECKLIST.md). Regenerate after large API refactors:

```bash
python3 docs/scripts/generate_api_test_inventory.py
```

## Legend

| Col | Meaning |
|-----|----------|
| **Beh** | Y = behavioral unit (Moq/service assertions); S = smoke-only; — = none; ? = inconclusive |
| **Smoke** | S = listed in aggregate/route smoke test |
| **Int** | Y = slice-level host test; P = feature-wide only; — = none |
| **Gap** | Agent fills: missing scenarios from gotcha matrix |

---



## Federation

| Action | Controller | HTTP | Route | Auth / gates | Filters | Beh | Smoke | Int | Integration test | Unit tests | Gap notes |
|--------|------------|------|-------|--------------|---------|-----|-------|-----|------------------|------------|----------|
| CreateFederatedInstance | `CreateFederatedInstanceController` | Post | `api/federation/instances` | JWT; Fed:Mutation; Perm(PermissionConstants.ADMIN_SYSTEM_SETTINGS) | — | Y | — | Y | `Federation/CreateFederatedInstance/CreateFederatedInstanceIntegrationTests.cs` | `Federation/CreateFederatedInstance/CreateFederatedInstanceControllerTests.cs; Federation/CreateFederatedInstance/CreateFederatedInstanceServiceTests.cs` | Auth C1 C2 C3; Gates G1 G2; 401 403 400 201; federation off 403; blank name, blank URL, and relative URL 400; success stores Pending and trims the base URL |
| DeleteFederatedInstance | `DeleteFederatedInstanceController` | Delete | `api/federation/instances` | JWT; Fed:Mutation; Perm(PermissionConstants.ADMIN_SYSTEM_SETTINGS) | — | Y | — | Y | `Federation/DeleteFederatedInstance/DeleteFederatedInstanceIntegrationTests.cs` | `Federation/DeleteFederatedInstance/DeleteFederatedInstanceControllerTests.cs` | Auth C1 C2 C3; Gates G1 G2; 401 403 400 404 204; federation off 403; malformed id 400; unknown id 404; success removes the row |
| ExchangeToken | `ExchangeTokenController` | Post | `api/federation/handshake` | Fed:Peer | — | Y | — | Y | `Federation/ExchangeToken/ExchangeTokenIntegrationTests.cs` | `Federation/ExchangeToken/ExchangeTokenControllerTests.cs; Federation/ExchangeToken/ExchangeTokenServiceTests.cs` | Auth C8; Gate G2; 403 400 404 401 200; missing id or token 400; bad token and expired handshake 401; foreign token sets the peer Active and stores both tokens |
| GetCatalog | `GetCatalogController` | Get | `api/federation/catalog` | Fed:Peer | — | Y | — | Y | `Federation/GetCatalog/GetCatalogIntegrationTests.cs` | `Federation/GetCatalog/GetCatalogControllerTests.cs; Federation/GetCatalog/GetCatalogServiceTests.cs` | Auth C8; Gates G2 G8; 401 403 503 200; missing bearer, disabled peer, pending peer, and wrong audience 401; private and federated models omitted; page 0 and pageSize 0 clamp headers; since omits older models; private site peer token 200 |
| GetCatalogChanges | `GetCatalogChangesController` | Get | `api/federation/catalog` | Fed:Peer | — | Y | — | Y | `Federation/GetCatalogChanges/GetCatalogChangesIntegrationTests.cs` | `Federation/GetCatalogChanges/GetCatalogChangesControllerTests.cs; Federation/GetCatalogChanges/GetCatalogChangesServiceTests.cs` | Auth C8; Gate G2; 401 403 503 200; disabled, pending, and wrong audience 401; created and updated public models; private and federated omitted; omitted since includes public models |
| GetCatalogModelFile | `GetCatalogModelFileController` | Get | `api/federation/catalog` | Fed:Peer | — | Y | — | Y | `Federation/GetCatalogModelFile/GetCatalogModelFileIntegrationTests.cs` | `Federation/GetCatalogModelFile/GetCatalogModelFileControllerTests.cs; Federation/GetCatalogModelFile/GetCatalogModelFileServiceTests.cs` | Auth C8; Gate G2; 401 403 503 404 200; private model, federated model, and unknown file 404; public local file returns the bytes |
| GetFederatedInstance | `GetFederatedInstanceController` | Get | `api/federation/instances` | JWT; Fed:AdminRead; Perm(PermissionConstants.ADMIN_SYSTEM_SETTINGS) | — | Y | — | Y | `Federation/GetFederatedInstance/GetFederatedInstanceIntegrationTests.cs` | `Federation/GetFederatedInstance/GetFederatedInstanceControllerTests.cs` | Auth C1 C2 C3; Gates G1 G2 AdminRead; 401 403 404 200; federation off still 200; unknown id 404 |
| GetFederatedInstances | `GetFederatedInstancesController` | Get | `api/federation/instances` | JWT; Fed:AdminRead; Perm(PermissionConstants.ADMIN_SYSTEM_SETTINGS) | — | Y | — | Y | `Federation/GetFederatedInstances/GetFederatedInstancesIntegrationTests.cs` | `Federation/GetFederatedInstances/GetFederatedInstancesControllerTests.cs` | Auth C1 C2 C3; Gates G1 G2 G8 AdminRead; 401 403 200; federation off still 200; private site anonymous 401 with marker |
| GetFederatedModels | `GetFederatedModelsController` | Get | `api/federation/models` | JWT; Fed:AdminRead; Perm(PermissionConstants.ADMIN_SYSTEM_SETTINGS) | — | Y | — | Y | `Federation/GetFederatedModels/GetFederatedModelsIntegrationTests.cs` | `Federation/GetFederatedModels/GetFederatedModelsControllerTests.cs; Federation/GetFederatedModels/GetFederatedModelsServiceTests.cs` | Auth C1 C2 C3; Gates G1 G2 AdminRead; 401 403 200; local models omitted; page and pageSize clamp in the service; X-Page keeps 0 while the body uses the clamped page |
| GetFederationHealth | `GetFederationHealthController` | Get | `api/federation/health` | JWT; Fed:AdminRead; Perm(PermissionConstants.ADMIN_SYSTEM_SETTINGS) | — | Y | — | Y | `Federation/GetFederationHealth/GetFederationHealthIntegrationTests.cs` | `Federation/GetFederationHealth/GetFederationHealthControllerTests.cs` | Auth C1 C2 C3; Gates G1 G2 AdminRead; 401 403 404 200; federation off still 200; unknown id 404; reachable peer |
| GetFederationIdentity | `GetFederationIdentityController` | Get | `api/federation` | Fed:Peer | — | Y | — | Y | `Federation/GetFederationIdentity/GetFederationIdentityIntegrationTests.cs` | `Federation/GetFederationIdentity/GetFederationIdentityControllerTests.cs; Federation/GetFederationIdentity/GetFederationIdentityServiceTests.cs` | Auth C1; Gates G2 G8; 403 503 200; missing name 503; ready identity FederationEnabled true; private site anonymous 200 |
| GetStagedFederatedModels | `GetStagedFederatedModelsController` | Get | `api/federation/instances` | JWT; Fed:AdminRead; Perm(PermissionConstants.ADMIN_SYSTEM_SETTINGS) | — | Y | — | Y | `Federation/GetStagedFederatedModels/GetStagedFederatedModelsIntegrationTests.cs` | `Federation/GetStagedFederatedModels/GetStagedFederatedModelsControllerTests.cs` | Auth C1 C2 C3; Gates G1 G2 AdminRead; 401 403 404 200; federation off still 200; incoming rows for that instance only |
| ImportFederatedModel | `ImportFederatedModelController` | Post | `api/federation/models` | JWT; Fed:Mutation; Perm(PermissionConstants.ADMIN_SYSTEM_SETTINGS) | — | Y | — | Y | `Federation/ImportFederatedModel/ImportFederatedModelIntegrationTests.cs` | `Federation/ImportFederatedModel/ImportFederatedModelControllerTests.cs; Federation/ImportFederatedModel/ImportFederatedModelServiceTests.cs; Federation/Services/FederationImportServiceTests.cs` | Auth C1 C2 C3; Gates G1 G2; 401 403 400 201; federation off 403; missing ids 400; import disabled 403; inactive, missing remote, and second import 400; stubbed catalog stores the model |
| InitiateHandshake | `InitiateHandshakeController` | Post | `api/federation/handshake` | Fed:Peer | — | Y | — | Y | `Federation/InitiateHandshake/InitiateHandshakeIntegrationTests.cs` | `Federation/InitiateHandshake/InitiateHandshakeControllerTests.cs; Federation/InitiateHandshake/InitiateHandshakeServiceTests.cs` | Auth C1; Gate G2; 403 503 400 422 200; missing fields and non-HTTPS 400; wrong invite 422; valid well-known stores a handshake |
| RegenerateFederationInviteCode | `RegenerateFederationInviteCodeController` | Post | `api/federation` | JWT; Fed:Mutation | — | Y | — | Y | `Federation/RegenerateFederationInviteCode/RegenerateFederationInviteCodeIntegrationTests.cs` | `Federation/RegenerateFederationInviteCode/RegenerateFederationInviteCodeControllerTests.cs; Federation/RegenerateFederationInviteCode/RegenerateFederationInviteCodeServiceTests.cs` | Auth C1 C2 C3; Gate G2; 401 403 200; non-admin 403; federation off 403 from the filter; second call returns a different code |
| StartHandshake | `StartHandshakeController` | Post | `api/federation/handshake` | Admin role; Fed:Mutation | — | Y | — | Y | `Federation/StartHandshake/StartHandshakeIntegrationTests.cs` | `Federation/StartHandshake/StartHandshakeControllerTests.cs; Federation/StartHandshake/StartHandshakeServiceTests.cs` | Auth C1 C2 C3 C4; Gates G2 Admin; 401 403 400 503 422 200; system settings without the Admin role 403; missing name 503; remote reject 422; success stores an Active peer |
| SyncFederatedInstance | `SyncFederatedInstanceController` | Post | `api/federation/instances` | JWT; Fed:Mutation; Perm(PermissionConstants.ADMIN_SYSTEM_SETTINGS) | — | Y | — | Y | `Federation/SyncFederatedInstance/SyncFederatedInstanceIntegrationTests.cs` | `Federation/SyncFederatedInstance/SyncFederatedInstanceControllerTests.cs; Federation/SyncFederatedInstance/FederationCatalogSyncServiceTests.cs` | Auth C1 C2 C3; Gates G1 G2; 401 403 404 422 200; pending or no token 422; token that does not decrypt 422; catalog failure 422; stubbed catalog stages the model |
| UpdateFederatedInstance | `UpdateFederatedInstanceController` | Put | `api/federation/instances` | JWT; Fed:Mutation; Perm(PermissionConstants.ADMIN_SYSTEM_SETTINGS) | — | Y | — | Y | `Federation/UpdateFederatedInstance/UpdateFederatedInstanceIntegrationTests.cs` | `Federation/UpdateFederatedInstance/UpdateFederatedInstanceControllerTests.cs; Federation/UpdateFederatedInstance/UpdateFederatedInstanceServiceTests.cs` | Auth C1 C2 C3; Gates G1 G2; 401 403 400 404 200; federation off 403; bad URL, sync mode, and interval 400; omitted fields kept; blank interval cleared; UpdatedById is the caller |

## Filaments

| Action | Controller | HTTP | Route | Auth / gates | Filters | Beh | Smoke | Int | Integration test | Unit tests | Gap notes |
|--------|------------|------|-------|--------------|---------|-----|-------|-----|------------------|------------|----------|
| CreateFilament | `CreateFilamentController` | Post | `api/filaments` | public* | — | Y | — | — | `—` | `Filaments/CreateFilament/CreateFilamentControllerTests.cs` | |
| DeleteFilament | `DeleteFilamentController` | Delete | `api/filaments` | public* | — | Y | — | — | `—` | `Filaments/DeleteFilament/DeleteFilamentControllerTests.cs` | |
| GetAllFilaments | `GetAllFilamentsController` | Get | `api/filaments` | public* | — | Y | — | — | `—` | `Filaments/GetAllFilaments/GetAllFilamentsControllerTests.cs` | |
| GetFilamentById | `GetFilamentByIdController` | Get | `api/filaments` | public* | — | Y | — | — | `—` | `Filaments/GetFilamentById/GetFilamentByIdControllerTests.cs` | |
| UpdateFilament | `UpdateFilamentController` | Put | `api/filaments` | public* | — | Y | — | — | `—` | `Filaments/UpdateFilament/UpdateFilamentControllerTests.cs` | |

## Files

| Action | Controller | HTTP | Route | Auth / gates | Filters | Beh | Smoke | Int | Integration test | Unit tests | Gap notes |
|--------|------------|------|-------|--------------|---------|-----|-------|-----|------------------|------------|----------|
| GetFileConfig | `GetFileConfigController` | Get | `api/files` | public* | — | Y | — | — | `—` | `Files/GetFileConfig/Http/GetFileConfigControllerTests.cs` | Auth: C1, C2; Gates: G8; Errors: 200, 401 |
| GetSupportedExtensions | `GetSupportedExtensionsController` | Get | `api/files` | public* | — | Y | — | — | `—` | `Files/GetSupportedExtensions/Http/GetSupportedExtensionsControllerTests.cs` | Auth: C1; Gates: G8; Errors: 200, 401 |
| GetSupportedExtensionsByType | `GetSupportedExtensionsByTypeController` | Get | `api/files` | public* | — | — | — | — | `—` | `—` | Auth: C1; Errors: 200, 400 |
| StreamFileById | `StreamFileByIdController` | Get | `api/files` | public* | download-policy | Y | — | — | `—` | `Files/StreamFileById/Http/StreamFileByIdControllerTests.cs` | Auth: C1, C2; Gates: G6, G8; Errors: 200, 400, 401, 403, 404, 500 |
| StreamModelFile | `StreamModelFileController` | Get | `api/files` | public* | download-policy | Y | — | — | `—` | `Files/StreamModelFile/Http/StreamModelFileControllerTests.cs` | Auth: C1, C2; Gates: G6; Errors: 200, 400, 401, 403, 404, 500 |

## ModelModeration

| Action | Controller | HTTP | Route | Auth / gates | Filters | Beh | Smoke | Int | Integration test | Unit tests | Gap notes |
|--------|------------|------|-------|--------------|---------|-----|-------|-----|------------------|------------|----------|
| ApproveModel | `ApproveModelController` | Post | `api/moderation/models` | JWT; Perm(PermissionConstants.MODERATION_APPROVE_MODELS) | — | Y | S | Y | `ModelModeration/ApproveModel/ApproveModelIntegrationTests.cs` | `ModelModeration/ModelModerationControllerTests.cs; ModelModeration/ApproveModel/Http/ApproveModelControllerTests.cs` | Auth: C1,C2,C3 \| Gates: G1 \| States: pending,approved,rejected,private \| Errors: 401,403,404,409 \| Side: audit,notice \| Tests: ApproveModel_Anonymous_ReturnsUnauthorized; ApproveModel_ViewOnly_ReturnsForbidden; ApproveModel_PublicPending_ReturnsNoContent; ApproveModel_PrivatePending_StaysHidden; ApproveModel_Missing_ReturnsNotFound; ApproveModel_MalformedId_ReturnsNotFound; ApproveModel_AlreadyApproved_ReturnsConflict; ApproveModel_Rejected_ReturnsConflict |
| EditModeratorModel | `EditModeratorModelController` | Put | `api/moderation/models` | JWT; Perm(PermissionConstants.MODERATION_EDIT_MODELS) | — | Y | S | Y | `ModelModeration/EditModeratorModel/EditModeratorModelIntegrationTests.cs` | `ModelModeration/ModelModerationControllerTests.cs; ModelModeration/ModeratorEditModel/Http/ModeratorEditModelControllerTests.cs` | Auth: C1,C2,C3 \| Gates: G1 \| States: pending \| Errors: 400,401,403,404 \| Side: audit \| Tests: EditModeratorModel_Anonymous_ReturnsUnauthorized; EditModeratorModel_WithoutEditPermission_ReturnsForbidden; EditModeratorModel_Valid_ReturnsOk; EditModeratorModel_ShortName_ReturnsBadRequest; EditModeratorModel_ShortDescription_ReturnsBadRequest; EditModeratorModel_Missing_ReturnsNotFound |
| GetApprovedModels | `GetApprovedModelsController` | Get | `api/moderation/models` | JWT; Perm(PermissionConstants.MODERATION_VIEW_QUEUE) | — | Y | S | Y | `ModelModeration/GetApprovedModels/GetApprovedModelsIntegrationTests.cs` | `ModelModeration/ModelModerationControllerTests.cs; ModelModeration/GetApprovedModels/Http/GetApprovedModelsControllerTests.cs` | Auth: C1,C2,C3 \| Gates: G1 \| States: approved,pending,rejected \| Errors: 401,403 \| Side: none \| Tests: GetApprovedModels_Anonymous_ReturnsUnauthorized; GetApprovedModels_WithoutPermission_ReturnsForbidden; GetApprovedModels_WithPermission_ReturnsReviewedApprovals; GetApprovedModels_PagePastEnd_ReturnsEmptyPage |
| GetModelForModeration | `GetModelForModerationController` | Get | `api/moderation/models` | JWT; Perm(PermissionConstants.MODERATION_EDIT_MODELS) | — | Y | S | Y | `ModelModeration/GetModelForModeration/GetModelForModerationIntegrationTests.cs` | `ModelModeration/ModelModerationControllerTests.cs; ModelModeration/GetModelForModeration/Http/GetModelForModerationControllerTests.cs` | Auth: C1,C2,C3 \| Gates: G1 \| States: pending \| Errors: 401,403,404 \| Side: none \| Tests: GetModelForModeration_Anonymous_ReturnsUnauthorized; GetModelForModeration_WithoutEditPermission_ReturnsForbidden; GetModelForModeration_WithEditPermission_ReturnsModel; GetModelForModeration_Missing_ReturnsNotFound |
| GetModelModerationStatus | `GetModelModerationStatusController` | Get | `api/models` | JWT | — | Y | — | Y | `ModelModeration/GetModelModerationStatus/GetModelModerationStatusIntegrationTests.cs` | `ModelModeration/GetModelModerationStatus/Http/GetModelModerationStatusControllerTests.cs` | Auth: C1,C2,C3,C5 \| Gates: none \| States: pending,approved,deleted \| Errors: 401,403,404 \| Side: none \| Tests: GetModelModerationStatus_Anonymous_ReturnsUnauthorized; GetModelModerationStatus_Missing_ReturnsNotFound; GetModelModerationStatus_Deleted_ReturnsNotFound; GetModelModerationStatus_OtherUser_ReturnsForbidden; GetModelModerationStatus_AuthorPending_ReturnsStatus; GetModelModerationStatus_Moderator_ReturnsReviewer; GetModelModerationStatus_Admin_ReturnsReviewer; GetModelModerationStatus_NoRecord_ReturnsNullStatus |
| GetModelsAwaitingModeration | `GetModelsAwaitingModerationController` | Get | `api/moderation/models` | JWT; Perm(PermissionConstants.MODERATION_VIEW_QUEUE) | — | Y | S | Y | `ModelModeration/GetModelsAwaitingModeration/GetModelsAwaitingModerationIntegrationTests.cs` | `ModelModeration/ModelModerationControllerTests.cs; ModelModeration/GetModelsAwaitingModeration/Http/GetModelsAwaitingModerationControllerTests.cs` | Auth: C1,C2,C3 \| Gates: G1 \| States: pending,approved,rejected,private,deleted \| Errors: 400,401,403 \| Side: none \| Tests: GetModelsAwaitingModeration_Anonymous_ReturnsUnauthorized; GetModelsAwaitingModeration_WithoutPermission_ReturnsForbidden; GetModelsAwaitingModeration_WithPermission_ReturnsPendingModels; GetModelsAwaitingModeration_InvalidPaging_ReturnsBadRequest; GetModelsAwaitingModeration_Empty_ReturnsZero |
| GetModerationSettings | `GetModerationSettingsController` | Get | `api/moderation/models` | JWT; Perm(PermissionConstants.MODERATION_VIEW_QUEUE) | — | Y | S | Y | `ModelModeration/GetModerationSettings/GetModerationSettingsIntegrationTests.cs` | `ModelModeration/ModelModerationControllerTests.cs; ModelModeration/GetModerationSettings/Http/GetModerationSettingsControllerTests.cs` | Auth: C1,C2,C3 \| Gates: G1 \| States: none \| Errors: 401,403 \| Side: none \| Tests: GetModerationSettings_Anonymous_ReturnsUnauthorized; GetModerationSettings_WithoutPermission_ReturnsForbidden; GetModerationSettings_WithPermission_ReturnsFlags |
| GetRejectedModels | `GetRejectedModelsController` | Get | `api/moderation/models` | JWT; Perm(PermissionConstants.MODERATION_VIEW_QUEUE) | — | Y | — | Y | `ModelModeration/GetRejectedModels/GetRejectedModelsIntegrationTests.cs` | `ModelModeration/GetRejectedModels/Http/GetRejectedModelsControllerTests.cs` | Auth: C1,C2,C3 \| Gates: G1 \| States: rejected,approved,pending \| Errors: 401,403 \| Side: none \| Tests: GetRejectedModels_Anonymous_ReturnsUnauthorized; GetRejectedModels_WithoutPermission_ReturnsForbidden; GetRejectedModels_WithPermission_ReturnsRejection |
| RejectModel | `RejectModelController` | Post | `api/moderation/models` | JWT; Perm(PermissionConstants.MODERATION_REJECT_MODELS) | — | Y | S | Y | `ModelModeration/RejectModel/RejectModelIntegrationTests.cs` | `ModelModeration/ModelModerationControllerTests.cs; ModelModeration/RejectModel/Http/RejectModelControllerTests.cs` | Auth: C1,C2,C3 \| Gates: G1 \| States: pending,approved \| Errors: 400,401,403,404,409 \| Side: audit,notice \| Tests: RejectModel_Anonymous_ReturnsUnauthorized; RejectModel_ApproveOnly_ReturnsForbidden; RejectModel_Disabled_ReturnsForbidden; RejectModel_MissingReason_ReturnsBadRequest; RejectModel_WhitespaceReason_ReturnsBadRequest; RejectModel_Pending_ReturnsNoContent; RejectModel_NotPending_ReturnsConflict; RejectModel_Missing_ReturnsNotFound |
| UpdateModerationSettings | `UpdateModerationSettingsController` | Put | `api/moderation/models` | JWT; Perm(PermissionConstants.ADMIN_SYSTEM_SETTINGS) | — | Y | S | Y | `ModelModeration/UpdateModerationSettings/UpdateModerationSettingsIntegrationTests.cs` | `ModelModeration/ModelModerationControllerTests.cs; ModelModeration/UpdateModerationSettings/Http/UpdateModerationSettingsControllerTests.cs` | Auth: C1,C2,C3 \| Gates: G1 \| States: pending,approved \| Errors: 401,403 \| Side: none \| Tests: UpdateModerationSettings_Anonymous_ReturnsUnauthorized; UpdateModerationSettings_Moderator_ReturnsForbidden; UpdateModerationSettings_Admin_PersistsFlags; UpdateModerationSettings_AutoApprove_ChangesTheNextUpload |

## Models

| Action | Controller | HTTP | Route | Auth / gates | Filters | Beh | Smoke | Int | Integration test | Unit tests | Gap notes |
|--------|------------|------|-------|--------------|---------|-----|-------|-----|------------------|------------|----------|
| AddCategoryToModel | `AddCategoryToModelController` | Post | `api/models` | JWT; Perm(PermissionRequirement.Any, PermissionConstants.MODEL...) | — | S | S | Y | `Models/AddCategoryToModel/AddCategoryToModelControllerTests.cs` | `Models/ModelsControllerTests.cs; Models/AddCategoryToModel/AddCategoryToModelControllerTests.cs` | |
| AddTagToModel | `AddTagToModelController` | Post | `api/models` | JWT; Perm(PermissionRequirement.Any, PermissionConstants.MODEL...) | — | S | S | Y | `Models/AddTagToModel/AddTagToModelControllerTests.cs` | `Models/ModelsControllerTests.cs; Models/AddTagToModel/AddTagToModelControllerTests.cs` | |
| CreateModel | `CreateModelController` | Post | `api/models` | public* | upload-policy | S | S | Y | `Models/CreateModel/CreateModelIntegrationTests.cs` | `Models/ModelsControllerTests.cs` | |
| CreateModelVersion | `CreateModelVersionController` | Post | `api/models` | JWT; Perm(PermissionRequirement.Any, PermissionConstants.MODEL...) | versioning | Y | S | Y | `Models/CreateModelVersion/CreateModelVersionIntegrationTests.cs` | `Models/ModelsControllerTests.cs; Models/CreateModelVersion/CreateModelVersionControllerTests.cs` | |
| DeleteAllModels | `DeleteAllModelsController` | Delete | `api/admin/models` | JWT; Perm(PermissionConstants.ADMIN_MANAGE_USERS) | — | Y | S | P | `Models/ModelVersioningAccessIntegrationTests.cs` | `Models/ModelsControllerTests.cs; Models/DeleteAllModels/Http/DeleteAllModelsControllerTests.cs` | |
| DeleteModel | `DeleteModelController` | Delete | `api/models` | JWT; Perm(PermissionRequirement.Any, PermissionConstants.MODEL...) | — | S | S | Y | `Models/DeleteModelVersion/DeleteModelVersionIntegrationTests.cs` | `Models/ModelsControllerTests.cs` | |
| DeleteModelVersion | `DeleteModelVersionController` | Delete | `api/models` | JWT; Perm(PermissionRequirement.Any, PermissionConstants.MODEL...) | versioning | Y | S | Y | `Models/DeleteModelVersion/DeleteModelVersionIntegrationTests.cs` | `Models/ModelsControllerTests.cs; Models/DeleteModelVersion/DeleteModelVersionControllerTests.cs` | |
| DislikeModel | `DislikeModelController` | Post | `api/models` | JWT | — | Y | — | P | `Models/ModelVersioningAccessIntegrationTests.cs` | `Models/DislikeModel/DislikeModelControllerTests.cs` | |
| DownloadModel | `DownloadModelController` | Get | `api/models` | public* | download-policy | Y | S | Y | `Models/DownloadModel/DownloadModelAccessIntegrationTests.cs` | `Models/ModelsControllerTests.cs; Models/DownloadModel/Http/DownloadModelControllerTests.cs` | |
| GenerateCustomThumbnail | `GenerateCustomThumbnailController` | Post | `api/models` | JWT | — | Y | S | P | `Models/ModelVersioningAccessIntegrationTests.cs` | `Models/ModelsControllerTests.cs; Models/GenerateCustomThumbnail/Http/GenerateCustomThumbnailControllerTests.cs` | |
| GenerateModelPreview | `GenerateModelPreviewController` | Post | `api/models` | JWT | — | Y | S | Y | `Models/GenerateModelPreview/ModelPreviewWorkerIntegrationTests.cs` | `Models/ModelsControllerTests.cs; Models/GenerateModelPreview/GenerateModelPreviewControllerTests.cs` | |
| GetModelById | `GetModelByIdController` | Get | `api/models` | public* | — | Y | S | P | `Models/ModelVersioningAccessIntegrationTests.cs` | `Models/ModelsControllerTests.cs; Models/GetModelById/GetModelByIdControllerTests.cs` | |
| GetModelByUserId | `GetModelByUserIdController` | Get | `api/models` | JWT | — | S | S | Y | `Models/GetModelByUserId/GetModelByUserIdIntegrationTests.cs` | `Models/ModelsControllerTests.cs` | |
| GetModelPreview | `GetModelPreviewController` | Get | `api/models` | public* | — | Y | S | P | `Models/ModelVersioningAccessIntegrationTests.cs` | `Models/ModelsControllerTests.cs; Models/GetModelPreview/Http/GetModelPreviewControllerTests.cs` | |
| GetModelThumbnail | `GetModelThumbnailController` | Get | `api/models` | public* | — | Y | — | P | `Models/ModelVersioningAccessIntegrationTests.cs` | `Models/GetModelThumbnail/GetModelThumbnailControllerTests.cs` | |
| GetModelVersions | `GetModelVersionsController` | Get | `api/models` | public* | — | Y | S | Y | `Models/GetModelVersions/GetModelVersionsIntegrationTests.cs` | `Models/ModelsControllerTests.cs; Models/GetModelVersions/GetModelVersionsControllerTests.cs` | |
| GetModels | `GetModelsController` | Get | `api/models` | public* | — | Y | S | P | `Models/ModelVersioningAccessIntegrationTests.cs` | `Models/ModelsControllerTests.cs; Models/GetModels/Http/GetModelsControllerTests.cs` | |
| LikeModel | `LikeModelController` | Post | `api/models` | JWT | — | Y | S | Y | `Models/LikeModel/LikeModelIntegrationTests.cs` | `Models/ModelsControllerTests.cs; Models/LikeModel/LikeModelControllerTests.cs` | |
| RecordModelView | `RecordModelViewController` | Post | `api/models` | public* | — | Y | — | P | `Models/ModelVersioningAccessIntegrationTests.cs` | `Models/RecordModelView/RecordModelViewControllerTests.cs` | |
| RemoveCategoryFromModel | `RemoveCategoryFromModelController` | Delete | `api/models` | JWT; Perm(PermissionRequirement.Any, PermissionConstants.MODEL...) | — | S | S | Y | `Models/RemoveCategoryFromModel/RemoveCategoryFromModelControllerTests.cs` | `Models/ModelsControllerTests.cs; Models/RemoveCategoryFromModel/RemoveCategoryFromModelControllerTests.cs` | |
| RemoveModelDislike | `RemoveModelDislikeController` | Delete | `api/models` | JWT | — | — | — | P | `Models/ModelVersioningAccessIntegrationTests.cs` | `—` | |
| RemoveTagFromModel | `RemoveTagFromModelController` | Delete | `api/models` | JWT; Perm(PermissionRequirement.Any, PermissionConstants.MODEL...) | — | S | S | Y | `Models/RemoveTagFromModel/RemoveTagFromModelControllerTests.cs` | `Models/ModelsControllerTests.cs; Models/RemoveTagFromModel/RemoveTagFromModelControllerTests.cs` | |
| UnlikeModel | `UnlikeModelController` | Delete | `api/models` | JWT | — | — | — | P | `Models/ModelVersioningAccessIntegrationTests.cs` | `—` | |
| UpdateModel | `UpdateModelController` | Put | `api/models` | JWT; Perm(PermissionRequirement.Any, PermissionConstants.MODEL...) | — | S | S | Y | `Models/UpdateModelVersion/UpdateModelVersionIntegrationTests.cs` | `Models/ModelsControllerTests.cs` | |
| UpdateModelVersion | `UpdateModelVersionController` | Put | `api/models` | JWT; Perm(PermissionRequirement.Any, PermissionConstants.MODEL...) | versioning | Y | S | Y | `Models/UpdateModelVersion/UpdateModelVersionIntegrationTests.cs` | `Models/ModelsControllerTests.cs; Models/UpdateModelVersion/UpdateModelVersionControllerTests.cs` | |

## Notifications

| Action | Controller | HTTP | Route | Auth / gates | Filters | Beh | Smoke | Int | Integration test | Unit tests | Gap notes |
|--------|------------|------|-------|--------------|---------|-----|-------|-----|------------------|------------|----------|
| GetNotifications | `GetNotificationsController` | Get | `api/notifications` | JWT | — | Y | — | P | `Notifications/NotificationsIntegrationTests.cs` | `Notifications/GetNotificationsControllerTests.cs` | |
| GetUnreadNotificationCount | `GetUnreadNotificationCountController` | Get | `api/notifications` | JWT | — | Y | — | P | `Notifications/NotificationsIntegrationTests.cs` | `Notifications/GetUnreadNotificationCountControllerTests.cs` | |
| MarkAllNotificationsRead | `MarkAllNotificationsReadController` | Post | `api/notifications` | JWT | — | Y | — | P | `Notifications/NotificationsIntegrationTests.cs` | `Notifications/MarkAllNotificationsReadControllerTests.cs` | |
| MarkNotificationRead | `MarkNotificationReadController` | Post | `api/notifications` | JWT | — | Y | — | P | `Notifications/NotificationsIntegrationTests.cs` | `Notifications/MarkNotificationReadControllerTests.cs` | |

## Plugins

| Action | Controller | HTTP | Route | Auth / gates | Filters | Beh | Smoke | Int | Integration test | Unit tests | Gap notes |
|--------|------------|------|-------|--------------|---------|-----|-------|-----|------------------|------------|----------|
| ApplyTheme | `ApplyThemeController` | Post | `api/plugins/themes` | JWT | — | — | — | Y | `Plugins/ApplyTheme/ApplyThemeIntegrationTests.cs` | `—` | |
| GetActiveThemes | `GetActiveThemesController` | Get | `api/plugins/themes` | JWT | — | — | — | Y | `Plugins/GetActiveThemes/GetActiveThemesIntegrationTests.cs` | `—` | |
| GetDefaultMetadata | `GetDefaultMetadataController` | Get | `api/plugins/metadata` | JWT | — | — | — | Y | `Plugins/GetDefaultMetadata/GetDefaultMetadataIntegrationTests.cs` | `—` | |
| GetInstalledPluginAsset | `GetInstalledPluginAssetController` | Get | `api/plugins/installed` | JWT | — | — | — | Y | `Plugins/GetInstalledPluginAsset/GetInstalledPluginAssetIntegrationTests.cs` | `—` | |
| GetInstalledPlugins | `GetInstalledPluginsController` | Get | `api/plugins` | JWT | — | Y | — | Y | `Plugins/GetInstalledPlugins/GetInstalledPluginsIntegrationTests.cs` | `Plugins/GetInstalledPlugins/GetInstalledPluginsControllerTests.cs` | |
| GetMarketplaceBaseUrl | `GetMarketplaceBaseUrlController` | Get | `api/admin/marketplace` | JWT; Perm(PermissionConstants.ADMIN_SYSTEM_SETTINGS) | — | — | — | Y | `Plugins/GetMarketplaceBaseUrl/GetMarketplaceBaseUrlIntegrationTests.cs` | `—` | |
| GetMarketplaceCategories | `GetMarketplaceCategoriesController` | Get | `api/plugins/marketplace` | JWT | — | — | — | Y | `Plugins/GetMarketplaceCategories/GetMarketplaceCategoriesIntegrationTests.cs` | `—` | |
| GetMarketplacePluginDetails | `GetMarketplacePluginDetailsController` | Get | `api/plugins/marketplace` | JWT | — | — | — | Y | `Plugins/GetMarketplacePluginDetails/GetMarketplacePluginDetailsIntegrationTests.cs` | `—` | |
| GetMarketplacePluginInstallationStatus | `GetMarketplacePluginInstallationStatusController` | Get | `api/plugins/marketplace` | JWT | — | — | — | Y | `Plugins/GetMarketplacePluginInstallationStatus/GetMarketplacePluginInstallationStatusIntegrationTests.cs` | `—` | |
| GetMarketplacePlugins | `GetMarketplacePluginsController` | Get | `api/plugins/marketplace` | JWT | — | — | — | Y | `Plugins/GetMarketplacePlugins/GetMarketplacePluginsIntegrationTests.cs` | `—` | |
| GetMetadataEntityFields | `GetMetadataEntityFieldsController` | Get | `api/plugins/metadata` | JWT | — | — | — | Y | `Plugins/GetMetadataEntityFields/GetMetadataEntityFieldsIntegrationTests.cs` | `—` | |
| GetMetadataPlugins | `GetMetadataPluginsController` | Get | `api/plugins/metadata` | JWT | — | — | — | Y | `Plugins/GetMetadataPlugins/GetMetadataPluginsIntegrationTests.cs` | `—` | |
| GetMetadataSchema | `GetMetadataSchemaController` | Get | `api/plugins/metadata` | JWT | — | — | — | Y | `Plugins/GetMetadataSchema/GetMetadataSchemaIntegrationTests.cs` | `—` | |
| GetOAuthAuthorizationUrl | `GetOAuthAuthorizationUrlController` | Get | `api/plugins/oauth` | JWT | — | — | — | Y | `Plugins/GetOAuthAuthorizationUrl/GetOAuthAuthorizationUrlIntegrationTests.cs` | `—` | |
| GetOAuthProviders | `GetOAuthProvidersController` | Get | `api/plugins/oauth` | JWT | — | — | — | Y | `Plugins/GetOAuthProviders/GetOAuthProvidersIntegrationTests.cs` | `—` | |
| GetOAuthUserInfo | `GetOAuthUserInfoController` | Get | `api/plugins/oauth` | JWT | — | — | — | Y | `Plugins/GetOAuthUserInfo/GetOAuthUserInfoIntegrationTests.cs` | `—` | |
| GetPluginDetails | `GetPluginDetailsController` | Get | `api/plugins` | JWT; Perm(PermissionConstants.PLUGIN_MANAGE) | — | Y | — | Y | `Plugins/GetPluginDetails/GetPluginDetailsIntegrationTests.cs` | `Plugins/GetPluginDetails/GetPluginDetailsControllerTests.cs` | |
| GetPluginHealth | `GetPluginHealthController` | Get | `api/plugins` | JWT | — | — | — | Y | `Plugins/GetPluginHealth/GetPluginHealthIntegrationTests.cs` | `—` | |
| GetPluginHooks | `GetPluginHooksController` | Get | `api/plugins` | JWT; Perm(PermissionConstants.PLUGIN_MANAGE) | — | — | — | Y | `Plugins/GetPluginHooks/GetPluginHooksIntegrationTests.cs` | `—` | |
| GetPluginSettings | `GetPluginSettingsController` | Get | `api/plugins` | JWT; Perm(PermissionConstants.PLUGIN_CONFIGURE) | — | — | — | Y | `Plugins/GetPluginSettings/GetPluginSettingsIntegrationTests.cs` | `—` | |
| GetPlugins | `GetPluginsController` | Get | `api/plugins` | JWT | — | Y | S | Y | `Plugins/GetPluginSettings/GetPluginSettingsIntegrationTests.cs` | `Plugins/PluginsControllerTests.cs; Plugins/GetPlugins/GetPluginsControllerTests.cs` | |
| GetPluginsOverview | `GetPluginsOverviewController` | Get | `api/plugins` | JWT; Perm(PermissionConstants.PLUGIN_MANAGE) | — | Y | — | Y | `Plugins/GetPluginsOverview/GetPluginsOverviewIntegrationTests.cs` | `Plugins/GetPluginsOverview/GetPluginsOverviewControllerTests.cs` | |
| GetThemeSettings | `GetThemeSettingsController` | Get | `api/plugins/themes` | JWT | — | Y | — | Y | `Plugins/GetThemeSettings/GetThemeSettingsIntegrationTests.cs` | `SystemSettings/GetThemeSettings/GetThemeSettingsControllerTests.cs` | |
| HandleOAuthCallback | `HandleOAuthCallbackController` | Post | `api/plugins/oauth` | JWT | — | — | — | Y | `Plugins/HandleOAuthCallback/HandleOAuthCallbackIntegrationTests.cs` | `—` | |
| InstallMarketplacePlugin | `InstallMarketplacePluginController` | Post | `api/plugins/marketplace` | JWT; Perm(PermissionConstants.ADMIN_SYSTEM_SETTINGS) | — | — | — | Y | `Plugins/InstallMarketplacePlugin/InstallMarketplacePluginIntegrationTests.cs` | `—` | |
| InstallPlugin | `InstallPluginController` | Post | `api/plugins` | JWT | — | Y | — | Y | `Plugins/UninstallPlugin/UninstallPluginIntegrationTests.cs` | `Plugins/InstallPlugin/InstallPluginControllerTests.cs` | |
| RefreshOAuthToken | `RefreshOAuthTokenController` | Post | `api/plugins/oauth` | JWT | — | — | — | Y | `Plugins/RefreshOAuthToken/RefreshOAuthTokenIntegrationTests.cs` | `—` | |
| ReloadPlugins | `ReloadPluginsController` | Post | `api/plugins` | Admin role | — | Y | S | Y | `Plugins/ReloadPlugins/ReloadPluginsIntegrationTests.cs` | `Plugins/PluginsControllerTests.cs; Plugins/ReloadPlugins/ReloadPluginsControllerTests.cs` | |
| RemoveTheme | `RemoveThemeController` | Delete | `api/plugins/themes` | JWT | — | — | — | Y | `Plugins/RemoveTheme/RemoveThemeIntegrationTests.cs` | `—` | |
| TransformMetadata | `TransformMetadataController` | Post | `api/plugins/metadata` | JWT | — | — | — | Y | `Plugins/TransformMetadata/TransformMetadataIntegrationTests.cs` | `—` | |
| UninstallPlugin | `UninstallPluginController` | Delete | `api/plugins` | JWT | — | Y | — | Y | `Plugins/UninstallPlugin/UninstallPluginIntegrationTests.cs` | `Plugins/UninstallPlugin/UninstallPluginControllerTests.cs` | |
| UpdateMarketplaceBaseUrl | `UpdateMarketplaceBaseUrlController` | Put | `api/admin/marketplace` | JWT; Perm(PermissionConstants.ADMIN_SYSTEM_SETTINGS) | — | — | — | Y | `Plugins/UpdateMarketplaceBaseUrl/UpdateMarketplaceBaseUrlIntegrationTests.cs` | `—` | |
| UpdatePluginSettings | `UpdatePluginSettingsController` | Put | `api/plugins` | JWT; Perm(PermissionConstants.PLUGIN_CONFIGURE) | — | — | — | Y | `Plugins/UpdatePluginSettings/UpdatePluginSettingsIntegrationTests.cs` | `—` | |
| UpdatePluginStatus | `UpdatePluginStatusController` | Put | `api/plugins` | JWT; Perm(PermissionConstants.PLUGIN_CONFIGURE) | — | — | — | Y | `Plugins/UpdatePluginStatus/UpdatePluginStatusIntegrationTests.cs` | `—` | |
| UpdateThemeSettings | `UpdateThemeSettingsController` | Put | `api/plugins/themes` | JWT | — | Y | — | Y | `Plugins/UpdateThemeSettings/UpdateThemeSettingsIntegrationTests.cs` | `SystemSettings/UpdateThemeSettings/UpdateThemeSettingsControllerTests.cs` | |
| ValidateMetadata | `ValidateMetadataController` | Post | `api/plugins/metadata` | JWT | — | — | — | Y | `Plugins/ValidateMetadata/ValidateMetadataIntegrationTests.cs` | `—` | |
| ValidateOAuthToken | `ValidateOAuthTokenController` | Post | `api/plugins/oauth` | JWT | — | — | — | Y | `Plugins/ValidateOAuthToken/ValidateOAuthTokenIntegrationTests.cs` | `—` | |

## Printers

| Action | Controller | HTTP | Route | Auth / gates | Filters | Beh | Smoke | Int | Integration test | Unit tests | Gap notes |
|--------|------------|------|-------|--------------|---------|-----|-------|-----|------------------|------------|----------|
| GetPrinters | `GetPrintersController` | Get | `api/printers` | JWT | — | Y | S | — | `—` | `Printers/PrintersControllerTests.cs; Printers/GetPrinters/Http/GetPrintersControllerTests.cs` | |

## Reports

| Action | Controller | HTTP | Route | Auth / gates | Filters | Beh | Smoke | Int | Integration test | Unit tests | Gap notes |
|--------|------------|------|-------|--------------|---------|-----|-------|-----|------------------|------------|----------|
| GetAllReports | `GetAllReportsController` | Get | `api/reports` | JWT; Perm(PermissionConstants.MODERATION_VIEW_REPORTS) | — | Y | S | — | `—` | `Reports/GetAllReportsControllerTests.cs; Reports/GetAllReports/Http/GetAllReportsControllerTests.cs` | |
| GetModeratorReportActivity | `GetModeratorReportActivityController` | Get | `api/reports/analytics` | JWT; Perm(PermissionConstants.MODERATION_VIEW_REPORTS) | — | — | — | — | `—` | `—` | |
| GetReport | `GetReportController` | Get | `api/reports` | JWT; Perm(PermissionConstants.MODERATION_VIEW_REPORTS) | — | Y | S | — | `—` | `Reports/GetReportControllerTests.cs; Reports/GetReport/Http/GetReportControllerTests.cs` | |
| GetReportTrends | `GetReportTrendsController` | Get | `api/reports/analytics` | JWT; Perm(PermissionConstants.MODERATION_VIEW_REPORTS) | — | Y | — | — | `—` | `Reports/GetReportAnalytics/Http/GetReportAnalyticsControllerTests.cs` | |
| GetReportsAnalytics | `GetReportsAnalyticsController` | Get | `api/reports/analytics` | JWT; Perm(PermissionConstants.MODERATION_VIEW_REPORTS) | — | Y | S | — | `—` | `Reports/GetReportAnalyticsControllerTests.cs; Reports/GetReportAnalytics/Http/GetReportAnalyticsControllerTests.cs` | |
| GetReportsForTarget | `GetReportsForTargetController` | Get | `api/reports` | JWT; Perm(PermissionConstants.MODERATION_VIEW_REPORTS) | — | Y | S | — | `—` | `Reports/GetReportsForTargetControllerTests.cs; Reports/GetReportsForTarget/Http/GetReportsForTargetControllerTests.cs` | |
| GetTopReportedComments | `GetTopReportedCommentsController` | Get | `api/reports/analytics` | JWT; Perm(PermissionConstants.MODERATION_VIEW_REPORTS) | — | — | — | — | `—` | `—` | |
| GetTopReportedModels | `GetTopReportedModelsController` | Get | `api/reports/analytics` | JWT; Perm(PermissionConstants.MODERATION_VIEW_REPORTS) | — | Y | — | — | `—` | `Reports/GetReportAnalytics/Http/GetReportAnalyticsControllerTests.cs` | |
| GetTopReportedUsers | `GetTopReportedUsersController` | Get | `api/reports/analytics` | JWT; Perm(PermissionConstants.MODERATION_VIEW_REPORTS) | — | — | — | — | `—` | `—` | |
| GetUnresolvedReports | `GetUnresolvedReportsController` | Get | `api/reports` | JWT; Perm(PermissionConstants.MODERATION_VIEW_REPORTS) | — | Y | S | — | `—` | `Reports/GetUnresolvedReportsControllerTests.cs; Reports/GetUnresolvedReports/Http/GetUnresolvedReportsControllerTests.cs` | |
| ResolveReport | `ResolveReportController` | Post | `api/reports` | JWT; Perm(PermissionConstants.MODERATION_HANDLE_REPORTS) | — | Y | S | — | `—` | `Reports/ResolveReportControllerTests.cs; Reports/ResolveReport/Http/ResolveReportControllerTests.cs` | |
| SubmitReport | `SubmitReportController` | Post | `api/reports` | JWT | — | Y | S | — | `—` | `Reports/SubmitReportControllerTests.cs; Reports/SubmitReport/Http/SubmitReportControllerTests.cs` | |

## Search

| Action | Controller | HTTP | Route | Auth / gates | Filters | Beh | Smoke | Int | Integration test | Unit tests | Gap notes |
|--------|------------|------|-------|--------------|---------|-----|-------|-----|------------------|------------|----------|
| Search | `SearchController` | Get | `api/search` | public* | — | ? | ? | Y | `Search/SearchIntegrationTests.cs` | `Search/SearchControllerTests.cs` | |
| SearchModels | `SearchModelsController` | Get | `api/search` | public* | — | Y | — | P | `Search/SearchIntegrationTests.cs` | `Search/SearchModels/Http/SearchModelsControllerTests.cs` | |

## SystemSettings

| Action | Controller | HTTP | Route | Auth / gates | Filters | Beh | Smoke | Int | Integration test | Unit tests | Gap notes |
|--------|------------|------|-------|--------------|---------|-----|-------|-----|------------------|------------|----------|
| ApplyStorageSetup | `ApplyStorageSetupController` | Post | `api/SystemSetup` | JWT | — | Y | — | Y | `SystemSettings/ApplyStorageSetup/ApplyStorageSetupIntegrationTests.cs` | `SystemSettings/ApplyStorageSetup/ApplyStorageSetupControllerTests.cs` | |
| BulkUpdateFileSettings | `BulkUpdateFileSettingsController` | Post | `api/system-settings/file-settings` | JWT; Perm(PermissionConstants.ADMIN_SYSTEM_SETTINGS) | — | Y | — | P | `SystemSettings/PrivateSiteAccessIntegrationTests.cs` | `SystemSettings/BulkUpdateFileSettings/BulkUpdateFileSettingsControllerTests.cs` | |
| CheckFirstTimeSetup | `CheckFirstTimeSetupController` | Get | `api/SystemSetup` | public* | — | Y | — | Y | `SystemSettings/CheckFirstTimeSetup/CheckFirstTimeSetupIntegrationTests.cs` | `SystemSettings/CheckFirstTimeSetup/CheckFirstTimeSetupControllerTests.cs` | |
| CompleteFirstTimeSetup | `CompleteFirstTimeSetupController` | Post | `api/SystemSetup` | JWT | — | Y | — | Y | `SystemSettings/CompleteFirstTimeSetup/CompleteFirstTimeSetupIntegrationTests.cs` | `SystemSettings/CompleteFirstTimeSetup/CompleteFirstTimeSetupControllerTests.cs` | |
| DeleteAllFileSettings | `DeleteAllFileSettingsController` | Delete | `api/system-settings/file-settings` | JWT; Perm(PermissionConstants.ADMIN_SYSTEM_SETTINGS) | — | Y | — | P | `SystemSettings/PrivateSiteAccessIntegrationTests.cs` | `SystemSettings/DeleteAllFileSettings/DeleteAllFileSettingsControllerTests.cs` | |
| GetActiveExtensibleTheme | `GetActiveExtensibleThemeController` | Get | `api/system-settings/extensible-theme` | public* | — | Y | — | Y | `SystemSettings/GetActiveExtensibleThemeComponents/GetActiveExtensibleThemeComponentsIntegrationTests.cs` | `SystemSettings/GetActiveExtensibleTheme/GetActiveExtensibleThemeControllerTests.cs` | |
| GetActiveExtensibleThemeComponents | `GetActiveExtensibleThemeComponentsController` | Get | `api/system-settings/extensible-theme` | public* | — | Y | — | Y | `SystemSettings/GetActiveExtensibleThemeComponents/GetActiveExtensibleThemeComponentsIntegrationTests.cs` | `SystemSettings/GetActiveExtensibleThemeComponents/GetActiveExtensibleThemeComponentsControllerTests.cs` | |
| GetAuthenticationSettings | `GetAuthenticationSettingsController` | Get | `api/system-settings/auth` | JWT; Perm(PermissionConstants.ADMIN_SYSTEM_SETTINGS) | — | Y | — | Y | `SystemSettings/GetAuthenticationSettings/GetAuthenticationSettingsIntegrationTests.cs` | `SystemSettings/GetAuthenticationSettings/GetAuthenticationSettingsControllerTests.cs` | |
| GetExtensibleThemeComponents | `GetExtensibleThemeComponentsController` | Get | `api/system-settings/extensible-theme` | public* | — | Y | — | Y | `SystemSettings/GetExtensibleThemeComponents/GetExtensibleThemeComponentsIntegrationTests.cs` | `SystemSettings/GetExtensibleThemeComponents/GetExtensibleThemeComponentsControllerTests.cs` | |
| GetExtensibleThemeConfiguration | `GetExtensibleThemeConfigurationController` | Get | `api/system-settings/extensible-theme` | public* | — | Y | — | Y | `SystemSettings/GetExtensibleThemeConfiguration/GetExtensibleThemeConfigurationIntegrationTests.cs` | `SystemSettings/GetExtensibleThemeConfiguration/GetExtensibleThemeConfigurationControllerTests.cs` | |
| GetExtensibleThemePlugins | `GetExtensibleThemePluginsController` | Get | `api/system-settings/extensible-theme` | Admin role | — | Y | — | Y | `SystemSettings/GetExtensibleThemePlugins/GetExtensibleThemePluginsIntegrationTests.cs` | `SystemSettings/GetExtensibleThemePlugins/GetExtensibleThemePluginsControllerTests.cs` | |
| GetExtensibleThemes | `GetExtensibleThemesController` | Get | `api/system-settings/extensible-theme` | public* | — | Y | — | Y | `SystemSettings/GetExtensibleThemes/GetExtensibleThemesIntegrationTests.cs` | `SystemSettings/GetExtensibleThemes/GetExtensibleThemesControllerTests.cs` | |
| GetFileSettings | `GetFileSettingsController` | Get | `api/system-settings/file-settings` | JWT; Perm(PermissionConstants.ADMIN_SYSTEM_SETTINGS) | — | Y | — | P | `SystemSettings/PrivateSiteAccessIntegrationTests.cs` | `SystemSettings/GetFileSettings/GetFileSettingsControllerTests.cs` | |
| GetFontAwesomeProEnabled | `GetFontAwesomeProEnabledController` | Get | `api/admin` | Admin role | — | Y | — | Y | `SystemSettings/GetFontAwesomeProEnabled/GetFontAwesomeProEnabledIntegrationTests.cs` | `SystemSettings/GetFontAwesomeProEnabled/GetFontAwesomeProEnabledControllerTests.cs` | |
| GetFontAwesomeSettings | `GetFontAwesomeSettingsController` | Get | `api/admin` | JWT; Perm(PermissionConstants.ADMIN_SYSTEM_SETTINGS) | — | Y | — | Y | `SystemSettings/GetFontAwesomeSettings/GetFontAwesomeSettingsIntegrationTests.cs` | `SystemSettings/GetFontAwesomeSettings/GetFontAwesomeSettingsControllerTests.cs` | |
| GetModelConfigurationSettings | `GetModelConfigurationSettingsController` | Get | `api/system-settings/model-configuration` | public* | — | Y | — | Y | `SystemSettings/GetModelConfigurationSettings/GetModelConfigurationSettingsIntegrationTests.cs` | `SystemSettings/GetModelConfigurationSettings/GetModelConfigurationSettingsControllerTests.cs` | |
| GetSiteModelSettings | `GetSiteModelSettingsController` | Get | `api/system-settings/model-settings` | public* | — | Y | — | Y | `SystemSettings/GetSiteModelSettings/GetSiteModelSettingsIntegrationTests.cs` | `SystemSettings/GetSiteModelSettings/GetSiteModelSettingsControllerTests.cs` | |
| GetSiteSettings | `GetSiteSettingsController` | Get | `api/SystemSetup` | JWT | — | Y | — | Y | `SystemSettings/GetSiteSettings/GetSiteSettingsIntegrationTests.cs` | `SystemSettings/GetSiteSettings/GetSiteSettingsControllerTests.cs` | |
| GetStorageProviders | `GetStorageProvidersController` | Get | `api/system-settings/storage` | JWT; Perm(PermissionConstants.ADMIN_SYSTEM_SETTINGS) | — | Y | — | Y | `SystemSettings/GetStorageProviders/GetStorageProvidersIntegrationTests.cs` | `SystemSettings/GetStorageProviders/GetStorageProvidersControllerTests.cs` | |
| GetStorageSettings | `GetStorageSettingsController` | Get | `api/system-settings/storage` | JWT; Perm(PermissionConstants.ADMIN_SYSTEM_SETTINGS) | — | Y | — | Y | `SystemSettings/GetStorageSettings/GetStorageSettingsIntegrationTests.cs` | `SystemSettings/GetStorageSettings/GetStorageSettingsControllerTests.cs` | |
| GetThemeSettings | `GetThemeSettingsController` | Get | `api/system-settings/theme` | public* | — | Y | — | P | `SystemSettings/PrivateSiteAccessIntegrationTests.cs` | `SystemSettings/GetThemeSettings/GetThemeSettingsControllerTests.cs` | |
| GetTokenSettings | `GetTokenSettingsController` | Get | `api/system-settings/token` | JWT; Perm(PermissionConstants.ADMIN_SYSTEM_SETTINGS) | — | Y | — | Y | `SystemSettings/GetTokenSettings/GetTokenSettingsIntegrationTests.cs` | `SystemSettings/GetTokenSettings/GetTokenSettingsControllerTests.cs` | |
| ResetExtensibleTheme | `ResetExtensibleThemeController` | Post | `api/system-settings/extensible-theme` | Admin role | — | Y | — | Y | `SystemSettings/ResetExtensibleTheme/ResetExtensibleThemeIntegrationTests.cs` | `SystemSettings/ResetExtensibleTheme/ResetExtensibleThemeControllerTests.cs` | |
| SetActiveExtensibleTheme | `SetActiveExtensibleThemeController` | Post | `api/system-settings/extensible-theme` | Admin role | — | Y | — | Y | `SystemSettings/SetActiveExtensibleTheme/SetActiveExtensibleThemeIntegrationTests.cs` | `SystemSettings/SetActiveExtensibleTheme/SetActiveExtensibleThemeControllerTests.cs` | |
| SetFileTypeUploadLimits | `SetFileTypeUploadLimitsController` | Post | `api/system-settings/file-settings` | JWT; Perm(PermissionConstants.ADMIN_SYSTEM_SETTINGS) | — | Y | — | P | `SystemSettings/PrivateSiteAccessIntegrationTests.cs` | `SystemSettings/SetFileTypeUploadLimits/SetFileTypeUploadLimitsControllerTests.cs` | |
| SkipEmailSetup | `SkipEmailSetupController` | Post | `api/SystemSetup` | JWT | — | Y | — | Y | `SystemSettings/SkipEmailSetup/SkipEmailSetupIntegrationTests.cs` | `SystemSettings/SkipEmailSetup/SkipEmailSetupControllerTests.cs` | |
| SyncAllowedFileTypes | `SyncAllowedFileTypesController` | Post | `api/system-settings/file-settings` | JWT; Perm(PermissionConstants.ADMIN_SYSTEM_SETTINGS) | — | Y | — | P | `SystemSettings/PrivateSiteAccessIntegrationTests.cs` | `SystemSettings/SyncAllowedFileTypes/SyncAllowedFileTypesControllerTests.cs` | |
| TestFontAwesomeLicense | `TestFontAwesomeLicenseController` | Post | `api/admin` | Admin role | — | Y | — | Y | `SystemSettings/TestFontAwesomeLicense/TestFontAwesomeLicenseIntegrationTests.cs` | `SystemSettings/TestFontAwesomeLicense/TestFontAwesomeLicenseControllerTests.cs` | |
| TestStorageConfiguration | `TestStorageConfigurationController` | Post | `api/system-settings/storage` | JWT; Perm(PermissionConstants.ADMIN_SYSTEM_SETTINGS) | — | Y | — | Y | `SystemSettings/TestStorageConfiguration/TestStorageConfigurationIntegrationTests.cs` | `SystemSettings/TestStorageConfiguration/TestStorageConfigurationControllerTests.cs` | |
| UpdateAuthenticationSettings | `UpdateAuthenticationSettingsController` | Put | `api/system-settings/auth` | JWT; Perm(PermissionConstants.ADMIN_SYSTEM_SETTINGS) | — | Y | — | Y | `SystemSettings/UpdateAuthenticationSettings/UpdateAuthenticationSettingsIntegrationTests.cs` | `SystemSettings/UpdateAuthenticationSettings/UpdateAuthenticationSettingsControllerTests.cs` | |
| UpdateExtensibleThemeConfiguration | `UpdateExtensibleThemeConfigurationController` | Put | `api/system-settings/extensible-theme` | Admin role | — | Y | — | Y | `SystemSettings/UpdateExtensibleThemeConfiguration/UpdateExtensibleThemeConfigurationIntegrationTests.cs` | `SystemSettings/UpdateExtensibleThemeConfiguration/UpdateExtensibleThemeConfigurationControllerTests.cs` | |
| UpdateFileSettings | `UpdateFileSettingsController` | Put | `api/system-settings/file-settings` | JWT; Perm(PermissionConstants.ADMIN_SYSTEM_SETTINGS) | — | Y | — | Y | `SystemSettings/UpdateFileSettings/UpdateFileSettingsIntegrationTests.cs` | `SystemSettings/UpdateFileSettings/UpdateFileSettingsControllerTests.cs` | |
| UpdateFontAwesomeSettings | `UpdateFontAwesomeSettingsController` | Post | `api/admin` | Admin role | — | Y | — | Y | `SystemSettings/UpdateFontAwesomeSettings/UpdateFontAwesomeSettingsIntegrationTests.cs` | `SystemSettings/UpdateFontAwesomeSettings/UpdateFontAwesomeSettingsControllerTests.cs` | |
| UpdateModelConfigurationSettings | `UpdateModelConfigurationSettingsController` | Put | `api/system-settings/model-configuration` | Admin role | — | Y | — | Y | `SystemSettings/UpdateModelConfigurationSettings/UpdateModelConfigurationSettingsIntegrationTests.cs` | `SystemSettings/UpdateModelConfigurationSettings/UpdateModelConfigurationSettingsControllerTests.cs` | |
| UpdateSiteModelSettings | `UpdateSiteModelSettingsController` | Put | `api/system-settings/model-settings` | Admin role | — | Y | — | Y | `SystemSettings/UpdateSiteModelSettings/UpdateSiteModelSettingsIntegrationTests.cs` | `SystemSettings/UpdateSiteModelSettings/UpdateSiteModelSettingsControllerTests.cs` | |
| UpdateSiteSettings | `UpdateSiteSettingsController` | Post | `api/SystemSetup` | JWT | — | Y | — | Y | `SystemSettings/UpdateSiteSettings/UpdateSiteSettingsIntegrationTests.cs` | `SystemSettings/UpdateSiteSettings/UpdateSiteSettingsControllerTests.cs` | |
| UpdateStorageSettings | `UpdateStorageSettingsController` | Put | `api/system-settings/storage` | JWT; Perm(PermissionConstants.ADMIN_SYSTEM_SETTINGS) | — | Y | — | Y | `SystemSettings/UpdateStorageSettings/UpdateStorageSettingsIntegrationTests.cs` | `SystemSettings/UpdateStorageSettings/UpdateStorageSettingsControllerTests.cs` | |
| UpdateThemeSettings | `UpdateThemeSettingsController` | Put | `api/system-settings/theme` | Admin role | — | Y | — | Y | `SystemSettings/UpdateThemeSettings/UpdateThemeSettingsIntegrationTests.cs` | `SystemSettings/UpdateThemeSettings/UpdateThemeSettingsControllerTests.cs` | |
| UpdateTokenSettings | `UpdateTokenSettingsController` | Put | `api/system-settings/token` | JWT; Perm(PermissionConstants.ADMIN_SYSTEM_SETTINGS) | — | Y | — | Y | `SystemSettings/UpdateTokenSettings/UpdateTokenSettingsIntegrationTests.cs` | `SystemSettings/UpdateTokenSettings/UpdateTokenSettingsControllerTests.cs` | |
| ValidateExtensibleThemeConfiguration | `ValidateExtensibleThemeConfigurationController` | Post | `api/system-settings/extensible-theme` | Admin role | — | Y | — | Y | `SystemSettings/ValidateExtensibleThemeConfiguration/ValidateExtensibleThemeConfigurationIntegrationTests.cs` | `SystemSettings/ValidateExtensibleThemeConfiguration/ValidateExtensibleThemeConfigurationControllerTests.cs` | |

## ThemeManagement

| Action | Controller | HTTP | Route | Auth / gates | Filters | Beh | Smoke | Int | Integration test | Unit tests | Gap notes |
|--------|------------|------|-------|--------------|---------|-----|-------|-----|------------------|------------|----------|
| CreateTheme | `CreateThemeController` | Post | `api/theme-management` | Admin role | — | Y | — | — | `—` | `ThemeManagement/CreateTheme/CreateThemeControllerTests.cs` | |
| GetActiveTheme | `GetActiveThemeController` | Get | `api/theme-management` | public* | — | Y | — | — | `—` | `ThemeManagement/GetActiveTheme/GetActiveThemeControllerTests.cs` | |
| GetThemes | `GetThemesController` | Get | `api/theme-management` | JWT; Perm(PermissionConstants.ADMIN_SYSTEM_SETTINGS) | — | Y | — | — | `—` | `ThemeManagement/GetThemes/GetThemesControllerTests.cs` | |
| SetActiveTheme | `SetActiveThemeController` | Post | `api/theme-management` | JWT | — | Y | — | — | `—` | `ThemeManagement/SetActiveTheme/SetActiveThemeControllerTests.cs` | |

## Users

| Action | Controller | HTTP | Route | Auth / gates | Filters | Beh | Smoke | Int | Integration test | Unit tests | Gap notes |
|--------|------------|------|-------|--------------|---------|-----|-------|-----|------------------|------------|----------|
| BanUser | `BanUserController` | Post | `api/admin/users` | JWT; Perm(PermissionConstants.ADMIN_BAN_USERS) | — | Y | — | Y | `Users/BanUser/BanUserIntegrationTests.cs` | `Users/BanUser/Http/BanUserControllerTests.cs` | |
| CreateUser | `CreateUserController` | Post | `api/admin/users` | JWT; Perm(PermissionConstants.ADMIN_MANAGE_USERS) | — | Y | — | — | `—` | `Users/CreateUser/Http/CreateUserControllerTests.cs` | |
| FollowUser | `FollowUserController` | Post | `api/users` | JWT | — | Y | — | — | `—` | `Users/FollowUser/FollowUserControllerTests.cs` | |
| GeneratePasswordResetLink | `GeneratePasswordResetLinkController` | Post | `api/admin/users` | JWT; Perm(PermissionConstants.ADMIN_MANAGE_USERS) | — | Y | — | — | `—` | `Users/GeneratePasswordResetLink/Http/GeneratePasswordResetLinkControllerTests.cs` | |
| GetAdminUser | `GetAdminUserController` | Get | `api/admin/users` | JWT; Perm(PermissionConstants.ADMIN_MANAGE_USERS) | — | Y | — | — | `—` | `Users/GetAdminUser/Http/GetAdminUserControllerTests.cs` | |
| GetBannedUsers | `GetBannedUsersController` | Get | `api/admin/users` | JWT; Perm(PermissionConstants.ADMIN_BAN_USERS) | — | S | S | — | `—` | `Users/GetBannedUsers/Http/GetBannedUsersControllerTests.cs` | |
| GetFollowerHistory | `GetFollowerHistoryController` | Get | `api/users` | JWT | — | Y | — | — | `—` | `Users/GetFollowerHistory/GetFollowerHistoryControllerTests.cs` | |
| GetFollowingHistory | `GetFollowingHistoryController` | Get | `api/users` | JWT | — | Y | — | — | `—` | `Users/GetFollowingHistory/GetFollowingHistoryControllerTests.cs` | |
| GetLikeHistory | `GetLikeHistoryController` | Get | `api/users` | JWT | — | Y | — | — | `—` | `Users/GetLikeHistory/GetLikeHistoryControllerTests.cs` | |
| GetPublicUserCollections | `GetPublicUserCollectionsController` | Get | `api/users` | public* | — | Y | — | — | `—` | `Users/GetPublicUserCollections/GetPublicUserCollectionsControllerTests.cs` | |
| GetUserById | `GetUserByIdController` | Get | `api/users` | JWT | — | Y | S | — | `—` | `Users/UsersControllerTests.cs; Users/GetUserById/Http/GetUserByIdControllerTests.cs` | |
| GetUserComments | `GetUserCommentsController` | Get | `api/users` | public* | — | Y | — | — | `—` | `Users/GetUserComments/Http/GetUserCommentsControllerTests.cs` | |
| GetUserFollowers | `GetUserFollowersController` | Get | `api/users` | public* | — | — | — | — | `—` | `—` | |
| GetUserFollowing | `GetUserFollowingController` | Get | `api/users` | public* | — | — | — | — | `—` | `—` | |
| GetUserLikedModels | `GetUserLikedModelsController` | Get | `api/users` | public* | — | Y | — | Y | `Users/GetUserLikedModels/GetUserLikedModelsIntegrationTests.cs` | `Users/GetUserLikedModels/GetUserLikedModelsControllerTests.cs` | |
| GetUserModels | `GetUserModelsController` | Get | `api/users/models` | public* | — | Y | — | — | `—` | `Users/GetUserModels/GetUserModelsControllerTests.cs` | |
| GetUserPrinters | `GetUserPrintersController` | Get | `api/users` | public* | — | Y | — | — | `—` | `Users/GetUserPrinters/Http/GetUserPrintersControllerTests.cs` | |
| GetUserProfile | `GetUserProfileController` | Get | `api/users/profile` | public* | — | Y | — | Y | `Users/GetUserProfile/GetUserProfilePrivacyIntegrationTests.cs` | `Users/GetUserProfile/GetUserProfileControllerTests.cs` | |
| GetUserSettings | `GetUserSettingsController` | Get | `api/users/settings` | JWT | — | Y | S | — | `—` | `UserSettings/UserSettingsControllerTests.cs; Users/GetUserSettings/Http/GetUserSettingsControllerTests.cs` | |
| GetUsers | `GetUsersController` | Get | `api/admin/users` | JWT; Perm(PermissionConstants.ADMIN_MANAGE_USERS) | — | Y | — | — | `—` | `Users/GetUsers/Http/GetUsersControllerTests.cs` | |
| MarkEmailVerified | `MarkEmailVerifiedController` | Post | `api/admin/users` | JWT; Perm(PermissionConstants.ADMIN_MANAGE_USERS) | — | Y | — | — | `—` | `Users/MarkEmailVerified/Http/MarkEmailVerifiedControllerTests.cs` | |
| RegenerateAvatar | `RegenerateAvatarController` | Post | `api/users` | JWT | — | Y | — | Y | `Users/RegenerateAvatar/RegenerateAvatarIntegrationTests.cs` | `Users/RegenerateAvatar/Http/RegenerateAvatarControllerTests.cs` | |
| UnbanUser | `UnbanUserController` | Post | `api/admin/users` | JWT; Perm(PermissionConstants.ADMIN_BAN_USERS) | — | Y | — | — | `—` | `Users/UnbanUser/Http/UnbanUserControllerTests.cs` | |
| UnfollowUser | `UnfollowUserController` | Delete | `api/users` | JWT | — | — | — | — | `—` | `—` | |
| UpdateUserAsAdmin | `UpdateUserAsAdminController` | Put | `api/admin/users` | JWT; Perm(PermissionConstants.ADMIN_MANAGE_USERS) | — | Y | — | Y | `Users/UpdateUserAsAdmin/UpdateUserAsAdminIntegrationTests.cs` | `Users/UpdateUserAsAdmin/Http/UpdateUserAsAdminControllerTests.cs` | |
| UpdateUserProfile | `UpdateUserProfileController` | Put | `api/users/profile/update` | JWT | — | Y | — | — | `—` | `Users/UpdateUserProfile/UpdateUserProfileControllerTests.cs` | |
| UpdateUserSettings | `UpdateUserSettingsController` | Put | `api/users/settings` | JWT | — | Y | S | — | `—` | `UserSettings/UserSettingsControllerTests.cs; Users/UpdateUserSettings/Http/UpdateUserSettingsControllerTests.cs` | |

---

## Suggested work queue (highest gap score)

| Rank | Feature | Action | Controller | Beh | Int | Why |
|------|---------|--------|------------|-----|-----|-----|
| 1 | ACL | AssignPermissionsToRole | `AssignPermissionsToRoleController` | Y | Y | covered in ACL section |
| 2 | ACL | DeleteRole | `DeleteRoleController` | Y | Y | covered in ACL section |
| 3 | ACL | GetAllRolesUnpaginated | `GetAllRolesUnpaginatedController` | Y | Y | covered in ACL section |
| 4 | ACL | GetUserPermissionCatalog | `GetUserPermissionCatalogController` | Y | Y | covered in ACL section |
| 5 | ACL | GetUserPermissions | `GetUserPermissionsController` | Y | Y | covered in ACL section |
| 6 | ACL | GrantUserPermission | `GrantUserPermissionController` | Y | Y | covered in ACL section |
| 7 | ACL | RemovePermissionsFromRole | `RemovePermissionsFromRoleController` | Y | Y | covered in ACL section |
| 8 | ACL | RevokeUserPermission | `RevokeUserPermissionController` | Y | Y | covered in ACL section |
| 9 | ACL | UpdateRole | `UpdateRoleController` | Y | Y | covered in ACL section |
| 10 | Reports | GetModeratorReportActivity | `GetModeratorReportActivityController` | — | — | no host test, weak unit, high-risk area |
| 11 | Reports | GetTopReportedComments | `GetTopReportedCommentsController` | — | — | no host test, weak unit, high-risk area |
| 12 | Reports | GetTopReportedUsers | `GetTopReportedUsersController` | — | — | no host test, weak unit, high-risk area |
| 13 | Federation | GetCatalogChanges | `GetCatalogChangesController` | — | — | no host test, weak unit, high-risk area |
| 14 | Files | GetSupportedExtensionsByType | `GetSupportedExtensionsByTypeController` | — | — | no host test, weak unit, high-risk area |
| 15 | ACL | AssignUserRole | `AssignUserRoleController` | Y | Y | covered in ACL section |
| 16 | ACL | CanUserModerateUser | `CanUserModerateUserController` | Y | Y | covered in ACL section |
| 17 | ACL | CreateRole | `CreateRoleController` | Y | Y | covered in ACL section |
| 18 | ACL | GetAllRoles | `GetAllRolesController` | Y | Y | covered in ACL section |
| 19 | ACL | GetRole | `GetRoleController` | Y | Y | covered in ACL section |
| 20 | ACL | GetRolePermissionsCatalog | `GetRolePermissionsCatalogController` | Y | Y | covered in ACL section |
| 21 | Federation | CreateFederatedInstance | `CreateFederatedInstanceController` | Y | — | no host test, high-risk area |
| 22 | Federation | DeleteFederatedInstance | `DeleteFederatedInstanceController` | Y | — | no host test, high-risk area |
| 23 | Federation | GetFederatedInstance | `GetFederatedInstanceController` | Y | — | no host test, high-risk area |
| 24 | Federation | GetFederatedInstances | `GetFederatedInstancesController` | Y | — | no host test, high-risk area |
| 25 | Federation | GetFederatedModels | `GetFederatedModelsController` | Y | — | no host test, high-risk area |
| 26 | Federation | GetFederationHealth | `GetFederationHealthController` | Y | — | no host test, high-risk area |
| 27 | Federation | GetStagedFederatedModels | `GetStagedFederatedModelsController` | Y | — | no host test, high-risk area |
| 28 | Federation | ImportFederatedModel | `ImportFederatedModelController` | Y | — | no host test, high-risk area |
| 29 | Federation | SyncFederatedInstance | `SyncFederatedInstanceController` | Y | — | no host test, high-risk area |
| 30 | Federation | UpdateFederatedInstance | `UpdateFederatedInstanceController` | Y | — | no host test, high-risk area |
| 31 | Reports | GetAllReports | `GetAllReportsController` | Y | — | no host test, high-risk area |
| 32 | Reports | GetReport | `GetReportController` | Y | — | no host test, high-risk area |
| 33 | Reports | GetReportTrends | `GetReportTrendsController` | Y | — | no host test, high-risk area |
| 34 | Reports | GetReportsAnalytics | `GetReportsAnalyticsController` | Y | — | no host test, high-risk area |
| 35 | Reports | GetReportsForTarget | `GetReportsForTargetController` | Y | — | no host test, high-risk area |
| 36 | Reports | GetTopReportedModels | `GetTopReportedModelsController` | Y | — | no host test, high-risk area |
| 37 | Reports | GetUnresolvedReports | `GetUnresolvedReportsController` | Y | — | no host test, high-risk area |
| 38 | Reports | ResolveReport | `ResolveReportController` | Y | — | no host test, high-risk area |
| 39 | ACL | GetCurrentUserPermissions | `GetCurrentUserPermissionsController` | Y | Y | covered in ACL section |
| 40 | Federation | ExchangeToken | `ExchangeTokenController` | Y | — | no host test, high-risk area |
