"use client";

import * as React from "react";
import {
  AlertTriangle,
  CheckCircle2,
  Info,
  OctagonAlert,
  type LucideIcon,
} from "lucide-react";
import { Button } from "@/components/primitives/button";
import { Skeleton } from "@/components/ui/glass/skeleton";
import { cn } from "@/lib/utils";

export type AdminTone =
  | "success"
  | "warning"
  | "danger"
  | "info"
  | "accent"
  | "neutral";

const PILL_TONES: Record<AdminTone, string> = {
  success: "bg-emerald-400/10 text-emerald-300 ring-emerald-400/25",
  warning: "bg-amber-400/10 text-amber-200 ring-amber-400/25",
  danger: "bg-red-400/10 text-red-300 ring-red-400/25",
  info: "bg-sky-400/10 text-sky-300 ring-sky-400/25",
  accent: "bg-primary/15 text-primary ring-primary/30",
  neutral: "bg-white/5 text-white/65 ring-white/15",
};

const DOT_TONES: Record<AdminTone, string> = {
  success: "bg-emerald-400",
  warning: "bg-amber-300",
  danger: "bg-red-400",
  info: "bg-sky-400",
  accent: "bg-primary",
  neutral: "bg-white/40",
};

interface StatusPillProps {
  tone?: AdminTone;
  dot?: boolean;
  icon?: LucideIcon;
  children: React.ReactNode;
  className?: string;
  style?: React.CSSProperties;
}

export function StatusPill({
  tone = "neutral",
  dot = true,
  icon: Icon,
  children,
  className,
  style,
}: StatusPillProps) {
  return (
    <span
      style={style}
      className={cn(
        "inline-flex w-fit shrink-0 items-center gap-1.5 whitespace-nowrap rounded-full px-2.5 py-0.5 text-xs font-medium ring-1 ring-inset",
        PILL_TONES[tone],
        className
      )}
    >
      {Icon ? (
        <Icon className="size-3" aria-hidden />
      ) : (
        dot && (
          <span
            className={cn("size-1.5 rounded-full", DOT_TONES[tone])}
            aria-hidden
          />
        )
      )}
      {children}
    </span>
  );
}

const NOTICE_TONES: Record<
  Exclude<AdminTone, "accent" | "neutral">,
  { box: string; icon: string; Icon: LucideIcon }
> = {
  info: {
    box: "border-sky-400/25 bg-sky-400/[0.07]",
    icon: "text-sky-300",
    Icon: Info,
  },
  success: {
    box: "border-emerald-400/25 bg-emerald-400/[0.07]",
    icon: "text-emerald-300",
    Icon: CheckCircle2,
  },
  warning: {
    box: "border-amber-400/30 bg-amber-400/[0.08]",
    icon: "text-amber-300",
    Icon: AlertTriangle,
  },
  danger: {
    box: "border-red-400/30 bg-red-400/[0.08]",
    icon: "text-red-300",
    Icon: OctagonAlert,
  },
};

interface AdminNoticeProps {
  tone?: keyof typeof NOTICE_TONES;
  title?: string;
  action?: React.ReactNode;
  children?: React.ReactNode;
  className?: string;
}

export function AdminNotice({
  tone = "info",
  title,
  action,
  children,
  className,
}: AdminNoticeProps) {
  const { box, icon, Icon } = NOTICE_TONES[tone];
  return (
    <div
      role={tone === "danger" || tone === "warning" ? "alert" : "status"}
      className={cn(
        "flex flex-wrap items-start gap-3 rounded-lg border px-4 py-3 text-sm",
        box,
        className
      )}
    >
      <Icon className={cn("mt-0.5 size-4 shrink-0", icon)} aria-hidden />
      <div className="min-w-0 flex-1 space-y-0.5">
        {title && <p className="font-medium text-white">{title}</p>}
        {children && (
          <div className="text-pretty text-white/75">{children}</div>
        )}
      </div>
      {action && <div className="shrink-0">{action}</div>}
    </div>
  );
}

interface AdminEmptyStateProps {
  icon?: LucideIcon;
  title: string;
  description?: React.ReactNode;
  action?: React.ReactNode;
  className?: string;
}

export function AdminEmptyState({
  icon: Icon,
  title,
  description,
  action,
  className,
}: AdminEmptyStateProps) {
  return (
    <div
      className={cn(
        "flex flex-col items-center gap-3 px-6 py-12 text-center",
        className
      )}
    >
      {Icon && (
        <span
          className="flex size-11 items-center justify-center rounded-xl bg-white/[0.07] text-white/60"
          aria-hidden
        >
          <Icon className="size-5" />
        </span>
      )}
      <div className="max-w-sm space-y-1">
        <p className="text-sm font-medium text-white">{title}</p>
        {description && (
          <p className="text-pretty text-sm text-white/55">{description}</p>
        )}
      </div>
      {action}
    </div>
  );
}

interface AdminErrorStateProps {
  message: string;
  onRetry?: () => void;
  className?: string;
}

export function AdminErrorState({
  message,
  onRetry,
  className,
}: AdminErrorStateProps) {
  return (
    <div
      role="alert"
      className={cn(
        "flex flex-col items-center gap-3 rounded-xl border border-red-400/25 bg-red-400/[0.06] px-6 py-10 text-center",
        className
      )}
    >
      <OctagonAlert className="size-6 text-red-300" aria-hidden />
      <p className="max-w-md text-pretty text-sm font-medium text-red-200">
        {message}
      </p>
      {onRetry && (
        <Button variant="outline" size="sm" onClick={onRetry}>
          Retry
        </Button>
      )}
    </div>
  );
}

export function AdminSectionSkeleton({
  rows = 3,
  className,
}: {
  rows?: number;
  className?: string;
}) {
  return (
    <div
      className={cn("overflow-hidden rounded-xl glass-bg", className)}
      aria-busy="true"
      aria-label="Loading"
    >
      <div className="flex items-start gap-4 border-b border-white/[0.08] px-5 py-4">
        <Skeleton className="size-8 shrink-0 rounded-lg" />
        <div className="flex-1 space-y-2">
          <Skeleton className="h-4 w-40" />
          <Skeleton className="h-3 w-64 max-w-full" />
        </div>
      </div>
      <div className="px-5 pb-2 pt-1">
        {Array.from({ length: rows }).map((_, i) => (
          <div
            key={i}
            className="flex items-center justify-between gap-6 border-b border-white/[0.07] py-4 last:border-0"
          >
            <div className="flex-1 space-y-1.5">
              <Skeleton className="h-4 w-36" />
              <Skeleton className="h-3 w-56 max-w-full" />
            </div>
            <Skeleton className="h-9 w-48 max-w-[40%]" />
          </div>
        ))}
      </div>
    </div>
  );
}

export function RolePill({
  name,
  color,
  className,
}: {
  name: string;
  color?: string | null;
  className?: string;
}) {
  return (
    <span
      className={cn(
        "inline-flex w-fit shrink-0 items-center gap-1.5 whitespace-nowrap rounded-full bg-white/5 px-2.5 py-0.5 text-xs font-medium text-white/90 ring-1 ring-inset ring-white/15",
        className
      )}
    >
      <span
        className="size-2 rounded-full"
        style={{ backgroundColor: color || "#94a3b8" }}
        aria-hidden
      />
      {name}
    </span>
  );
}
