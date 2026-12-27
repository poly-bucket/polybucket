import { getApiConfig } from "@/lib/api/config";
import { getOrCreateRefreshPromise } from "@/lib/auth/authSession";

export class BffFileDownloadError extends Error {
  readonly status: number;

  constructor(message: string, status: number) {
    super(message);
    this.name = "BffFileDownloadError";
    this.status = status;
  }
}

export function parseContentDispositionFileName(
  contentDisposition: string | null | undefined
): string | undefined {
  if (!contentDisposition) {
    return undefined;
  }

  let fileNameMatch = /filename\*=(?:(\\?['"])(.*?)\1|(?:[^\s]+'.*?')?([^;\n]*))/gi.exec(
    contentDisposition
  );
  let fileName =
    fileNameMatch && fileNameMatch.length > 1 ? fileNameMatch[3] || fileNameMatch[2] : undefined;
  if (fileName) {
    return decodeURIComponent(fileName);
  }

  fileNameMatch = /filename="?([^"]*?)"?(;|$)/gi.exec(contentDisposition);
  return fileNameMatch && fileNameMatch.length > 1 ? fileNameMatch[1] : undefined;
}

export function headersToRecord(headers: Headers): Record<string, unknown> {
  return Object.fromEntries(headers.entries());
}

function buildBffApiUrl(relativeApiPath: string): string {
  const base = getApiConfig().baseUrl.replace(/\/$/, "");
  const path = relativeApiPath.replace(/^\//, "").replace(/^api\//, "");
  return `${base}/api/${path}`;
}

async function fetchWithAuthRetry(url: string): Promise<Response> {
  let response = await fetch(url, {
    method: "GET",
    credentials: "include",
    cache: "no-store",
    headers: { Accept: "application/octet-stream" },
  });
  if (response.status === 401) {
    await getOrCreateRefreshPromise();
    response = await fetch(url, {
      method: "GET",
      credentials: "include",
      cache: "no-store",
      headers: { Accept: "application/octet-stream" },
    });
  }
  return response;
}

function triggerBlobDownload(blob: Blob, fileName: string): void {
  const url = URL.createObjectURL(blob);
  const link = document.createElement("a");
  link.href = url;
  link.download = fileName;
  document.body.appendChild(link);
  link.click();
  document.body.removeChild(link);
  setTimeout(() => URL.revokeObjectURL(url), 5000);
}

async function tryStreamSaveWithFilePicker(
  response: Response,
  fileName: string
): Promise<boolean> {
  if (typeof window === "undefined" || !("showSaveFilePicker" in window) || !response.body) {
    return false;
  }

  const showSaveFilePicker = window.showSaveFilePicker as (
    options: { suggestedName: string }
  ) => Promise<FileSystemFileHandle>;

  try {
    const handle = await showSaveFilePicker({ suggestedName: fileName });
    const writable = await handle.createWritable();
    await response.body.pipeTo(writable);
    return true;
  } catch (error) {
    if (error instanceof DOMException && error.name === "AbortError") {
      throw error;
    }
    return false;
  }
}

export async function downloadBffApiFile(
  relativeApiPath: string,
  options?: { suggestedFileName?: string }
): Promise<{ fileName: string; headers: Record<string, unknown> }> {
  const url = buildBffApiUrl(relativeApiPath);
  let response = await fetchWithAuthRetry(url);

  if (!response.ok) {
    if (response.status === 503) {
      throw new BffFileDownloadError(
        "Download servers are busy. Try again in a moment.",
        503
      );
    }
    throw new BffFileDownloadError(`Download failed (${response.status})`, response.status);
  }

  const disposition = response.headers.get("content-disposition");
  const fileName =
    parseContentDispositionFileName(disposition) ??
    options?.suggestedFileName ??
    "download";
  const headerRecord = headersToRecord(response.headers);

  const savedWithPicker = await tryStreamSaveWithFilePicker(response, fileName);
  if (savedWithPicker) {
    return { fileName, headers: headerRecord };
  }

  if (!savedWithPicker && response.bodyUsed) {
    response = await fetchWithAuthRetry(url);
    if (!response.ok) {
      throw new BffFileDownloadError(`Download failed (${response.status})`, response.status);
    }
  }

  const blob = await response.blob();
  if (blob.size === 0) {
    throw new BffFileDownloadError("Download failed: No file data received", response.status);
  }

  triggerBlobDownload(blob, fileName);
  return { fileName, headers: headerRecord };
}