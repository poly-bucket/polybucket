import { ApiClientFactory } from "@/lib/api/clientFactory";
import axiosInstance from "@/lib/api/axiosConfig";
import { isAxiosError } from "axios";
import type {
  GetAdminModelStatisticsResponse,
  GetUsersResult,
  PaginatedRolesResponse,
  RoleDto,
  CreateRoleRequest,
  UpdateRoleRequest,
  AssignPermissionsToRoleRequest,
  RemovePermissionsFromRoleRequest,
  PermissionCatalogItemDto,
  BanUserRequest,
  CreateUserCommand,
  CreateUserResponseDto,
  GetModelConfigurationSettingsResponse,
  UpdateModelConfigurationSettingsCommand,
  UpdateModelConfigurationSettingsResponse,
  GetSiteModelSettingsResponse,
  UpdateSiteModelSettingsCommand,
  UpdateSiteModelSettingsResponse,
  GetFileSettingsResponse,
  UpdateFileSettingsCommand,
  UpdateFileSettingsResponse,
  BulkUpdateFileSettingsCommand,
  BulkUpdateFileSettingsResponse,
  SetFileTypeUploadLimitsCommand,
  SetFileTypeUploadLimitsResponse,
  SyncAllowedFileTypesResponse,
  GetCategoriesResponse,
  CreateCategoryResponse,
  UpdateCategoryCommand,
  UpdateCategoryResponse,
  DeleteCategoryResponse,
  TokenSettings,
  McpPortalSettings,
  IMcpPortalSettings,
  CheckFirstTimeSetupResponse,
  UpdateSiteSettingsCommand,
  UpdateSiteSettingsResponse,
  DeleteAllModelsRequest,
  AuthenticationSettings,
  TestFontAwesomeLicenseResponseDto,
} from "@/lib/api/client";
import {
  CreateCategoryCommand,
  DeleteAllModelsResponse,
  TestFontAwesomeLicenseRequestDto,
  UpdateMcpSettingsRequestDto,
} from "@/lib/api/client";

const client = () => ApiClientFactory.getApiClient();

export async function getAdminModelStatistics(): Promise<GetAdminModelStatisticsResponse> {
  return client().getAdminModelStatistics_GetAdminModelStatistics();
}

export interface AdminUserDetails {
  id: string;
  email: string;
  pendingEmail?: string | null;
  emailVerifiedAt?: string | null;
  username: string;
  firstName?: string | null;
  lastName?: string | null;
  bio?: string | null;
  country?: string | null;
  websiteUrl?: string | null;
  twitterUrl?: string | null;
  instagramUrl?: string | null;
  youTubeUrl?: string | null;
  isProfilePublic: boolean;
  showEmail: boolean;
  showLastLogin: boolean;
  showStatistics: boolean;
  primaryRoleId?: string | null;
  roleIds: string[];
  isBanned: boolean;
  isFederated: boolean;
}

export interface AdminUserUpdate {
  email: string;
  username: string;
  firstName?: string | null;
  lastName?: string | null;
  bio?: string | null;
  country?: string | null;
  websiteUrl?: string | null;
  twitterUrl?: string | null;
  instagramUrl?: string | null;
  youTubeUrl?: string | null;
  isProfilePublic: boolean;
  showEmail: boolean;
  showLastLogin: boolean;
  showStatistics: boolean;
  primaryRoleId: string;
  roleIds: string[];
}

export async function getAdminUser(userId: string): Promise<AdminUserDetails> {
  const { data } = await axiosInstance.get<AdminUserDetails>(`/api/admin/users/${userId}`);
  return data;
}

export async function updateUserAsAdmin(
  userId: string,
  body: AdminUserUpdate
): Promise<AdminUserDetails> {
  const { data } = await axiosInstance.put<AdminUserDetails>(`/api/admin/users/${userId}`, body);
  return data;
}

export async function getUsers(
  page?: number,
  pageSize?: number,
  searchQuery?: string | null,
  roleFilter?: string | null,
  statusFilter?: string | null,
  sortBy?: string | null,
  sortDescending?: boolean
): Promise<GetUsersResult> {
  return client().getUsers_GetUsers(
    page,
    pageSize,
    searchQuery ?? undefined,
    roleFilter ?? undefined,
    statusFilter ?? undefined,
    sortBy ?? undefined,
    sortDescending ?? false
  );
}

export async function createUser(command: CreateUserCommand): Promise<CreateUserResponseDto> {
  return client().createUser_CreateUser(command);
}

export async function banUser(userId: string, request: BanUserRequest): Promise<void> {
  return client().banUser_BanUser(userId, request);
}

