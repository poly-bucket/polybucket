import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { NextRequest } from "next/server";
import { POST } from "./route";

describe("POST /federation/token/renew", () => {
  const fetchMock = vi.fn();

  beforeEach(() => {
    fetchMock.mockReset();
    vi.stubGlobal("fetch", fetchMock);
    process.env.POLYBUCKET_API_URL = "http://api:11666";
  });

  afterEach(() => {
    vi.unstubAllGlobals();
  });

  it("proxies the renew call to the private API token renew endpoint", async () => {
    // Arrange
    fetchMock.mockResolvedValue(
      new Response(JSON.stringify({ status: "accepted" }), {
        status: 200,
        headers: { "content-type": "application/json" },
      })
    );
    const request = new NextRequest("http://localhost/federation/token/renew", {
      method: "POST",
      body: JSON.stringify({ token: "new-peer-jwt" }),
      headers: {
        "content-type": "application/json",
        authorization: "Bearer peer-jwt-token",
      },
    });

    // Act
    const response = await POST(request);

    // Assert
    expect(response.status).toBe(200);
    expect(fetchMock).toHaveBeenCalledTimes(1);
    expect(fetchMock.mock.calls[0][0]).toBe("http://api:11666/api/federation/token/renew");
    const passedHeaders = fetchMock.mock.calls[0][1].headers as Headers;
    expect(passedHeaders.get("authorization")).toBe("Bearer peer-jwt-token");
  });

  it("returns the upstream Unauthorized status when the peer token is rejected", async () => {
    // Arrange
    fetchMock.mockResolvedValue(
      new Response("Valid federation token required", {
        status: 401,
        headers: { "content-type": "text/plain" },
      })
    );
    const request = new NextRequest("http://localhost/federation/token/renew", {
      method: "POST",
      body: JSON.stringify({ token: "new-peer-jwt" }),
      headers: { "content-type": "application/json" },
    });

    // Act
    const response = await POST(request);

    // Assert
    expect(response.status).toBe(401);
    expect(await response.text()).toBe("Valid federation token required");
  });
});
