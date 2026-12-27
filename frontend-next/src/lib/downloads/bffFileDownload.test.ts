import { describe, it, expect, vi, beforeEach, afterEach } from "vitest";
import {
  BffFileDownloadError,
  downloadBffApiFile,
  parseContentDispositionFileName,
} from "./bffFileDownload";

vi.mock("@/lib/api/config", () => ({
  getApiConfig: () => ({ baseUrl: "/api/polybucket", timeout: 30000, withCredentials: true }),
}));

const mockRefresh = vi.fn(async () => null);
vi.mock("@/lib/auth/authSession", () => ({
  getOrCreateRefreshPromise: () => mockRefresh(),
}));

describe("parseContentDispositionFileName", () => {
  it("parses a quoted filename", () => {
    expect(
      parseContentDispositionFileName('attachment; filename="part.stl"')
    ).toBe("part.stl");
  });

  it("parses filename* values", () => {
    expect(
      parseContentDispositionFileName("attachment; filename*=UTF-8''bench%2Ezip")
    ).toBe("bench.zip");
  });
});

describe("downloadBffApiFile", () => {
  const originalFetch = globalThis.fetch;
  const appendChildSpy = vi.spyOn(document.body, "appendChild");
  const removeChildSpy = vi.spyOn(document.body, "removeChild");

  beforeEach(() => {
    mockRefresh.mockClear();
    appendChildSpy.mockImplementation((node) => node);
    removeChildSpy.mockImplementation((node) => node);
    vi.spyOn(URL, "createObjectURL").mockReturnValue("blob:vitest");
    vi.spyOn(URL, "revokeObjectURL").mockImplementation(() => {});
  });

  afterEach(() => {
    globalThis.fetch = originalFetch;
    vi.restoreAllMocks();
  });

  it("retries once after 401 using the session refresh promise", async () => {
    const blobSpy = vi.spyOn(Response.prototype, "blob");
    globalThis.fetch = vi
      .fn()
      .mockResolvedValueOnce(new Response(null, { status: 401 }))
      .mockResolvedValueOnce(
        new Response(new Uint8Array([1, 2, 3]), {
          status: 200,
          headers: { "content-disposition": 'attachment; filename="m.zip"' },
        })
      );

    await downloadBffApiFile("models/id/download");

    expect(mockRefresh).toHaveBeenCalledOnce();
    expect(globalThis.fetch).toHaveBeenCalledTimes(2);
    expect(blobSpy).toHaveBeenCalled();
  });

  it("throws a 503-specific error when the BFF reports saturation", async () => {
    globalThis.fetch = vi.fn(async () => new Response(null, { status: 503 }));

    await expect(downloadBffApiFile("models/id/download")).rejects.toMatchObject({
      status: 503,
      message: expect.stringContaining("busy"),
    } satisfies Partial<BffFileDownloadError>);
  });

  it("pipes the response body when showSaveFilePicker is available", async () => {
    const pipeToSpy = vi.spyOn(ReadableStream.prototype, "pipeTo");
    const writable = new WritableStream<Uint8Array>();
    const createWritable = vi.fn(async () => writable);
    const showSaveFilePicker = vi.fn(async () => ({ createWritable }));
    Object.defineProperty(window, "showSaveFilePicker", {
      configurable: true,
      writable: true,
      value: showSaveFilePicker,
    });

    const body = new ReadableStream<Uint8Array>({
      start(controller) {
        controller.enqueue(new Uint8Array([9]));
        controller.close();
      },
    });
    const blobSpy = vi.spyOn(Response.prototype, "blob");
    globalThis.fetch = vi.fn(async () =>
      new Response(body, {
        status: 200,
        headers: {
          "content-disposition": 'attachment; filename="streamed.zip"',
          "x-model-download-counted": "true",
          "x-model-downloads": "3",
        },
      })
    );

    const result = await downloadBffApiFile("models/id/download");

    expect(showSaveFilePicker).toHaveBeenCalledWith({ suggestedName: "streamed.zip" });
    expect(pipeToSpy).toHaveBeenCalled();
    expect(blobSpy).not.toHaveBeenCalled();
    expect(result.fileName).toBe("streamed.zip");
    expect(result.headers["x-model-downloads"]).toBe("3");
    pipeToSpy.mockRestore();
  });
});