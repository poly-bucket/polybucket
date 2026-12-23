/**
 * MCP HTTP fallback: agents use the same API key on model create and ZIP download routes.
 *
 * Requires integrated credentials, MCP enabled on the API, and E2E_ADMIN_* for key creation.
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

function apiKeyHeader(bearer: string): Record<string, string> {
  const token = bearer.startsWith("Bearer ") ? bearer.slice("Bearer ".length).trim() : bearer.trim();
  return { "X-API-Key": token };
}

test.describe("Integrated · MCP HTTP API key fallback", { tag: "@integrated" }, () => {
  test("upload_model guidance works over POST /api/models with the same API key", async ({ page, request }) => {
    test.skip(!hasAdminCredentials(), "Set E2E_ADMIN_EMAIL and E2E_ADMIN_PASSWORD");

    // Arrange
    const loggedIn = await loginAsAdmin(page);
    test.skip(!loggedIn, "Admin login failed");
    test.skip(!(await mcpEndpointReachable(request)), "MCP endpoint is not available on the API");

    const createKey = await page.request.post(`${BFF_API_PREFIX}/api-keys`, {
      data: { name: "e2e-http-fallback", scopes: ["models.download", "models.write"] },
    });
    expect(createKey.ok()).toBeTruthy();
    const keyPayload = (await createKey.json()) as { bearerToken?: string };
    const bearer = keyPayload.bearerToken;
    expect(bearer).toBeTruthy();

    const uploadTool = await mcpToolsCall(request, bearer!, "upload_model", {
      name: `e2e-mcp-http-${Date.now()}`,
      description: "MCP HTTP fallback E2E",
    });
    expect(uploadTool.status).toBeLessThan(400);
    expect(uploadTool.bodyText).toContain("/api/models");
    expect(uploadTool.bodyText).toContain("same API key");

    const stlBody =
      "solid e2e\ntriangle\n  facet normal 0 0 1\n    outer loop\n      vertex 0 0 0\n      vertex 1 0 0\n      vertex 0 1 0\n    endloop\n  endfacet\nendsolid e2e\n";

    // Act
    const uploadResponse = await request.post(`${apiBaseUrl}/api/models`, {
      headers: apiKeyHeader(bearer!),
      multipart: {
        name: `e2e-mcp-http-${Date.now()}`,
        description: "via API key",
        license: "CCBy4",
        files: {
          name: "e2e.stl",
          mimeType: "application/octet-stream",
          buffer: Buffer.from(stlBody, "utf8"),
        },
      },
      failOnStatusCode: false,
    });

    // Assert
    expect(uploadResponse.status(), await uploadResponse.text()).toBeGreaterThanOrEqual(200);
    expect(uploadResponse.status()).toBeLessThan(300);
  });

  test("download_model ZIP guidance accepts GET /api/models/{id}/download with the same API key", async ({
    page,
    request,
  }) => {
    test.skip(!hasAdminCredentials(), "Set E2E_ADMIN_EMAIL and E2E_ADMIN_PASSWORD");

    // Arrange
    const loggedIn = await loginAsAdmin(page);
    test.skip(!loggedIn, "Admin login failed");
    test.skip(!(await mcpEndpointReachable(request)), "MCP endpoint is not available on the API");

    const createKey = await page.request.post(`${BFF_API_PREFIX}/api-keys`, {
      data: { name: "e2e-http-dl", scopes: ["models.download", "models.write"] },
    });
    expect(createKey.ok()).toBeTruthy();
    const keyPayload = (await createKey.json()) as { bearerToken?: string };
    const bearer = keyPayload.bearerToken;
    expect(bearer).toBeTruthy();

    const modelName = `e2e-zip-${Date.now()}`;
    const uploadResponse = await request.post(`${apiBaseUrl}/api/models`, {
      headers: apiKeyHeader(bearer!),
      multipart: {
        name: modelName,
        license: "CCBy4",
        Files: [
          {
            name: "one.stl",
            mimeType: "application/octet-stream",
            buffer: Buffer.from("solid one\nendsolid one\n", "utf8"),
          },
          {
            name: "two.stl",
            mimeType: "application/octet-stream",
            buffer: Buffer.from("solid two\nendsolid two\n", "utf8"),
          },
        ],
      },
      failOnStatusCode: false,
    });
    expect(uploadResponse.ok(), await uploadResponse.text()).toBeTruthy();
    const created = (await uploadResponse.json()) as { model?: { id?: string } };
    const modelId = created.model?.id;
    expect(modelId).toBeTruthy();

    const downloadTool = await mcpToolsCall(request, bearer!, "download_model", {
      modelId,
    });
    expect(downloadTool.status).toBeLessThan(400);
    expect(downloadTool.bodyText).toContain("/download");
    expect(downloadTool.bodyText).toContain("same API key");
    expect(downloadTool.bodyText).toContain("multiFile");

    // Act
    const downloadResponse = await request.get(`${apiBaseUrl}/api/models/${modelId}/download`, {
      headers: apiKeyHeader(bearer!),
      failOnStatusCode: false,
    });

    // Assert
    expect(downloadResponse.status(), await downloadResponse.text()).not.toBe(401);
    expect(downloadResponse.status()).not.toBe(403);
    expect(downloadResponse.ok()).toBeTruthy();
  });
});