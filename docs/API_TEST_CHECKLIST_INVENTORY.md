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

## ACL

| Action | Controller | HTTP | Route | Auth / gates | Filters | Beh | Smoke | Int | Integration test | Unit tests | Gap notes |
|--------|------------|------|-------|--------------|---------|-----|-------|-----|------------------|------------|----------|
| AssignPermissionsToRole | `AssignPermissionsToRoleController` | Post | `api/admin/roles` | JWT; Perm(PermissionConstants.ADMIN_MANAGE_ROLES) | — | Y | — | Y | `ACL/AssignPermissionsToRole/AssignPermissionsToRoleIntegrationTests.cs` | `ACL/AssignPermissionsToRole/Http/AssignPermissionsToRoleControllerTests.cs; ACL/AssignPermissionsToRole/Domain/AssignPermissionsToRoleServiceTests.cs; ACL/Services/RoleManagementServiceTests.cs` | Auth C1 C2 C3; Gate G1; 401 403 400 200; empty list and unknown name stay 200; unknown role 403 |
| AssignUserRole | `AssignUserRoleController` | Post | `api/admin/user-permissions` | JWT; Perm(PermissionConstants.ADMIN_MANAGE_USERS) | — | Y | — | Y | `ACL/AssignUserRole/AssignUserRoleIntegrationTests.cs` | `ACL/AssignUserRole/Http/AssignUserRoleControllerTests.cs; ACL/AssignUserRole/Domain/AssignUserRoleServiceTests.cs; ACL/Services/PermissionServiceMembershipTests.cs` | Auth C1 C2 C3 C4; Gate G1; 401 403 400 200; C4 also holds manage-roles so the service can assign; null roleId 400; unknown role 403 |
| CanUserModerateUser | `CanUserModerateUserController` | Get | `api/admin/user-permissions` | JWT; Perm(PermissionConstants.ADMIN_VIEW_USER_DETAILS) | — | Y | — | Y | `ACL/CanUserModerateUser/CanUserModerateUserIntegrationTests.cs` | `ACL/CanUserModerateUser/Http/CanUserModerateUserControllerTests.cs; ACL/Services/PermissionServiceMembershipTests.cs` | Auth C1 C2 C3; Gate G1; 401 403 200; admin vs admin true; user vs admin false; unknown ids false and Unknown roles |
| CreateRole | `CreateRoleController` | Post | `api/admin/roles` | JWT; Perm(PermissionConstants.ADMIN_MANAGE_ROLES) | — | Y | — | Y | `ACL/CreateRole/CreateRoleIntegrationTests.cs` | `ACL/CreateRole/Http/CreateRoleControllerTests.cs; ACL/CreateRole/Domain/CreateRoleServiceTests.cs; ACL/Services/RoleManagementServiceTests.cs` | Auth C1 C2 C3; Gate G1; 401 403 400 201; duplicate name; hierarchy; short name; priority; color; known and unknown initial permissions |
| DeleteRole | `DeleteRoleController` | Delete | `api/admin/roles` | JWT; Perm(PermissionConstants.ADMIN_MANAGE_ROLES) | — | Y | — | Y | `ACL/DeleteRole/DeleteRoleIntegrationTests.cs` | `ACL/DeleteRole/Http/DeleteRoleControllerTests.cs; ACL/DeleteRole/Domain/DeleteRoleServiceTests.cs; ACL/Services/RoleManagementServiceTests.cs` | Auth C1 C2 C3; Gate G1; 401 403 400 204; unknown id 403; Admin role with CanBeDeleted false 403; system role and assigned users 400 |
| GetAllRoles | `GetAllRolesController` | Get | `api/admin/roles` | JWT; Perm(PermissionConstants.ADMIN_MANAGE_ROLES) | — | Y | — | Y | `ACL/GetAllRoles/GetAllRolesIntegrationTests.cs` | `ACL/GetAllRoles/Http/GetAllRolesControllerTests.cs; ACL/GetAllRoles/Domain/GetAllRolesServiceTests.cs` | Auth C1 C2 C3 C4; Gate G1; 401 403 200; page and pageSize clamp to 1 and 10; search; name sort; inactive role included |
| GetAllRolesUnpaginated | `GetAllRolesUnpaginatedController` | Get | `api/admin/roles` | JWT; Perm(PermissionConstants.ADMIN_MANAGE_ROLES) | — | Y | — | Y | `ACL/GetAllRolesUnpaginated/GetAllRolesUnpaginatedIntegrationTests.cs` | `ACL/GetAllRolesUnpaginated/Http/GetAllRolesUnpaginatedControllerTests.cs` | Auth C1 C2 C3; Gate G1; 401 403 200; Admin User Moderator; permission names; userCount |
| GetCurrentUserPermissions | `GetCurrentUserPermissionsController` | Get | `api/admin/user-permissions` | JWT | — | Y | — | Y | `ACL/GetCurrentUserPermissions/GetCurrentUserPermissionsIntegrationTests.cs` | `ACL/GetCurrentUserPermissions/Http/GetCurrentUserPermissionsControllerTests.cs; ACL/GetCurrentUserPermissions/Domain/GetCurrentUserPermissionsServiceTests.cs` | Auth C1 C2; 401 200 404; grant override included; deny override omitted from effective; expired override stays on permissionOverrides |
| GetRole | `GetRoleController` | Get | `api/admin/roles` | JWT; Perm(PermissionConstants.ADMIN_MANAGE_ROLES) | — | Y | — | Y | `ACL/GetRole/GetRoleIntegrationTests.cs` | `ACL/GetRole/Http/GetRoleControllerTests.cs` | Auth C1 C2 C3; Gate G1; 401 403 200 404; unknown id 404 |
| GetRolePermissionsCatalog | `GetRolePermissionsCatalogController` | Get | `api/admin/roles` | JWT; Perm(PermissionConstants.ADMIN_MANAGE_ROLES) | — | Y | — | Y | `ACL/GetRolePermissionsCatalog/GetRolePermissionsCatalogIntegrationTests.cs` | `ACL/GetRolePermissionsCatalog/Http/GetRolePermissionsCatalogControllerTests.cs; ACL/GetRolePermissionsCatalog/Domain/GetRolePermissionsCatalogServiceTests.cs` | Auth C1 C2 C3; Gate G1; 401 403 200; name category description; ordered by category then name |
| GetUserPermissionCatalog | `GetUserPermissionCatalogController` | Get | `api/admin/user-permissions` | JWT; Perm(PermissionConstants.ADMIN_VIEW_USER_DETAILS) | — | Y | — | Y | `ACL/GetUserPermissionCatalog/GetUserPermissionCatalogIntegrationTests.cs` | `ACL/GetUserPermissionCatalog/Http/GetUserPermissionCatalogControllerTests.cs; ACL/GetUserPermissionCatalog/Domain/GetUserPermissionCatalogServiceTests.cs` | Auth C1 C2 C3; Gate G1; 401 403 200; admin.manage.roles category Administration; unknown prefix Other |
| GetUserPermissions | `GetUserPermissionsController` | Get | `api/admin/user-permissions` | JWT; Perm(PermissionConstants.ADMIN_VIEW_USER_DETAILS) | — | Y | — | Y | `ACL/GetUserPermissions/GetUserPermissionsIntegrationTests.cs` | `ACL/GetUserPermissions/Http/GetUserPermissionsControllerTests.cs; ACL/GetUserPermissions/Domain/GetUserPermissionsServiceTests.cs` | Auth C1 C2 C3 C4; Gate G1; 401 403 200 404; grant deny and expired overrides; unknown user 404 |
| GrantUserPermission | `GrantUserPermissionController` | Post | `api/admin/user-permissions` | JWT; Perm(PermissionConstants.ADMIN_MANAGE_PERMISSIONS) | — | Y | — | Y | `ACL/GrantUserPermission/GrantUserPermissionIntegrationTests.cs` | `ACL/GrantUserPermission/Http/GrantUserPermissionControllerTests.cs; ACL/GrantUserPermission/Domain/GrantUserPermissionServiceTests.cs; ACL/Services/PermissionServiceMembershipTests.cs` | Auth C1 C2 C3 C4; Gate G1; 401 403 400 200; second grant replaces row; admin.* by non-admin 403; empty permission and long reason 400 |
| RemovePermissionsFromRole | `RemovePermissionsFromRoleController` | Delete | `api/admin/roles` | JWT; Perm(PermissionConstants.ADMIN_MANAGE_ROLES) | — | Y | — | Y | `ACL/RemovePermissionsFromRole/RemovePermissionsFromRoleIntegrationTests.cs` | `ACL/RemovePermissionsFromRole/Http/RemovePermissionsFromRoleControllerTests.cs; ACL/RemovePermissionsFromRole/Domain/RemovePermissionsFromRoleServiceTests.cs; ACL/Services/RoleManagementServiceTests.cs` | Auth C1 C2 C3; Gate G1; 401 403 200; IsGranted false and row kept; missing name and empty list 200 |
| RevokeUserPermission | `RevokeUserPermissionController` | Delete | `api/admin/user-permissions` | JWT; Perm(PermissionConstants.ADMIN_MANAGE_PERMISSIONS) | — | Y | — | Y | `ACL/RevokeUserPermission/RevokeUserPermissionIntegrationTests.cs` | `ACL/RevokeUserPermission/Http/RevokeUserPermissionControllerTests.cs; ACL/RevokeUserPermission/Domain/RevokeUserPermissionServiceTests.cs; ACL/Services/PermissionServiceMembershipTests.cs` | Auth C1 C2 C3; Gate G1; 401 403 400 200; row removed; no override 200; unknown name 400; admin.* by non-admin 403 |
| UpdateRole | `UpdateRoleController` | Put | `api/admin/roles` | JWT; Perm(PermissionConstants.ADMIN_MANAGE_ROLES) | — | Y | — | Y | `ACL/UpdateRole/UpdateRoleIntegrationTests.cs` | `ACL/UpdateRole/Http/UpdateRoleControllerTests.cs; ACL/UpdateRole/Domain/UpdateRoleServiceTests.cs; ACL/Services/RoleManagementServiceTests.cs` | Auth C1 C2 C3; Gate G1; 401 403 400 200; omitted fields kept; duplicate name 400; unknown id 403; lower priority with manage-roles 403 |

