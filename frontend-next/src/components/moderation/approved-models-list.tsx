"use client";

import { useCallback, useEffect, useState } from "react";
import { CheckCircle } from "lucide-react";
import { TableCell, TableRow } from "@/components/ui/table";
import {
  getApprovedModels,
  type ApprovedModelItem,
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
      tone="approved"
      summary="Models a moderator approved, with the approval date and the reviewer."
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
      head={
        <>
          <ReviewColumn>Model</ReviewColumn>
          <ReviewColumn>Uploaded by</ReviewColumn>
          <ReviewColumn>Uploaded</ReviewColumn>
          <ReviewColumn>Approved</ReviewColumn>
          <ReviewColumn>Approved by</ReviewColumn>
        </>
      }
      mobile={items.map((model) => (
        <ReviewRecord
          key={model.id}
          title={<ModelNameLink id={model.id} name={model.name} />}
          fields={[
            { label: "Uploaded by", value: <ReviewPerson name={model.authorUsername} /> },
            { label: "Uploaded", value: <ReviewDate value={model.createdAt} /> },
            { label: "Approved", value: <ReviewDate value={model.reviewedAt} /> },
            { label: "Approved by", value: <ReviewPerson name={model.reviewedByUsername} /> },
          ]}
        />
      ))}
    >
      {items.map((model) => (
        <TableRow key={model.id} className={reviewRowClass}>
          <TableCell className={cn(reviewCellClass, "min-w-48")}>
            <ModelNameLink id={model.id} name={model.name} />
          </TableCell>
          <TableCell className={cn(reviewCellClass, "whitespace-nowrap")}>
            <ReviewPerson name={model.authorUsername} />
          </TableCell>
          <TableCell className={cn(reviewCellClass, "whitespace-nowrap")}>
            <ReviewDate value={model.createdAt} />
          </TableCell>
          <TableCell className={cn(reviewCellClass, "whitespace-nowrap")}>
            <ReviewDate value={model.reviewedAt} />
          </TableCell>
          <TableCell className={cn(reviewCellClass, "whitespace-nowrap")}>
            <ReviewPerson name={model.reviewedByUsername} />
          </TableCell>
        </TableRow>
      ))}
    </ModelReviewLedger>
  );
}
