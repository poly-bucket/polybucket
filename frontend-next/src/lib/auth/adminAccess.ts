export const ADMIN_SYSTEM_SETTINGS_PERMISSION = "admin.system.settings";

export const MODEL_VIEW_PRIVATE_PERMISSION = "model.view.private";

export function hasAdminSystemSettings(
  permissions: readonly string[] | null | undefined
): boolean {
  return permissions?.includes(ADMIN_SYSTEM_SETTINGS_PERMISSION) ?? false;
}

export function hasModelViewPrivate(
  permissions: readonly string[] | null | undefined
): boolean {
  return permissions?.includes(MODEL_VIEW_PRIVATE_PERMISSION) ?? false;
}

export function isPermissionGatedBrowsePath(pathname: string): boolean {
  if (pathname === "/admin" || pathname.startsWith("/admin/")) {
    return true;
  }
  if (pathname === "/moderation" || pathname.startsWith("/moderation/")) {
    return true;
  }
  if (pathname === "/setup" || pathname.startsWith("/setup/")) {
    return true;
  }
  return false;
}