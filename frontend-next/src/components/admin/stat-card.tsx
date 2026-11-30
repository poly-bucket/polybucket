"use client";

import * as React from "react";
import type { LucideIcon } from "lucide-react";
import { cn } from "@/lib/utils";

interface StatCardProps {
  icon: LucideIcon;
  value: React.ReactNode;
  label: string;
  hint?: React.ReactNode;
  colorClass?: string;
  className?: string;
}

export function StatCard({
  icon: Icon,
  value,
  label,
  hint,
  colorClass = "text-sky-300",
  className,
}: StatCardProps) {
  return (
    <div
      className={cn(
        "relative min-w-0 overflow-hidden rounded-xl glass-bg p-4",
        className
      )}
    >
      <div className="flex items-center justify-between gap-3">
        <p className="truncate font-mono text-[11px] uppercase tracking-[0.14em] text-white/50">
          {label}
        </p>
        <Icon className={cn("size-4 shrink-0", colorClass)} aria-hidden />
      </div>
      <p className="mt-3 truncate text-3xl font-semibold tabular-nums tracking-tight text-white">
        {value}
      </p>
      {hint && <p className="mt-1 truncate text-xs text-white/50">{hint}</p>}
    </div>
  );
}
