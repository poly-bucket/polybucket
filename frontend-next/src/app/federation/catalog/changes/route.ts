import type { NextRequest } from "next/server";
import { proxyFederationPeerGet } from "@/lib/bff/federationPeerProxy";

export const runtime = "nodejs";

export async function GET(request: NextRequest) {
  return proxyFederationPeerGet(request, "federation/catalog/changes");
}
