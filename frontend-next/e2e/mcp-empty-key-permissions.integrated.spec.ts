/**
 * MCP API-key authorization after policy ceiling shrink.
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

const adminCeilingWithoutModelsWrite = {
  creationAudience: "allUsers",
  ceilings: {
    User: { maxAuthLevel: "read", scopes: ["catalog.read", "models.download"] },
    Moderator: {
      maxAuthLevel: "write",
      scopes: ["catalog.read", "models.download", "account.read", "comments.write"],
    },
    Admin: {
      maxAuthLevel: "admin",
      scopes: ["catalog.read", "models.download", "account.read", "comments.write"],
    },
  },
};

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

async function mcpToolsCall(
  request: APIRequestContext,
  bearerToken: string,
  toolName: string,
  args: Record<string, unknown>
): Promise<{ status: number; bodyText: string }> {
  const response = await request.post(mcpUrl, {
    headers: {
      Authorization: bearerToken.startsWith("Bearer ") ? bearerToken : `Bearer ${bearerToken}`,
      Accept: "application/json",
      "Content-Type": "application/json",
    },
    data: {
      jsonrpc: "2.0",
      id: 2,
      method: "tools/call",
      params: {
        name: toolName,
        arguments: args,
      },
    },
    failOnStatusCode: false,
  });

  return { status: response.status(), bodyText: await response.text() };
}

test.describe("Integrated · MCP empty API-key grants", { tag: "@integrated" }, () => {
  test("denies upload_model after Admin ceiling removes models.write", async ({ page, request }) => {
    test.skip(!hasAdminCredentials(), "Set E2E_ADMIN_EMAIL and E2E_ADMIN_PASSWORD");

    // Arrange
    const loggedIn = await loginAsAdmin(page);
    test.skip(!loggedIn, "Admin login failed");

    test.skip(!(await mcpEndpointReachable(request)), "MCP endpoint is not available on the API");

    const createKey = await page.request.post(`${BFF_API_PREFIX}/api-keys`, {
      data: { name: "e2e-write-agent", scopes: ["models.write"] },
    });
    expect(createKey.ok()).toBeTruthy();
    const keyPayload = (await createKey.json()) as { bearerToken?: string };
    const bearer = keyPayload.bearerToken;
    expect(bearer).toBeTruthy();

    const tighten = await page.request.put(`${BFF_API_PREFIX}/system-settings/api-keys`, {
      data: adminCeilingWithoutModelsWrite,
    });
    expect(tighten.ok()).toBeTruthy();

    // Act
    const call = await mcpToolsCall(request, bearer!, "upload_model", { name: "e2e-model" });

    // Assert
    expect(call.status).toBeGreaterThanOrEqual(400);
  });
});