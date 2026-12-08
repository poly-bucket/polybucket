import { describe, expect, it, vi, beforeEach, afterEach } from "vitest";
import { NextRequest } from "next/server";
import { proxyFederationPeerPost } from "./federationPeerProxy";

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