## Admin

| Action | Controller | HTTP | Route | Auth / gates | Filters | Beh | Smoke | Int | Integration test | Unit tests | Gap notes |
|--------|------------|------|-------|--------------|---------|-----|-------|-----|------------------|------------|----------|
| GetAdminModelStatistics | `GetAdminModelStatisticsController` | Get | `api/admin/models` | JWT | — | Y | — | — | `—` | `Admin/GetAdminModelStatistics/GetAdminModelStatisticsControllerTests.cs` | |
| GetModerationAuditLogs | `GetModerationAuditLogsController` | Get | `api/admin/moderation` | JWT | — | Y | — | — | `—` | `Admin/GetModerationAuditLogs/GetModerationAuditLogsControllerTests.cs` | |

## Authentication

| Action | Controller | HTTP | Route | Auth / gates | Filters | Beh | Smoke | Int | Integration test | Unit tests | Gap notes |
|--------|------------|------|-------|--------------|---------|-----|-------|-----|------------------|------------|----------|
| ChangePassword | `ChangePasswordController` | Post | `api/[controller]` | JWT | — | Y | — | P | `Authentication/EmailVerificationFlowIntegrationTests.cs` | `Authentication/ChangePassword/Http/ChangePasswordControllerTests.cs` | |
| DeleteAccount | `DeleteAccountController` | Post | `api/auth/account` | JWT; Perm(PermissionConstants.USER_DELETE_ACCOUNT) | — | Y | — | P | `Authentication/EmailVerificationFlowIntegrationTests.cs` | `Authentication/DeleteAccount/Http/DeleteAccountControllerTests.cs` | |
| ExportAccount | `ExportAccountController` | Get | `api/auth/account` | JWT | — | Y | — | P | `Authentication/EmailVerificationFlowIntegrationTests.cs` | `Authentication/ExportAccount/Http/ExportAccountControllerTests.cs` | |
| ForgotPassword | `ForgotPasswordController` | Post | `api/auth` | public* | — | Y | S | P | `Authentication/EmailVerificationFlowIntegrationTests.cs` | `Authentication/AuthenticationControllerTests.cs; Authentication/Http/ForgotPasswordCommandControllerTests.cs` | |
| GetActiveSessions | `GetActiveSessionsController` | Get | `api/auth/account/sessions` | JWT | — | Y | — | P | `Authentication/EmailVerificationFlowIntegrationTests.cs` | `Authentication/GetActiveSessions/Http/GetActiveSessionsControllerTests.cs` | |
| GetRegistrationStatus | `GetRegistrationStatusController` | Get | `api/auth` | public* | — | ? | ? | P | `Authentication/EmailVerificationFlowIntegrationTests.cs` | `Authentication/Http/GetRegistrationStatusControllerTests.cs` | |
| GetSiteAccess | `GetSiteAccessController` | Get | `api/auth` | public* | — | Y | — | P | `Authentication/EmailVerificationFlowIntegrationTests.cs` | `Authentication/Http/GetSiteAccessControllerTests.cs` | |
| Login | `LoginController` | Post | `api/auth` | public* | — | S | S | Y | `Authentication/TwoFactorAuth/LoginWithTwoFactorAuthTests.cs` | `Authentication/AuthenticationControllerTests.cs` | |
| Logout | `LogoutController` | Post | `api/auth` | public* | — | Y | — | P | `Authentication/EmailVerificationFlowIntegrationTests.cs` | `Authentication/Http/LogoutCommandControllerTests.cs` | |
| Me | `MeController` | Get | `api/auth` | JWT | — | Y | — | Y | `Authentication/EmailVerificationFlowIntegrationTests.cs` | `Authentication/Me/Http/MeControllerTests.cs` | |
| OAuthAuthorize | `OAuthAuthorizeController` | Get | `api/auth/oauth` | public* | — | Y | S | P | `Authentication/EmailVerificationFlowIntegrationTests.cs` | `Authentication/AuthenticationControllerTests.cs; Authentication/Http/OAuthControllerTests.cs` | |
| OAuthCallback | `OAuthCallbackController` | Post | `api/auth/oauth` | public* | — | Y | S | P | `Authentication/EmailVerificationFlowIntegrationTests.cs` | `Authentication/AuthenticationControllerTests.cs; Authentication/Http/OAuthControllerTests.cs` | |
| RecoveryCodeResetPassword | `RecoveryCodeResetPasswordController` | Post | `api/auth` | public* | — | S | S | Y | `Authentication/RecoveryCodeResetPassword/RecoveryCodePasswordResetIntegrationTests.cs` | `Authentication/AuthenticationControllerTests.cs` | |
| RecoveryCodes | `AcknowledgeRecoveryCodesController` | Post | `api/auth/recovery-codes` | JWT | — | S | S | P | `Authentication/EmailVerificationFlowIntegrationTests.cs` | `Authentication/AuthenticationControllerTests.cs` | |
| RecoveryCodes | `GetPendingRecoveryCodesDisplayController` | Get | `api/auth/recovery-codes` | JWT | — | S | S | P | `Authentication/EmailVerificationFlowIntegrationTests.cs` | `Authentication/AuthenticationControllerTests.cs` | |
| RecoveryCodes | `RegenerateRecoveryCodesController` | Post | `api/auth/recovery-codes` | JWT | — | Y | S | P | `Authentication/EmailVerificationFlowIntegrationTests.cs` | `Authentication/AuthenticationControllerTests.cs; Authentication/RecoveryCodes/RegenerateRecoveryCodes/Http/RegenerateRecoveryCodesControllerTests.cs` | |
| RefreshToken | `RefreshTokenController` | Post | `api/auth` | public* | — | Y | S | P | `Authentication/EmailVerificationFlowIntegrationTests.cs` | `Authentication/AuthenticationControllerTests.cs; Authentication/Http/RefreshTokenCommandControllerTests.cs` | |
| Register | `RegisterController` | Post | `api/auth` | public* | — | Y | S | P | `Authentication/EmailVerificationFlowIntegrationTests.cs` | `Authentication/AuthenticationControllerTests.cs; Authentication/Http/RegisterCommandControllerTests.cs` | |
| RequestEmailChange | `RequestEmailChangeController` | Post | `api/auth` | JWT | — | Y | — | P | `Authentication/EmailVerificationFlowIntegrationTests.cs` | `Authentication/Http/RequestEmailChangeControllerTests.cs` | |
| ResendVerificationEmail | `ResendVerificationEmailController` | Post | `api/auth` | public* | — | Y | — | P | `Authentication/EmailVerificationFlowIntegrationTests.cs` | `Authentication/Http/ResendVerificationEmailControllerTests.cs` | |
| ResetPassword | `ResetPasswordController` | Post | `api/auth` | public* | — | Y | S | Y | `Authentication/RecoveryCodeResetPassword/RecoveryCodePasswordResetIntegrationTests.cs` | `Authentication/AuthenticationControllerTests.cs; Authentication/Http/ResetPasswordCommandControllerTests.cs` | |
| RevokeAllSessions | `RevokeAllSessionsController` | Post | `api/auth/account/sessions` | JWT | — | Y | — | P | `Authentication/EmailVerificationFlowIntegrationTests.cs` | `Authentication/RevokeAllSessions/Http/RevokeAllSessionsControllerTests.cs` | |
| RevokeSession | `RevokeSessionController` | Post | `api/auth/account/sessions` | JWT | — | Y | — | P | `Authentication/EmailVerificationFlowIntegrationTests.cs` | `Authentication/RevokeSession/Http/RevokeSessionControllerTests.cs` | |
| SkipPasswordChange | `SkipPasswordChangeController` | Post | `api/ChangePassword` | Admin role | — | — | — | P | `Authentication/EmailVerificationFlowIntegrationTests.cs` | `—` | |
| StartImpersonation | `StartImpersonationController` | Post | `api/auth/impersonation` | JWT | — | Y | — | P | `Authentication/EmailVerificationFlowIntegrationTests.cs` | `Authentication/StartImpersonation/Http/StartImpersonationControllerTests.cs` | |
| StopImpersonation | `StopImpersonationController` | Post | `api/auth/impersonation` | JWT | — | Y | — | P | `Authentication/EmailVerificationFlowIntegrationTests.cs` | `Authentication/StopImpersonation/Http/StopImpersonationControllerTests.cs` | |
| TwoFactorAuth | `DisableTwoFactorAuthController` | Post | `api/auth/2fa` | JWT | — | — | — | Y | `Authentication/TwoFactorAuth/ConcurrentTwoFactorAuthTests.cs` | `—` | |
| TwoFactorAuth | `EnableTwoFactorAuthController` | Post | `api/auth/2fa` | JWT | — | — | — | Y | `Authentication/TwoFactorAuth/ConcurrentTwoFactorAuthTests.cs` | `—` | |
| TwoFactorAuth | `GetTwoFactorAuthStatusController` | Get | `api/auth/2fa` | JWT | — | — | — | Y | `Authentication/TwoFactorAuth/ConcurrentTwoFactorAuthTests.cs` | `—` | |
| TwoFactorAuth | `InitializeTwoFactorAuthController` | Post | `api/auth/2fa` | JWT | — | — | — | Y | `Authentication/TwoFactorAuth/ConcurrentTwoFactorAuthTests.cs` | `—` | |
| TwoFactorAuth | `RegenerateBackupCodesController` | Post | `api/auth/2fa` | JWT | — | — | — | Y | `Authentication/TwoFactorAuth/ConcurrentTwoFactorAuthTests.cs` | `—` | |
| VerifyEmail | `VerifyEmailController` | Post | `api/auth` | public* | — | Y | S | P | `Authentication/EmailVerificationFlowIntegrationTests.cs` | `Authentication/AuthenticationControllerTests.cs; Authentication/Http/VerifyEmailCommandControllerTests.cs` | |

