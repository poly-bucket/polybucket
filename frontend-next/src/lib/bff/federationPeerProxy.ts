import type { NextRequest } from "next/server";
import { NextResponse } from "next/server";
import { getPolybucketApiUrl } from "./env";

const ALLOWED_PEER_POST_PATHS = new Map<string, string>([
  ["federation/handshake/initiate", "federation/handshake/initiate"],
  ["federation/handshake/exchange-token", "federation/handshake/exchange-token"],
]);

export async function proxyFederationPeerPost(
  request: NextRequest,
  publicPath: string
): Promise<NextResponse> {
  const apiSuffix = ALLOWED_PEER_POST_PATHS.get(publicPath);
  if (!apiSuffix) {
    return NextResponse.json({ message: "Not found" }, { status: 404 });
  }

  const base = getPolybucketApiUrl();
  const targetUrl = `${base}/api/${apiSuffix}`;

  const headers = new Headers();
  const contentType = request.headers.get("content-type");
  if (contentType) {
    headers.set("content-type", contentType);
  }
  const authorization = request.headers.get("authorization");
  if (authorization) {
    headers.set("authorization", authorization);
  }

  const body = await request.arrayBuffer();
  const upstream = await fetch(targetUrl, {
    method: "POST",
    headers,
    body: body.byteLength > 0 ? body : undefined,
    cache: "no-store",
  });

  const responseHeaders = new Headers();
  const upstreamContentType = upstream.headers.get("content-type");
  if (upstreamContentType) {
    responseHeaders.set("content-type", upstreamContentType);
  }

  const responseBody = await upstream.arrayBuffer();
  return new NextResponse(responseBody, {
    status: upstream.status,
    statusText: upstream.statusText,
    headers: responseHeaders,
  });
}

export async function fetchFederationIdentityFromApi(): Promise<Response> {
  const base = getPolybucketApiUrl();
  return fetch(`${base}/api/federation/identity`, { cache: "no-store" });
}