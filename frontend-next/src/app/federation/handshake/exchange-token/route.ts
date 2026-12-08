import type { NextRequest } from "next/server";
import { proxyFederationPeerPost } from "@/lib/bff/federationPeerProxy";

export const runtime = "nodejs";

export async function POST(request: NextRequest) {
  return proxyFederationPeerPost(request, "federation/handshake/exchange-token");
}