## Categories

| Action | Controller | HTTP | Route | Auth / gates | Filters | Beh | Smoke | Int | Integration test | Unit tests | Gap notes |
|--------|------------|------|-------|--------------|---------|-----|-------|-----|------------------|------------|----------|
| CreateCategory | `CreateCategoryController` | Post | `api/admin/categories` | JWT; Perm(PermissionConstants.ADMIN_MANAGE_CATEGORIES) | — | Y | — | P | `Categories/CategoryManagementTests.cs` | `Categories/CreateCategory/CreateCategoryControllerTests.cs` | |
| DeleteAllCategories | `DeleteAllCategoriesController` | Delete | `api/admin/categories` | JWT; Perm(PermissionConstants.ADMIN_MANAGE_CATEGORIES) | — | Y | — | P | `Categories/CategoryManagementTests.cs` | `Categories/DeleteAllCategories/DeleteAllCategoriesControllerTests.cs` | |
| DeleteCategories | `DeleteCategoriesController` | Post | `api/admin/categories` | JWT; Perm(PermissionConstants.ADMIN_MANAGE_CATEGORIES) | — | Y | — | P | `Categories/CategoryManagementTests.cs` | `Categories/DeleteCategories/DeleteCategoriesControllerTests.cs` | |
| DeleteCategory | `DeleteCategoryController` | Delete | `api/admin/categories` | JWT; Perm(PermissionConstants.ADMIN_MANAGE_CATEGORIES) | — | Y | — | P | `Categories/CategoryManagementTests.cs` | `Categories/DeleteCategory/DeleteCategoryControllerTests.cs` | |
| GetCategories | `GetCategoriesController` | Get | `api/admin/categories` | JWT; Perm(PermissionConstants.ADMIN_MANAGE_CATEGORIES) | — | Y | — | P | `Categories/CategoryManagementTests.cs` | `Categories/GetCategories/GetCategoriesControllerTests.cs` | |
| GetCategoryById | `GetCategoryByIdController` | Get | `api/admin/categories` | JWT; Perm(PermissionConstants.ADMIN_MANAGE_CATEGORIES) | — | Y | — | P | `Categories/CategoryManagementTests.cs` | `Categories/GetCategoryById/Http/GetCategoryByIdControllerTests.cs` | |
| UpdateCategory | `UpdateCategoryController` | Put | `api/admin/categories` | JWT; Perm(PermissionConstants.ADMIN_MANAGE_CATEGORIES) | — | Y | — | P | `Categories/CategoryManagementTests.cs` | `Categories/UpdateCategory/UpdateCategoryControllerTests.cs` | |

