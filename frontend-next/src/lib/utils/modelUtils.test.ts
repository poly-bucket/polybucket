import { describe, it, expect } from "vitest";
import { isImageUrl, resolveModelThumbnailSrc } from "./modelUtils";

describe("isImageUrl", () => {
  it("returns true for image extensions", () => {
    expect(isImageUrl("https://example.com/preview.png")).toBe(true);
    expect(isImageUrl("https://example.com/photo.JPG")).toBe(true);
    expect(isImageUrl("https://example.com/image.webp")).toBe(true);
  });

  it("returns true for image URLs with presigned query strings", () => {
    expect(
      isImageUrl(
        "http://localhost:9000/bucket/models/x/preview.png?X-Amz-Algorithm=AWS4-HMAC-SHA256&X-Amz-Signature=abc"
      )
    ).toBe(true);
  });

  it("returns false for 3D mesh files", () => {
    expect(isImageUrl("http://localhost:9000/bucket/models/x/part.stl")).toBe(
      false
    );
    expect(
      isImageUrl(
        "http://localhost:9000/bucket/models/x/part.stl?X-Amz-Signature=abc"
      )
    ).toBe(false);
  });

  it("returns false for non-http URLs with image extensions", () => {
    expect(isImageUrl("javascript:alert(1).png")).toBe(false);
    expect(isImageUrl("/preview.png")).toBe(false);
  });

  it("returns false for empty or missing values", () => {
    expect(isImageUrl(undefined)).toBe(false);
    expect(isImageUrl(null)).toBe(false);
    expect(isImageUrl("")).toBe(false);
  });
});

describe("resolveModelThumbnailSrc", () => {
  it("returns an absolute image URL unchanged", () => {
    // Arrange
    const url = "https://example.com/preview.png";

    // Act
    const src = resolveModelThumbnailSrc(url);

    // Assert
    expect(src).toBe(url);
  });

  it("prefixes a stable cover path with the API base", () => {
    // Arrange
    const url = "/api/models/aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee/thumbnail/cover.png";

    // Act
    const src = resolveModelThumbnailSrc(url);

    // Assert
    expect(src).toBe(`/api/polybucket${url}`);
  });

  it("returns undefined for a storage object key", () => {
    // Arrange
    const url = "models/a/cover.png";

    // Act
    const src = resolveModelThumbnailSrc(url);

    // Assert
    expect(src).toBeUndefined();
  });
});
