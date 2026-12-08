import { fetchFederationIdentityFromApi } from "@/lib/bff/federationPeerProxy";

export const runtime = "nodejs";

export async function GET() {
  const upstream = await fetchFederationIdentityFromApi();
  const body = await upstream.text();
  const headers = new Headers();
  const contentType = upstream.headers.get("content-type");
  if (contentType) {
    headers.set("content-type", contentType);
  } else {
    headers.set("content-type", "application/json");
  }

  return new Response(body, { status: upstream.status, headers });
}