## Collections

| Action | Controller | HTTP | Route | Auth / gates | Filters | Beh | Smoke | Int | Integration test | Unit tests | Gap notes |
|--------|------------|------|-------|--------------|---------|-----|-------|-----|------------------|------------|----------|
| AccessCollection | `AccessCollectionController` | Post | `api/collections` | public* | collections-read | Y | — | P | `Collections/CollectionPasswordProtectionTests.cs` | `Collections/AccessCollection/AccessCollectionControllerTests.cs` | |
| AddModelToCollection | `AddModelToCollectionController` | Post | `api/collections` | JWT | collections-write | Y | S | P | `Collections/CollectionPasswordProtectionTests.cs` | `Collections/CollectionsControllerTests.cs; Collections/AddModelToCollection/AddModelToCollectionControllerTests.cs` | |
| CreateCollection | `CreateCollectionController` | Post | `api/collections` | JWT | collections-write | Y | S | P | `Collections/CollectionPasswordProtectionTests.cs` | `Collections/CollectionsControllerTests.cs; Collections/CreateCollection/CreateCollectionControllerTests.cs` | |
| DeleteAllCollections | `DeleteAllCollectionsController` | Delete | `api/admin/collections` | JWT; Perm(PermissionConstants.COLLECTION_DELETE_ANY) | collections-write | Y | — | P | `Collections/CollectionPasswordProtectionTests.cs` | `Collections/DeleteAllCollections/DeleteAllCollectionsControllerTests.cs` | |
| DeleteCollection | `DeleteCollectionController` | Delete | `api/collections` | JWT | collections-write | Y | S | P | `Collections/CollectionPasswordProtectionTests.cs` | `Collections/CollectionsControllerTests.cs; Collections/DeleteCollection/DeleteCollectionControllerTests.cs` | |
| FavoriteCollection | `FavoriteCollectionController` | Post | `api/collections` | JWT | collections-write | Y | — | Y | `Collections/GetFavoriteCollectionsTests.cs` | `Collections/FavoriteCollection/FavoriteCollectionControllerTests.cs` | |
| GetCollectionById | `GetCollectionByIdController` | Get | `api/collections` | public* | collections-read | Y | S | P | `Collections/CollectionPasswordProtectionTests.cs` | `Collections/CollectionsControllerTests.cs; Collections/GetCollectionById/GetCollectionByIdControllerTests.cs` | |
| GetFavoriteCollections | `GetFavoriteCollectionsController` | Get | `api/collections` | JWT | collections-read | ? | ? | Y | `Collections/GetFavoriteCollectionsTests.cs` | `Collections/GetFavoriteCollectionsTests.cs` | |
| GetUserCollections | `GetUserCollectionsController` | Get | `api/collections` | JWT | collections-read | Y | S | P | `Collections/CollectionPasswordProtectionTests.cs` | `Collections/CollectionsControllerTests.cs; Collections/GetUserCollections/GetUserCollectionsControllerTests.cs` | |
| RemoveModelFromCollection | `RemoveModelFromCollectionController` | Delete | `api/collections` | JWT | collections-write | Y | S | P | `Collections/CollectionPasswordProtectionTests.cs` | `Collections/CollectionsControllerTests.cs; Collections/RemoveModelFromCollection/RemoveModelFromCollectionControllerTests.cs` | |
| UpdateCollection | `UpdateCollectionController` | Put | `api/collections` | JWT | collections-write | Y | S | P | `Collections/CollectionPasswordProtectionTests.cs` | `Collections/CollectionsControllerTests.cs; Collections/UpdateCollection/UpdateCollectionControllerTests.cs` | |

