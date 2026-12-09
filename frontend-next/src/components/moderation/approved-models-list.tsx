"use client";

import { useCallback, useEffect, useState } from "react";
import { CheckCircle } from "lucide-react";
import {
  getApprovedModels,
  type ApprovedModelItem,
} from "@/lib/services/modelModerationService";
import {
  ModelReviewLedger,
  ReviewDate,
  ReviewPerson,
} from "@/components/moderation/model-review-ledger";
import { ModerationModelCard } from "@/components/moderation/moderation-model-card";

export function ApprovedModelsList() {
  const [items, setItems] = useState<ApprovedModelItem[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [page, setPage] = useState(1);
  const [pageSize] = useState(10);
  const [totalCount, setTotalCount] = useState(0);

  const loadApproved = useCallback(async () => {
    try {
      setLoading(true);
      setError(null);
      const response = await getApprovedModels(page, pageSize);
      setItems(response.items ?? []);
      setTotalCount(response.totalCount ?? 0);
    } catch {
      setError("Approved models did not load.");
    } finally {
      setLoading(false);
    }
  }, [page, pageSize]);

  useEffect(() => {
    loadApproved();
  }, [loadApproved]);

  return (
    <ModelReviewLedger
      summary="Models a moderator approved, with the approval date and the reviewer."
      presentation="cards"
      loading={loading}
      error={error}
      onRetry={loadApproved}
      isEmpty={items.length === 0}
      emptyIcon={CheckCircle}
      emptyTitle="No approved models"
      emptyDescription="Models you approve leave the queue and show up here."
      page={page}
      pageSize={pageSize}
      totalCount={totalCount}
      onPageChange={setPage}
    >
      {items.map((model) => (
        <ModerationModelCard
          key={model.id}
          id={model.id}
          name={model.name}
          fileFormat={model.fileFormat ?? undefined}
          thumbnailUrl={model.thumbnailUrl}
          authorName={model.authorUsername}
          uploadedAt={model.createdAt}
          detail={
            <p className="flex flex-wrap items-center gap-x-2 gap-y-1 text-white/55">
              <span className="text-white/70">Approved</span>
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
          }
        />
      ))}
    </ModelReviewLedger>
  );
}