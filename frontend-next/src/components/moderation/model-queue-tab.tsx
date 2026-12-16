"use client";

import { useCallback, useEffect, useRef, useState } from "react";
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
import { ModelReviewLedger } from "@/components/moderation/model-review-ledger";
import {
  ModerationModelCard,
  moderationModelActionClass,
} from "@/components/moderation/moderation-model-card";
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
    if (pendingId != null) return;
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
        summary="Open a model to inspect it. Approve it to publish, or reject it with a reason."
        presentation="cards"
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
        {items.map((model) => {
          const pending = pendingId === model.id;
          const locked = pendingId != null && pendingId !== model.id;
          const disabled = pending || locked;
          const description = model.description?.trim();

          return (
            <ModerationModelCard
              key={model.id}
              id={model.id}
              name={model.name}
              fileFormat={model.fileFormat}
              thumbnailUrl={model.thumbnailUrl}
              authorName={model.userName}
              uploadedAt={model.createdAt}
              busy={pending}
              detail={
                description ? (
                  <p className="line-clamp-2 text-pretty">{description}</p>
                ) : undefined
              }
              actions={
                <>
                  <Button
                    type="button"
                    variant="outline"
                    disabled={disabled}
                    onClick={() => openReject(model)}
                    className={moderationModelActionClass(
                      "border-rose-300/30 bg-transparent text-rose-100 shadow-none hover:border-rose-300/55 hover:bg-rose-400/10 hover:text-rose-50"
                    )}
                  >
                    Reject
                  </Button>
                  <Button
                    type="button"
                    variant="default"
                    disabled={disabled}
                    onClick={() => handleApprove(model)}
                    className={cn(
                      moderationModelActionClass("sm:min-w-32"),
                      pending && "tabular-nums"
                    )}
                  >
                    {pending ? "Approving" : "Approve"}
                  </Button>
                </>
              }
            />
          );
        })}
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