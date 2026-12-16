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

## Filaments

| Action | Controller | HTTP | Route | Auth / gates | Filters | Beh | Smoke | Int | Integration test | Unit tests | Gap notes |
|--------|------------|------|-------|--------------|---------|-----|-------|-----|------------------|------------|----------|
| CreateFilament | `CreateFilamentController` | Post | `api/filaments` | public* | — | Y | — | — | `—` | `Filaments/CreateFilament/CreateFilamentControllerTests.cs` | |
| DeleteFilament | `DeleteFilamentController` | Delete | `api/filaments` | public* | — | Y | — | — | `—` | `Filaments/DeleteFilament/DeleteFilamentControllerTests.cs` | |
| GetAllFilaments | `GetAllFilamentsController` | Get | `api/filaments` | public* | — | Y | — | — | `—` | `Filaments/GetAllFilaments/GetAllFilamentsControllerTests.cs` | |
| GetFilamentById | `GetFilamentByIdController` | Get | `api/filaments` | public* | — | Y | — | — | `—` | `Filaments/GetFilamentById/GetFilamentByIdControllerTests.cs` | |
| UpdateFilament | `UpdateFilamentController` | Put | `api/filaments` | public* | — | Y | — | — | `—` | `Filaments/UpdateFilament/UpdateFilamentControllerTests.cs` | |

## Models

