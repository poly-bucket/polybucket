import { afterEach, describe, expect, it } from "vitest";
import { AxiosError, type AxiosResponse } from "axios";
import {
  isEmailUnverifiedError,
  resolvePasswordResetLinkUrl,
  takeTokenFromUrl,
} from "./accountEmailService";

function axiosError(status: number, data: unknown): AxiosError {
  const response = {
    status,
    data,
    statusText: "",
    headers: {},
    config: { headers: {} },
  } as AxiosResponse;
  return new AxiosError("request failed", "ERR_BAD_REQUEST", undefined, {}, response);
}

describe("takeTokenFromUrl", () => {
  afterEach(() => {
    window.history.replaceState(window.history.state, "", "/");
  });

  it("reads the token once and removes it from the url", () => {
    // Arrange
    window.history.pushState({}, "", "/reset?token=abc&keep=1");

    // Act
    const first = takeTokenFromUrl();
    const second = takeTokenFromUrl();

    // Assert
    expect(first).toBe("abc");
    expect(second).toBeNull();
    expect(window.location.pathname).toBe("/reset");
    expect(window.location.search).toBe("?keep=1");
  });
});

describe("isEmailUnverifiedError", () => {
  it("matches a 403 whose code is email_unverified", () => {
    // Arrange
    const error = axiosError(403, { code: "email_unverified" });

    // Act
    const matched = isEmailUnverifiedError(error);

    // Assert
    expect(matched).toBe(true);
  });

  it("does not match a 403 with another code", () => {
    // Arrange
    const error = axiosError(403, { code: "forbidden" });

    // Act
    const matched = isEmailUnverifiedError(error);

    // Assert
    expect(matched).toBe(false);
  });

  it("does not match email_unverified on another status", () => {
    // Arrange
    const error = axiosError(401, { code: "email_unverified" });

    // Act
    const matched = isEmailUnverifiedError(error);

    // Assert
    expect(matched).toBe(false);
  });

  it("does not match a non-axios error", () => {
    // Arrange
    const error = new Error("email_unverified");

    // Act
    const matched = isEmailUnverifiedError(error);

    // Assert
    expect(matched).toBe(false);
  });
});

describe("resolvePasswordResetLinkUrl", () => {
  it("joins a relative reset path to the app origin", () => {
    // Arrange
    const link = {
      path: "/reset?token=abc",
      url: null,
      expiresAt: "2026-06-16T12:00:00.000Z",
    };

    // Act
    const url = resolvePasswordResetLinkUrl(link, "https://bench.example/");

    // Assert
    expect(url).toBe("https://bench.example/reset?token=abc");
  });

  it("keeps an absolute reset url", () => {
    // Arrange
    const link = {
      path: "/reset?token=abc",
      url: "https://bench.example/reset?token=abc",
      expiresAt: "2026-06-16T12:00:00.000Z",
    };

    // Act
    const url = resolvePasswordResetLinkUrl(link, "https://other.example");

    // Assert
    expect(url).toBe("https://bench.example/reset?token=abc");
  });

  it("rejects a protocol-relative reset url", () => {
    // Arrange
    const link = {
      path: "/reset?token=abc",
      url: "//evil.example/reset",
      expiresAt: "2026-06-16T12:00:00.000Z",
    };

    // Act
    const resolve = () => resolvePasswordResetLinkUrl(link, "https://bench.example");

    // Assert
    expect(resolve).toThrow("Invalid reset link");
  });

  it("rejects a protocol-relative reset path", () => {
    // Arrange
    const link = {
      path: "//evil.example/reset",
      url: null,
      expiresAt: "2026-06-16T12:00:00.000Z",
    };

    // Act
    const resolve = () => resolvePasswordResetLinkUrl(link, "https://bench.example");

    // Assert
    expect(resolve).toThrow("Invalid reset link");
  });
});
