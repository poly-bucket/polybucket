import { describe, it, expect } from "vitest";
import {
  admitUploadFiles,
  isFileTypeAllowed,
  partitionUploadFilesByAllowance,
  type FileTypeSettingsData,
} from "./fileTypeSettingsService";

const stlType: FileTypeSettingsData = {
  fileExtension: ".stl",
  enabled: true,
  maxFileSizeBytes: 100 * 1024 * 1024,
  category: "3D",
};

function file(name: string, size = 100): File {
  return new File([new Uint8Array(size)], name);
}

describe("partitionUploadFilesByAllowance", () => {
  it("keeps allowed files and lists rejected names", () => {
    const { allowed, rejected } = partitionUploadFilesByAllowance(
      [stlType],
      [file("part.stl"), file("drawing.dxf"), file("readme.txt")]
    );

    expect(allowed.map((f) => f.name)).toEqual(["part.stl"]);
    expect(rejected).toEqual(["drawing.dxf", "readme.txt"]);
  });
});

describe("admitUploadFiles", () => {
  it("accepts files up to the site cap and names the skipped count", () => {
    // Arrange
    const incoming = [file("a.stl"), file("b.stl"), file("c.stl")];

    // Act
    const result = admitUploadFiles({
      currentNames: [],
      incoming,
      fileTypes: [stlType],
      siteMaxFiles: 2,
    });

    // Assert
    expect(result.accepted.map((item) => item.name)).toEqual(["a.stl", "b.stl"]);
    expect(result.message).toContain("Maximum of 2 files allowed.");
    expect(result.message).toContain("1 file(s) were not added.");
  });

  it("skips an extension that is already at its type limit and keeps the other extension", () => {
    // Arrange
    const stlLimited: FileTypeSettingsData = { ...stlType, maxPerUpload: 1 };
    const threeMf: FileTypeSettingsData = {
      fileExtension: ".3mf",
      enabled: true,
      maxPerUpload: 2,
      category: "3D",
    };

    // Act
    const result = admitUploadFiles({
      currentNames: ["queued.stl"],
      incoming: [file("another.stl"), file("box.3mf")],
      fileTypes: [stlLimited, threeMf],
      siteMaxFiles: 5,
    });

    // Assert
    expect(result.accepted.map((item) => item.name)).toEqual(["box.3mf"]);
    expect(result.message).toContain(".stl");
  });

  it("accepts a file with no dot under the empty extension", () => {
    // Arrange
    const incoming = [file("readme")];

    // Act
    const result = admitUploadFiles({
      currentNames: [],
      incoming,
      fileTypes: [stlType],
      siteMaxFiles: 5,
    });

    // Assert
    expect(result.accepted.map((item) => item.name)).toEqual(["readme"]);
    expect(result.message).toBeNull();
  });
});

describe("isFileTypeAllowed", () => {
  it("rejects a disabled extension", () => {
    // Arrange
    const disabled: FileTypeSettingsData = { ...stlType, enabled: false };

    // Act
    const allowed = isFileTypeAllowed([disabled], file("part.stl"));

    // Assert
    expect(allowed).toBe(false);
  });

  it("rejects a file larger than the type limit and smaller than the site limit", () => {
    // Arrange
    const typeLimit = 1000;
    const siteLimit = 5000;
    const oversized = file("part.stl", typeLimit + 1);
    const limited: FileTypeSettingsData = { ...stlType, maxFileSizeBytes: typeLimit };

    // Act
    const allowed = isFileTypeAllowed([limited], oversized, siteLimit);

    // Assert
    expect(oversized.size).toBeGreaterThan(typeLimit);
    expect(oversized.size).toBeLessThan(siteLimit);
    expect(allowed).toBe(false);
  });
});