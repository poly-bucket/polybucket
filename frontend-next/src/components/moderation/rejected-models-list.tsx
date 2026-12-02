"use client";

import { useCallback, useEffect, useState } from "react";
import { XCircle } from "lucide-react";
import { TableCell, TableRow } from "@/components/ui/table";
import {
  getRejectedModels,
  type RejectedModelItem,
} from "@/lib/services/modelModerationService";
import {
  ModelNameLink,
  ModelReviewLedger,
  ReviewColumn,
  ReviewDate,
  ReviewPerson,
  ReviewRecord,
  reviewCellClass,
  reviewRowClass,
} from "@/components/moderation/model-review-ledger";
import { cn } from "@/lib/utils";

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
      tone="rejected"
      summary="Models a moderator rejected, with the date, the reviewer, and the reason."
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
      head={
        <>
          <ReviewColumn>Model</ReviewColumn>
          <ReviewColumn>Uploaded by</ReviewColumn>
          <ReviewColumn>Uploaded</ReviewColumn>
          <ReviewColumn>Rejected</ReviewColumn>
          <ReviewColumn>Rejected by</ReviewColumn>
          <ReviewColumn>Reason</ReviewColumn>
        </>
      }
      mobile={items.map((model) => {
        const reason = model.rejectionReason?.trim();
        return (
          <ReviewRecord
            key={model.id}
            title={<ModelNameLink id={model.id} name={model.name} />}
            fields={[
              { label: "Uploaded by", value: <ReviewPerson name={model.authorUsername} /> },
              { label: "Uploaded", value: <ReviewDate value={model.createdAt} /> },
              { label: "Rejected", value: <ReviewDate value={model.reviewedAt} /> },
              { label: "Rejected by", value: <ReviewPerson name={model.reviewedByUsername} /> },
              {
                label: "Reason",
                wide: true,
                value: reason ? (
                  <span className="text-pretty text-white/75">{reason}</span>
                ) : (
                  <span className="text-white/35">No reason given</span>
                ),
              },
            ]}
          />
        );
      })}
    >
      {items.map((model) => {
        const reason = model.rejectionReason?.trim();
        return (
          <TableRow key={model.id} className={cn(reviewRowClass, "align-top")}>
            <TableCell className={cn(reviewCellClass, "min-w-48 align-top")}>
              <ModelNameLink id={model.id} name={model.name} />
            </TableCell>
            <TableCell className={cn(reviewCellClass, "whitespace-nowrap align-top")}>
              <ReviewPerson name={model.authorUsername} />
            </TableCell>
            <TableCell className={cn(reviewCellClass, "whitespace-nowrap align-top")}>
              <ReviewDate value={model.createdAt} />
            </TableCell>
            <TableCell className={cn(reviewCellClass, "whitespace-nowrap align-top")}>
              <ReviewDate value={model.reviewedAt} />
            </TableCell>
            <TableCell className={cn(reviewCellClass, "whitespace-nowrap align-top")}>
              <ReviewPerson name={model.reviewedByUsername} />
            </TableCell>
            <TableCell className={cn(reviewCellClass, "max-w-sm min-w-56 whitespace-normal align-top")}>
              {reason ? (
                <p className="text-pretty text-sm text-white/75">{reason}</p>
              ) : (
                <span className="text-sm text-white/35">No reason given</span>
              )}
            </TableCell>
          </TableRow>
        );
      })}
    </ModelReviewLedger>
  );
}
