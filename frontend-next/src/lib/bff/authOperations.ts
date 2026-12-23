import type { NextRequest } from "next/server";
import { NextResponse } from "next/server";
import {
  apiGetJson,
  apiPostJson,
  type ApiLoginResponse,
  type ApiRefreshResponse,
  type ApiRegisterResponse,
} from "./apiClient";
import { appendSessionCookie, readSessionCookieValue, sessionMaxAgeSeconds } from "./cookies";
import {
  accessTokenExpMs,
  unsealSession,
  type SealedSessionPayload,
} from "./session";
import { isImpersonationEnabled } from "./impersonationConfig";
import { hasAdminSystemSettings } from "@/lib/auth/adminAccess";
import { rolesFromRoleString } from "./userProfile";
import {
  profileFromAccessToken,
  profileFromAuthentication,
  profileFromLoginResponse,
  toClientJson,
  type BffUserProfile,
} from "./userProfile";

export interface ImpersonationActorStamp {
  targetUserId: string;
  adminUserId: string;
  adminRoles: string[];
}

export async function sealTokensInResponse(
  response: NextResponse,
  accessToken: string,
  refreshToken: string,
  refreshExpiresAt?: string,
  roles: string[] = [],
  continuation?: {
    actor?: ImpersonationActorStamp | null;
    refreshExp?: number;
  }
): Promise<SealedSessionPayload> {
  const payload: SealedSessionPayload = {
    accessToken,
    refreshToken,
    accessExp: accessTokenExpMs(accessToken),
    roles,
    refreshExp: continuation?.refreshExp,
  };
  if (continuation?.actor?.targetUserId && continuation.actor.adminUserId) {
    payload.actorTargetUserId = continuation.actor.targetUserId;
    payload.actorAdminUserId = continuation.actor.adminUserId;
    payload.actorAdminRoles = continuation.actor.adminRoles;
  }
  await writeSealedSession(response, payload, refreshExpiresAt);
  return payload;
}

export async function writeSealedSession(
  response: NextResponse,
  payload: SealedSessionPayload,
  refreshExpiresAt?: string
): Promise<SealedSessionPayload> {
  const refreshExp = resolveRefreshExp(refreshExpiresAt, payload.refreshExp);
  const stored: SealedSessionPayload = { ...payload, refreshExp };
  const maxAge = refreshExp
    ? sessionMaxAgeSeconds(new Date(refreshExp).toISOString(), stored.accessExp)
    : stored.refreshToken.trim()
      ? sessionMaxAgeSeconds(new Date(Date.now() + 7 * 24 * 60 * 60 * 1000).toISOString(), stored.accessExp)
      : sessionMaxAgeSeconds(undefined, stored.accessExp);
  await appendSessionCookie(response, stored, maxAge);
  return stored;
}

function resolveRefreshExp(iso: string | undefined, existing?: number): number | undefined {
  if (iso?.trim()) {
    const parsed = Date.parse(iso);
    if (!Number.isNaN(parsed)) {
      return parsed;
    }
  }
  return existing;
}

function messageFromApiBody(data: unknown, fallback: string): string {
  if (data && typeof data === "object" && "message" in data) {
    const message = (data as { message?: unknown }).message;
    if (typeof message === "string" && message.trim()) {
      return message;
    }
  }
  return fallback;
}

export async function readSealedSession(request: NextRequest): Promise<SealedSessionPayload | null> {
  const raw = readSessionCookieValue(request);
  if (!raw) {
    return null;
  }
  return unsealSession(raw);
}

export async function refreshSessionPayload(
  refreshToken: string
): Promise<
  | { ok: true; payload: SealedSessionPayload; profile: BffUserProfile; refreshExpiresAt?: string }
  | { ok: false; status: number }
> {
  if (!refreshToken.trim()) {
    return { ok: false, status: 401 };
  }
  const result = await apiPostJson<ApiRefreshResponse>("/api/auth/refresh-token", {
    refreshToken,
  });
  if (!result.ok || !result.data?.authentication) {
    return { ok: false, status: result.status || 401 };
  }
  const auth = result.data.authentication;
  const accessToken = auth.accessToken ?? "";
  const newRefresh = auth.refreshToken ?? "";
  if (!accessToken.trim()) {
    return { ok: false, status: 401 };
  }
  if (!newRefresh.trim()) {
    return { ok: false, status: 401 };
  }
  const profile = profileFromAuthentication(auth);
  if (!profile) {
    return { ok: false, status: 401 };
  }
  const hydrated = await hydrateProfileFromMe(accessToken);
  const roles = hydrated?.roles ?? profile.roles ?? [];
  const parsedRefreshExp = Date.parse(auth.refreshTokenExpiresAt ?? "");
  const payload: SealedSessionPayload = {
    accessToken,
    refreshToken: newRefresh,
    accessExp: accessTokenExpMs(accessToken),
    roles,
    refreshExp: Number.isNaN(parsedRefreshExp) ? undefined : parsedRefreshExp,
  };
  return {
    ok: true,
    payload,
    profile: hydrated ?? profile,
    refreshExpiresAt: auth.refreshTokenExpiresAt,
  };
}

