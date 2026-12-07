export interface JWTPayload {
  sub: string;
  email: string;
  name: string;
  role: string;
  email_verified: string;
  exp: number;
  iat: number;
  iss: string;
  aud: string;
}

export interface DecodedUser {
  id: string;
  email: string;
  username: string;
  role: string;
  roles: string[];
  isEmailVerified: boolean;
  impersonatorId?: string;
  impersonatorUsername?: string;
}

export const decodeJWT = (token: string): JWTPayload | null => {
  try {
    const parts = token.split(".");
    if (parts.length !== 3) {
      return null;
    }

    const payload = parts[1];
    const paddedPayload = payload + "=".repeat((4 - (payload.length % 4)) % 4);
    const decodedPayload = atob(paddedPayload.replace(/-/g, "+").replace(/_/g, "/"));

    return JSON.parse(decodedPayload) as JWTPayload;
  } catch {
    return null;
  }
};

const ROLE_CLAIM =
  "http://schemas.microsoft.com/ws/2008/06/identity/claims/role";

export const extractUserFromJWT = (token: string): DecodedUser | null => {
  const payload = decodeJWT(token);
  if (!payload) {
    return null;
  }

  const roles = readRoleClaims(payload as JWTPayload & Record<string, unknown>);

  const record = payload as JWTPayload & Record<string, unknown>;
  const impersonatorId = readStringClaim(record.impersonator_sub);
  const impersonatorUsername = readStringClaim(record.impersonator_name);

  return {
    id: payload.sub,
    email: payload.email,
    username: payload.name,
    role: roles[0] ?? "",
    roles,
    isEmailVerified: payload.email_verified === "true",
    impersonatorId,
    impersonatorUsername,
  };
};

function readStringClaim(value: unknown): string | undefined {
  if (typeof value !== "string") {
    return undefined;
  }
  const trimmed = value.trim();
  return trimmed ? trimmed : undefined;
}

function readRoleClaims(record: JWTPayload & Record<string, unknown>): string[] {
  const rawRole: unknown =
    record.role ?? record[ROLE_CLAIM] ?? record.roles;
  if (typeof rawRole === "string") {
    const trimmed = rawRole.trim();
    return trimmed ? [trimmed] : [];
  }
  if (Array.isArray(rawRole)) {
    return rawRole
      .filter((role): role is string => typeof role === "string")
      .map((role) => role.trim())
      .filter(Boolean);
  }
  return [];
}

export const isTokenExpired = (token: string): boolean => {
  const payload = decodeJWT(token);
  if (!payload) {
    return true;
  }

  const currentTime = Math.floor(Date.now() / 1000);
  return payload.exp < currentTime;
};
