import { hasAnyRole } from "@/lib/security/roles";

export function canImpersonateListedUser(
  roleName?: string | null,
  roleNames?: readonly string[] | null
): boolean {
  const names = [roleName, ...(roleNames ?? [])].filter((name): name is string => !!name?.trim());
  return !hasAnyRole(names, ["Admin"]);
}

export async function fetchImpersonationEnabled(): Promise<boolean> {
  try {
    const response = await fetch("/api/auth/impersonation", {
      method: "GET",
      credentials: "include",
      headers: { Accept: "application/json" },
      cache: "no-store",
    });
    if (!response.ok) {
      return false;
    }
    const data = (await response.json()) as { enabled?: boolean };
    return data.enabled === true;
  } catch {
    return false;
  }
}

export async function startImpersonation(userId: string): Promise<void> {
  const response = await fetch("/api/auth/impersonation", {
    method: "POST",
    credentials: "include",
    headers: { Accept: "application/json", "Content-Type": "application/json" },
    body: JSON.stringify({ userId }),
  });
  if (!response.ok) {
    throw new Error(await readError(response, "Could not view the site as this user."));
  }
  window.location.assign("/");
}

export async function stopImpersonation(): Promise<void> {
  const response = await fetch("/api/auth/impersonation/stop", {
    method: "POST",
    credentials: "include",
    headers: { Accept: "application/json" },
  });
  if (!response.ok) {
    throw new Error(await readError(response, "Could not return to your account."));
  }
  window.location.assign("/admin");
}

async function readError(response: Response, fallback: string): Promise<string> {
  try {
    const data = (await response.json()) as { message?: string };
    if (data.message?.trim()) {
      return data.message;
    }
  } catch {
    return fallback;
  }
  return fallback;
}
