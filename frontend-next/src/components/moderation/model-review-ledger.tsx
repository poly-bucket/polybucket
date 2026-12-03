"use client";

import Link from "next/link";
import type { LucideIcon } from "lucide-react";
import {
  AdminEmptyState,
  AdminErrorState,
  AdminNotice,
  AdminTableFooter,
  adminTableCellClass,
  adminTableHeadClass,
  adminTableRowClass,
} from "@/components/admin/kit";
import {
  Table,
  TableBody,
  TableHead,
  TableHeader,
  TableRow,
} from "@/components/ui/table";
import { Skeleton } from "@/components/ui/glass/skeleton";
import { TableRowsSkeleton } from "@/components/ui/skeletons";
import { cn } from "@/lib/utils";

export type ReviewTone = "queue" | "approved" | "rejected";

const TONE_RULE: Record<ReviewTone, string> = {
  queue: "border-l-[#e4b15a]",
  approved: "border-l-[#8fbfa8]",
  rejected: "border-l-[#d4a0a6]",
};

export function formatReviewDate(value?: string | null): string {
  if (!value) return "";
  const date = new Date(value);
  if (Number.isNaN(date.getTime())) return "";
  return new Intl.DateTimeFormat(undefined, {
    month: "short",
    day: "numeric",
    year: "numeric",
    hour: "numeric",
    minute: "2-digit",
  }).format(date);
}

export function ReviewDate({ value }: { value?: string | null }) {
  const label = formatReviewDate(value);
  if (!label || !value) {
    return <span className="text-white/35">—</span>;
  }
  const date = new Date(value);
  return (
    <time
      dateTime={Number.isNaN(date.getTime()) ? undefined : date.toISOString()}
      className="font-mono text-[13px] tabular-nums text-white/75"
    >
      {label}
    </time>
  );
}

export function ReviewPerson({ name }: { name?: string | null }) {
  const label = name?.trim();
  if (!label) {
    return <span className="text-white/35">—</span>;
  }
  return <span className="text-white/85">{label}</span>;
}

export function ModelNameLink({
  id,
  name,
  fileFormat,
}: {
  id: string;
  name: string;
  fileFormat?: string;
}) {
  return (
    <div className="flex min-w-0 items-baseline gap-2">
      <Link
        href={`/models/${id}`}
        className="truncate font-medium text-white underline-offset-4 transition-colors hover:text-white/80 focus-visible:rounded-sm focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-primary/70"
      >
        {name}
      </Link>
      {fileFormat ? (
        <span className="shrink-0 font-mono text-[11px] uppercase tracking-[0.08em] text-white/40">
          {fileFormat}
        </span>
      ) : null}
    </div>
  );
}

export const reviewHeadClass = adminTableHeadClass;
export const reviewCellClass = adminTableCellClass;
export const reviewRowClass = adminTableRowClass;

interface ModelReviewLedgerProps {
  tone: ReviewTone;
  summary: string;
  loading: boolean;
  error: string | null;
  onRetry: () => void;
  isEmpty: boolean;
  emptyIcon: LucideIcon;
  emptyTitle: string;
  emptyDescription: string;
  page: number;
  pageSize: number;
  totalCount: number;
  onPageChange: (page: number) => void;
  presentation?: "table" | "cards";
  head?: React.ReactNode;
  mobile?: React.ReactNode;
  children: React.ReactNode;
}

