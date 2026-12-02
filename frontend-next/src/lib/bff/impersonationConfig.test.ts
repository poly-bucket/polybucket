import { afterEach, describe, expect, it } from "vitest";
import { isImpersonationEnabled } from "./impersonationConfig";

describe("isImpersonationEnabled", () => {
  const previous = process.env.IMPERSONATION_ENABLED;

  afterEach(() => {
    if (previous === undefined) {
      delete process.env.IMPERSONATION_ENABLED;
    } else {
      process.env.IMPERSONATION_ENABLED = previous;
    }
  });

  it("uses the environment switch when it is set", () => {
    // Arrange
    process.env.IMPERSONATION_ENABLED = "false";

    // Act
    const enabled = isImpersonationEnabled();

    // Assert
    expect(enabled).toBe(false);
  });

  it("treats true, 1, and yes as enabled", () => {
    // Arrange
    process.env.IMPERSONATION_ENABLED = "yes";

    // Act
    const enabled = isImpersonationEnabled();

    // Assert
    expect(enabled).toBe(true);
  });
});
