import { describe, expect, it } from "vitest";
import { canImpersonateListedUser } from "./impersonation";

describe("canImpersonateListedUser", () => {
  it("allows a user who has no admin role", () => {
    // Arrange
    const roleName = "User";
    const roleNames = ["User", "Moderator"];

    // Act
    const allowed = canImpersonateListedUser(roleName, roleNames);

    // Assert
    expect(allowed).toBe(true);
  });

  it("blocks a user whose extra role is Admin", () => {
    // Arrange
    const roleName = "User";
    const roleNames = ["User", "Admin"];

    // Act
    const allowed = canImpersonateListedUser(roleName, roleNames);

    // Assert
    expect(allowed).toBe(false);
  });
});