## Comments

| Action | Controller | HTTP | Route | Auth / gates | Filters | Beh | Smoke | Int | Integration test | Unit tests | Gap notes |
|--------|------------|------|-------|--------------|---------|-----|-------|-----|------------------|------------|----------|
| CreateComment | `CreateCommentController` | Post | `api/comments` | JWT | comments-write | Y | S | Y | `Comments/CreateComment/CreateCommentIntegrationTests.cs` | `Comments/CommentsControllerTests.cs; Comments/CreateComment/CreateCommentControllerTests.cs` | |
| DeleteAllCommentsForTarget | `DeleteAllCommentsForTargetController` | Delete | `api/comments` | Admin role | comments-write | Y | S | Y | `Comments/DeleteAllCommentsForTarget/DeleteAllCommentsForTargetIntegrationTests.cs` | `Comments/CommentsControllerTests.cs; Comments/DeleteAllCommentsForTarget/DeleteAllCommentsForTargetControllerTests.cs` | |
| DeleteComment | `DeleteCommentController` | Delete | `api/comments` | JWT | comments-write | Y | S | Y | `Comments/DeleteComment/DeleteCommentIntegrationTests.cs` | `Comments/CommentsControllerTests.cs; Comments/DeleteComment/DeleteCommentControllerTests.cs` | |
| DislikeComment | `DislikeCommentController` | Post | `api/comments` | JWT | comments-write | Y | S | Y | `Comments/DislikeComment/DislikeCommentIntegrationTests.cs` | `Comments/CommentsControllerTests.cs; Comments/DislikeComment/DislikeCommentControllerTests.cs` | |
| GetComment | `GetCommentController` | Get | `api/comments` | JWT | comments-read | Y | S | Y | `Comments/GetCommentStatistics/GetCommentStatisticsIntegrationTests.cs` | `Comments/CommentsControllerTests.cs; Comments/GetComment/GetCommentControllerTests.cs` | |
| GetCommentStatistics | `GetCommentStatisticsController` | Get | `api/comments` | JWT | comments-read | Y | S | Y | `Comments/GetCommentStatistics/GetCommentStatisticsIntegrationTests.cs` | `Comments/CommentsControllerTests.cs; Comments/GetCommentStatistics/GetCommentStatisticsControllerTests.cs` | |
| GetCommentsForTarget | `GetCommentsForTargetController` | Get | `api/comments` | JWT | comments-read | Y | S | Y | `Comments/GetCommentsForTarget/GetCommentsForTargetIntegrationTests.cs` | `Comments/CommentsControllerTests.cs; Comments/GetCommentsForTarget/GetCommentsForTargetControllerTests.cs` | |
| GetModeratedComments | `GetModeratedCommentsController` | Get | `api/comments` | public* | comments-read | Y | S | Y | `Comments/GetModeratedComments/GetModeratedCommentsIntegrationTests.cs` | `Comments/CommentsControllerTests.cs; Comments/GetModeratedComments/GetModeratedCommentsControllerTests.cs` | |
| GetUserCommentStatistics | `GetUserCommentStatisticsController` | Get | `api/comments` | JWT | comments-read | Y | S | Y | `Comments/GetUserCommentStatistics/GetUserCommentStatisticsIntegrationTests.cs` | `Comments/CommentsControllerTests.cs; Comments/GetUserCommentStatistics/GetUserCommentStatisticsControllerTests.cs` | |
| LikeComment | `LikeCommentController` | Post | `api/comments` | JWT | comments-write | Y | S | Y | `Comments/LikeComment/LikeCommentIntegrationTests.cs` | `Comments/CommentsControllerTests.cs; Comments/LikeComment/LikeCommentControllerTests.cs` | |
| ModerateAllUserComments | `ModerateAllUserCommentsController` | Post | `api/comments` | public* | comments-write | Y | S | Y | `Comments/ModerateAllUserComments/ModerateAllUserCommentsIntegrationTests.cs` | `Comments/CommentsControllerTests.cs; Comments/ModerateAllUserComments/ModerateAllUserCommentsControllerTests.cs` | |
| ModerateComment | `ModerateCommentController` | Post | `api/comments` | public* | comments-write | Y | S | Y | `Comments/UnmoderateComment/UnmoderateCommentIntegrationTests.cs` | `Comments/CommentsControllerTests.cs; Comments/ModerateComment/ModerateCommentControllerTests.cs` | |
| RemoveCommentDislike | `RemoveCommentDislikeController` | Delete | `api/comments` | JWT | comments-write | Y | S | Y | `Comments/RemoveCommentDislike/RemoveCommentDislikeIntegrationTests.cs` | `Comments/CommentsControllerTests.cs; Comments/RemoveCommentDislike/RemoveCommentDislikeControllerTests.cs` | |
| RemoveCommentLike | `RemoveCommentLikeController` | Delete | `api/comments` | JWT | comments-write | Y | S | Y | `Comments/RemoveCommentLike/RemoveCommentLikeIntegrationTests.cs` | `Comments/CommentsControllerTests.cs; Comments/RemoveCommentLike/RemoveCommentLikeControllerTests.cs` | |
| ReportComment | `ReportCommentController` | Post | `api/comments` | JWT | comments-write | Y | S | Y | `Comments/ReportComment/ReportCommentIntegrationTests.cs` | `Comments/CommentsControllerTests.cs; Comments/ReportComment/ReportCommentControllerTests.cs` | |
| UnmoderateComment | `UnmoderateCommentController` | Post | `api/comments` | public* | comments-write | Y | S | Y | `Comments/UnmoderateComment/UnmoderateCommentIntegrationTests.cs` | `Comments/CommentsControllerTests.cs; Comments/UnmoderateComment/UnmoderateCommentControllerTests.cs` | |
| UpdateComment | `UpdateCommentController` | Put | `api/comments` | JWT | comments-write | Y | S | Y | `Comments/UpdateComment/UpdateCommentIntegrationTests.cs` | `Comments/CommentsControllerTests.cs; Comments/UpdateComment/UpdateCommentControllerTests.cs` | |