export async function unbanUser(userId: string): Promise<void> {
  return client().unbanUser_UnbanUser(userId);
}

export async function getRoles(
  page?: number,
  pageSize?: number,
  searchTerm?: string | null,
  sortBy?: string | null,
  sortDescending?: boolean
): Promise<PaginatedRolesResponse> {
  return client().getAllRoles_GetAllRoles(
    page,
    pageSize,
    searchTerm ?? undefined,
    sortBy ?? undefined,
    sortDescending ?? false
  );
}

export async function getAllRolesUnpaginated(): Promise<RoleDto[]> {
  return client().getAllRolesUnpaginated_GetAllRolesUnpaginated();
}

export async function getRole(id: string): Promise<RoleDto> {
  return client().getRole_GetRole(id);
}

export async function createRole(request: CreateRoleRequest): Promise<RoleDto> {
  return client().createRole_CreateRole(request);
}

export async function updateRole(id: string, request: UpdateRoleRequest): Promise<RoleDto> {
  return client().updateRole_UpdateRole(id, request);
}

export async function deleteRole(id: string): Promise<void> {
  return client().deleteRole_DeleteRole(id);
}

export async function assignPermissionsToRole(
  id: string,
  request: AssignPermissionsToRoleRequest
): Promise<void> {
  return client().assignPermissionsToRole_AssignPermissionsToRole(id, request);
}

export async function removePermissionsFromRole(
  id: string,
  request: RemovePermissionsFromRoleRequest
): Promise<void> {
  return client().removePermissionsFromRole_RemovePermissionsFromRole(id, request);
}

export async function getAllPermissions(): Promise<PermissionCatalogItemDto[]> {
  return client().getRolePermissionsCatalog_GetAllPermissions();
}

export async function getModelConfigurationSettings(): Promise<GetModelConfigurationSettingsResponse> {
  return client().getModelConfigurationSettings_GetModelConfigurationSettings();
}

export async function updateModelConfigurationSettings(
  command: UpdateModelConfigurationSettingsCommand
): Promise<UpdateModelConfigurationSettingsResponse> {
  return client().updateModelConfigurationSettings_UpdateModelConfigurationSettings(command);
}

export async function getSiteModelSettings(): Promise<GetSiteModelSettingsResponse> {
  return client().getSiteModelSettings_GetSiteModelSettings();
}

export async function updateSiteModelSettings(
  command: UpdateSiteModelSettingsCommand
): Promise<UpdateSiteModelSettingsResponse> {
  return client().updateSiteModelSettings_UpdateSiteModelSettings(command);
}

export async function getFileSettings(
  page = 1,
  pageSize = 20,
  searchTerm?: string | null,
  category?: string | null
): Promise<GetFileSettingsResponse> {
  return client().getFileSettings_GetFileSettings(
    page,
    pageSize,
    searchTerm ?? undefined,
    category ?? undefined
  );
}

export async function updateFileSettings(
  command: UpdateFileSettingsCommand
): Promise<UpdateFileSettingsResponse> {
  return client().updateFileSettings_UpdateFileSettings(command);
}

export async function bulkUpdateFileSettings(
  command: BulkUpdateFileSettingsCommand
): Promise<BulkUpdateFileSettingsResponse> {
  return client().bulkUpdateFileSettings_BulkUpdateFileSettings(command);
}

export async function setFileTypeUploadLimits(
  command: SetFileTypeUploadLimitsCommand
): Promise<SetFileTypeUploadLimitsResponse> {
  return client().setFileTypeUploadLimits_SetFileTypeUploadLimits(command);
}

export async function syncAllowedFileTypes(): Promise<SyncAllowedFileTypesResponse> {
  return client().syncAllowedFileTypes_SyncAllowedFileTypes();
}

export async function getTokenSettings(): Promise<TokenSettings> {
  return client().getTokenSettings_GetTokenSettings();
}

export async function updateTokenSettings(settings: TokenSettings): Promise<void> {
  return client().updateTokenSettings_UpdateTokenSettings(settings);
}

export type { McpPortalSettings, IMcpPortalSettings };

export async function getMcpSettings(): Promise<McpPortalSettings> {
  return client().getMcpSettings_GetMcpSettings();
}

export async function updateMcpSettings(enabled: boolean): Promise<void> {
  return client().updateMcpSettings_UpdateMcpSettings(
    new UpdateMcpSettingsRequestDto({ enabled })
  );
}

