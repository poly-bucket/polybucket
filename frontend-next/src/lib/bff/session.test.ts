// @vitest-environment node
import { describe, it, expect, beforeEach, afterEach } from "vitest";
import { sealSession, unsealSession } from "./session";
import { clearEncryptionKeyCacheForTests } from "./sessionKey";

describe("sealed session", () => {
  const previousSecret = process.env.SESSION_SECRET;

  beforeEach(() => {
    process.env.SESSION_SECRET = "test-session-secret-at-least-32-chars";
    clearEncryptionKeyCacheForTests();
  });

  afterEach(() => {
    process.env.SESSION_SECRET = previousSecret;
    clearEncryptionKeyCacheForTests();
  });

  it("seals and unseals a payload with roles", async () => {
    const payload = {
      refreshToken: "refresh",
      accessToken: "access",
      accessExp: Date.now() + 60_000,
      roles: ["Admin"],
    };
    const sealed = await sealSession(payload, 3600);
    const opened = await unsealSession(sealed);
    expect(opened?.refreshToken).toBe("refresh");
    expect(opened?.accessToken).toBe("access");
    expect(opened?.accessExp).toBe(payload.accessExp);
    expect(opened?.roles).toEqual(["Admin"]);
  });

  it("seals and unseals the administrator who is viewing another user", async () => {
    // Arrange
    const payload = {
      refreshToken: "admin-refresh",
      accessToken: "viewed-access",
      accessExp: Date.now() + 60_000,
      roles: ["User"],
      refreshExp: Date.now() + 86_400_000,
      actorTargetUserId: "user-1",
      actorAdminUserId: "admin-1",
      actorAdminRoles: ["Admin"],
    };

    // Act
    const sealed = await sealSession(payload, 3600);
    const opened = await unsealSession(sealed);

    // Assert
    expect(opened?.accessToken).toBe("viewed-access");
    expect(opened?.refreshToken).toBe("admin-refresh");
    expect(opened?.actorTargetUserId).toBe("user-1");
    expect(opened?.actorAdminUserId).toBe("admin-1");
    expect(opened?.actorAdminRoles).toEqual(["Admin"]);
    expect(opened?.roles).toEqual(["User"]);
  });

  it("seals and unseals a payload with an empty refresh token", async () => {
    const payload = {
      refreshToken: "",
      accessToken: "access",
      accessExp: Date.now() + 60_000,
      roles: ["User"],
    };
    const sealed = await sealSession(payload, 3600);
    const opened = await unsealSession(sealed);
    expect(opened?.refreshToken).toBe("");
    expect(opened?.accessToken).toBe("access");
  });
});