## Email

| Action | Controller | HTTP | Route | Auth / gates | Filters | Beh | Smoke | Int | Integration test | Unit tests | Gap notes |
|--------|------------|------|-------|--------------|---------|-----|-------|-----|------------------|------------|----------|
| GetEmailOutbox | `GetEmailOutboxController` | Get | `api/admin/email/outbox` | JWT; Perm(PermissionConstants.ADMIN_SYSTEM_SETTINGS) | — | Y | S | P | `Email/EmailOutboxIntegrationTests.cs` | `Email/EmailControllerSecurityTests.cs; Email/GetEmailOutbox/GetEmailOutboxControllerTests.cs` | |
| GetEmailSettings | `GetEmailSettingsController` | Get | `api/system-settings/email` | JWT; Perm(PermissionConstants.ADMIN_SYSTEM_SETTINGS) | — | Y | S | P | `Email/EmailOutboxIntegrationTests.cs` | `Email/EmailControllerSecurityTests.cs; Email/GetEmailSettings/GetEmailSettingsControllerTests.cs` | |
| PreviewEmailTemplate | `PreviewEmailTemplateController` | Get | `api/admin/email/templates` | JWT; Perm(PermissionConstants.ADMIN_SYSTEM_SETTINGS) | — | Y | S | P | `Email/EmailOutboxIntegrationTests.cs` | `Email/EmailControllerSecurityTests.cs; Email/PreviewEmailTemplate/PreviewEmailTemplateControllerTests.cs` | |
| RetryEmailMessage | `RetryEmailMessageController` | Post | `api/admin/email/outbox` | JWT; Perm(PermissionConstants.ADMIN_SYSTEM_SETTINGS) | — | Y | S | P | `Email/EmailOutboxIntegrationTests.cs` | `Email/EmailControllerSecurityTests.cs; Email/RetryEmailMessage/RetryEmailMessageControllerTests.cs` | |
| TestEmailConfiguration | `TestEmailConfigurationController` | Post | `api/system-settings/email` | JWT; Perm(PermissionConstants.ADMIN_SYSTEM_SETTINGS) | — | Y | S | P | `Email/EmailOutboxIntegrationTests.cs` | `Email/EmailControllerSecurityTests.cs; Email/TestEmailConfiguration/TestEmailConfigurationControllerTests.cs` | |
| UpdateEmailSettings | `UpdateEmailSettingsController` | Put | `api/system-settings/email` | JWT; Perm(PermissionConstants.ADMIN_SYSTEM_SETTINGS) | — | Y | S | P | `Email/EmailOutboxIntegrationTests.cs` | `Email/EmailControllerSecurityTests.cs; Email/UpdateEmailSettings/UpdateEmailSettingsControllerTests.cs` | |

