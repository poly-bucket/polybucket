import { describe, expect, it, vi, beforeEach, afterEach } from "vitest";
import { NextRequest } from "next/server";
import {
  proxyFederationPeerGet,
  proxyFederationPeerPost,
} from "./federationPeerProxy";

describe("proxyFederationPeerPost", () => {
  const fetchMock = vi.fn();

  beforeEach(() => {
    fetchMock.mockReset();
    vi.stubGlobal("fetch", fetchMock);
    process.env.POLYBUCKET_API_URL = "http://api:11666";
  });

  afterEach(() => {
    vi.unstubAllGlobals();
  });

  it("forwards allowed handshake initiate requests to the private API", async () => {
    // Arrange
    fetchMock.mockResolvedValue(
      new Response(JSON.stringify({ status: "Accepted" }), {
        status: 200,
        headers: { "content-type": "application/json" },
      })
    );
    const request = new NextRequest("http://localhost/federation/handshake/initiate", {
      method: "POST",
      body: JSON.stringify({ initiatorUrl: "https://a.example.com" }),
      headers: { "content-type": "application/json" },
    });

    // Act
    const response = await proxyFederationPeerPost(request, "federation/handshake/initiate");

    // Assert
    expect(response.status).toBe(200);
    expect(fetchMock).toHaveBeenCalledWith(
      "http://api:11666/api/federation/handshake/initiate",
      expect.objectContaining({ method: "POST" })
    );
  });

  it("forwards token renew requests with the body and Authorization header", async () => {
    // Arrange
    fetchMock.mockResolvedValue(
      new Response(JSON.stringify({ status: "accepted" }), {
        status: 200,
        headers: { "content-type": "application/json" },
      })
    );
    const body = JSON.stringify({ token: "new-peer-jwt", tokenExpiry: "2027-03-01T00:00:00Z" });
    const request = new NextRequest("http://localhost/federation/token/renew", {
      method: "POST",
      body,
      headers: {
        "content-type": "application/json",
        authorization: "Bearer peer-jwt-token",
      },
    });

    // Act
    const response = await proxyFederationPeerPost(request, "federation/token/renew");

    // Assert
    expect(response.status).toBe(200);
    expect(await response.json()).toEqual({ status: "accepted" });
    expect(fetchMock).toHaveBeenCalledWith(
      "http://api:11666/api/federation/token/renew",
      expect.objectContaining({ method: "POST" })
    );
    const init = fetchMock.mock.calls[0][1];
    const passedHeaders = init.headers as Headers;
    expect(passedHeaders.get("authorization")).toBe("Bearer peer-jwt-token");
    expect(passedHeaders.get("content-type")).toBe("application/json");
    expect((init.body as ArrayBuffer).byteLength).toBe(new TextEncoder().encode(body).byteLength);
  });

  it.each([400, 401, 404])("passes the upstream %i status of token renew to the caller", async (status) => {
    // Arrange
    fetchMock.mockResolvedValue(
      new Response("upstream message", {
        status,
        headers: { "content-type": "text/plain" },
      })
    );
    const request = new NextRequest("http://localhost/federation/token/renew", {
      method: "POST",
      body: JSON.stringify({ token: "new-peer-jwt" }),
      headers: { "content-type": "application/json" },
    });

    // Act
    const response = await proxyFederationPeerPost(request, "federation/token/renew");

    // Assert
    expect(response.status).toBe(status);
    expect(await response.text()).toBe("upstream message");
  });

  it("rejects token renew over GET because the path is POST only", async () => {
    // Arrange
    const request = new NextRequest("http://localhost/federation/token/renew", { method: "GET" });

    // Act
    const response = await proxyFederationPeerGet(request, "federation/token/renew");

    // Assert
    expect(response.status).toBe(404);
    expect(fetchMock).not.toHaveBeenCalled();
  });

  it("rejects paths outside the allowlist", async () => {
    // Arrange
    const request = new NextRequest("http://localhost/federation/catalog", { method: "POST" });

    // Act
    const response = await proxyFederationPeerPost(request, "federation/catalog");

    // Assert
    expect(response.status).toBe(404);
    expect(fetchMock).not.toHaveBeenCalled();
  });
});

