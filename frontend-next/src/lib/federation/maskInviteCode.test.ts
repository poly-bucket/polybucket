import { describe, expect, it } from "vitest";
import { maskInviteCode } from "./maskInviteCode";

describe("maskInviteCode", () => {
  it("masks the middle of long codes while keeping the first and last four characters", () => {
    // Arrange
    const code = "abcd1234wxyz9876efgh";

    // Act
    const masked = maskInviteCode(code);

    // Assert
    expect(masked.startsWith("abcd")).toBe(true);
    expect(masked.endsWith("efgh")).toBe(true);
    expect(masked).toContain("•");
    expect(masked).not.toBe(code);
  });

  it("returns bullets for short codes", () => {
    // Act
    const masked = maskInviteCode("short");

    // Assert
    expect(masked).toBe("••••••••");
  });
});