## Federation

| Action | Controller | HTTP | Route | Auth / gates | Filters | Beh | Smoke | Int | Integration test | Unit tests | Gap notes |
|--------|------------|------|-------|--------------|---------|-----|-------|-----|------------------|------------|----------|
| CreateFederatedInstance | `CreateFederatedInstanceController` | Post | `api/federation/instances` | JWT; Fed:Mutation; Perm(PermissionConstants.ADMIN_SYSTEM_SETTINGS) | — | Y | — | — | `—` | `Federation/CreateFederatedInstance/CreateFederatedInstanceControllerTests.cs` | |
| DeleteFederatedInstance | `DeleteFederatedInstanceController` | Delete | `api/federation/instances` | JWT; Fed:Mutation; Perm(PermissionConstants.ADMIN_SYSTEM_SETTINGS) | — | Y | — | — | `—` | `Federation/DeleteFederatedInstance/DeleteFederatedInstanceControllerTests.cs` | |
| ExchangeToken | `ExchangeTokenController` | Post | `api/federation/handshake` | Fed:Peer | — | Y | — | — | `—` | `Federation/ExchangeToken/ExchangeTokenControllerTests.cs` | |
| GetCatalog | `GetCatalogController` | Get | `api/federation/catalog` | Fed:Peer | — | Y | — | — | `—` | `Federation/GetCatalog/GetCatalogControllerTests.cs` | |
| GetCatalogChanges | `GetCatalogChangesController` | Get | `api/federation/catalog` | Fed:Peer | — | — | — | — | `—` | `—` | |
| GetCatalogModelFile | `GetCatalogModelFileController` | Get | `api/federation/catalog` | Fed:Peer | — | Y | — | — | `—` | `Federation/GetCatalogModelFile/GetCatalogModelFileControllerTests.cs` | |
| GetFederatedInstance | `GetFederatedInstanceController` | Get | `api/federation/instances` | JWT; Fed:AdminRead; Perm(PermissionConstants.ADMIN_SYSTEM_SETTINGS) | — | Y | — | — | `—` | `Federation/GetFederatedInstance/GetFederatedInstanceControllerTests.cs` | |
| GetFederatedInstances | `GetFederatedInstancesController` | Get | `api/federation/instances` | JWT; Fed:AdminRead; Perm(PermissionConstants.ADMIN_SYSTEM_SETTINGS) | — | Y | — | — | `—` | `Federation/GetFederatedInstances/GetFederatedInstancesControllerTests.cs` | |
| GetFederatedModels | `GetFederatedModelsController` | Get | `api/federation/models` | JWT; Fed:AdminRead; Perm(PermissionConstants.ADMIN_SYSTEM_SETTINGS) | — | Y | — | — | `—` | `Federation/GetFederatedModels/GetFederatedModelsControllerTests.cs` | |
| GetFederationHealth | `GetFederationHealthController` | Get | `api/federation/health` | JWT; Fed:AdminRead; Perm(PermissionConstants.ADMIN_SYSTEM_SETTINGS) | — | Y | — | — | `—` | `Federation/GetFederationHealth/GetFederationHealthControllerTests.cs` | |
| GetFederationIdentity | `GetFederationIdentityController` | Get | `api/federation` | Fed:Peer | — | Y | — | — | `—` | `Federation/GetFederationIdentity/GetFederationIdentityControllerTests.cs` | |
| GetStagedFederatedModels | `GetStagedFederatedModelsController` | Get | `api/federation/instances` | JWT; Fed:AdminRead; Perm(PermissionConstants.ADMIN_SYSTEM_SETTINGS) | — | Y | — | — | `—` | `Federation/GetStagedFederatedModels/GetStagedFederatedModelsControllerTests.cs` | |
| ImportFederatedModel | `ImportFederatedModelController` | Post | `api/federation/models` | JWT; Fed:Mutation; Perm(PermissionConstants.ADMIN_SYSTEM_SETTINGS) | — | Y | — | — | `—` | `Federation/ImportFederatedModel/ImportFederatedModelControllerTests.cs` | |
| InitiateHandshake | `InitiateHandshakeController` | Post | `api/federation/handshake` | Fed:Peer | — | Y | — | — | `—` | `Federation/InitiateHandshake/InitiateHandshakeControllerTests.cs` | |
| RegenerateFederationInviteCode | `RegenerateFederationInviteCodeController` | Post | `api/federation` | JWT; Fed:Mutation | — | Y | — | — | `—` | `Federation/RegenerateFederationInviteCode/RegenerateFederationInviteCodeControllerTests.cs` | |
| StartHandshake | `StartHandshakeController` | Post | `api/federation/handshake` | Admin role; Fed:Mutation | — | Y | — | — | `—` | `Federation/StartHandshake/StartHandshakeControllerTests.cs` | |
| SyncFederatedInstance | `SyncFederatedInstanceController` | Post | `api/federation/instances` | JWT; Fed:Mutation; Perm(PermissionConstants.ADMIN_SYSTEM_SETTINGS) | — | Y | — | — | `—` | `Federation/SyncFederatedInstance/SyncFederatedInstanceControllerTests.cs` | |
| UpdateFederatedInstance | `UpdateFederatedInstanceController` | Put | `api/federation/instances` | JWT; Fed:Mutation; Perm(PermissionConstants.ADMIN_SYSTEM_SETTINGS) | — | Y | — | — | `—` | `Federation/UpdateFederatedInstance/UpdateFederatedInstanceControllerTests.cs` | |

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
| GetFileConfig | `GetFileConfigController` | Get | `api/files` | public* | — | Y | — | — | `—` | `Files/GetFileConfig/Http/GetFileConfigControllerTests.cs` | |
| GetSupportedExtensions | `GetSupportedExtensionsController` | Get | `api/files` | public* | — | Y | — | — | `—` | `Files/GetSupportedExtensions/Http/GetSupportedExtensionsControllerTests.cs` | |
| GetSupportedExtensionsByType | `GetSupportedExtensionsByTypeController` | Get | `api/files` | public* | — | — | — | — | `—` | `—` | |
| StreamFileById | `StreamFileByIdController` | Get | `api/files` | public* | download-policy | Y | — | — | `—` | `Files/StreamFileById/Http/StreamFileByIdControllerTests.cs` | |
| StreamModelFile | `StreamModelFileController` | Get | `api/files` | public* | download-policy | Y | — | — | `—` | `Files/StreamModelFile/Http/StreamModelFileControllerTests.cs` | |

