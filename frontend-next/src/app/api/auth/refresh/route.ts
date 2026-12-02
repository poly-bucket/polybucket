import type { NextRequest } from "next/server";
import { NextResponse } from "next/server";
import { readSealedSession, refreshCurrentSession, writeSealedSession } from "@/lib/bff/authOperations";
import { clearSessionCookie } from "@/lib/bff/cookies";
import { toClientJson } from "@/lib/bff/userProfile";

export const runtime = "nodejs";

export async function POST(request: NextRequest) {
  const session = await readSealedSession(request);
  if (!session?.refreshToken) {
    const res = NextResponse.json({ message: "Unauthorized" }, { status: 401 });
    clearSessionCookie(res);
    return res;
  }
  const refreshed = await refreshCurrentSession(session);
  if (!refreshed.ok) {
    const res = NextResponse.json({ message: "Unauthorized" }, { status: 401 });
    clearSessionCookie(res);
    return res;
  }
  const res = NextResponse.json({ user: toClientJson(refreshed.profile).user });
  await writeSealedSession(res, refreshed.payload, refreshed.refreshExpiresAt);
  return res;
}
