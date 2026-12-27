import { NextResponse } from "next/server";

export const NULL_BODY_RESPONSE_STATUSES = new Set([204, 205, 304]);

export function proxyUpstreamResponse(upstream: Response, responseHeaders: Headers): NextResponse {
  if (NULL_BODY_RESPONSE_STATUSES.has(upstream.status)) {
    return new NextResponse(null, {
      status: upstream.status,
      statusText: upstream.statusText,
      headers: responseHeaders,
    });
  }

  if (upstream.body) {
    return new NextResponse(upstream.body, {
      status: upstream.status,
      statusText: upstream.statusText,
      headers: responseHeaders,
    });
  }

  return new NextResponse(null, {
    status: upstream.status,
    statusText: upstream.statusText,
    headers: responseHeaders,
  });
}

export function copyUpstreamHeaders(upstream: Response, headerNames: readonly string[]): Headers {
  const responseHeaders = new Headers();
  for (const name of headerNames) {
    const value = upstream.headers.get(name);
    if (value) {
      responseHeaders.set(name, value);
    }
  }
  return responseHeaders;
}