## ModelModeration

| Action | Controller | HTTP | Route | Auth / gates | Filters | Beh | Smoke | Int | Integration test | Unit tests | Gap notes |
|--------|------------|------|-------|--------------|---------|-----|-------|-----|------------------|------------|----------|
| ApproveModel | `ApproveModelController` | Post | `api/moderation/models` | JWT; Perm(PermissionConstants.MODERATION_APPROVE_MODELS) | — | Y | S | P | `ModelModeration/ModelModerationIntegrationTests.cs` | `ModelModeration/ModelModerationControllerTests.cs; ModelModeration/ApproveModel/Http/ApproveModelControllerTests.cs` | |
| EditModeratorModel | `EditModeratorModelController` | Put | `api/moderation/models` | JWT; Perm(PermissionConstants.MODERATION_EDIT_MODELS) | — | Y | S | P | `ModelModeration/ModelModerationIntegrationTests.cs` | `ModelModeration/ModelModerationControllerTests.cs; ModelModeration/ModeratorEditModel/Http/ModeratorEditModelControllerTests.cs` | |
| GetApprovedModels | `GetApprovedModelsController` | Get | `api/moderation/models` | JWT; Perm(PermissionConstants.MODERATION_VIEW_QUEUE) | — | Y | S | P | `ModelModeration/ModelModerationIntegrationTests.cs` | `ModelModeration/ModelModerationControllerTests.cs; ModelModeration/GetApprovedModels/Http/GetApprovedModelsControllerTests.cs` | |
| GetModelForModeration | `GetModelForModerationController` | Get | `api/moderation/models` | JWT; Perm(PermissionConstants.MODERATION_EDIT_MODELS) | — | Y | S | P | `ModelModeration/ModelModerationIntegrationTests.cs` | `ModelModeration/ModelModerationControllerTests.cs; ModelModeration/ModeratorEditModel/Http/ModeratorEditModelControllerTests.cs` | |
| GetModelModerationStatus | `GetModelModerationStatusController` | Get | `api/models` | JWT | — | Y | — | P | `ModelModeration/ModelModerationIntegrationTests.cs` | `ModelModeration/GetModelModerationStatus/Http/GetModelModerationStatusControllerTests.cs` | |
| GetModelsAwaitingModeration | `GetModelsAwaitingModerationController` | Get | `api/moderation/models` | JWT; Perm(PermissionConstants.MODERATION_VIEW_QUEUE) | — | Y | S | P | `ModelModeration/ModelModerationIntegrationTests.cs` | `ModelModeration/ModelModerationControllerTests.cs; ModelModeration/GetModelsAwaitingModeration/Http/GetModelsAwaitingModerationControllerTests.cs` | |
| GetModerationSettings | `GetModerationSettingsController` | Get | `api/moderation/models` | JWT; Perm(PermissionConstants.MODERATION_VIEW_QUEUE) | — | Y | S | P | `ModelModeration/ModelModerationIntegrationTests.cs` | `ModelModeration/ModelModerationControllerTests.cs; ModelModeration/GetModerationSettings/Http/GetModerationSettingsControllerTests.cs` | |
| GetRejectedModels | `GetRejectedModelsController` | Get | `api/moderation/models` | JWT; Perm(PermissionConstants.MODERATION_VIEW_QUEUE) | — | Y | — | P | `ModelModeration/ModelModerationIntegrationTests.cs` | `ModelModeration/GetRejectedModels/Http/GetRejectedModelsControllerTests.cs` | |
| RejectModel | `RejectModelController` | Post | `api/moderation/models` | JWT; Perm(PermissionConstants.MODERATION_REJECT_MODELS) | — | Y | S | P | `ModelModeration/ModelModerationIntegrationTests.cs` | `ModelModeration/ModelModerationControllerTests.cs; ModelModeration/RejectModel/Http/RejectModelControllerTests.cs` | |
| UpdateModerationSettings | `UpdateModerationSettingsController` | Put | `api/moderation/models` | JWT; Perm(PermissionConstants.ADMIN_SYSTEM_SETTINGS) | — | Y | S | P | `ModelModeration/ModelModerationIntegrationTests.cs` | `ModelModeration/ModelModerationControllerTests.cs; ModelModeration/UpdateModerationSettings/Http/UpdateModerationSettingsControllerTests.cs` | |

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
