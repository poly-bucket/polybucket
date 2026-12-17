import { PrivacySettings } from "@/lib/api/client";

export const DEFAULT_ALLOWED_FILE_TYPES =
  ".stl,.obj,.fbx,.3ds,.glb,.gltf,.ply,.step,.stp,.iges,.igs,.brep,.png,.jpg,.jpeg,.gif";

export const DEFAULT_SITE_DESCRIPTION = "3D Model Repository";

export const defaultNonSecuritySiteSettings = {
  siteDescription: DEFAULT_SITE_DESCRIPTION,
  disableEmailSettings: false,
  maxFileSizeBytes: 100 * 1024 * 1024,
  allowedFileTypes: DEFAULT_ALLOWED_FILE_TYPES,
  maxFilesPerUpload: 5,
  enableFileCompression: true,
  autoGeneratePreviews: true,
  defaultModelPrivacy: PrivacySettings.Public,
  defaultUserRole: "User",
  allowCustomRoles: false,
  defaultTheme: "dark",
  defaultLanguage: "en",
} as const;

export const defaultSecuritySiteSettings = {
  requireLoginForUpload: true,
  requireEmailVerification: false,
  maxFailedLoginAttempts: 5,
  lockoutDurationMinutes: 15,
  requireStrongPasswords: true,
  passwordMinLength: 8,
  autoApproveModels: false,
  requireModeration: true,
} as const;
