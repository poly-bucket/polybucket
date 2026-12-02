import { describe, expect, it } from "vitest";
import { extractUserFromJWT } from "./jwtUtils";

function token(payload: Record<string, unknown>): string {
  const body = btoa(JSON.stringify(payload))
    .replace(/\+/g, "-")
    .replace(/\//g, "_")
    .replace(/=+$/, "");
  return `header.${body}.signature`;
}

describe("extractUserFromJWT", () => {
  it("returns every role when the role claim is an array", () => {
    const decoded = extractUserFromJWT(
      token({
        sub: "user-1",
        email: "maker@example.com",
        name: "maker",
        role: ["User", "Moderator"],
        email_verified: "true",
        exp: 4_000_000_000,
      })
    );

    expect(decoded?.roles).toEqual(["User", "Moderator"]);
    expect(decoded?.role).toBe("User");
  });

  it("keeps the impersonator separate from the viewed user", () => {
    // Arrange
    const accessToken = token({
      sub: "user-1",
      email: "maker@example.com",
      name: "maker",
      role: "User",
      email_verified: "true",
      exp: 4_000_000_000,
      impersonator_sub: "admin-1",
      impersonator_name: "root",
    });

    // Act
    const decoded = extractUserFromJWT(accessToken);

    // Assert
    expect(decoded?.id).toBe("user-1");
    expect(decoded?.impersonatorId).toBe("admin-1");
    expect(decoded?.impersonatorUsername).toBe("root");
  });
});
