import { describe, expect, it } from "vitest";
import { profileFromAccessToken } from "./userProfile";

function token(payload: Record<string, unknown>): string {
  const body = btoa(JSON.stringify(payload))
    .replace(/\+/g, "-")
    .replace(/\//g, "_")
    .replace(/=+$/, "");
  return `header.${body}.signature`;
}

describe("profileFromAccessToken", () => {
  it("keeps every role from a token whose role claim is an array", () => {
    const profile = profileFromAccessToken(
      token({
        sub: "user-1",
        email: "maker@example.com",
        name: "maker",
        role: ["User", "Moderator"],
        email_verified: "true",
        exp: 4_000_000_000,
      })
    );

    expect(profile?.roles).toEqual(["User", "Moderator"]);
  });

  it("copies the impersonator claims onto the profile", () => {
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
    const profile = profileFromAccessToken(accessToken);

    // Assert
    expect(profile?.id).toBe("user-1");
    expect(profile?.impersonatorId).toBe("admin-1");
    expect(profile?.impersonatorUsername).toBe("root");
  });
});
