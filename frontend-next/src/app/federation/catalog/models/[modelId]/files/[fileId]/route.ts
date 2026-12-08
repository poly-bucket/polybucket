import type { NextRequest } from "next/server";
import { proxyFederationPeerGet } from "@/lib/bff/federationPeerProxy";

export const runtime = "nodejs";

export async function GET(
  request: NextRequest,
  context: { params: Promise<{ modelId: string; fileId: string }> }
) {
  const { modelId, fileId } = await context.params;
  return proxyFederationPeerGet(
    request,
    `federation/catalog/models/${modelId}/files/${fileId}`
  );
}
