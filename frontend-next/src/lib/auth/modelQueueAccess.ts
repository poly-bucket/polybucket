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
  if (pathname !== "/moderation" && !pathname.startsWith("/moderation/")) {
    return roleRedirect;
  }
  const permissions = await loadPermissions();
  if (hasModelQueuePermission(permissions)) {
    return null;
  }
  return roleRedirect;
}