describe("proxyFederationPeerGet", () => {
  const fetchMock = vi.fn();

  beforeEach(() => {
    fetchMock.mockReset();
    vi.stubGlobal("fetch", fetchMock);
    process.env.POLYBUCKET_API_URL = "http://api:11666";
  });

  afterEach(() => {
    vi.unstubAllGlobals();
  });

  it("forwards catalog GET requests with query parameters and Authorization header", async () => {
    // Arrange
    fetchMock.mockResolvedValue(
      new Response(JSON.stringify({ totalModels: 1, models: [] }), {
        status: 200,
        headers: {
          "content-type": "application/json",
          "x-total-count": "1",
          "x-page": "2",
        },
      })
    );
    const request = new NextRequest(
      "http://localhost/federation/catalog?page=2&pageSize=25",
      {
        method: "GET",
        headers: { authorization: "Bearer peer-jwt-token" },
      }
    );

    // Act
    const response = await proxyFederationPeerGet(request, "federation/catalog");

    // Assert
    expect(response.status).toBe(200);
    expect(response.headers.get("x-total-count")).toBe("1");
    expect(fetchMock).toHaveBeenCalledWith(
      "http://api:11666/api/federation/catalog?page=2&pageSize=25",
      expect.objectContaining({
        method: "GET",
        headers: expect.any(Headers),
      })
    );
    const passedHeaders = fetchMock.mock.calls[0][1].headers as Headers;
    expect(passedHeaders.get("authorization")).toBe("Bearer peer-jwt-token");
  });

  it("forwards catalog model file downloads matching UUID paths", async () => {
    // Arrange
    const modelId = "11111111-1111-1111-1111-111111111111";
    const fileId = "22222222-2222-2222-2222-222222222222";
    const publicPath = `federation/catalog/models/${modelId}/files/${fileId}`;
    fetchMock.mockResolvedValue(
      new Response(new Uint8Array([1, 2, 3]), {
        status: 200,
        headers: {
          "content-type": "model/stl",
          "content-disposition": 'attachment; filename="part.stl"',
        },
      })
    );
    const request = new NextRequest(`http://localhost/${publicPath}`, {
      method: "GET",
      headers: { authorization: "Bearer peer-jwt-token" },
    });

    // Act
    const response = await proxyFederationPeerGet(request, publicPath);

    // Assert
    expect(response.status).toBe(200);
    expect(response.headers.get("content-type")).toBe("model/stl");
    expect(fetchMock).toHaveBeenCalledWith(
      `http://api:11666/api/${publicPath}`,
      expect.objectContaining({ method: "GET" })
    );
  });

  it("forwards single catalog model requests matching a UUID path", async () => {
    // Arrange
    const modelId = "11111111-1111-1111-1111-111111111111";
    const publicPath = `federation/catalog/models/${modelId}`;
    fetchMock.mockResolvedValue(
      new Response(JSON.stringify({ id: modelId, name: "Gear" }), {
        status: 200,
        headers: { "content-type": "application/json" },
      })
    );
    const request = new NextRequest(`http://localhost/${publicPath}`, {
      method: "GET",
      headers: { authorization: "Bearer peer-jwt-token" },
    });

    // Act
    const response = await proxyFederationPeerGet(request, publicPath);

    // Assert
    expect(response.status).toBe(200);
    expect(await response.json()).toEqual({ id: modelId, name: "Gear" });
    expect(fetchMock).toHaveBeenCalledWith(
      `http://api:11666/api/${publicPath}`,
      expect.objectContaining({ method: "GET" })
    );
    const passedHeaders = fetchMock.mock.calls[0][1].headers as Headers;
    expect(passedHeaders.get("authorization")).toBe("Bearer peer-jwt-token");
  });

  it("passes the upstream 404 of a single catalog model to the caller", async () => {
    // Arrange
    const publicPath = "federation/catalog/models/11111111-1111-1111-1111-111111111111";
    fetchMock.mockResolvedValue(
      new Response("Model not found", {
        status: 404,
        headers: { "content-type": "text/plain" },
      })
    );
    const request = new NextRequest(`http://localhost/${publicPath}`, { method: "GET" });

    // Act
    const response = await proxyFederationPeerGet(request, publicPath);

    // Assert
    expect(response.status).toBe(404);
    expect(await response.text()).toBe("Model not found");
  });

  it("rejects catalog model paths whose id is not a UUID", async () => {
    // Arrange
    const publicPath = "federation/catalog/models/not-a-guid";
    const request = new NextRequest(`http://localhost/${publicPath}`, { method: "GET" });

    // Act
    const response = await proxyFederationPeerGet(request, publicPath);

    // Assert
    expect(response.status).toBe(404);
    expect(fetchMock).not.toHaveBeenCalled();
  });

  it("rejects GET paths outside the catalog allowlist", async () => {
    // Arrange
    const request = new NextRequest("http://localhost/federation/instances", {
      method: "GET",
    });

    // Act
    const response = await proxyFederationPeerGet(request, "federation/instances");

    // Assert
    expect(response.status).toBe(404);
    expect(fetchMock).not.toHaveBeenCalled();
  });
});
