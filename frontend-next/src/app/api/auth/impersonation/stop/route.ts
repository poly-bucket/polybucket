import type { NextRequest } from "next/server";
import { handleStopImpersonation } from "@/lib/bff/authOperations";

export const runtime = "nodejs";
export const dynamic = "force-dynamic";

export async function POST(request: NextRequest) {
  return handleStopImpersonation(request);
}
