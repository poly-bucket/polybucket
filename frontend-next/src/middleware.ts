import { NextResponse } from "next/server";
import type { NextRequest } from "next/server";
import {
  isFederationPeerPath,
  resolvePrivateBrowseRedirect,
} from "@/lib/auth/browseAccess";
import {
  E2E_ALLOW_PUBLIC_BROWSING_COOKIE,
  readE2EPublicBrowsingOverride,
} from "@/lib/auth/e2eSiteAccessOverride";
import { fetchSiteAccessPolicy } from "@/lib/bff/fetchSiteAccessPolicy";
import { isActionTokenPath, redirectWithoutQueryToken } from "@/lib/bff/actionToken";
import {
  hasValidSessionCookieShape,
  readSessionCookieValue,
} from "@/lib/bff/cookies";
import { unsealSession } from "@/lib/bff/session";
import { resolveModerationEntry } from "@/lib/auth/modelQueueAccess";

export async function middleware(request: NextRequest) {
  const pathname = request.nextUrl.pathname;

  if (pathname.startsWith("/api/") || isFederationPeerPath(pathname)) {
    return NextResponse.next();
  }

  if (isActionTokenPath(pathname)) {
    const stripped = redirectWithoutQueryToken(request);
    if (stripped) {
      return stripped;
    }
    return NextResponse.next();
  }

  const origin = request.nextUrl.origin;
  const { allowPublicBrowsing } = await fetchSiteAccessPolicy(origin);
  const publicBrowsingOverride = readE2EPublicBrowsingOverride(
    process.env.E2E_SITE_ACCESS_OVERRIDE,
    request.cookies.get(E2E_ALLOW_PUBLIC_BROWSING_COOKIE)?.value
  );
  const allowPublicBrowse = publicBrowsingOverride ?? allowPublicBrowsing;

  const sealedCookie = readSessionCookieValue(request);
  const hasBrowseSession = hasValidSessionCookieShape(request);
  let session = null;
  if (sealedCookie) {
    session = await unsealSession(sealedCookie);
  }
  const hasValidSession = session !== null;

  const privateRedirect = resolvePrivateBrowseRedirect(
    pathname,
    origin,
    allowPublicBrowse,
    hasBrowseSession || hasValidSession
  );
  if (privateRedirect) {
    return NextResponse.redirect(new URL(privateRedirect, request.url));
  }

  const roleRedirect = await resolveModerationEntry(
    pathname,
    origin,
    hasValidSession,
    session?.roles,
    () => loadModelQueuePermissions(origin, request)
  );
  if (roleRedirect) {
    return NextResponse.redirect(new URL(roleRedirect, request.url));
  }

  return NextResponse.next();
}

async function loadModelQueuePermissions(origin: string, request: NextRequest): Promise<string[] | null> {
  try {
    const response = await fetch(
      new URL("/api/polybucket/admin/user-permissions/me/permissions", origin),
      {
        headers: { cookie: request.headers.get("cookie") ?? "" },
        cache: "no-store",
      }
    );
    if (!response.ok) {
      return null;
    }
    const data = (await response.json()) as { effectivePermissions?: string[] };
    return data.effectivePermissions ?? [];
  } catch {
    return null;
  }
}

export const config = {
  matcher: [
    "/((?!_next/static|_next/image|favicon.ico|.*\\.(?:svg|png|jpg|jpeg|gif|webp|ico|webmanifest)$).*)",
  ],
};
