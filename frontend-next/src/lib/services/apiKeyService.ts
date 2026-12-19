import axiosInstance from "@/lib/api/axiosConfig";
import {
  parseAuthLevel,
  parseCreationAudience,
  type ApiKeyAuthLevel,
  type ApiKeyCreationAudience,
  type ApiKeyRoleTier,
} from "./apiKeyCatalog";

export interface ApiKeyRoleCeilingDto {
  maxAuthLevel: ApiKeyAuthLevel;
  scopes: string[];
}

export interface ApiKeyPolicyDto {
  creationAudience: ApiKeyCreationAudience;
  ceilings: Record<ApiKeyRoleTier, ApiKeyRoleCeilingDto>;
}

export interface ApiKeyScopeOptionDto {
  id: string;
  label: string;
  authLevel: ApiKeyAuthLevel;
  mcpTools: string[];
}

export interface ApiKeyUserOptionsDto {
  canCreate: boolean;
  maxAuthLevel: ApiKeyAuthLevel;
  scopes: ApiKeyScopeOptionDto[];
}

export interface ApiKeySummaryDto {
  id: string;
  name: string;
  key: string;
  description?: string | null;
  scopes: string[];
  effectiveScopes: string[];
  isActive: boolean;
  expiresAt?: string | null;
  lastUsedAt?: string | null;
  rateLimitPerHour: number;
  rateLimitPerDay: number;
  totalRequests: number;
  revokedAt?: string | null;
  createdAt: string;
}

export interface CreateApiKeyResponseDto {
  id: string;
  name: string;
  key: string;
  secret: string;
  bearerToken: string;
  scopes: string[];
  permissions: string[];
  expiresAt?: string | null;
  rateLimitPerHour: number;
  rateLimitPerDay: number;
  createdAt: string;
}

function normalizePolicy(raw: Record<string, unknown>): ApiKeyPolicyDto {
  const ceilingsRaw = (raw.ceilings ?? {}) as Record<string, { maxAuthLevel?: unknown; scopes?: string[] }>;
  const ceilings = {} as Record<ApiKeyRoleTier, ApiKeyRoleCeilingDto>;
  for (const tier of ["User", "Moderator", "Admin"] as const) {
    const entry = ceilingsRaw[tier] ?? { maxAuthLevel: "read", scopes: [] };
    ceilings[tier] = {
      maxAuthLevel: parseAuthLevel(entry.maxAuthLevel as string | number),
      scopes: entry.scopes ?? [],
    };
  }
  return {
    creationAudience: parseCreationAudience(raw.creationAudience as string | number),
    ceilings,
  };
}

function normalizeUserOptions(raw: Record<string, unknown>): ApiKeyUserOptionsDto {
  const scopes = Array.isArray(raw.scopes)
    ? raw.scopes.map((s) => {
        const item = s as Record<string, unknown>;
        return {
          id: String(item.id ?? ""),
          label: String(item.label ?? ""),
          authLevel: parseAuthLevel(item.authLevel as string | number),
          mcpTools: Array.isArray(item.mcpTools) ? item.mcpTools.map(String) : [],
        };
      })
    : [];

  return {
    canCreate: Boolean(raw.canCreate),
    maxAuthLevel: parseAuthLevel(raw.maxAuthLevel as string | number),
    scopes,
  };
}

export async function getApiKeyPolicy(): Promise<ApiKeyPolicyDto> {
  const { data } = await axiosInstance.get<Record<string, unknown>>("/api/system-settings/api-keys");
  return normalizePolicy(data);
}

export async function updateApiKeyPolicy(policy: ApiKeyPolicyDto): Promise<ApiKeyPolicyDto> {
  const body = {
    creationAudience: policy.creationAudience,
    ceilings: policy.ceilings,
  };
  const { data } = await axiosInstance.put<Record<string, unknown>>("/api/system-settings/api-keys", body);
  return normalizePolicy(data);
}

export async function getApiKeyOptions(): Promise<ApiKeyUserOptionsDto> {
  const { data } = await axiosInstance.get<Record<string, unknown>>("/api/api-keys/options");
  return normalizeUserOptions(data);
}

export async function listApiKeys(): Promise<ApiKeySummaryDto[]> {
  const { data } = await axiosInstance.get<ApiKeySummaryDto[]>("/api/api-keys");
  return data;
}

export async function createApiKey(body: {
  name: string;
  description?: string;
  scopes: string[];
  expiresAt?: string | null;
}): Promise<CreateApiKeyResponseDto> {
  const { data } = await axiosInstance.post<CreateApiKeyResponseDto>("/api/api-keys", body);
  return data;
}

export async function revokeApiKey(id: string, reason?: string): Promise<void> {
  await axiosInstance.delete(`/api/api-keys/${id}`, {
    data: { reason: reason ?? "Revoked by user" },
  });
}

export function getApiKeyErrorMessage(error: unknown, fallback: string): string {
  if (typeof error === "object" && error !== null && "response" in error) {
    const response = (error as { response?: { data?: { message?: string } } }).response;
    return response?.data?.message ?? fallback;
  }
  return fallback;
}