| Action | Controller | HTTP | Route | Auth / gates | Filters | Beh | Smoke | Int | Integration test | Unit tests | Gap notes |
|--------|------------|------|-------|--------------|---------|-----|-------|-----|------------------|------------|----------|
| AddCategoryToModel | `AddCategoryToModelController` | Post | `api/models` | JWT; Perm(PermissionRequirement.Any, PermissionConstants.MODEL...) | — | S | S | Y | `Models/AddCategoryToModel/AddCategoryToModelControllerTests.cs` | `Models/ModelsControllerTests.cs; Models/AddCategoryToModel/AddCategoryToModelControllerTests.cs` | Auth C2 C5; Gate G1; 401 403 404; owner links the category; missing category, missing model, and deleted model fail; non-owner 403; MODEL_EDIT_ANY links |
| AddTagToModel | `AddTagToModelController` | Post | `api/models` | JWT; Perm(PermissionRequirement.Any, PermissionConstants.MODEL...) | — | S | S | Y | `Models/AddTagToModel/AddTagToModelControllerTests.cs` | `Models/ModelsControllerTests.cs; Models/AddTagToModel/AddTagToModelControllerTests.cs` | Auth C2 C5; Gate G1; 401 403 400 404; blank name 400; existing tag is reused; deleted model and missing model fail; non-owner 403; MODEL_EDIT_ANY links |
| CreateModel | `CreateModelController` | Post | `api/models` | public* | upload-policy | Y | S | Y | `Models/CreateModel/CreateModelIntegrationTests.cs` | `Models/CreateModel/CreateModelControllerTests.cs; Models/CreateModel/CreateModelServiceTests.cs` | Auth C1 C2; Gate G7; 201 400 401 500; empty name, no files, file cap, NSFW off, missing thumbnail, and bad type 400; anonymous upload when enabled; controller maps validation to 400 and other errors to 500 |
| CreateModelVersion | `CreateModelVersionController` | Post | `api/models` | JWT; Perm(PermissionRequirement.Any, PermissionConstants.MODEL...) | versioning | Y | S | Y | `Models/CreateModelVersion/CreateModelVersionIntegrationTests.cs` | `Models/ModelsControllerTests.cs; Models/CreateModelVersion/CreateModelVersionControllerTests.cs` | Auth C1 C2 C5; Gates G1 G5; 201 400 401 403 404; missing model 404; non-owner 403; no files, file cap, and bad type 400; versioning disabled 403 |
| DeleteAllModels | `DeleteAllModelsController` | Delete | `api/admin/models` | JWT; Perm(PermissionConstants.ADMIN_MANAGE_USERS) | — | Y | S | Y | `Models/DeleteAllModels/DeleteAllModelsIntegrationTests.cs` | `Models/DeleteAllModels/DeleteAllModelsServiceTests.cs; Models/DeleteAllModels/Http/DeleteAllModelsControllerTests.cs` | Auth C1 C2 C3; Gate G1; 401 403 400 200 500; missing user, blank password, and non-admin throw; empty password is 400 from model validation; any non-blank password deletes; second call returns deletedCount 0; invalid model state 400; repository failure 500 |
| DeleteModel | `DeleteModelController` | Delete | `api/models` | JWT; Perm(PermissionRequirement.Any, PermissionConstants.MODEL...) | — | Y | S | Y | `Models/DeleteModel/DeleteModelIntegrationTests.cs` | `Models/DeleteModel/DeleteModelControllerTests.cs; Models/DeleteModel/DeleteModelServiceTests.cs` | Auth C1 C2 C5; Gate G1; 204 400 401 403 404 500; missing and already deleted 404; non-owner 403; owner deletion disabled; MODEL_DELETE_ANY deletes; controller maps validation, not found, forbid, and unexpected errors |
| DeleteModelVersion | `DeleteModelVersionController` | Delete | `api/models` | JWT; Perm(PermissionRequirement.Any, PermissionConstants.MODEL...) | versioning | Y | S | Y | `Models/DeleteModelVersion/DeleteModelVersionIntegrationTests.cs` | `Models/ModelsControllerTests.cs; Models/DeleteModelVersion/DeleteModelVersionControllerTests.cs` | Auth C2 C5; Gates G1 G5; 204; service delete maps to No Content; versioning disabled is covered by the versioning access host test |
| DislikeModel | `DislikeModelController` | Post | `api/models` | JWT | — | Y | — | Y | `Models/DislikeModel/DislikeModelIntegrationTests.cs` | `Models/DislikeModel/DislikeModelControllerTests.cs; Models/DislikeModel/DislikeModelServiceTests.cs` | Auth C1 C2 C3 C5; 401 400 403 404 200; anonymous 401; bad id 400; missing model 404; author 403; private stranger 401; reactions disabled 403; first dislike persists; second dislike stays at 1; like then dislike moves the counts; unlisted, admin, and moderator can react |
| DownloadModel | `DownloadModelController` | Get | `api/models` | public* | download-policy | Y | S | Y | `Models/DownloadModel/DownloadModelAccessIntegrationTests.cs` | `Models/ModelsControllerTests.cs; Models/DownloadModel/Http/DownloadModelControllerTests.cs` | Auth C1; Gate G6; 200 401 403 404; anonymous downloads off 401; site downloads off 403; single file, zip, and download-count headers |
| GenerateCustomThumbnail | `GenerateCustomThumbnailController` | Post | `api/models` | JWT | — | Y | S | Y | `Models/GenerateCustomThumbnail/GenerateCustomThumbnailIntegrationTests.cs` | `Models/GenerateCustomThumbnail/Http/GenerateCustomThumbnailControllerTests.cs` | Auth C1 C2; 401 400 200; anonymous 401; null settings 400 and the service is not called; omitted size is sent as thumbnail; file fields and ForceRegenerate are copied; success returns queued |
| GenerateModelPreview | `GenerateModelPreviewController` | Post | `api/models` | JWT | — | Y | S | Y | `Models/GenerateModelPreview/ModelPreviewWorkerIntegrationTests.cs` | `Models/ModelsControllerTests.cs; Models/GenerateModelPreview/GenerateModelPreviewControllerTests.cs` | Auth C2 C5; 200 400 401 403 404; missing user id 401; bad size 400; missing model 404; non-owner 403; queue handles pending, failed, completed, force, and in-progress rows |
| GetModelById | `GetModelByIdController` | Get | `api/models` | public* | — | Y | S | Y | `Models/GetModelById/GetModelByIdIntegrationTests.cs` | `Models/GetModelById/GetModelByIdControllerTests.cs; Models/GetModelById/GetModelByIdQueryHandlerTests.cs` | Auth C1 C2 C3 C5; Gate G8; 200 401 403 404; public anonymous 200; public flag false, private, and unlisted anonymous 403; owner, admin, and moderator see private; signed-in stranger sees unlisted; deleted 404; versioning off hides versions from a stranger; like and dislike flags; private site anonymous 401 with marker; author DTO omits secrets |
| GetModelByUserId | `GetModelByUserIdController` | Get | `api/models` | JWT | — | Y | S | Y | `Models/GetModelByUserId/GetModelByUserIdIntegrationTests.cs` | `Models/GetModelByUserId/GetModelByUserIdControllerTests.cs; Models/GetModelByUserId/GetModelByUserIdServiceTests.cs` | Auth C1 C2 C5; 200 400 401 500; anonymous 401; other user without MODEL_VIEW_PRIVATE 400; own models and pagination 200; public route allows anonymous and omits private models; page below 1 becomes 1; page size outside 1-100 becomes 12; search filters name and description; service errors 500 |
| GetModelPreview | `GetModelPreviewController` | Get | `api/models` | public* | — | Y | S | Y | `Models/GetModelPreview/GetModelPreviewIntegrationTests.cs` | `Models/GetModelPreview/GetModelPreviewQueryHandlerTests.cs; Models/GetModelPreview/Http/GetModelPreviewControllerTests.cs` | Auth C1; Gate G8; 200 401; missing row returns Pending and no URL; stored row returns status, URL, size, error, time, width, height, and bytes; private site anonymous 401 with marker |
| GetModelThumbnail | `GetModelThumbnailController` | Get | `api/models` | public* | — | Y | — | Y | `Models/GetModelThumbnail/GetModelThumbnailIntegrationTests.cs` | `Models/GetModelThumbnail/GetModelThumbnailControllerTests.cs; Models/GetModelThumbnail/GetModelThumbnailServiceTests.cs` | Auth C1 C5; Gate G8; 200 401 403 404; public cover uses public cache; private stranger 403; owner private cache; wrong file name 404; private site anonymous 401 with marker |
| GetModelVersions | `GetModelVersionsController` | Get | `api/models` | public* | — | Y | S | Y | `Models/GetModelVersions/GetModelVersionsIntegrationTests.cs` | `Models/ModelsControllerTests.cs; Models/GetModelVersions/GetModelVersionsControllerTests.cs` | Auth C1 C2 C3 C5; Gate G5; 200; public versions newest first; missing model empty; private stranger hidden; pending hidden from others and visible to owner and moderator; admin sees private; unlisted needs sign-in; versioning disabled returns an empty list to strangers and history to the owner |
| GetModels | `GetModelsController` | Get | `api/models` | public* | — | Y | S | Y | `Models/GetModels/GetModelsIntegrationTests.cs` | `Models/GetModels/GetModelsQueryHandlerTests.cs; Models/GetModels/GetModelsRepositoryTests.cs; Models/GetModels/Http/GetModelsControllerTests.cs` | Auth C1; Gate G8; 200 401; public and approved models listed; private, unlisted, pending, rejected, and deleted omitted; page 2 does not repeat page 1; sorts downloads, likes, dislikes, score, name, blank, and unknown; presigned file URL and thumbnail resolve; total pages round up; private site anonymous 401 with marker |
| LikeModel | `LikeModelController` | Post | `api/models` | JWT | — | Y | S | Y | `Models/LikeModel/LikeModelIntegrationTests.cs` | `Models/LikeModel/LikeModelControllerTests.cs; Models/LikeModel/LikeModelServiceTests.cs` | Auth C1 C2 C3 C5; 401 400 403 404 200; anonymous 401; bad id 400; missing model 404; author 403; private stranger 401; reactions disabled 403; first like persists; same like is unchanged; dislike switches to like; unlisted, admin, and moderator can like; unlike after like decrements the count |
| RecordModelView | `RecordModelViewController` | Post | `api/models` | public* | — | Y | — | Y | `Models/RecordModelView/RecordModelViewIntegrationTests.cs` | `Models/RecordModelView/RecordModelViewControllerTests.cs; Models/RecordModelView/RecordModelViewServiceTests.cs` | Auth C1 C2 C3 C5; Gate G8; 200 401 403 404; anonymous public view is counted; author is not counted; second view inside the dedup window is not counted; private anonymous and stranger 403; unlisted anonymous 403 and signed-in stranger counted; admin private counted; public flag false 403; analytics off does not increase Views; private site anonymous 401 with marker |
| RemoveCategoryFromModel | `RemoveCategoryFromModelController` | Delete | `api/models` | JWT; Perm(PermissionRequirement.Any, PermissionConstants.MODEL...) | — | S | S | Y | `Models/RemoveCategoryFromModel/RemoveCategoryFromModelControllerTests.cs` | `Models/ModelsControllerTests.cs; Models/RemoveCategoryFromModel/RemoveCategoryFromModelControllerTests.cs` | Auth C2 C5; Gate G1; 401 403 404; owner unlinks; unlinked category, missing model, and deleted model fail; non-owner 403; MODEL_EDIT_ANY unlinks |
| RemoveModelDislike | `RemoveModelDislikeController` | Delete | `api/models` | JWT | — | Y | — | Y | `Models/RemoveModelDislike/RemoveModelDislikeIntegrationTests.cs` | `Models/RemoveModelDislike/RemoveModelDislikeControllerTests.cs; Models/RemoveModelDislike/RemoveModelDislikeServiceTests.cs` | Auth C1 C2 C5; 401 400 403 404 200; anonymous 401; bad id 400; missing model 404; author 403; no dislike returns 200 and leaves the count at 0; a dislike is removed; a like stays in place; a second remove is unchanged |
| RemoveTagFromModel | `RemoveTagFromModelController` | Delete | `api/models` | JWT; Perm(PermissionRequirement.Any, PermissionConstants.MODEL...) | — | S | S | Y | `Models/RemoveTagFromModel/RemoveTagFromModelControllerTests.cs` | `Models/ModelsControllerTests.cs; Models/RemoveTagFromModel/RemoveTagFromModelControllerTests.cs` | Auth C2 C5; Gate G1; 401 403 404; owner unlinks and keeps the tag row; unlinked tag, missing model, and deleted model fail; non-owner 403; MODEL_EDIT_ANY unlinks |
| UnlikeModel | `UnlikeModelController` | Delete | `api/models` | JWT | — | Y | — | Y | `Models/UnlikeModel/UnlikeModelIntegrationTests.cs` | `Models/UnlikeModel/UnlikeModelControllerTests.cs; Models/UnlikeModel/UnlikeModelServiceTests.cs` | Auth C1 C2 C5; 401 400 403 404 200; anonymous 401; bad id 400; missing model 404; author 403; no like returns 200 and leaves the count at 0; a like is removed; a dislike stays in place; a second unlike is unchanged; unlike after like decrements the count |
| UpdateModel | `UpdateModelController` | Put | `api/models` | JWT; Perm(PermissionRequirement.Any, PermissionConstants.MODEL...) | — | Y | S | Y | `Models/UpdateModel/UpdateModelIntegrationTests.cs` | `Models/UpdateModel/UpdateModelControllerTests.cs; Models/UpdateModel/UpdateModelServiceTests.cs` | Auth C1 C2 C5; Gate G1; 200 400 401 403 404 500; anonymous 401; missing model 404; non-owner 403; empty name 400; deleted model fails; MODEL_EDIT_ANY updates; controller maps validation, not found, forbid, and unexpected errors |
| UpdateModelVersion | `UpdateModelVersionController` | Put | `api/models` | JWT; Perm(PermissionRequirement.Any, PermissionConstants.MODEL...) | versioning | Y | S | Y | `Models/UpdateModelVersion/UpdateModelVersionIntegrationTests.cs` | `Models/ModelsControllerTests.cs; Models/UpdateModelVersion/UpdateModelVersionControllerTests.cs` | Auth C1 C2 C5; Gates G1 G5; 200 401 403 404; anonymous 401; missing version and wrong model id 404; non-owner 403; MODEL_EDIT_ANY updates; controller maps success to 200 |