export async function handleLoginBody(
  body: Record<string, unknown>
): Promise<
  | {
      kind: "twoFactor";
      response: NextResponse;
    }
  | {
      kind: "success";
      response: NextResponse;
    }
  | {
      kind: "error";
      response: NextResponse;
    }
> {
  const LOGIN_UPSTREAM_TIMEOUT_MS = 4000;
  let result: Awaited<ReturnType<typeof apiPostJson<ApiLoginResponse>>>;
  try {
    result = await apiPostJson<ApiLoginResponse>(
      "/api/auth/login",
      body,
      undefined,
      LOGIN_UPSTREAM_TIMEOUT_MS
    );
  } catch {
    return {
      kind: "error",
      response: NextResponse.json({ message: "Login failed" }, { status: 503 }),
    };
  }
  if (!result.ok || !result.data) {
    const upstreamText = result.text?.trim() ?? "";
    const message =
      upstreamText && !upstreamText.startsWith("<") ? upstreamText : "Login failed";
    return {
      kind: "error",
      response: NextResponse.json(result.data ?? { message }, { status: result.status || 401 }),
    };
  }
  const login = result.data;
  if (login.requiresTwoFactor) {
    return {
      kind: "twoFactor",
      response: NextResponse.json({
        requiresTwoFactor: true,
        twoFactorToken: login.twoFactorToken ?? null,
      }),
    };
  }
  const accessToken = login.token ?? "";
  const refreshToken = login.refreshToken ?? "";
  if (!accessToken.trim()) {
    return {
      kind: "error",
      response: NextResponse.json({ message: "Invalid login response" }, { status: 502 }),
    };
  }
  const profile = profileFromLoginResponse(login, accessToken);
  if (!profile) {
    return {
      kind: "error",
      response: NextResponse.json({ message: "Invalid token" }, { status: 502 }),
    };
  }
  const hydrated = await hydrateProfileFromMe(accessToken);
  const effectiveProfile = hydrated ?? profile;
  const permissions = await fetchEffectivePermissions(accessToken);
  const json = NextResponse.json({
    user: toClientJson(effectiveProfile).user,
    requiresFirstTimeSetup: login.requiresFirstTimeSetup ?? false,
    setupStep: login.setupStep ?? null,
    isAdmin: hasAdminSystemSettings(permissions),
  });
  await sealTokensInResponse(
    json,
    accessToken,
    refreshToken,
    login.refreshTokenExpiresAt,
    effectiveProfile.roles ?? []
  );
  return { kind: "success", response: json };
}

export async function handleRegisterBody(
  body: Record<string, unknown>
): Promise<
  | { kind: "verification"; response: NextResponse }
  | { kind: "success"; response: NextResponse }
  | { kind: "error"; response: NextResponse }
> {
  const result = await apiPostJson<ApiRegisterResponse>("/api/auth/register", {
    email: body.email,
    username: body.username,
    password: body.password,
    confirmPassword: body.confirmPassword,
    userAgent: body.userAgent ?? "",
  });
  if (!result.ok || result.data === null) {
    let message = result.text || "Registration failed";
    if (result.data && typeof result.data === "object" && "message" in result.data) {
      const m = (result.data as { message?: string }).message;
      if (m) {
        message = m;
      }
    }
    return {
      kind: "error",
      response: NextResponse.json({ message }, { status: result.status || 400 }),
    };
  }
  const register = result.data;
  if (register.requiresEmailVerification) {
    return {
      kind: "verification",
      response: NextResponse.json({ requiresEmailVerification: true }),
    };
  }
  const auth = register.authentication;
  const accessToken = auth?.accessToken ?? "";
  const refreshToken = auth?.refreshToken ?? "";
  if (!accessToken.trim()) {
    return {
      kind: "error",
      response: NextResponse.json({ message: "Invalid registration response" }, { status: 502 }),
    };
  }
  const profile = profileFromAuthentication(auth!);
  if (!profile) {
    return {
      kind: "error",
      response: NextResponse.json({ message: "Invalid token" }, { status: 502 }),
    };
  }
  const hydrated = await hydrateProfileFromMe(accessToken);
  const effectiveProfile = hydrated ?? profile;
  const json = NextResponse.json({
    user: toClientJson(effectiveProfile).user,
  });
  await sealTokensInResponse(
    json,
    accessToken,
    refreshToken,
    auth?.refreshTokenExpiresAt,
    effectiveProfile.roles ?? []
  );
  return { kind: "success", response: json };
}

