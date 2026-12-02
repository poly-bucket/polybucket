import type { NextRequest } from "next/server";
import { NextResponse } from "next/server";
import { handleStartImpersonation } from "@/lib/bff/authOperations";
import { isImpersonationEnabled } from "@/lib/bff/impersonationConfig";

export const runtime = "nodejs";
export const dynamic = "force-dynamic";

export async function GET() {
  return NextResponse.json({ enabled: isImpersonationEnabled() });
}

export async function POST(request: NextRequest) {
  let body: { userId?: string };
  try {
    body = (await request.json()) as { userId?: string };
  } catch {
    return NextResponse.json({ message: "Invalid JSON body" }, { status: 400 });
  }
  return handleStartImpersonation(request, body.userId ?? "");
}
