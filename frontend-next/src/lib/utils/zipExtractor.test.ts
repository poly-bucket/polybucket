import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import JSZip from "jszip";
import { extractZipFile } from "./zipExtractor";

async function zipFile(entries: Record<string, string>): Promise<File> {
  const zip = new JSZip();
  for (const [name, content] of Object.entries(entries)) {
    zip.file(name, content);
  }
  const buffer = await zip.generateAsync({ type: "arraybuffer" });
  return new File([buffer], "models.zip", { type: "application/zip" });
}

describe("extractZipFile", () => {
  beforeEach(() => {
    vi.stubGlobal("fetch", vi.fn().mockResolvedValue({ ok: true }));
  });

  afterEach(() => {
    vi.unstubAllGlobals();
  });

  it("returns the stl file from a zip", async () => {
    // Arrange
    const file = await zipFile({ "part.stl": "solid part" });

    // Act
    const result = await extractZipFile(file);

    // Assert
    expect(result.success).toBe(true);
    expect(result.files).toHaveLength(1);
    expect(result.files[0]?.name).toBe("part.stl");
    expect(result.files[0]?.type).toBe("application/octet-stream");
  });

  it("drops a path that escapes the archive", async () => {
    // Arrange
    const file = await zipFile({
      "part.stl": "solid part",
      "../secret.stl": "solid secret",
    });

    // Act
    const result = await extractZipFile(file);

    // Assert
    expect(result.success).toBe(true);
    expect(result.files.map((entry) => entry.name)).toEqual(["part.stl"]);
  });

  it("returns no files when every entry escapes the archive", async () => {
    // Arrange
    const file = await zipFile({ "../secret.stl": "solid secret" });

    // Act
    const result = await extractZipFile(file);

    // Assert
    expect(result.success).toBe(false);
    expect(result.files).toEqual([]);
  });
});