export function getAdminApiErrorMessage(error: unknown, fallback: string): string {
  if (!isAxiosError(error)) {
    return fallback;
  }

  if (error.response?.status === 403) {
    return "You do not have permission to manage system settings. Sign in with an administrator account or ask an admin to grant access.";
  }

  const body = error.response?.data as
    | { detail?: string; title?: string; message?: string }
    | undefined;

  return body?.detail ?? body?.message ?? body?.title ?? fallback;
}

export async function getSetupStatus(): Promise<CheckFirstTimeSetupResponse> {
  return client().checkFirstTimeSetup_GetSetupStatus();
}

export async function updateSiteSettings(
  command: UpdateSiteSettingsCommand
): Promise<UpdateSiteSettingsResponse> {
  return client().updateSiteSettings_UpdateSiteSettings(command);
}

export {
  getSiteSettings,
  updateSiteSettingsMerged,
} from "./siteSettingsService";
export type { SiteSettingsData, SiteSettingsPatch } from "./siteSettingsTypes";
export { mergeSiteSettingsPatch, siteSettingsToCommand } from "./siteSettingsForm";
export {
  getModerationSettings,
  updateModerationSettings,
} from "./moderationSettingsService";
export type { ModerationSettings } from "./moderationSettingsService";
export { reloadPlugins } from "./pluginsAdminService";

export async function deleteAllModels(
  request: DeleteAllModelsRequest
): Promise<DeleteAllModelsResponse> {
  return client().deleteAllModels_DeleteAllModels(request);
}

export async function deleteAllCategories(
  request: DeleteAllModelsRequest
): Promise<DeleteAllModelsResponse> {
  const { data } = await axiosInstance.delete<DeleteAllModelsResponse>(
    "/api/admin/categories/delete-all",
    { data: request }
  );
  return DeleteAllModelsResponse.fromJS(data);
}

export async function deleteAllFileSettings(
  request: DeleteAllModelsRequest
): Promise<DeleteAllModelsResponse> {
  const { data } = await axiosInstance.delete<DeleteAllModelsResponse>(
    "/api/system-settings/file-settings/delete-all",
    { data: request }
  );
  return DeleteAllModelsResponse.fromJS(data);
}

export async function deleteAllCollections(
  request: DeleteAllModelsRequest
): Promise<DeleteAllModelsResponse> {
  const { data } = await axiosInstance.delete<DeleteAllModelsResponse>(
    "/api/admin/collections/delete-all",
    { data: request }
  );
  return DeleteAllModelsResponse.fromJS(data);
}

export async function getCategories(
  page?: number,
  pageSize?: number,
  searchTerm?: string | null
): Promise<GetCategoriesResponse> {
  return client().getCategories_GetCategories(
    page,
    pageSize,
    searchTerm ?? undefined
  );
}

export async function createCategory(
  command: CreateCategoryCommand
): Promise<CreateCategoryResponse> {
  return client().createCategory_CreateCategory(command);
}

export async function updateCategory(
  id: string,
  command: UpdateCategoryCommand
): Promise<UpdateCategoryResponse> {
  return client().updateCategory_UpdateCategory(id, command);
}

export async function deleteCategory(
  id: string
): Promise<DeleteCategoryResponse> {
  return client().deleteCategory_DeleteCategory(id);
}

export interface DeleteCategoriesResult {
  deletedCount: number;
  failedCount: number;
  results: Array<{
    id: string;
    name?: string;
    success: boolean;
    message: string;
  }>;
}

export async function deleteCategories(
  ids: string[]
): Promise<DeleteCategoriesResult> {
  const { data } = await axiosInstance.post<{
    deletedCount: number;
    failedCount: number;
    results: Array<{
      id: string;
      name?: string;
      success: boolean;
      message: string;
    }>;
  }>("/api/admin/categories/bulk-delete", { ids });

  return {
    deletedCount: data.deletedCount ?? 0,
    failedCount: data.failedCount ?? 0,
    results: data.results ?? [],
  };
}

export async function getAuthenticationSettings(): Promise<AuthenticationSettings> {
  return client().getAuthenticationSettings_GetAuthenticationSettings();
}

export async function updateAuthenticationSettings(
  settings: AuthenticationSettings
): Promise<void> {
  return client().updateAuthenticationSettings_UpdateAuthenticationSettings(settings);
}

export async function getOAuthProviders(): Promise<
  import("@/lib/api/client").OAuthProviderInfo[]
> {
  return client().getOAuthProviders_GetOAuthProviders();
}

