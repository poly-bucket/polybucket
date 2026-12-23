/**
 * MCP per-key rate limiting and API-key authentication on /mcp.
 *
 * Requires integrated credentials and a reachable API with MCP enabled
 * (Mcp__Enabled=true, typically http://localhost:11666/mcp).
 */
import { expect, test, type APIRequestContext } from "@playwright/test";
import {
  hasAdminCredentials,
  loginAsAdmin,
} from "./helpers/integratedCredentials";

const BFF_API_PREFIX = "/api/polybucket/api";
const apiBaseUrl =
  process.env.POLYBUCKET_API_URL?.replace(/\/$/, "") ?? "http://localhost:11666";
const mcpUrl = `${apiBaseUrl}/mcp`;

async function mcpEndpointReachable(request: APIRequestContext): Promise<boolean> {
  const response = await request.post(mcpUrl, {
    headers: {
      Accept: "application/json",
      "Content-Type": "application/json",
    },
    data: {
      jsonrpc: "2.0",
      id: 1,
      method: "initialize",
      params: {
        protocolVersion: "2024-11-05",
        capabilities: {},
        clientInfo: { name: "polybucket-e2e", version: "1.0.0" },
      },
    },
    failOnStatusCode: false,
  });

  return response.status() !== 404;
}

async function mcpInitialize(
  request: APIRequestContext,
  bearerToken?: string
): Promise<{ status: number; headers: Record<string, string> }> {
  const headers: Record<string, string> = {
    Accept: "application/json",
    "Content-Type": "application/json",
  };
  if (bearerToken) {
    headers.Authorization = bearerToken.startsWith("Bearer ")
      ? bearerToken
      : `Bearer ${bearerToken}`;
  }

  const response = await request.post(mcpUrl, {
    headers,
    data: {
      jsonrpc: "2.0",
      id: 1,
      method: "initialize",
      params: {
        protocolVersion: "2024-11-05",
        capabilities: {},
        clientInfo: { name: "polybucket-e2e", version: "1.0.0" },
      },
    },
    failOnStatusCode: false,
  });

  const headerMap: Record<string, string> = {};
  for (const [key, value] of Object.entries(response.headers())) {
    if (typeof value === "string") {
      headerMap[key.toLowerCase()] = value;
    }
  }

  return { status: response.status(), headers: headerMap };
}

test.describe("Integrated · MCP rate limit", { tag: "@integrated" }, () => {
  test("rejects unauthenticated initialize with Unauthorized", async ({ request }) => {
    test.skip(!(await mcpEndpointReachable(request)), "MCP endpoint is not available on the API");

    // Act
    const result = await mcpInitialize(request);

    // Assert
    expect(result.status).toBe(401);
  });

  test("accepts authenticated initialize with an API key", async ({ page, request }) => {
    test.skip(!hasAdminCredentials(), "Set E2E_ADMIN_EMAIL and E2E_ADMIN_PASSWORD");

    const loggedIn = await loginAsAdmin(page);
    test.skip(!loggedIn, "Admin login failed");
    test.skip(!(await mcpEndpointReachable(request)), "MCP endpoint is not available on the API");

    const createKey = await page.request.post(`${BFF_API_PREFIX}/api-keys`, {
      data: { name: "e2e-mcp-auth", scopes: ["catalog.read"] },
    });
    expect(createKey.ok()).toBeTruthy();
    const keyPayload = (await createKey.json()) as { bearerToken?: string };
    const bearer = keyPayload.bearerToken;
    expect(bearer).toBeTruthy();

    // Act
    const result = await mcpInitialize(request, bearer);

    // Assert
    expect(result.status).not.toBe(401);
  });

  test("returns 429 with Retry-After when hourly per-key limit is exceeded", async ({
    page,
    request,
  }) => {
    test.skip(!hasAdminCredentials(), "Set E2E_ADMIN_EMAIL and E2E_ADMIN_PASSWORD");

    const loggedIn = await loginAsAdmin(page);
    test.skip(!loggedIn, "Admin login failed");
    test.skip(!(await mcpEndpointReachable(request)), "MCP endpoint is not available on the API");

    const createKey = await page.request.post(`${BFF_API_PREFIX}/api-keys`, {
      data: {
        name: "e2e-rate-limit",
        scopes: ["catalog.read"],
        rateLimitPerHour: 1,
        rateLimitPerDay: 0,
      },
    });
    expect(createKey.ok()).toBeTruthy();
    const keyPayload = (await createKey.json()) as { bearerToken?: string };
    const bearer = keyPayload.bearerToken;
    expect(bearer).toBeTruthy();

    // Act
    const first = await mcpInitialize(request, bearer);
    const second = await mcpInitialize(request, bearer);

    // Assert
    expect(first.status).not.toBe(429);
    expect(second.status).toBe(429);
    const retryAfter = Number.parseInt(second.headers["retry-after"] ?? "", 10);
    expect(retryAfter).toBeGreaterThanOrEqualTo(1);
    expect(retryAfter).toBeLessThanOrEqualTo(3600);
  });
});