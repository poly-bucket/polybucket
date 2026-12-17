import type { NextRequest } from "next/server";
import { NextResponse } from "next/server";
import { getPolybucketApiUrl } from "./env";

const ALLOWED_PEER_POST_PATHS = new Map<string, string>([
  ["federation/handshake/initiate", "federation/handshake/initiate"],
  ["federation/handshake/exchange-token", "federation/handshake/exchange-token"],
  ["federation/token/renew", "federation/token/renew"],
]);

const ALLOWED_PEER_GET_PATHS = new Map<string, string>([
  ["federation/catalog", "federation/catalog"],
  ["federation/catalog/changes", "federation/catalog/changes"],
]);

const CATALOG_MODEL_PATH_PATTERN =
  /^federation\/catalog\/models\/[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}$/;

const CATALOG_MODEL_FILE_PATH_PATTERN =
  /^federation\/catalog\/models\/[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}\/files\/[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}$/;

const FORWARDED_RESPONSE_HEADERS = [
  "content-type",
  "content-disposition",
  "x-total-count",
  "x-page",
  "x-page-size",
  "x-total-pages",
];

function resolveAllowedGetApiSuffix(publicPath: string): string | null {
  const mapped = ALLOWED_PEER_GET_PATHS.get(publicPath);
  if (mapped) {
    return mapped;
  }
  if (
    CATALOG_MODEL_PATH_PATTERN.test(publicPath) ||
    CATALOG_MODEL_FILE_PATH_PATTERN.test(publicPath)
  ) {
    return publicPath;
  }
  return null;
}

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

export async function proxyFederationPeerGet(
  request: NextRequest,
  publicPath: string
): Promise<NextResponse> {
  const apiSuffix = resolveAllowedGetApiSuffix(publicPath);
  if (!apiSuffix) {
    return NextResponse.json({ message: "Not found" }, { status: 404 });
  }

  const base = getPolybucketApiUrl();
  const search = request.nextUrl.search;
  const targetUrl = `${base}/api/${apiSuffix}${search}`;

  const headers = new Headers();
  const authorization = request.headers.get("authorization");
  if (authorization) {
    headers.set("authorization", authorization);
  }

  const upstream = await fetch(targetUrl, {
    method: "GET",
    headers,
    cache: "no-store",
  });

  const responseHeaders = new Headers();
  for (const name of FORWARDED_RESPONSE_HEADERS) {
    const value = upstream.headers.get(name);
    if (value) {
      responseHeaders.set(name, value);
    }
  }

  if (upstream.body) {
    return new NextResponse(upstream.body, {
      status: upstream.status,
      statusText: upstream.statusText,
      headers: responseHeaders,
    });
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
