import axiosInstance from "@/lib/api/axiosConfig";

const inflight = new Map<string, Promise<string[]>>();

export function loadEffectivePermissions(userId: string): Promise<string[]> {
  const existing = inflight.get(userId);
  if (existing) {
    return existing;
  }
  const request = axiosInstance
    .get<{ effectivePermissions?: string[] }>("/api/admin/user-permissions/me/permissions")
    .then((response) => response.data.effectivePermissions ?? [])
    .finally(() => {
      inflight.delete(userId);
    });
  inflight.set(userId, request);
  return request;
}
