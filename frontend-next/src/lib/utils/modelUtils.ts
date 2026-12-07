import { getApiConfig } from "@/lib/api/config";

export type ModelFileType = "3d" | "image" | "pdf" | "markdown" | "unknown";

export function getFileType(fileName: string): ModelFileType {
  const fileExtension = fileName
    .toLowerCase()
    .substring(fileName.lastIndexOf("."));
  if (
    [
      ".stl",
      ".obj",
      ".fbx",
      ".gltf",
      ".glb",
      ".3mf",
      ".step",
      ".stp",
    ].includes(fileExtension)
  )
    return "3d";
  if (
    [".jpg", ".jpeg", ".png", ".gif", ".webp", ".bmp"].includes(fileExtension)
  )
    return "image";
  if (fileName.toLowerCase().endsWith(".pdf")) return "pdf";
  if ([".md", ".markdown"].includes(fileExtension)) return "markdown";
  return "unknown";
}

export function isImageUrl(url: string | undefined | null): boolean {
  return isTrustedImageUrl(url);
}

const STABLE_THUMBNAIL_PATH =
  /^\/api\/models\/[^/]+\/thumbnail\/.+\.(jpg|jpeg|png|gif|webp|bmp)$/i;

export function resolveModelThumbnailSrc(
  url: string | undefined | null
): string | undefined {
  if (!url) return undefined;
  const trimmed = url.trim();
  if (isImageUrl(trimmed)) return trimmed;
  const path = trimmed.split("?")[0];
  if (!STABLE_THUMBNAIL_PATH.test(path)) return undefined;
  const base = getApiConfig().baseUrl.replace(/\/$/, "");
  return `${base}${path}`;
}

export function isTrustedImageUrl(url: string | undefined | null): boolean {
  if (!url) return false;
  const trimmed = url.trim();
  if (!trimmed.startsWith("http://") && !trimmed.startsWith("https://")) {
    return false;
  }
  try {
    const parsed = new URL(trimmed);
    if (parsed.protocol !== "http:" && parsed.protocol !== "https:") {
      return false;
    }
  } catch {
    return false;
  }
  const path = trimmed.split("?")[0];
  return getFileType(path) === "image";
}

export function isMarkdownFile(fileName: string): boolean {
  const fileExtension = fileName
    .toLowerCase()
    .substring(fileName.lastIndexOf("."));
  return fileExtension === ".md" || fileExtension === ".markdown";
}

export function formatNumber(num: number | undefined): string {
  if (num === undefined || num === null) return "0";
  if (num >= 1000000) return (num / 1000000).toFixed(1) + "M";
  if (num >= 1000) return (num / 1000).toFixed(1) + "K";
  return num.toString();
}
