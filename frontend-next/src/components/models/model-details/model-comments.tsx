"use client";

import { useCallback, useEffect, useState } from "react";
import Link from "next/link";
import { toast } from "sonner";
import { Flag, MessageSquare, Reply, ThumbsDown, ThumbsUp, Trash2 } from "lucide-react";
import { useAuth } from "@/contexts/AuthContext";
import { formatDate } from "@/lib/utils/format";
import { useUserLocale } from "@/lib/locale/user-locale";
import { Card, CardContent, CardHeader, CardTitle } from "@/components/primitives/card";
import { Button } from "@/components/primitives/button";
import { Textarea } from "@/components/ui/glass/textarea";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from "@/components/ui/dialog";
import {
  applyReaction,
  COMMENT_MAX_LENGTH,
  COMMENT_REPORT_REASONS,
  createComment,
  deleteComment,
  getComments,
  reactToComment,
  removeCommentFromTree,
  removeCommentReaction,
  reportComment,
  updateCommentInTree,
  type CommentItem,
  type CommentReaction,
  type CommentReportReason,
  type CommentTarget,
} from "@/lib/services/commentsService";
import { getAccountApiErrorMessage, isEmailUnverifiedError } from "@/lib/services/accountEmailService";
import { CommentSkeleton } from "@/components/ui/skeletons";

const PAGE_SIZE = 20;

function commentErrorMessage(error: unknown, fallback: string): string {
  if (isEmailUnverifiedError(error)) {
    return "Verify your email address to join the discussion.";
  }
  return getAccountApiErrorMessage(error, fallback);
}

interface ComposerProps {
  label: string;
  submitLabel: string;
  placeholder: string;
  autoFocus?: boolean;
  onSubmit: (content: string) => Promise<boolean>;
  onCancel?: () => void;
}

function CommentComposer({ label, submitLabel, placeholder, autoFocus, onSubmit, onCancel }: ComposerProps) {
  const [content, setContent] = useState("");
  const [submitting, setSubmitting] = useState(false);
  const trimmed = content.trim();

  const handleSubmit = async (event: React.FormEvent) => {
    event.preventDefault();
    if (!trimmed || submitting) {
      return;
    }
    setSubmitting(true);
    const posted = await onSubmit(trimmed);
    setSubmitting(false);
    if (posted) {
      setContent("");
    }
  };

  return (
    <form onSubmit={handleSubmit} className="space-y-2">
      <Textarea
        aria-label={label}
        value={content}
        maxLength={COMMENT_MAX_LENGTH}
        placeholder={placeholder}
        autoFocus={autoFocus}
        onChange={(event) => setContent(event.target.value)}
        className="min-h-20 text-white"
      />
      <div className="flex items-center justify-between gap-2">
        <span className="text-xs text-white/50">
          {content.length}/{COMMENT_MAX_LENGTH}
        </span>
        <div className="flex gap-2">
          {onCancel && (
            <Button type="button" variant="ghost" size="sm" onClick={onCancel}>
              Cancel
            </Button>
          )}
          <Button type="submit" variant="glass" size="sm" disabled={!trimmed || submitting}>
            {submitting ? "Posting..." : submitLabel}
          </Button>
        </div>
      </div>
    </form>
  );
}

interface CommentRowProps {
  comment: CommentItem;
  isReply?: boolean;
  canWrite: boolean;
  onReact: (comment: CommentItem, reaction: CommentReaction) => void;
  onReply?: (comment: CommentItem) => void;
  onDelete: (comment: CommentItem) => void;
  onReport: (comment: CommentItem) => void;
}

function CommentRow({ comment, isReply, canWrite, onReact, onReply, onDelete, onReport }: CommentRowProps) {
  const { timeZone } = useUserLocale();
  return (
    <article
      aria-label={`Comment by ${comment.authorUsername}`}
      className={isReply ? "border-l border-white/10 pl-4" : undefined}
    >
      <header className="flex flex-wrap items-baseline gap-2 text-sm">
        <Link href={`/profile/${comment.authorId}`} className="font-medium text-white hover:underline">
          {comment.authorUsername}
        </Link>
        <time dateTime={comment.createdAt} className="text-white/50">
          {formatDate(comment.createdAt, { timeZone })}
        </time>
        {comment.isEdited && <span className="text-xs text-white/40">(edited)</span>}
      </header>
      <p className="mt-1 whitespace-pre-wrap break-words text-white/80">{comment.content}</p>
      {canWrite && (
        <div className="mt-2 flex flex-wrap items-center gap-1 text-white/60">
          <Button
            type="button"
            variant="ghost"
            size="sm"
            aria-pressed={comment.userHasLiked}
            aria-label={`Like (${comment.likes})`}
            onClick={() => onReact(comment, "like")}
            className={comment.userHasLiked ? "text-white" : undefined}
          >
            <ThumbsUp className="h-4 w-4" />
            <span>{comment.likes}</span>
          </Button>
          <Button
            type="button"
            variant="ghost"
            size="sm"
            aria-pressed={comment.userHasDisliked}
            aria-label={`Dislike (${comment.dislikes})`}
            onClick={() => onReact(comment, "dislike")}
            className={comment.userHasDisliked ? "text-white" : undefined}
          >
            <ThumbsDown className="h-4 w-4" />
            <span>{comment.dislikes}</span>
          </Button>
          {onReply && (
            <Button type="button" variant="ghost" size="sm" onClick={() => onReply(comment)}>
              <Reply className="h-4 w-4" />
              Reply
            </Button>
          )}
          {comment.canDelete ? (
            <Button type="button" variant="ghost" size="sm" onClick={() => onDelete(comment)}>
              <Trash2 className="h-4 w-4" />
              Delete
            </Button>
          ) : (
            <Button type="button" variant="ghost" size="sm" onClick={() => onReport(comment)}>
              <Flag className="h-4 w-4" />
              Report
            </Button>
          )}
        </div>
      )}
    </article>
  );
}

