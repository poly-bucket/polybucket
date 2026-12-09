"use client";

import Link from "next/link";
import { Box } from "lucide-react";
import {
  ModelNameLink,
  ReviewDate,
  ReviewPerson,
} from "@/components/moderation/model-review-ledger";
import { resolveModelThumbnailSrc } from "@/lib/utils/modelUtils";
import { cn } from "@/lib/utils";

export function ModerationModelCard({
  id,
  name,
  fileFormat,
  thumbnailUrl,
  authorName,
  uploadedAt,
  detail,
  actions,
  busy,
}: {
  id: string;
  name: string;
  fileFormat?: string;
  thumbnailUrl?: string | null;
  authorName?: string | null;
  uploadedAt?: string | null;
  detail?: React.ReactNode;
  actions?: React.ReactNode;
  busy?: boolean;
}) {
  const thumbnail = resolveModelThumbnailSrc(thumbnailUrl ?? undefined);

  return (
    <article
      className="flex flex-col gap-4 px-4 py-4 sm:flex-row sm:items-center sm:gap-5"
      aria-busy={busy}
    >
      <div className="flex min-w-0 flex-1 items-start gap-4">
        <Link
          href={`/models/${id}`}
          aria-label={`View ${name}`}
          className="relative size-[4.5rem] shrink-0 overflow-hidden rounded-lg bg-white/[0.04] shadow-[inset_0_0_0_1px_rgba(255,255,255,0.1)] transition-opacity hover:opacity-90 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-primary/70"
        >
          {thumbnail ? (
            <img src={thumbnail} alt="" className="size-full object-cover" />
          ) : (
            <span className="flex size-full items-center justify-center text-white/35">
              <Box className="size-6" aria-hidden />
            </span>
          )}
        </Link>

        <div className="min-w-0 flex-1">
          <ModelNameLink id={id} name={name} fileFormat={fileFormat} />
          <p className="mt-1 flex flex-wrap items-center gap-x-2 gap-y-1 text-sm text-white/55">
            <span>
              by <ReviewPerson name={authorName} />
            </span>
            <span aria-hidden className="text-white/25">
              ·
            </span>
            <ReviewDate value={uploadedAt} />
          </p>
          {detail ? <div className="mt-2 text-pretty text-sm text-white/70">{detail}</div> : null}
        </div>
      </div>

      {actions ? (
        <div className="flex w-full items-center gap-3 sm:w-auto sm:shrink-0">{actions}</div>
      ) : null}
    </article>
  );
}

export function moderationModelActionClass(className?: string) {
  return cn(
    "h-10 flex-1 motion-reduce:active:scale-100 sm:min-w-28 sm:flex-none",
    className
  );
}