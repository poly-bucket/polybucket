import { describe, expect, it } from "vitest";
import { getRegisterApiErrorMessage } from "./registrationService";

describe("getRegisterApiErrorMessage", () => {
  it("returns the server message for a 409", () => {
    // Arrange
    const error = { status: 409, message: "Email already registered" };

    // Act
    const message = getRegisterApiErrorMessage(error, "Registration failed");

    // Assert
    expect(message).toBe("Email already registered");
  });

  it("returns the fallback when the error has no message", () => {
    // Arrange
    const error = { status: 500 };

    // Act
    const message = getRegisterApiErrorMessage(error, "Registration failed");

    // Assert
    expect(message).toBe("Registration failed");
  });
});