export interface ModelCommentsProps {
  modelId: string;
  canWrite?: boolean;
}

export function ModelComments({ modelId, canWrite = true }: ModelCommentsProps) {
  const { isAuthenticated } = useAuth();
  const [comments, setComments] = useState<CommentItem[]>([]);
  const [totalCount, setTotalCount] = useState(0);
  const [page, setPage] = useState(1);
  const [totalPages, setTotalPages] = useState(0);
  const [loading, setLoading] = useState(false);
  const [loadError, setLoadError] = useState<string | null>(null);
  const [replyingTo, setReplyingTo] = useState<string | null>(null);
  const [reportingComment, setReportingComment] = useState<CommentItem | null>(null);
  const [reportReason, setReportReason] = useState<CommentReportReason>("Spam");
  const [reportDescription, setReportDescription] = useState("");
  const [reportSubmitting, setReportSubmitting] = useState(false);

  const target: CommentTarget = { targetId: modelId, targetType: "Model" };

  const load = useCallback(
    async (nextPage: number) => {
      setLoading(true);
      setLoadError(null);
      try {
        const result = await getComments({ targetId: modelId, targetType: "Model" }, nextPage, PAGE_SIZE);
        const nextComments = result.comments ?? [];
        setComments((previous) =>
          nextPage === 1 ? nextComments : [...previous, ...nextComments]
        );
        setTotalCount(result.totalCount);
        setTotalPages(result.totalPages);
        setPage(nextPage);
      } catch (error) {
        setLoadError(commentErrorMessage(error, "Comments could not be loaded."));
      } finally {
        setLoading(false);
      }
    },
    [modelId]
  );

  useEffect(() => {
    if (isAuthenticated) {
      load(1);
    }
  }, [isAuthenticated, load]);

  const handleCreate = async (content: string): Promise<boolean> => {
    try {
      const created = await createComment(target, content);
      setComments((previous) => [{ ...created, replies: created.replies ?? [] }, ...previous]);
      setTotalCount((count) => count + 1);
      return true;
    } catch (error) {
      toast.error(commentErrorMessage(error, "Your comment could not be posted."));
      return false;
    }
  };

  const handleReply = async (parent: CommentItem, content: string): Promise<boolean> => {
    try {
      const created = await createComment(target, content, parent.id);
      setComments((previous) =>
        updateCommentInTree(previous, parent.id, (comment) => ({
          ...comment,
          replies: [...comment.replies, { ...created, replies: [] }],
        }))
      );
      setReplyingTo(null);
      return true;
    } catch (error) {
      toast.error(commentErrorMessage(error, "Your reply could not be posted."));
      return false;
    }
  };

  const handleReact = async (comment: CommentItem, reaction: CommentReaction) => {
    const active = reaction === "like" ? comment.userHasLiked : comment.userHasDisliked;
    try {
      const result = active
        ? await removeCommentReaction(comment.id, reaction)
        : await reactToComment(comment.id, reaction);
      setComments((previous) => updateCommentInTree(previous, comment.id, (c) => applyReaction(c, result)));
    } catch (error) {
      toast.error(commentErrorMessage(error, "Your reaction could not be saved."));
    }
  };

  const handleDelete = async (comment: CommentItem) => {
    if (!window.confirm("Delete this comment?")) {
      return;
    }
    try {
      await deleteComment(comment.id);
      setComments((previous) => removeCommentFromTree(previous, comment.id));
      if (!comment.parentCommentId) {
        setTotalCount((count) => Math.max(0, count - 1));
      }
      toast.success("Comment deleted");
    } catch (error) {
      toast.error(commentErrorMessage(error, "The comment could not be deleted."));
    }
  };

  const openReportDialog = (comment: CommentItem) => {
    setReportingComment(comment);
    setReportReason("Spam");
    setReportDescription("");
  };

  const closeReportDialog = () => {
    if (reportSubmitting) {
      return;
    }
    setReportingComment(null);
  };

  const submitReport = async () => {
    if (!reportingComment || reportSubmitting) {
      return;
    }
    setReportSubmitting(true);
    try {
      await reportComment(reportingComment.id, reportReason, reportDescription.trim());
      toast.success("Thanks, a moderator will review this comment.");
      setReportingComment(null);
    } catch (error) {
      toast.error(commentErrorMessage(error, "The report could not be sent."));
    } finally {
      setReportSubmitting(false);
    }
  };

  return (
    <Card variant="glass" className="border-white/20">
      <CardHeader>
        <CardTitle className="flex items-center gap-2 text-white">
          <MessageSquare className="h-5 w-5" />
          Comments{isAuthenticated && totalCount > 0 ? ` (${totalCount})` : ""}
        </CardTitle>
      </CardHeader>
      <CardContent className="space-y-6">
        {!isAuthenticated ? (
          <p className="text-white/70">
            <Link href="/login" className="font-medium text-white underline">
              Sign in
            </Link>{" "}
            to read and join the discussion.
          </p>
        ) : (
          <>
            {canWrite && (
              <CommentComposer
                label="Write a comment"
                submitLabel="Post comment"
                placeholder="Share feedback, print settings, or questions"
                onSubmit={handleCreate}
              />
            )}

            {loadError && (
              <div role="alert" className="flex items-center justify-between gap-2 text-sm text-red-300">
                <span>{loadError}</span>
                <Button type="button" variant="outline" size="sm" onClick={() => load(1)}>
                  Retry
                </Button>
              </div>
            )}

            {!loadError && !loading && comments.length === 0 && (
              <p className="text-white/60">No comments yet. Start the conversation.</p>
            )}

            <ul className="space-y-6">
              {comments.map((comment) => (
                <li key={comment.id} className="space-y-3">
                  <CommentRow
                    comment={comment}
                    canWrite={canWrite}
                    onReact={handleReact}
                    onReply={canWrite ? (c) => setReplyingTo(replyingTo === c.id ? null : c.id) : undefined}
                    onDelete={handleDelete}
                    onReport={openReportDialog}
                  />
                  {comment.replies.length > 0 && (
                    <ul className="ml-4 space-y-3">
                      {comment.replies.map((reply) => (
                        <li key={reply.id}>
                          <CommentRow
                            comment={reply}
                            isReply
                            canWrite={canWrite}
                            onReact={handleReact}
                            onDelete={handleDelete}
                            onReport={openReportDialog}
                          />
                        </li>
                      ))}
                    </ul>
                  )}
                  {canWrite && replyingTo === comment.id && (
                    <div className="ml-4">
                      <CommentComposer
                        label={`Reply to ${comment.authorUsername}`}
                        submitLabel="Post reply"
                        placeholder="Write a reply"
                        autoFocus
                        onSubmit={(content) => handleReply(comment, content)}
                        onCancel={() => setReplyingTo(null)}
                      />
                    </div>
                  )}
                </li>
              ))}
            </ul>

            {loading && <CommentSkeleton count={3} />}

            {!loading && page < totalPages && (
              <Button type="button" variant="outline" size="sm" onClick={() => load(page + 1)}>
                Load more comments
              </Button>
            )}
          </>
        )}
      </CardContent>

      <Dialog open={reportingComment != null} onOpenChange={(open) => !open && closeReportDialog()}>
        <DialogContent className="border-white/20 bg-slate-900/95 text-white sm:max-w-md">
          <DialogHeader>
            <DialogTitle>Report comment</DialogTitle>
            <DialogDescription className="text-white/70">
              Tell moderators why this comment should be reviewed.
            </DialogDescription>
          </DialogHeader>
          <h3 className="sr-only" id="report-reason-label">
            Report reason
          </h3>
          <div className="space-y-2">
            <p className="text-sm font-medium text-white/80">Reason</p>
            <div className="flex flex-wrap gap-2" role="radiogroup" aria-labelledby="report-reason-label">
              {COMMENT_REPORT_REASONS.map((option) => (
                <Button
                  key={option.value}
                  type="button"
                  size="sm"
                  variant={reportReason === option.value ? "glass" : "outline"}
                  aria-pressed={reportReason === option.value}
                  onClick={() => setReportReason(option.value)}
                >
                  {option.label}
                </Button>
              ))}
            </div>
          </div>
          <div className="space-y-2">
            <label htmlFor="report-comment-details" className="text-sm font-medium text-white/80">
              Details
            </label>
            <Textarea
              id="report-comment-details"
              value={reportDescription}
              maxLength={1000}
              placeholder="What is wrong with this comment?"
              onChange={(event) => setReportDescription(event.target.value)}
              className="min-h-24 text-white"
            />
          </div>
          <DialogFooter>
            <Button
              type="button"
              variant="outline"
              disabled={reportSubmitting}
              onClick={closeReportDialog}
              className="border-white/20 text-white/80"
            >
              Cancel
            </Button>
            <Button type="button" variant="glass" disabled={reportSubmitting} onClick={submitReport}>
              {reportSubmitting ? "Sending..." : "Submit report"}
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </Card>
  );
}
