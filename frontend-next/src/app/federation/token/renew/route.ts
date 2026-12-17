import type { NextRequest } from "next/server";
import { proxyFederationPeerPost } from "@/lib/bff/federationPeerProxy";

export async function POST(request: NextRequest) {
  return proxyFederationPeerPost(request, "federation/token/renew");
}