import {
  hasAdminSystemSettings,
  isPermissionGatedBrowsePath,
} from "@/lib/auth/adminAccess";
import { resolveRoleProtectedRedirect } from "@/lib/auth/browseAccess";

export const MODEL_QUEUE_PERMISSION = "moderation.view.queue";

export const MODERATION_ENTRY_ROLES = ["Admin", "Moderator"] as const;

export function hasModelQueuePermission(permissions: readonly string[] | null | undefined): boolean {
  return permissions?.includes(MODEL_QUEUE_PERMISSION) ?? false;
}

export async function resolveModerationEntry(
  pathname: string,
  origin: string,
  hasValidSession: boolean,
  roles: string[] | undefined,
  loadPermissions: () => Promise<readonly string[] | null>
): Promise<string | null> {
  const roleRedirect = resolveRoleProtectedRedirect(pathname, origin, hasValidSession, roles);
  if (roleRedirect !== "/dashboard") {
    return roleRedirect;
  }
  if (!isPermissionGatedBrowsePath(pathname)) {
    return roleRedirect;
  }
  const permissions = await loadPermissions();
  if (pathname === "/admin" || pathname.startsWith("/admin/")) {
    return hasAdminSystemSettings(permissions) ? null : "/dashboard";
  }
  if (pathname === "/setup" || pathname.startsWith("/setup/")) {
    return hasAdminSystemSettings(permissions) ? null : "/dashboard";
  }
  if (hasModelQueuePermission(permissions)) {
    return null;
  }
  return "/dashboard";
}
