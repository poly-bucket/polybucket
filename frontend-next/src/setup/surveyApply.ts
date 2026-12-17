import {
  PrivacySettings,
  UpdateModelConfigurationSettingsCommand,
  UpdateSiteSettingsCommand,
  type ModelConfigurationSettingsData,
} from "@/lib/api/client";
import {
  defaultNonSecuritySiteSettings,
  defaultSecuritySiteSettings,
} from "./setupSiteDefaults";
import type { SurveyState } from "./surveyModel";

export type DerivedSiteFlags = {
  allowPublicBrowsing: boolean;
  allowUserRegistration: boolean;
  requireLoginForUpload: boolean;
  requireEmailVerification: boolean;
  defaultModelPrivacy: PrivacySettings;
  requireModeration: boolean;
  autoApproveModels: boolean;
  enableFederation: boolean;
  instanceName: string;
  adminContact: string;
  allowAnonDownloads: boolean;
  allowAnonUploads: boolean;
  enableModelComments: boolean;
  enableModelLikes: boolean;
  enableModelCollections: boolean;
  commentsDisabledMode: string;
  requireUploadModeration: boolean;
  requireModeratorApproval: boolean;
  autoApproveVerifiedUsers: boolean;
  wantsEmailVerificationOnEmailSettings: boolean;
};

export function deriveSiteFlags(state: SurveyState): DerivedSiteFlags {
  const solo = state.audience === "solo";
  const shared = state.audience === "invited" || state.audience === "public";

  let allowPublicBrowsing = false;
  let allowAnonDownloads = false;
  let allowUserRegistration = false;
  let requireEmailVerification = false;
  let defaultModelPrivacy = PrivacySettings.Private;
  let requireModeration = false;
  let autoApproveModels = true;
  let requireUploadModeration = false;
  let requireModeratorApproval = false;
  let autoApproveVerifiedUsers = false;
  let enableModelComments = false;
  let enableModelLikes = false;

  if (solo) {
    allowPublicBrowsing = false;
    allowAnonDownloads = false;
    allowUserRegistration = false;
    requireEmailVerification = false;
    defaultModelPrivacy = PrivacySettings.Private;
    requireModeration = false;
    autoApproveModels = true;
    requireUploadModeration = false;
    requireModeratorApproval = false;
    enableModelComments = false;
    enableModelLikes = false;
  } else if (shared) {
    defaultModelPrivacy = PrivacySettings.Public;
    enableModelComments = true;
    enableModelLikes = true;

    if (state.access === "signin") allowPublicBrowsing = false;
    if (state.access === "browse") {
      allowPublicBrowsing = true;
      allowAnonDownloads = false;
    }
    if (state.access === "open") {
      allowPublicBrowsing = true;
      allowAnonDownloads = true;
    }

    if (state.accounts === "created") allowUserRegistration = false;
    if (state.accounts === "register") {
      allowUserRegistration = true;
      requireEmailVerification = false;
    }
    if (state.accounts === "verified") {
      allowUserRegistration = true;
      requireEmailVerification = true;
    }

    if (state.uploads === "immediate") {
      requireModeration = false;
      autoApproveModels = true;
      requireUploadModeration = false;
      requireModeratorApproval = false;
    }
    if (state.uploads === "review") {
      requireModeration = true;
      autoApproveModels = false;
      requireUploadModeration = true;
      requireModeratorApproval = true;
    }
  }

  const federationOn = state.federation === true;

  return {
    allowPublicBrowsing,
    allowUserRegistration,
    requireLoginForUpload: true,
    requireEmailVerification,
    defaultModelPrivacy,
    requireModeration,
    autoApproveModels,
    enableFederation: federationOn,
    instanceName: federationOn ? state.siteName.trim() : "",
    adminContact: federationOn ? state.contactEmail.trim() : "",
    allowAnonDownloads,
    allowAnonUploads: false,
    enableModelComments,
    enableModelLikes,
    enableModelCollections: true,
    commentsDisabledMode: enableModelComments ? "ReadOnly" : "Hidden",
    requireUploadModeration,
    requireModeratorApproval,
    autoApproveVerifiedUsers,
    wantsEmailVerificationOnEmailSettings: state.accounts === "verified",
  };
}

export function buildUpdateSiteSettingsCommand(state: SurveyState): UpdateSiteSettingsCommand {
  const base = defaultNonSecuritySiteSettings;
  const flags = deriveSiteFlags(state);
  const password = defaultSecuritySiteSettings;

  return new UpdateSiteSettingsCommand({
    siteName: state.siteName.trim(),
    siteDescription: base.siteDescription,
    contactEmail: state.contactEmail.trim(),
    allowPublicBrowsing: flags.allowPublicBrowsing,
    allowUserRegistration: flags.allowUserRegistration,
    requireLoginForUpload: flags.requireLoginForUpload,
    requireEmailVerification: flags.requireEmailVerification,
    disableEmailSettings: base.disableEmailSettings,
    maxFileSizeBytes: base.maxFileSizeBytes,
    allowedFileTypes: base.allowedFileTypes,
    maxFilesPerUpload: base.maxFilesPerUpload,
    enableFileCompression: base.enableFileCompression,
    autoGeneratePreviews: base.autoGeneratePreviews,
    defaultModelPrivacy: flags.defaultModelPrivacy,
    autoApproveModels: flags.autoApproveModels,
    requireModeration: flags.requireModeration,
    defaultUserRole: base.defaultUserRole,
    allowCustomRoles: base.allowCustomRoles,
    maxFailedLoginAttempts: password.maxFailedLoginAttempts,
    lockoutDurationMinutes: password.lockoutDurationMinutes,
    requireStrongPasswords: password.requireStrongPasswords,
    passwordMinLength: password.passwordMinLength,
    defaultTheme: base.defaultTheme,
    defaultLanguage: base.defaultLanguage,
    showAdvancedOptions: false,
    enableFederation: flags.enableFederation,
    instanceName: flags.instanceName,
    instanceDescription: "",
    adminContact: flags.adminContact || undefined,
  });
}

export function buildModelConfigurationCommand(
  existing: ModelConfigurationSettingsData,
  state: SurveyState
): UpdateModelConfigurationSettingsCommand {
  const flags = deriveSiteFlags(state);
  return new UpdateModelConfigurationSettingsCommand({
    ...existing,
    allowAnonUploads: flags.allowAnonUploads,
    allowAnonDownloads: flags.allowAnonDownloads,
    enableModelComments: flags.enableModelComments,
    commentsDisabledMode: flags.commentsDisabledMode,
    enableModelLikes: flags.enableModelLikes,
    enableModelCollections: flags.enableModelCollections,
    requireUploadModeration: flags.requireUploadModeration,
    requireModeratorApproval: flags.requireModeratorApproval,
    autoApproveVerifiedUsers: flags.autoApproveVerifiedUsers,
    collectionsDisabledMode: existing.collectionsDisabledMode ?? "ReadOnly",
  });
}