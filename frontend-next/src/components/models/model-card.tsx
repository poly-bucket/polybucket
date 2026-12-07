"use client";

import Link from "next/link";
import { Card } from "@/components/primitives/card";
import { Download, Eye, Heart } from "lucide-react";
import type { ModelWithReactions } from "@/lib/types/modelReactions";
import { Skeleton } from "@/components/ui/glass/skeleton";
import { cn } from "@/lib/utils";
import { formatNumber, isImageUrl } from "@/lib/utils/modelUtils";
import type { ModelCardSize } from "@/lib/layout/model-browse-layout";
import {
  modelCardShellClass,
  modelCardSizeClasses,
  modelCardSkeletonShellClass,
} from "@/lib/layout/model-card-size-styles";
import { ModelStamps } from "@/components/models/model-stamps";
import {
  formatModelAge,
  primaryFileMark,
  shortLicense,
} from "@/components/models/model-card-meta";

interface ModelCardProps {
  model: ModelWithReactions;
  onClick?: (model: ModelWithReactions) => void;
  className?: string;
  size?: ModelCardSize;
}

export function ModelCard({ model, onClick, className, size = "medium" }: ModelCardProps) {
  const sizeStyles = modelCardSizeClasses(size);
  const thumbnailUrl = isImageUrl(model.thumbnailUrl)
    ? model.thumbnailUrl
    : undefined;
  // #region agent log
  if (typeof window !== "undefined" && window.location.pathname.startsWith("/profile")) {
    const raw = model.thumbnailUrl ?? null;
    fetch("http://127.0.0.1:7425/ingest/0e4469e7-8733-4f5f-86f7-c22a81b7a59f", {
      method: "POST",
      headers: { "Content-Type": "application/json", "X-Debug-Session-Id": "2c9bd1" },
      body: JSON.stringify({
        sessionId: "2c9bd1",
        runId: "pre-fix",
        hypothesisId: "A-E",
        location: "model-card.tsx:ModelCard",
        message: "card thumbnail accept",
        data: {
          name: model.name,
          accepted: Boolean(thumbnailUrl),
          kind: !raw ? "empty" : raw.startsWith("http://") || raw.startsWith("https://") ? "absolute" : "object-key",
        },
        timestamp: Date.now(),
      }),
    }).catch(() => {});
  }
  // #endregion
  const authorName = model.author?.username ?? "Unknown";
  const license = shortLicense(model.license);
  const age = formatModelAge(model.createdAt);
  const fileMark = primaryFileMark(model.files);
  const showViews = typeof model.views === "number";

  const handleImageError = (e: React.SyntheticEvent<HTMLImageElement>) => {
    (e.target as HTMLImageElement).style.display = "none";
    const container = e.currentTarget.parentElement;
    if (container) {
      const placeholder = document.createElement("div");
      placeholder.className = "flex h-full w-full items-center justify-center bg-white/10";
      placeholder.innerHTML = `
        <div class="text-center">
          <svg class="mx-auto mb-2 h-12 w-12 text-white/40" fill="none" stroke="currentColor" viewBox="0 0 24 24">
            <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M19 11H5m14 0a2 2 0 012 2v6a2 2 0 01-2 2H5a2 2 0 01-2-2v-6a2 2 0 012-2m14 0V9a2 2 0 00-2-2M5 11V9a2 2 0 012-2m0 0V5a2 2 0 012-2h6a2 2 0 012 2v2M7 7h10" />
          </svg>
          <div class="text-sm text-white/40">No preview</div>
        </div>
      `;
      container.appendChild(placeholder);
    }
  };

  const content = (
    <>
      <div className={cn("relative overflow-hidden bg-white/10", sizeStyles.thumb)}>
        {thumbnailUrl ? (
          <img
            src={thumbnailUrl}
            alt={model.name ?? "Model thumbnail"}
            className="h-full w-full object-cover outline outline-1 -outline-offset-1 outline-white/10 transition-transform duration-300 group-hover:scale-[1.03] motion-reduce:transition-none motion-reduce:group-hover:scale-100"
            onError={handleImageError}
          />
        ) : (
          <div className="flex h-full w-full items-center justify-center bg-white/10">
            <svg
              className="h-12 w-12 text-white/40"
              fill="none"
              stroke="currentColor"
              viewBox="0 0 24 24"
            >
              <path
                strokeLinecap="round"
                strokeLinejoin="round"
                strokeWidth={2}
                d="M19 11H5m14 0a2 2 0 012 2v6a2 2 0 01-2 2H5a2 2 0 01-2-2v-6a2 2 0 012-2m14 0V9a2 2 0 00-2-2M5 11V9a2 2 0 012-2m0 0V5a2 2 0 012-2h6a2 2 0 012 2v2M7 7h10"
              />
            </svg>
          </div>
        )}
        <ModelStamps model={model} className="absolute left-2 top-2 max-w-[calc(100%-1rem)]" />
        {fileMark ? (
          <span className="absolute bottom-2 left-2 rounded-[3px] bg-black/65 px-1.5 py-1 font-mono text-[10px] font-medium uppercase leading-none tracking-[0.18em] text-white/95 shadow-[inset_0_1px_0_rgba(255,255,255,0.22)] ring-1 ring-inset ring-white/20 backdrop-blur-md">
            {fileMark}
          </span>
        ) : null}
      </div>
      <div className={cn("flex min-h-0 flex-1 flex-col", sizeStyles.bodyPad)}>
        <h3
          title={model.name ?? "Untitled Model"}
          className={cn(
            "font-semibold leading-tight tracking-tight text-white text-pretty line-clamp-2",
            sizeStyles.title
          )}
        >
          {model.name ?? "Untitled Model"}
        </h3>
        <div className="mt-1 flex min-w-0 items-baseline justify-between gap-2">
          <p className="min-w-0 truncate text-xs text-white/60">by {authorName}</p>
          {license ? (
            <span
              title={String(model.license)}
              className="shrink-0 text-[10px] font-medium uppercase tracking-[0.14em] text-white/45"
            >
              {license}
            </span>
          ) : null}
        </div>
        <div className="mt-auto flex items-center justify-between gap-2 pt-2.5 text-xs tabular-nums text-white/70">
          <span className="flex items-center gap-1" title="Likes">
            <Heart className="h-3 w-3 fill-current text-red-400" />
            {formatNumber(model.likes ?? 0)}
          </span>
          <span className="flex items-center gap-1" title="Downloads">
            <Download className="h-3 w-3 text-emerald-400" />
            {formatNumber(model.downloads ?? 0)}
          </span>
          {showViews ? (
            <span className="flex items-center gap-1" title="Views">
              <Eye className="h-3 w-3 text-sky-300" />
              {formatNumber(model.views)}
            </span>
          ) : null}
          {age && size !== "small" ? (
            <span className="text-[10px] tracking-wide text-white/40">{age}</span>
          ) : null}
        </div>
      </div>
    </>
  );

  const cardClasses = modelCardShellClass(size, className);

  if (model.id) {
    return (
      <Link href={`/models/${model.id}`} className={cardClasses}>
        <Card
          variant="glass"
          className="flex h-full flex-col gap-0 overflow-hidden border-white/15 py-0 transition-[border-color] duration-200 group-hover:border-white/30"
        >
          {content}
        </Card>
      </Link>
    );
  }

  return (
    <div
      className={cardClasses}
      onClick={() => onClick?.(model)}
      onKeyDown={(e) => e.key === "Enter" && onClick?.(model)}
      role="button"
      tabIndex={0}
    >
      <Card
        variant="glass"
        className="flex h-full flex-col gap-0 overflow-hidden border-white/15 py-0 transition-[border-color] duration-200 group-hover:border-white/30"
      >
        {content}
      </Card>
    </div>
  );
}

export function ModelCardSkeleton({ size = "medium" }: { size?: ModelCardSize }) {
  const sizeStyles = modelCardSizeClasses(size);
  return (
    <Card variant="glass" className={cn(modelCardSkeletonShellClass(size), "gap-0")}>
      <Skeleton className={cn("flex-shrink-0", sizeStyles.thumb)} />
      <div className={cn("flex min-h-0 flex-1 flex-col", sizeStyles.bodyPad)}>
        <Skeleton className="h-4 w-3/4" />
        <Skeleton className="mt-1 h-4 w-2/5" />
        <Skeleton className="mt-2 h-3 w-1/2" />
        <div className="mt-auto flex gap-3 pt-3">
          <Skeleton className="h-3 w-8" />
          <Skeleton className="h-3 w-8" />
          <Skeleton className="h-3 w-8" />
        </div>
      </div>
    </Card>
  );
}