## Notifications

| Action | Controller | HTTP | Route | Auth / gates | Filters | Beh | Smoke | Int | Integration test | Unit tests | Gap notes |
|--------|------------|------|-------|--------------|---------|-----|-------|-----|------------------|------------|----------|
| GetNotifications | `GetNotificationsController` | Get | `api/notifications` | JWT | — | Y | — | Y | `Notifications/GetNotifications/GetNotificationsIntegrationTests.cs` | `Notifications/GetNotificationsControllerTests.cs` | Auth C1 C2 C5; Gate G8; 401 400 200; invalid bearer 401; private site anonymous 401 with marker; empty list zeros; other user, deleted, and expired omitted; future expiry included; newest first; unreadOnly sets unread count to the page total; page past the end keeps totalCount; page 0, page size 0, and page size above 50 return 400; page size 50 returns 200; JSON omits metadata, dedupeKey, actorUserId, iconUrl, expiresAt, and deletedAt; service unreadOnly skips the unread query and total pages round up |
| GetUnreadNotificationCount | `GetUnreadNotificationCountController` | Get | `api/notifications` | JWT | — | Y | — | Y | `Notifications/GetUnreadNotificationCount/GetUnreadNotificationCountIntegrationTests.cs` | `Notifications/GetUnreadNotificationCountControllerTests.cs` | Auth C1 C2 C5; Gate G8; 401 400 200; private site anonymous 401 with marker; zero when none unread; skips read, deleted, expired, and other users; future expiry counted; type filter; unknown type 400; Cache-Control no-store |
| MarkAllNotificationsRead | `MarkAllNotificationsReadController` | Post | `api/notifications` | JWT | — | Y | — | Y | `Notifications/MarkAllNotificationsRead/MarkAllNotificationsReadIntegrationTests.cs` | `Notifications/MarkAllNotificationsReadControllerTests.cs` | Auth C1 C2 C5; 401 200; no unread returns 0 and keeps ReadAt; expired unread rows are marked; deleted unread stays unread; other user stays unread |
| MarkNotificationRead | `MarkNotificationReadController` | Post | `api/notifications` | JWT | — | Y | — | Y | `Notifications/MarkNotificationRead/MarkNotificationReadIntegrationTests.cs` | `Notifications/MarkNotificationReadControllerTests.cs` | Auth C1 C2 C5; 401 404 204; malformed id 404 because the guid route does not match; unknown id 404; other user 404 and stays unread; deleted 404; already read keeps ReadAt; expired unread is marked; a second row stays unread |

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