async function fetchEffectivePermissions(accessToken: string): Promise<string[]> {
  const result = await apiGetJson<{ effectivePermissions?: string[] }>(
    "/api/admin/user-permissions/me/permissions",
    accessToken
  );
  if (!result.ok || !result.data?.effectivePermissions) {
    return [];
  }
  return result.data.effectivePermissions;
}

export async function hydrateProfileFromMe(accessToken: string): Promise<BffUserProfile | null> {
  const me = await apiGetJson<{
    id?: string;
    email?: string;
    username?: string;
    role?: string;
    roles?: string[];
    isEmailVerified?: boolean;
    avatar?: string;
    profilePictureUrl?: string;
    impersonatorUserId?: string;
    impersonatorUsername?: string;
  }>("/api/auth/me", accessToken);
  if (!me.ok || !me.data?.id) {
    return profileFromAccessTokenOnly(accessToken);
  }
  const base = profileFromAccessTokenOnly(accessToken);
  if (!base) {
    return null;
  }
  const rolesFromMe = (me.data.roles ?? [])
    .map((role) => role?.trim())
    .filter((role): role is string => !!role);
  return {
    ...base,
    roles: rolesFromMe.length > 0 ? rolesFromMe : me.data.role ? rolesFromRoleString(me.data.role) : base.roles,
    avatar: me.data.avatar ?? base.avatar,
    profilePictureUrl: me.data.profilePictureUrl ?? base.profilePictureUrl,
    isEmailVerified: me.data.isEmailVerified ?? base.isEmailVerified,
    impersonatorId: base.impersonatorId || me.data.impersonatorUserId || undefined,
    impersonatorUsername: base.impersonatorUsername || me.data.impersonatorUsername || undefined,
  };
}

function profileFromAccessTokenOnly(accessToken: string): BffUserProfile | null {
  return profileFromAccessToken(accessToken);
}

export async function ensureFreshAccessToken(
  session: SealedSessionPayload
): Promise<
  | { ok: true; session: SealedSessionPayload; rotated: boolean; refreshExpiresAt?: string }
  | { ok: false }
> {
  const skewMs = 60_000;
  if (session.accessExp - Date.now() > skewMs) {
    return { ok: true, session, rotated: false };
  }
  if (!session.refreshToken.trim()) {
    return { ok: false };
  }
  const refreshed = await refreshCurrentSession(session);
  if (!refreshed.ok) {
    return { ok: false };
  }
  return {
    ok: true,
    session: refreshed.payload,
    rotated: true,
    refreshExpiresAt: refreshed.refreshExpiresAt,
  };
}

type SessionRefreshResult =
  | { ok: true; payload: SealedSessionPayload; profile: BffUserProfile; refreshExpiresAt?: string }
  | { ok: false; status: number };

export async function refreshCurrentSession(session: SealedSessionPayload): Promise<SessionRefreshResult> {
  if (session.actorTargetUserId?.trim() && session.actorAdminUserId?.trim()) {
    return refreshImpersonatedSession(session);
  }
  return refreshSessionPayload(session.refreshToken);
}