export type FederatedInstanceItem = {
  id?: string;
  name?: string;
  baseUrl?: string;
  status?: string;
  description?: string;
  isEnabled?: boolean;
  syncMode?: string;
  syncInterval?: string | null;
  autoImportNewModels?: boolean;
  lastSyncAt?: string | null;
  nextSyncAt?: string | null;
  createdAt?: string;
  updatedAt?: string | null;
};

export type UpdateFederatedInstancePayload = {
  name?: string;
  baseUrl?: string;
  description?: string;
  publicKey?: string;
  sharedSecret?: string;
  isEnabled?: boolean;
  status?: string;
  syncMode?: string;
  syncInterval?: string;
  autoImportNewModels?: boolean;
};

export type SyncFederatedInstanceResponse = {
  instanceId: string;
  discoveredCount: number;
  importedCount: number;
  updatedCount: number;
  deletedCount: number;
  failedCount: number;
  lastSyncAt: string;
  nextSyncAt?: string | null;
};

export type StagedFederatedModelItem = {
  id: string;
  federatedInstanceId: string;
  remoteModelId?: string | null;
  localModelId?: string | null;
  remoteModelName: string;
  remoteModelDescription: string;
  remoteAuthorName?: string | null;
  remoteLicense?: string | null;
  remoteFileSize: number;
  syncStatus: string;
  syncError?: string | null;
  isVisible: boolean;
  hasLocalCache: boolean;
  lastSyncAt?: string | null;
  remoteUpdatedAt: string;
};

export type ImportFederatedModelPayload = {
  instanceId: string;
  remoteModelId: string;
};

export type ImportFederatedModelResult = {
  id: string;
  name: string;
  description: string;
  remoteInstanceId?: string | null;
  remoteModelId?: string | null;
  isFederated: boolean;
  lastFederationSync?: string | null;
  createdAt: string;
};

export async function getFederatedInstances(): Promise<FederatedInstanceItem[]> {
  const axios = (await import("@/lib/api/axiosConfig")).default;
  const { data } = await axios.get<FederatedInstanceItem[]>(
    "/api/federation/instances"
  );
  return data;
}

export async function getFederatedInstance(
  id: string
): Promise<import("@/lib/api/client").FederatedInstanceDetailDto> {
  return client().getFederatedInstance_GetFederatedInstance(id);
}

export async function createFederatedInstance(
  request: import("@/lib/api/client").CreateFederatedInstanceRequest
): Promise<import("@/lib/api/client").CreateFederatedInstanceResponse> {
  return client().createFederatedInstance_CreateFederatedInstance(request);
}

export async function updateFederatedInstance(
  id: string,
  request: UpdateFederatedInstancePayload
): Promise<FederatedInstanceItem> {
  const axios = (await import("@/lib/api/axiosConfig")).default;
  const { data } = await axios.put<FederatedInstanceItem>(
    `/api/federation/instances/${id}`,
    request
  );
  return data;
}

export async function syncFederatedInstance(
  instanceId: string
): Promise<SyncFederatedInstanceResponse> {
  const axios = (await import("@/lib/api/axiosConfig")).default;
  const { data } = await axios.post<SyncFederatedInstanceResponse>(
    `/api/federation/instances/${instanceId}/sync`
  );
  return data;
}

export async function getStagedFederatedModels(
  instanceId: string
): Promise<StagedFederatedModelItem[]> {
  const axios = (await import("@/lib/api/axiosConfig")).default;
  const { data } = await axios.get<StagedFederatedModelItem[]>(
    `/api/federation/instances/${instanceId}/catalog`
  );
  return data;
}

export async function importFederatedModel(
  request: ImportFederatedModelPayload
): Promise<ImportFederatedModelResult> {
  const axios = (await import("@/lib/api/axiosConfig")).default;
  const { data } = await axios.post<ImportFederatedModelResult>(
    "/api/federation/models/import",
    request
  );
  return data;
}

export async function deleteFederatedInstance(id: string): Promise<void> {
  return client().deleteFederatedInstance_DeleteFederatedInstance(id);
}

export async function getFederationHealth(
  instanceId: string
): Promise<import("@/lib/api/client").FederationHealthResponse> {
  return client().getFederationHealth_GetFederationHealth(instanceId);
}

export async function initiateHandshake(
  request: import("@/lib/api/client").InitiateHandshakeRequest
): Promise<import("@/lib/api/client").InitiateHandshakeResponse> {
  return client().initiateHandshake_InitiateHandshake(request);
}

export type StartFederationHandshakeRequest = {
  remoteUrl: string;
  remoteName?: string;
  remoteInviteCode: string;
};

export type StartFederationHandshakeResponse = {
  instanceId?: string;
  remoteUrl?: string;
  remoteName?: string;
  status?: string;
  message?: string;
};

