import { describe, it, expect } from "vitest";
import {
  safeExternalHref,
  safeImageSrc,
  safeInternalPath,
  safeNotificationHref,
} from "./safeUrl";

describe("safeExternalHref", () => {
  it("allows https URLs", () => {
    expect(safeExternalHref("https://example.com/path")).toBe(
      "https://example.com/path"
    );
  });

  it("rejects javascript URLs", () => {
    expect(safeExternalHref("javascript:alert(1)")).toBeNull();
  });

  it("rejects data URLs", () => {
    expect(safeExternalHref("data:text/html,hi")).toBeNull();
  });
});

describe("safeInternalPath", () => {
  it("allows root-relative paths", () => {
    expect(safeInternalPath("/models/1")).toBe("/models/1");
  });

  it("rejects protocol-relative paths", () => {
    expect(safeInternalPath("//evil.example/phish")).toBeNull();
  });

  it("rejects backslash paths", () => {
    expect(safeInternalPath("/path\\evil")).toBeNull();
  });
});

describe("safeImageSrc", () => {
  it("allows BFF-relative stream URLs used for model previews", () => {
    expect(
      safeImageSrc("/api/polybucket/api/files/stream/model/m1/photo.png", false)
    ).toBe("/api/polybucket/api/files/stream/model/m1/photo.png");
  });

  it("prefers https external URLs", () => {
    expect(safeImageSrc("https://cdn.example.com/a.png", false)).toBe(
      "https://cdn.example.com/a.png"
    );
  });
});

describe("safeNotificationHref", () => {
  it("allows internal notification paths", () => {
    expect(safeNotificationHref("/models/abc")).toBe("/models/abc");
  });

  it("rejects external URLs", () => {
    expect(safeNotificationHref("https://evil.example/")).toBeNull();
  });
});
