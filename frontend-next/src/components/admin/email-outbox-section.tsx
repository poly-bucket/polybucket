"use client";

import { useCallback, useEffect, useState } from "react";
import { Inbox, RefreshCw, RotateCcw } from "lucide-react";
import { toast } from "sonner";
import {
  AdminEmptyState,
  AdminErrorState,
  AdminSection,
  StatusPill,
  adminTableCellClass,
  adminTableHeadClass,
  adminTableRowClass,
  type AdminTone,
} from "@/components/admin/kit";
import { Button } from "@/components/primitives/button";
import { DataTablePagination } from "@/components/primitives/pagination";
import { TableRowsSkeleton } from "@/components/ui/skeletons";
import {
  getEmailApiErrorMessage,
  getEmailOutbox,
  retryEmailMessage,
  type EmailMessageStatus,
  type EmailOutboxPage,
} from "@/lib/services/emailService";

const STATUS_FILTERS: { value: EmailMessageStatus | "All"; label: string }[] = [
  { value: "All", label: "All" },
  { value: "Pending", label: "Pending" },
  { value: "Sending", label: "Sending" },
  { value: "Failed", label: "Retrying" },
  { value: "DeadLetter", label: "Dead-lettered" },
  { value: "Sent", label: "Sent" },
];

const STATUS_TONES: Record<EmailMessageStatus, AdminTone> = {
  Pending: "info",
  Sending: "accent",
  Sent: "success",
  Failed: "warning",
  DeadLetter: "danger",
};

const STATUS_LABELS: Record<EmailMessageStatus, string> = {
  Pending: "Pending",
  Sending: "Sending",
  Sent: "Sent",
  Failed: "Retrying",
  DeadLetter: "Dead-lettered",
};

export function EmailOutboxSection() {
  const [status, setStatus] = useState<EmailMessageStatus | "All">("All");
  const [page, setPage] = useState(1);
  const [data, setData] = useState<EmailOutboxPage | null>(null);
  const [loading, setLoading] = useState(true);
  const [retrying, setRetrying] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);

  const load = useCallback(async () => {
    try {
      setLoading(true);
      setError(null);
      setData(await getEmailOutbox(status === "All" ? undefined : status, page, 25));
    } catch (err) {
      setError(getEmailApiErrorMessage(err, "Failed to load the email outbox"));
    } finally {
      setLoading(false);
    }
  }, [status, page]);

  useEffect(() => {
    load();
  }, [load]);

  const retry = async (id: string) => {
    setRetrying(id);
    try {
      await retryEmailMessage(id);
      toast.success("Email queued for another attempt");
      await load();
    } catch (err) {
      toast.error(getEmailApiErrorMessage(err, "Failed to retry email"));
    } finally {
      setRetrying(null);
    }
  };

  return (
    <AdminSection
      icon={Inbox}
      title="Email Outbox"
      description="Every email is queued here first and retried automatically if delivery fails."
      className="mt-6"
      actions={
        <Button size="sm" variant="ghost" onClick={load} aria-label="Refresh outbox">
          <RefreshCw className={loading ? "size-4 animate-spin" : "size-4"} />
        </Button>
      }
      bodyClassName="px-0 pb-0"
    >
      <div
        role="group"
        aria-label="Filter by status"
        className="flex flex-wrap items-center gap-1.5 border-b border-white/[0.08] px-5 py-3"
      >
        {STATUS_FILTERS.map((filter) => {
          const count =
            filter.value === "All"
              ? undefined
              : data?.statusCounts?.[filter.value as EmailMessageStatus];
          return (
            <Button
              key={filter.value}
              size="sm"
              variant={status === filter.value ? "default" : "ghost"}
              aria-pressed={status === filter.value}
              onClick={() => {
                setStatus(filter.value);
                setPage(1);
              }}
            >
              {filter.label}
              {count !== undefined && (
                <span className="ml-1 font-mono text-xs tabular-nums text-white/60">
                  ({count})
                </span>
              )}
            </Button>
          );
        })}
      </div>

      {error && (
        <div className="p-5">
          <AdminErrorState message={error} onRetry={load} />
        </div>
      )}

      {loading && !data ? (
        <div className="px-5 py-4">
          <TableRowsSkeleton variant="default" rows={6} />
        </div>
      ) : data && data.items.length === 0 ? (
        <AdminEmptyState
          icon={Inbox}
          title="No emails match this filter."
          description="Messages appear here as soon as PolyBucket queues one, such as a verification or password reset."
        />
      ) : (
        data && (
          <div className="overflow-x-auto">
            <table className="w-full text-left text-sm text-white/80">
              <thead className="border-b border-white/[0.08] bg-black/10">
                <tr>
                  <th className={adminTableHeadClass}>Template</th>
                  <th className={adminTableHeadClass}>Recipient</th>
                  <th className={adminTableHeadClass}>Status</th>
                  <th className={adminTableHeadClass}>Attempts</th>
                  <th className={adminTableHeadClass}>Created</th>
                  <th className={adminTableHeadClass}>Details</th>
                  <th className={adminTableHeadClass}>
                    <span className="sr-only">Actions</span>
                  </th>
                </tr>
              </thead>
              <tbody>
                {data.items.map((item) => (
                  <tr key={item.id} className={`${adminTableRowClass} align-top`}>
                    <td className={adminTableCellClass}>{item.template}</td>
                    <td className={`${adminTableCellClass} break-all`}>{item.recipient}</td>
                    <td className={adminTableCellClass}>
                      <StatusPill tone={STATUS_TONES[item.status]}>
                        {STATUS_LABELS[item.status]}
                      </StatusPill>
                    </td>
                    <td className={`${adminTableCellClass} font-mono tabular-nums`}>
                      {item.attempts}
                    </td>
                    <td className={`${adminTableCellClass} whitespace-nowrap text-white/60`}>
                      {new Date(item.createdAt).toLocaleString()}
                    </td>
                    <td className={`${adminTableCellClass} max-w-xs text-xs text-white/60`}>
                      {item.status === "Sent" && item.sentAt
                        ? `Sent ${new Date(item.sentAt).toLocaleString()}`
                        : item.status === "Failed"
                          ? `Next attempt ${new Date(item.nextAttemptAt).toLocaleString()}${item.lastError ? `: ${item.lastError}` : ""}`
                          : item.lastError ?? ""}
                    </td>
                    <td className={`${adminTableCellClass} text-right`}>
                      {(item.status === "Failed" || item.status === "DeadLetter") && (
                        <Button
                          size="sm"
                          variant="outline"
                          onClick={() => retry(item.id)}
                          disabled={retrying === item.id}
                        >
                          <RotateCcw className="mr-1 size-3" />
                          Retry now
                        </Button>
                      )}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
            {data.totalPages > 1 && (
              <div className="border-t border-white/[0.08] bg-black/15 px-4 py-3">
                <DataTablePagination page={data.page} totalPages={data.totalPages} onPageChange={setPage} />
              </div>
            )}
          </div>
        )
      )}
    </AdminSection>
  );
}