export async function startFederationHandshake(
  request: StartFederationHandshakeRequest
): Promise<StartFederationHandshakeResponse> {
  const axios = (await import("@/lib/api/axiosConfig")).default;
  const { data } = await axios.post<StartFederationHandshakeResponse>(
    "/api/federation/handshake/start",
    request
  );
  return data;
}

export type PreviewFederationPeerRequest = {
  remoteUrl: string;
};

export type PreviewFederationPeerResponse = {
  remoteUrl?: string;
  instanceName?: string;
  software?: string;
  federationEnabled?: boolean;
};

export async function previewFederationPeer(
  request: PreviewFederationPeerRequest
): Promise<PreviewFederationPeerResponse> {
  const axios = (await import("@/lib/api/axiosConfig")).default;
  const { data } = await axios.post<PreviewFederationPeerResponse>(
    "/api/federation/handshake/preview",
    request
  );
  return data;
}

export type FederationHandshakeHistoryItem = {
  id: string;
  peerUrl: string;
  peerName: string;
  initiatorUrl: string;
  responderUrl: string;
  direction: string;
  status: string;
  errorMessage?: string | null;
  createdAt: string;
  updatedAt?: string | null;
  completedAt?: string | null;
  expiresAt: string;
};

export async function getFederationHandshakeHistory(): Promise<
  FederationHandshakeHistoryItem[]
> {
  const axios = (await import("@/lib/api/axiosConfig")).default;
  const { data } = await axios.get<FederationHandshakeHistoryItem[]>(
    "/api/federation/handshakes"
  );
  return data;
}

export type RegenerateFederationInviteCodeResponse = {
  federationInviteCode: string;
};

export async function regenerateFederationInviteCode(): Promise<RegenerateFederationInviteCodeResponse> {
  const axios = (await import("@/lib/api/axiosConfig")).default;
  const { data } = await axios.post<RegenerateFederationInviteCodeResponse>(
    "/api/federation/invite-code/regenerate"
  );
  return data;
}

export async function getPresetThemes(): Promise<
  import("@/lib/api/client").ThemeListResponse
> {
  return client().getThemes_GetThemes();
}

export async function activatePresetTheme(themeId: number): Promise<void> {
  const result = await client().setActiveTheme_SetActiveTheme(String(themeId));
  if (!result.success) {
    throw new Error(result.message ?? "Failed to activate theme");
  }
}

export async function getThemeConfiguration(): Promise<
  Record<string, unknown>
> {
  return client().getExtensibleThemeConfiguration_GetCurrentConfiguration();
}

export async function updateThemeConfiguration(
  config: Record<string, unknown>
): Promise<import("@/lib/api/client").ThemeApplicationResult> {
  return client().updateExtensibleThemeConfiguration_UpdateConfiguration(config);
}

export async function resetThemeToDefault(): Promise<
  import("@/lib/api/client").ThemeApplicationResult
> {
  return client().resetExtensibleTheme_ResetToDefault();
}

export interface AdminFontAwesomeSettings {
  id?: string;
  isProEnabled?: boolean;
  hasProLicenseKey?: boolean;
  proLicenseKey?: string;
  proKitUrl?: string;
  useProIcons?: boolean;
  fallbackToFree?: boolean;
  lastLicenseCheck?: string;
  isLicenseValid?: boolean;
  licenseErrorMessage?: string;
}

export async function getFontAwesomeSettings(): Promise<AdminFontAwesomeSettings> {
  const { data } = await axiosInstance.get<AdminFontAwesomeSettings>(
    "/api/admin/fontawesome-settings"
  );
  return data;
}

export async function updateFontAwesomeSettings(
  settings: AdminFontAwesomeSettings
): Promise<AdminFontAwesomeSettings> {
  const { data } = await axiosInstance.post<AdminFontAwesomeSettings>(
    "/api/admin/fontawesome-settings",
    {
      isProEnabled: settings.isProEnabled ?? false,
      proLicenseKey: settings.proLicenseKey?.trim() || undefined,
      proKitUrl: settings.proKitUrl,
      useProIcons: settings.useProIcons ?? true,
      fallbackToFree: settings.fallbackToFree ?? true,
    }
  );
  return data;
}

export async function testFontAwesomeLicense(request: {
  licenseKey?: string;
}): Promise<TestFontAwesomeLicenseResponseDto> {
  return client().testFontAwesomeLicense_TestFontAwesomeLicense(
    new TestFontAwesomeLicenseRequestDto(request)
  );
}
