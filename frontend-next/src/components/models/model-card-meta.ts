import type { ModelWithReactions } from "@/lib/types/modelReactions";

const PRINTABLE_EXTENSIONS = [
  ".stl",
  ".3mf",
  ".obj",
  ".step",
  ".stp",
  ".glb",
  ".gltf",
  ".fbx",
];

const LICENSE_SHORT: Record<string, string> = {
  MIT: "MIT",
  GPLv3: "GPL",
  Apache2: "Apache",
  CCBy4: "CC BY",
  CCBySA4: "CC BY-SA",
  CCByND4: "CC BY-ND",
  CCByNC4: "CC BY-NC",
  CCByNCSA4: "CC BY-NC-SA",
  CCByNCND4: "CC BY-NC-ND",
  BSD: "BSD",
};

export interface ModelStamp {
  key: string;
  label: string;
  title: string;
  tone: string;
}

const STAMP_LIMIT = 4;

export function shortLicense(license: unknown): string | undefined {
  if (license === undefined || license === null || license === "") return undefined;
  const key = String(license);
  return LICENSE_SHORT[key] ?? key;
}

export function formatModelAge(date?: Date | string | null): string | undefined {
  if (!date) return undefined;
  const value = date instanceof Date ? date : new Date(date);
  const time = value.getTime();
  if (Number.isNaN(time)) return undefined;

  const days = Math.floor((Date.now() - time) / 86_400_000);
  if (days < 1) return "Today";
  if (days === 1) return "1d ago";
  if (days < 14) return `${days}d ago`;
  if (days < 60) return `${Math.floor(days / 7)}w ago`;
  if (days < 365) return `${Math.floor(days / 30)}mo ago`;
  const years = Math.floor(days / 365);
  return years <= 1 ? "1y ago" : `${years}y ago`;
}

export function primaryFileMark(
  files?: { name?: string | null }[] | null
): string | undefined {
  if (!files?.length) return undefined;

  const counts = new Map<string, number>();
  for (const file of files) {
    const name = file.name?.trim() ?? "";
    const dot = name.lastIndexOf(".");
    if (dot < 0) continue;
    const ext = name.slice(dot).toLowerCase();
    if (!PRINTABLE_EXTENSIONS.includes(ext)) continue;
    const label = ext.slice(1).toUpperCase();
    counts.set(label, (counts.get(label) ?? 0) + 1);
  }

  if (counts.size === 0) return undefined;

  const [label, count] = [...counts.entries()].sort((a, b) => b[1] - a[1])[0];
  return count > 1 ? `${label} · ${count}` : label;
}

export function getModelStamps(model: ModelWithReactions): ModelStamp[] {
  const stamps: ModelStamp[] = [];
  const privacy = model.privacy ? String(model.privacy) : "";

  if (model.nsfw) {
    stamps.push({
      key: "nsfw",
      label: "NSFW",
      title: "Not safe for work",
      tone: "bg-rose-950/80 text-rose-50 ring-rose-200/55",
    });
  }
  if (model.wip) {
    stamps.push({
      key: "wip",
      label: "WIP",
      title: "Work in progress",
      tone: "bg-amber-950/80 text-amber-50 ring-amber-200/55",
    });
  }
  if (privacy === "Private" || privacy === "Unlisted") {
    stamps.push({
      key: "privacy",
      label: privacy,
      title: privacy === "Private" ? "Private model" : "Unlisted model",
      tone: "bg-slate-950/80 text-slate-50 ring-white/30",
    });
  }
  if (model.aiGenerated) {
    stamps.push({
      key: "ai",
      label: "AI",
      title: "AI generated",
      tone: "bg-cyan-950/80 text-cyan-50 ring-cyan-200/50",
    });
  }
  if (model.isRemix) {
    stamps.push({
      key: "remix",
      label: "Remix",
      title: model.remixUrl ? `Remix of ${model.remixUrl}` : "Remix",
      tone: "bg-[#3a2414]/85 text-[#f3d7b0] ring-[#e7b98a]/55",
    });
  }
  if (model.isFeatured) {
    stamps.push({
      key: "featured",
      label: "Featured",
      title: "Featured model",
      tone: "bg-yellow-950/75 text-yellow-50 ring-yellow-200/50",
    });
  }
  if (model.isFederated) {
    const peerName = model.remoteInstanceName?.trim();
    stamps.push({
      key: "remote",
      label: peerName ? `via ${peerName}` : "Remote",
      title: peerName
        ? model.remoteSourceUrl
          ? `Federated copy from ${peerName}`
          : `Federated copy via ${peerName}`
        : "Federated copy",
      tone: "bg-violet-950/80 text-violet-50 ring-violet-200/45",
    });
  }

  return stamps.slice(0, STAMP_LIMIT);
}
