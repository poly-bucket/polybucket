"use client";

import { useCallback, useEffect, useRef, useState } from "react";
import Link from "next/link";
import { Box } from "lucide-react";
import { toast } from "sonner";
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
import {
  approveModel,
  getModelsAwaitingModeration,
  rejectModel,
  type ModelModerationQueueItem,
} from "@/lib/services/modelModerationService";
import {
  ModelNameLink,
  ModelReviewLedger,
  ReviewDate,
  ReviewPerson,
} from "@/components/moderation/model-review-ledger";
import { isImageUrl } from "@/lib/utils/modelUtils";
import { cn } from "@/lib/utils";

export function ModelQueueTab({
  onTotalCountChange,
}: {
  onTotalCountChange?: (count: number) => void;
}) {
  const [items, setItems] = useState<ModelModerationQueueItem[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [page, setPage] = useState(1);
  const [pageSize] = useState(10);
  const [totalCount, setTotalCount] = useState(0);
  const [pendingId, setPendingId] = useState<string | null>(null);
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
      const count = response.totalCount ?? 0;
      setItems(response.items ?? []);
      setTotalCount(count);
      onTotalCountChange?.(count);
    } catch {
      setError("The queue did not load.");
    } finally {
      setLoading(false);
    }
  }, [onTotalCountChange, page, pageSize]);

  useEffect(() => {
    loadQueue();
  }, [loadQueue]);

  const handleApprove = async (model: ModelModerationQueueItem) => {
    try {
      setPendingId(model.id);
      await approveModel(model.id);
      toast.success("Approved");
      await loadQueue();
    } catch {
      setError("The model was not approved.");
    } finally {
      setPendingId(null);
    }
  };

  const handleRejectConfirm = async () => {
    if (!rejectTarget) return;
    try {
      setPendingId(rejectTarget.id);
      await rejectModel(rejectTarget.id, rejectReason.trim() || undefined);
      setRejectTarget(null);
      setRejectReason("");
      toast.success("Rejected");
      await loadQueue();
    } catch {
      setError("The model was not rejected.");
    } finally {
      setPendingId(null);
    }
  };

  const openReject = (model: ModelModerationQueueItem) => {
    setRejectReason("");
    setRejectTarget(model);
  };

  return (
    <>
      <ModelReviewLedger
        tone="queue"
        presentation="cards"
        summary="Open a model to inspect it. Approve it to publish, or reject it with a reason."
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
      >
        {items.map((model) => (
          <QueueModelCard
            key={model.id}
            model={model}
            pending={pendingId === model.id}
            locked={pendingId != null && pendingId !== model.id}
            onApprove={() => handleApprove(model)}
            onReject={() => openReject(model)}
          />
        ))}
      </ModelReviewLedger>

      <Dialog open={rejectTarget != null} onOpenChange={(open) => !open && setRejectTarget(null)}>
        <DialogContent variant="glass">
          <DialogHeader className="text-left">
            <DialogTitle>Reject model</DialogTitle>
            <DialogDescription>
              Reject &quot;{rejectNameRef.current}&quot;. The author sees this reason.
            </DialogDescription>
          </DialogHeader>
          <Textarea
            value={rejectReason}
            onChange={(e) => setRejectReason(e.target.value)}
            placeholder="What should the author fix?"
            aria-label="Reason"
            rows={4}
            className="min-h-24 border-white/25 bg-black/80 text-white shadow-none placeholder:text-white/60 focus-visible:border-white/50 dark:bg-black/80"
          />
          <DialogFooter>
            <Button type="button" variant="outline" className="h-10 motion-reduce:active:scale-100" onClick={() => setRejectTarget(null)}>
              Cancel
            </Button>
            <Button
              type="button"
              variant="destructive"
              className="h-10 motion-reduce:active:scale-100"
              disabled={pendingId != null}
              onClick={handleRejectConfirm}
            >
              {pendingId != null ? "Rejecting" : "Reject"}
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </>
  );
}

function QueueModelCard({
  model,
  pending,
  locked,
  onApprove,
  onReject,
}: {
  model: ModelModerationQueueItem;
  pending: boolean;
  locked: boolean;
  onApprove: () => void;
  onReject: () => void;
}) {
  const thumbnail = isImageUrl(model.thumbnailUrl) ? model.thumbnailUrl : undefined;
  const description = model.description?.trim();
  const disabled = pending || locked;

  return (
    <article className="flex flex-col gap-4 px-4 py-4 sm:flex-row sm:items-center sm:gap-5" aria-busy={pending}>
      <div className="flex min-w-0 flex-1 items-start gap-4">
        <Link
          href={`/models/${model.id}`}
          aria-label={`View ${model.name}`}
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
          <ModelNameLink id={model.id} name={model.name} fileFormat={model.fileFormat} />
          <p className="mt-1 flex flex-wrap items-center gap-x-2 gap-y-1 text-sm text-white/55">
            <span>
            by <ReviewPerson name={model.userName} />
          </span>
            <span aria-hidden className="text-white/25">
              ·
            </span>
            <ReviewDate value={model.createdAt} />
          </p>
          {description ? (
            <p className="mt-2 line-clamp-2 text-pretty text-sm text-white/70">{description}</p>
          ) : null}
        </div>
      </div>

      <div className="flex w-full items-center gap-3 sm:w-auto sm:shrink-0">
        <Button
          type="button"
          variant="outline"
          disabled={disabled}
          onClick={onReject}
          className="h-10 flex-1 border-rose-300/30 bg-transparent text-rose-100 shadow-none motion-reduce:active:scale-100 hover:border-rose-300/55 hover:bg-rose-400/10 hover:text-rose-50 sm:min-w-28 sm:flex-none"
        >
          Reject
        </Button>
        <Button
          type="button"
          variant="default"
          disabled={disabled}
          onClick={onApprove}
          className={cn(
            "h-10 flex-1 motion-reduce:active:scale-100 sm:min-w-32 sm:flex-none",
            pending && "tabular-nums"
          )}
        >
          {pending ? "Approving" : "Approve"}
        </Button>
      </div>
    </article>
  );
}
