export type ApiKeyAuthLevel = "read" | "write" | "admin";

export type ApiKeyCreationAudience =
  | "off"
  | "admins"
  | "moderators"
  | "allUsers";

export const API_KEY_SCOPE_CATALOG: {
  id: string;
  label: string;
  authLevel: ApiKeyAuthLevel;
}[] = [
  { id: "catalog.read", label: "Catalog read", authLevel: "read" },
  { id: "models.download", label: "Model download", authLevel: "read" },
  { id: "models.write", label: "Models write", authLevel: "write" },
  { id: "account.read", label: "Account read", authLevel: "read" },
  { id: "comments.write", label: "Comments write", authLevel: "write" },
];

export const API_KEY_ROLE_TIERS = ["User", "Moderator", "Admin"] as const;

export type ApiKeyRoleTier = (typeof API_KEY_ROLE_TIERS)[number];

export function authLevelRank(level: ApiKeyAuthLevel): number {
  switch (level) {
    case "read":
      return 0;
    case "write":
      return 1;
    case "admin":
      return 2;
    default:
      return 0;
  }
}

export function parseAuthLevel(value: string | number | undefined): ApiKeyAuthLevel {
  if (typeof value === "number") {
    if (value === 1) return "write";
    if (value === 2) return "admin";
    return "read";
  }
  const normalized = (value ?? "read").toString().toLowerCase();
  if (normalized === "write") return "write";
  if (normalized === "admin") return "admin";
  return "read";
}

export function parseCreationAudience(value: string | number | undefined): ApiKeyCreationAudience {
  if (typeof value === "number") {
    switch (value) {
      case 1:
        return "admins";
      case 2:
        return "moderators";
      case 3:
        return "allUsers";
      default:
        return "off";
    }
  }
  const normalized = (value ?? "allUsers").toString();
  const lower = normalized.charAt(0).toLowerCase() + normalized.slice(1);
  if (lower === "off" || lower === "admins" || lower === "moderators" || lower === "allUsers") {
    return lower;
  }
  return "allUsers";
}

export function audienceLabel(audience: ApiKeyCreationAudience): string {
  switch (audience) {
    case "off":
      return "Off";
    case "admins":
      return "Admins only";
    case "moderators":
      return "Moderators and admins";
    case "allUsers":
      return "Everyone";
    default:
      return audience;
  }
}