export function ModelReviewLedger({
  tone,
  summary,
  loading,
  error,
  onRetry,
  isEmpty,
  emptyIcon,
  emptyTitle,
  emptyDescription,
  page,
  pageSize,
  totalCount,
  onPageChange,
  presentation = "table",
  head,
  mobile,
  children,
}: ModelReviewLedgerProps) {
  const totalPages = Math.max(1, Math.ceil(totalCount / pageSize));

  return (
    <div className="space-y-3">
      <p className="max-w-2xl text-pretty text-sm text-white/55">{summary}</p>

      {loading && isEmpty ? (
        <div
          className={cn(
            "overflow-hidden rounded-xl border border-white/10 border-l-2 glass-bg",
            TONE_RULE[tone]
          )}
          aria-busy="true"
        >
          {presentation === "cards" ? <ReviewCardSkeleton /> : <TableRowsSkeleton rows={6} />}
        </div>
      ) : error && isEmpty ? (
        <AdminErrorState message={error} onRetry={onRetry} />
      ) : (
        <div
          className={cn(
            "overflow-hidden rounded-xl border border-white/10 border-l-2 glass-bg",
            TONE_RULE[tone]
          )}
        >
          {error ? (
            <div className="border-b border-white/10 p-3">
              <AdminNotice
                tone="danger"
                action={
                  <button
                    type="button"
                    onClick={onRetry}
                    className="h-10 rounded-md px-3 text-sm text-white/80 transition-colors hover:bg-white/10 hover:text-white focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-primary/70 active:scale-[0.96]"
                  >
                    Retry
                  </button>
                }
              >
                {error}
              </AdminNotice>
            </div>
          ) : null}
          {isEmpty ? (
            <AdminEmptyState
              icon={emptyIcon}
              title={emptyTitle}
              description={emptyDescription}
            />
          ) : presentation === "cards" ? (
            <div className="divide-y divide-white/[0.06]">{children}</div>
          ) : (
            <>
              {mobile ? (
                <div className="divide-y divide-white/[0.06] md:hidden">{mobile}</div>
              ) : null}
              <div className={cn(mobile && "hidden md:block")}>
                <Table>
                  <TableHeader className="bg-black/20">
                    <TableRow className="border-white/[0.08] hover:bg-transparent">
                      {head}
                    </TableRow>
                  </TableHeader>
                  <TableBody>{children}</TableBody>
                </Table>
              </div>
            </>
          )}
          <AdminTableFooter
            page={page}
            pageSize={pageSize}
            totalCount={totalCount}
            totalPages={totalPages}
            noun="models"
            onPageChange={onPageChange}
          />
        </div>
      )}
    </div>
  );
}

function ReviewCardSkeleton() {
  return (
    <div className="divide-y divide-white/[0.06]">
      {Array.from({ length: 3 }).map((_, index) => (
        <div key={index} className="flex items-center gap-5 px-4 py-4">
          <Skeleton className="size-[4.5rem] shrink-0 rounded-lg" />
          <div className="min-w-0 flex-1 space-y-2">
            <Skeleton className="h-4 w-40" />
            <Skeleton className="h-3 w-32" />
            <Skeleton className="h-3 w-full max-w-md" />
          </div>
          <Skeleton className="hidden h-10 w-28 rounded-md sm:block" />
          <Skeleton className="hidden h-10 w-32 rounded-md sm:block" />
        </div>
      ))}
    </div>
  );
}

export function ReviewRecord({
  title,
  fields,
  children,
}: {
  title: React.ReactNode;
  fields: { label: string; value: React.ReactNode; wide?: boolean }[];
  children?: React.ReactNode;
}) {
  return (
    <article className="space-y-3 px-4 py-4">
      <div className="min-w-0">{title}</div>
      <dl className="grid grid-cols-2 gap-x-4 gap-y-3">
        {fields.map((field) => (
          <div key={field.label} className={cn("min-w-0", field.wide && "col-span-2")}>
            <dt className="font-mono text-[10px] uppercase tracking-[0.12em] text-white/40">
              {field.label}
            </dt>
            <dd className="mt-1 text-sm text-white/80">{field.value}</dd>
          </div>
        ))}
      </dl>
      {children}
    </article>
  );
}

export function ReviewColumn({
  className,
  children,
}: {
  className?: string;
  children: React.ReactNode;
}) {
  return <TableHead className={cn(reviewHeadClass, className)}>{children}</TableHead>;
}
