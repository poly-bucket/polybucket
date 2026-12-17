// @vitest-environment node
import { describe, it, expect, vi, beforeEach, afterEach } from "vitest";
import { handleLoginBody, handleRegisterBody, handleStartImpersonation } from "./authOperations";
import { NextRequest } from "next/server";
import { clearEncryptionKeyCacheForTests } from "./sessionKey";

const mockPost = vi.fn();

vi.mock("./apiClient", () => ({
  apiPostJson: (...args: unknown[]) => mockPost(...args),
  apiGetJson: vi.fn().mockResolvedValue({ ok: false, status: 401, data: null }),
}));

vi.mock("./userProfile", () => ({
  profileFromAuthentication: () => ({
    id: "user-1",
    email: "new@test.com",
    username: "newuser",
    roles: ["User"],
  }),
  profileFromAccessToken: () => ({
    id: "user-1",
    email: "new@test.com",
    username: "newuser",
    roles: ["User"],
  }),
  toClientJson: (profile: { id: string }) => ({ user: profile }),
  rolesFromRoleString: (role?: string | null) => (role ? [role] : []),
  profileFromLoginResponse: () => null,
}));

describe("handleLoginBody", () => {
  beforeEach(() => {
    mockPost.mockReset();
  });

  it("returns login failed when the auth api cannot be reached", async () => {
    // Arrange
    mockPost.mockRejectedValue(new Error("fetch failed"));

    // Act
    const outcome = await handleLoginBody({
      emailOrUsername: "invalid@test.com",
      password: "wrongpassword",
    });

    // Assert
    expect(outcome.kind).toBe("error");
    if (outcome.kind !== "error") {
      return;
    }
    expect(outcome.response.status).toBe(503);
    const body = (await outcome.response.json()) as { message?: string };
    expect(body.message).toBe("Login failed");
  });
});

describe("handleRegisterBody", () => {
  const previousSecret = process.env.SESSION_SECRET;

  beforeEach(() => {
    process.env.SESSION_SECRET = "test-session-secret-at-least-32-chars";
    clearEncryptionKeyCacheForTests();
    mockPost.mockReset();
  });

  afterEach(() => {
    process.env.SESSION_SECRET = previousSecret;
    clearEncryptionKeyCacheForTests();
  });

  it("returns verification outcome without setting a session cookie when verification is required", async () => {
    // Arrange
    mockPost.mockResolvedValue({
      ok: true,
      status: 200,
      data: { requiresEmailVerification: true, authentication: null },
      text: "{}",
    });

    // Act
    const outcome = await handleRegisterBody({
      email: "new@test.com",
      username: "newuser",
      password: "Password123!",
      confirmPassword: "Password123!",
    });

    // Assert
    expect(outcome.kind).toBe("verification");
    expect(outcome.response.headers.get("set-cookie")).toBeNull();
    const json = await outcome.response.json();
    expect(json.requiresEmailVerification).toBe(true);
  });

  it("seals a session cookie and omits tokens from JSON when registration returns tokens", async () => {
    // Arrange
    mockPost.mockResolvedValue({
      ok: true,
      status: 200,
      data: {
        requiresEmailVerification: false,
        authentication: {
          accessToken: "access-token-value",
          refreshToken: "refresh-token-value",
          refreshTokenExpiresAt: new Date(Date.now() + 86400000).toISOString(),
        },
      },
      text: "{}",
    });

    // Act
    const outcome = await handleRegisterBody({
      email: "new@test.com",
      username: "newuser",
      password: "Password123!",
      confirmPassword: "Password123!",
    });

    // Assert
    expect(outcome.kind).toBe("success");
    expect(outcome.response.headers.get("set-cookie")).toContain("polybucket-session");
    const json = await outcome.response.json();
    expect(json.user?.id).toBe("user-1");
    expect(JSON.stringify(json)).not.toContain("access-token-value");
  });

  it("seals an access-only session when registration returns no refresh token", async () => {
    // Arrange
    const accessToken = "eyJhbGciOiJIUzI1NiJ9.eyJleHAiOjk5OTk5OTk5OTl9.signature";
    mockPost.mockResolvedValue({
      ok: true,
      status: 200,
      data: {
        requiresEmailVerification: false,
        authentication: {
          accessToken,
          refreshToken: "",
        },
      },
      text: "{}",
    });

    // Act
    const outcome = await handleRegisterBody({
      email: "new@test.com",
      username: "newuser",
      password: "Password123!",
      confirmPassword: "Password123!",
    });

    // Assert
    expect(outcome.kind).toBe("success");
    expect(outcome.response.headers.get("set-cookie")).toContain("polybucket-session");
  });
});

describe("handleStartImpersonation", () => {
  const previousFlag = process.env.IMPERSONATION_ENABLED;

  beforeEach(() => {
    mockPost.mockReset();
    process.env.IMPERSONATION_ENABLED = "false";
  });

  afterEach(() => {
    if (previousFlag === undefined) {
      delete process.env.IMPERSONATION_ENABLED;
    } else {
      process.env.IMPERSONATION_ENABLED = previousFlag;
    }
  });

  it("returns not found when the Next.js app setting is off", async () => {
    // Arrange
    process.env.IMPERSONATION_ENABLED = "false";
    const request = new NextRequest("http://localhost/api/auth/impersonation", {
      method: "POST",
    });

    // Act
    const response = await handleStartImpersonation(request, "user-1");

    // Assert
    expect(response.status).toBe(404);
    expect(mockPost).not.toHaveBeenCalled();
    const body = (await response.json()) as { message?: string };
    expect(body.message).toBe("Impersonation is disabled.");
  });
});