async function refreshImpersonatedSession(session: SealedSessionPayload): Promise<SessionRefreshResult> {
  const targetUserId = session.actorTargetUserId?.trim();
  if (!targetUserId) {
    return { ok: false, status: 401 };
  }
  const admin = await refreshSessionPayload(session.refreshToken);
  if (!admin.ok) {
    return admin;
  }
  const started = await apiPostJson<{ accessToken?: string; message?: string }>(
    "/api/auth/impersonation",
    { userId: targetUserId },
    admin.payload.accessToken
  );
  if (!started.ok || !started.data?.accessToken?.trim()) {
    return admin;
  }
  const accessToken = started.data.accessToken;
  const hydrated = await hydrateProfileFromMe(accessToken);
  const profile = hydrated ?? profileFromAccessToken(accessToken);
  if (!profile) {
    return admin;
  }
  return {
    ok: true,
    payload: {
      accessToken,
      refreshToken: admin.payload.refreshToken,
      accessExp: accessTokenExpMs(accessToken),
      roles: profile.roles ?? [],
      refreshExp: admin.payload.refreshExp,
      actorTargetUserId: targetUserId,
      actorAdminUserId: session.actorAdminUserId,
      actorAdminRoles: admin.profile.roles ?? session.actorAdminRoles ?? [],
    },
    profile,
    refreshExpiresAt: admin.refreshExpiresAt,
  };
}

export async function handleStartImpersonation(
  request: NextRequest,
  userId: string
): Promise<NextResponse> {
  if (!isImpersonationEnabled()) {
    return NextResponse.json({ message: "Impersonation is disabled." }, { status: 404 });
  }
  const targetUserId = userId.trim();
  if (!targetUserId) {
    return NextResponse.json({ message: "Select a user." }, { status: 400 });
  }
  const session = await readSealedSession(request);
  if (!session?.accessToken) {
    return NextResponse.json({ message: "Unauthorized" }, { status: 401 });
  }
  if (session.actorTargetUserId) {
    return NextResponse.json(
      { message: "Return to your account before viewing the site as someone else." },
      { status: 409 }
    );
  }
  const fresh = await ensureFreshAccessToken(session);
  if (!fresh.ok) {
    return NextResponse.json({ message: "Unauthorized" }, { status: 401 });
  }
  const adminProfile = profileFromAccessToken(fresh.session.accessToken);
  if (!adminProfile?.id) {
    return NextResponse.json({ message: "Unauthorized" }, { status: 401 });
  }
  const result = await apiPostJson<{ accessToken?: string; message?: string }>(
    "/api/auth/impersonation",
    { userId: targetUserId },
    fresh.session.accessToken
  );
  if (!result.ok || !result.data?.accessToken?.trim()) {
    return NextResponse.json(
      { message: messageFromApiBody(result.data, "Could not view the site as this user.") },
      { status: result.status || 400 }
    );
  }
  const profile =
    (await hydrateProfileFromMe(result.data.accessToken)) ??
    profileFromAccessToken(result.data.accessToken);
  if (!profile?.id) {
    return NextResponse.json({ message: "Invalid token" }, { status: 502 });
  }
  const json = NextResponse.json({ user: toClientJson(profile).user });
  await sealTokensInResponse(
    json,
    result.data.accessToken,
    fresh.session.refreshToken,
    fresh.refreshExpiresAt,
    profile.roles ?? [],
    {
      refreshExp: fresh.session.refreshExp,
      actor: {
        targetUserId,
        adminUserId: adminProfile.id,
        adminRoles: fresh.session.roles,
      },
    }
  );
  return json;
}

export async function handleStopImpersonation(request: NextRequest): Promise<NextResponse> {
  const session = await readSealedSession(request);
  if (!session?.actorTargetUserId) {
    return NextResponse.json(
      { message: "You are not viewing the site as another user." },
      { status: 400 }
    );
  }
  const stop = await apiPostJson<{ accessToken?: string; message?: string }>(
    "/api/auth/impersonation/stop",
    {},
    session.accessToken
  );
  if (stop.ok && stop.data?.accessToken?.trim()) {
    const profile =
      (await hydrateProfileFromMe(stop.data.accessToken)) ??
      profileFromAccessToken(stop.data.accessToken);
    if (profile?.id) {
      const json = NextResponse.json({ user: toClientJson(profile).user });
      await sealTokensInResponse(
        json,
        stop.data.accessToken,
        session.refreshToken,
        undefined,
        profile.roles ?? [],
        { refreshExp: session.refreshExp }
      );
      return json;
    }
  }
  if (!session.refreshToken.trim()) {
    return NextResponse.json({ message: "Sign in again to return to your account." }, { status: 401 });
  }
  const refreshed = await refreshSessionPayload(session.refreshToken);
  if (!refreshed.ok) {
    return NextResponse.json({ message: "Sign in again to return to your account." }, { status: 401 });
  }
  const json = NextResponse.json({ user: toClientJson(refreshed.profile).user });
  await writeSealedSession(json, refreshed.payload, refreshed.refreshExpiresAt);
  return json;
}
