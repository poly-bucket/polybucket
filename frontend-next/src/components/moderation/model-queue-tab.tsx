"use client";

import { useCallback, useEffect, useRef, useState } from "react";
import { Box, CheckCircle, XCircle } from "lucide-react";
import { Button } from "@/components/primitives/button";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from "@/components/ui/dialog";
import { Textarea } from "@/components/ui/textarea";
import { TableCell, TableRow } from "@/components/ui/table";
import {
  approveModel,
  getModelsAwaitingModeration,
  rejectModel,
  type ModelModerationQueueItem,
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

export function ModelQueueTab() {
  const [items, setItems] = useState<ModelModerationQueueItem[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [page, setPage] = useState(1);
  const [pageSize] = useState(10);
  const [totalCount, setTotalCount] = useState(0);
  const [actionLoading, setActionLoading] = useState(false);
  const [rejectTarget, setRejectTarget] = useState<ModelModerationQueueItem | null>(null);
  const [rejectReason, setRejectReason] = useState("");
  const rejectNameRef = useRef("");
  if (rejectTarget?.name) {
    rejectNameRef.current = rejectTarget.name;
  }

  const loadQueue = useCallback(async () => {
    try {
      setLoading(true);
      setError(null);
      const response = await getModelsAwaitingModeration(page, pageSize);
      setItems(response.items ?? []);
      setTotalCount(response.totalCount ?? 0);
    } catch {
      setError("The queue did not load.");
    } finally {
      setLoading(false);
    }
  }, [page, pageSize]);

  useEffect(() => {
    loadQueue();
  }, [loadQueue]);

  const handleApprove = async (modelId: string) => {
    try {
      setActionLoading(true);
      await approveModel(modelId);
      await loadQueue();
    } catch {
      setError("The model was not approved.");
    } finally {
      setActionLoading(false);
    }
  };

  const handleRejectConfirm = async () => {
    if (!rejectTarget) return;
    try {
      setActionLoading(true);
      await rejectModel(rejectTarget.id, rejectReason.trim() || undefined);
      setRejectTarget(null);
      setRejectReason("");
      await loadQueue();
    } catch {
      setError("The model was not rejected.");
    } finally {
      setActionLoading(false);
    }
  };

  const openReject = (model: ModelModerationQueueItem) => {
    setRejectReason("");
    setRejectTarget(model);
  };

  const renderActions = (model: ModelModerationQueueItem, stretch: boolean) => (
    <div className={cn("flex gap-2", stretch ? "w-full" : "justify-end")}>
      <Button
        type="button"
        size="default"
        disabled={actionLoading}
        onClick={() => handleApprove(model.id)}
        className={cn("h-10 gap-1.5 motion-reduce:active:scale-100", stretch && "flex-1")}
      >
        <CheckCircle className="h-4 w-4" />
        Approve
      </Button>
      <Button
        type="button"
        size="default"
        variant="outline"
        disabled={actionLoading}
        onClick={() => openReject(model)}
        className={cn(
          "h-10 gap-1.5 border-red-400/40 text-red-200 motion-reduce:active:scale-100 hover:bg-red-400/10",
          stretch && "flex-1"
        )}
      >
        <XCircle className="h-4 w-4" />
        Reject
      </Button>
    </div>
  );

  return (
    <>
      <ModelReviewLedger
        tone="queue"
        summary="Uploads waiting for a decision. Approve a model to publish it, or reject it with a reason."
        loading={loading}
        error={error}
        onRetry={loadQueue}
        isEmpty={items.length === 0}
        emptyIcon={Box}
        emptyTitle="The queue is empty"
        emptyDescription="New uploads that need a review show up here."
        page={page}
        pageSize={pageSize}
        totalCount={totalCount}
        onPageChange={setPage}
        head={
          <>
            <ReviewColumn>Model</ReviewColumn>
            <ReviewColumn>Uploaded by</ReviewColumn>
            <ReviewColumn>Uploaded</ReviewColumn>
            <ReviewColumn className="text-right">
              <span className="sr-only">Actions</span>
            </ReviewColumn>
          </>
        }
        mobile={items.map((model) => (
          <ReviewRecord
            key={model.id}
            title={<ModelNameLink id={model.id} name={model.name} fileFormat={model.fileFormat} />}
            fields={[
              { label: "Uploaded by", value: <ReviewPerson name={model.userName} /> },
              { label: "Uploaded", value: <ReviewDate value={model.createdAt} /> },
            ]}
          >
            {renderActions(model, true)}
          </ReviewRecord>
        ))}
      >
        {items.map((model) => (
          <TableRow key={model.id} className={reviewRowClass}>
            <TableCell className={cn(reviewCellClass, "min-w-48")}>
              <ModelNameLink id={model.id} name={model.name} fileFormat={model.fileFormat} />
            </TableCell>
            <TableCell className={cn(reviewCellClass, "whitespace-nowrap")}>
              <ReviewPerson name={model.userName} />
            </TableCell>
            <TableCell className={cn(reviewCellClass, "whitespace-nowrap")}>
              <ReviewDate value={model.createdAt} />
            </TableCell>
            <TableCell className={cn(reviewCellClass, "text-right")}>
              {renderActions(model, false)}
            </TableCell>
          </TableRow>
        ))}
      </ModelReviewLedger>

      <Dialog open={rejectTarget != null} onOpenChange={(open) => !open && setRejectTarget(null)}>
        <DialogContent>
          <DialogHeader>
            <DialogTitle>Reject model</DialogTitle>
            <DialogDescription>
              Reject &quot;{rejectNameRef.current}&quot;. The author sees this reason.
            </DialogDescription>
          </DialogHeader>
          <Textarea
            value={rejectReason}
            onChange={(e) => setRejectReason(e.target.value)}
            placeholder="Reason"
            rows={4}
          />
          <DialogFooter>
            <Button type="button" variant="outline" className="h-10" onClick={() => setRejectTarget(null)}>
              Cancel
            </Button>
            <Button
              type="button"
              variant="destructive"
              className="h-10"
              disabled={actionLoading}
              onClick={handleRejectConfirm}
            >
              Reject
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </>
  );
}
