"use client";

import * as React from "react";
import { Search, X } from "lucide-react";
import { Input } from "@/components/primitives/input";
import { DataTablePagination } from "@/components/primitives/pagination";
import { cn } from "@/lib/utils";

export const adminTableHeadClass =
  "px-4 py-3 text-left font-mono text-[11px] font-medium uppercase tracking-[0.12em] text-white/45 whitespace-nowrap";

export const adminTableCellClass = "px-4 py-3 align-middle";

export const adminTableRowClass =
  "border-b border-white/[0.06] transition-colors last:border-b-0 hover:bg-white/[0.04]";

export const adminCheckboxClass =
  "size-4 cursor-pointer rounded border-white/30 bg-white/10 accent-[var(--primary)]";

export function AdminToolbar({
  className,
  children,
}: {
  className?: string;
  children: React.ReactNode;
}) {
  return (
    <div
      className={cn(
        "flex flex-wrap items-center gap-2 rounded-xl glass-bg p-3",
        className
      )}
    >
      {children}
    </div>
  );
}

interface AdminSearchInputProps {
  value: string;
  onChange: (value: string) => void;
  placeholder: string;
  label?: string;
  className?: string;
}

export function AdminSearchInput({
  value,
  onChange,
  placeholder,
  label,
  className,
}: AdminSearchInputProps) {
  return (
    <div className={cn("relative min-w-[14rem] flex-1", className)}>
      <Input
        variant="glass"
        type="search"
        aria-label={label ?? placeholder}
        icon={<Search className="size-4" />}
        placeholder={placeholder}
        value={value}
        onChange={(e) => onChange(e.target.value)}
        className="pr-9 text-white placeholder:text-white/45 [&::-webkit-search-cancel-button]:hidden"
      />
      {value && (
        <button
          type="button"
          onClick={() => onChange("")}
          aria-label="Clear search"
          className="absolute right-2 top-1/2 z-10 flex size-6 -translate-y-1/2 items-center justify-center rounded text-white/50 transition-colors hover:text-white"
        >
          <X className="size-3.5" />
        </button>
      )}
    </div>
  );
}

interface AdminTableFooterProps {
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
  noun: string;
  onPageChange: (page: number) => void;
  className?: string;
}

export function AdminTableFooter({
  page,
  pageSize,
  totalCount,
  totalPages,
  noun,
  onPageChange,
  className,
}: AdminTableFooterProps) {
  if (totalCount <= 0) return null;
  const from = (page - 1) * pageSize + 1;
  const to = Math.min(page * pageSize, totalCount);

  return (
    <div
      className={cn(
        "flex flex-col gap-3 border-t border-white/[0.08] bg-black/15 px-4 py-3 sm:flex-row sm:items-center sm:justify-between",
        className
      )}
    >
      <p className="font-mono text-xs tabular-nums text-white/50">
        {from}–{to} of {totalCount.toLocaleString()} {noun}
      </p>
      {totalPages > 1 && (
        <div className="[&>nav]:mx-0 [&>nav]:w-auto">
          <DataTablePagination
            page={page}
            totalPages={totalPages}
            onPageChange={onPageChange}
          />
        </div>
      )}
    </div>
  );
}

export function AdminBulkBar({
  count,
  noun,
  onClear,
  children,
}: {
  count: number;
  noun: string;
  onClear: () => void;
  children: React.ReactNode;
}) {
  if (count === 0) return null;
  return (
    <div
      className="flex flex-wrap items-center gap-2 rounded-xl border border-primary/30 bg-primary/10 px-3 py-2"
      role="region"
      aria-label="Bulk actions"
    >
      <p className="mr-auto text-sm text-white">
        <span className="font-mono tabular-nums">{count}</span> {noun} selected
      </p>
      {children}
      <button
        type="button"
        onClick={onClear}
        className="rounded px-2 py-1 text-xs text-white/60 transition-colors hover:text-white"
      >
        Clear
      </button>
    </div>
  );
}
