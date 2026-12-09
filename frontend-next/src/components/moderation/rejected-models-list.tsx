"use client";

import { useCallback, useEffect, useState } from "react";
import { XCircle } from "lucide-react";
import {
  getRejectedModels,
  type RejectedModelItem,
} from "@/lib/services/modelModerationService";
import {
  ModelReviewLedger,
  ReviewDate,
  ReviewPerson,
} from "@/components/moderation/model-review-ledger";
import { ModerationModelCard } from "@/components/moderation/moderation-model-card";

export function RejectedModelsList() {
  const [items, setItems] = useState<RejectedModelItem[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [page, setPage] = useState(1);
  const [pageSize] = useState(10);
  const [totalCount, setTotalCount] = useState(0);

  const loadRejected = useCallback(async () => {
    try {
      setLoading(true);
      setError(null);
      const response = await getRejectedModels(page, pageSize);
      setItems(response.items ?? []);
      setTotalCount(response.totalCount ?? 0);
    } catch {
      setError("Rejected models did not load.");
    } finally {
      setLoading(false);
    }
  }, [page, pageSize]);

  useEffect(() => {
    loadRejected();
  }, [loadRejected]);

  return (
    <ModelReviewLedger
      summary="Models a moderator rejected, with the date, the reviewer, and the reason."
      presentation="cards"
      loading={loading}
      error={error}
      onRetry={loadRejected}
      isEmpty={items.length === 0}
      emptyIcon={XCircle}
      emptyTitle="No rejected models"
      emptyDescription="Models you reject show up here with the reason."
      page={page}
      pageSize={pageSize}
      totalCount={totalCount}
      onPageChange={setPage}
    >
      {items.map((model) => {
        const reason = model.rejectionReason?.trim();
        return (
          <ModerationModelCard
            key={model.id}
            id={model.id}
            name={model.name}
            fileFormat={model.fileFormat ?? undefined}
            thumbnailUrl={model.thumbnailUrl}
            authorName={model.authorUsername}
            uploadedAt={model.createdAt}
            detail={
              <>
                <p className="flex flex-wrap items-center gap-x-2 gap-y-1 text-white/55">
                  <span className="text-white/70">Rejected</span>
                  <span aria-hidden className="text-white/25">
                    ·
                  </span>
                  <ReviewDate value={model.reviewedAt} />
                  <span aria-hidden className="text-white/25">
                    ·
                  </span>
                  <span>
                    by <ReviewPerson name={model.reviewedByUsername} />
                  </span>
                </p>
                {reason ? (
                  <p className="mt-2 line-clamp-2 text-pretty text-white/75">{reason}</p>
                ) : (
                  <p className="mt-2 text-white/35">No reason given</p>
                )}
              </>
            }
          />
        );
      })}
    </ModelReviewLedger>
  );
}