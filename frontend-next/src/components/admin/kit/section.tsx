"use client";

import * as React from "react";
import type { LucideIcon } from "lucide-react";
import { Button } from "@/components/primitives/button";
import { cn } from "@/lib/utils";

interface AdminSectionProps {
  title: string;
  description?: React.ReactNode;
  icon?: LucideIcon;
  status?: React.ReactNode;
  actions?: React.ReactNode;
  tone?: "default" | "danger";
  children: React.ReactNode;
  className?: string;
  bodyClassName?: string;
  id?: string;
}

export function AdminSection({
  title,
  description,
  icon: Icon,
  status,
  actions,
  tone = "default",
  children,
  className,
  bodyClassName,
  id,
}: AdminSectionProps) {
  const headingId = React.useId();

  return (
    <section
      id={id}
      aria-labelledby={headingId}
      className={cn(
        "min-w-0 scroll-mt-6 overflow-hidden rounded-xl glass-bg",
        tone === "danger" && "border-red-400/30",
        className
      )}
    >
      <header className="flex flex-wrap items-start gap-x-4 gap-y-3 border-b border-white/[0.08] px-5 py-4">
        {Icon && (
          <span
            className={cn(
              "mt-0.5 flex size-8 shrink-0 items-center justify-center rounded-lg",
              tone === "danger"
                ? "bg-red-400/15 text-red-300"
                : "bg-white/10 text-white/80"
            )}
            aria-hidden
          >
            <Icon className="size-4" />
          </span>
        )}
        <div className="min-w-0 flex-1">
          <h3
            id={headingId}
            className="text-base font-semibold leading-snug text-white"
          >
            {title}
          </h3>
          {description && (
            <p className="mt-0.5 text-pretty text-sm text-white/60">
              {description}
            </p>
          )}
        </div>
        {(status || actions) && (
          <div className="flex shrink-0 flex-wrap items-center gap-2">
            {status}
            {actions}
          </div>
        )}
      </header>
      <div className={cn("min-w-0 px-5 pb-5 pt-1", bodyClassName)}>
        {children}
      </div>
    </section>
  );
}

export function AdminSubheading({
  children,
  className,
}: {
  children: React.ReactNode;
  className?: string;
}) {
  return (
    <div
      className={cn(
        "border-b border-white/[0.06] pb-2 pt-6 font-mono text-[11px] uppercase tracking-[0.14em] text-white/40 first:pt-4",
        className
      )}
    >
      {children}
    </div>
  );
}

interface AdminSectionFooterProps {
  onSave?: () => void;
  onCancel?: () => void;
  onReset?: () => void;
  isSaving?: boolean;
  isDirty?: boolean;
  submit?: boolean;
  saveLabel?: string;
  className?: string;
  children?: React.ReactNode;
}

export function AdminSectionFooter({
  onSave,
  onCancel,
  onReset,
  isSaving = false,
  isDirty = false,
  submit = false,
  saveLabel = "Save changes",
  className,
  children,
}: AdminSectionFooterProps) {
  return (
    <div
      className={cn(
        "-mx-5 -mb-5 mt-4 flex flex-wrap items-center gap-3 border-t border-white/[0.08] bg-black/15 px-5 py-3",
        className
      )}
    >
      <p
        className={cn(
          "mr-auto flex items-center gap-2 text-xs transition-opacity",
          isDirty ? "text-amber-200/90 opacity-100" : "opacity-0"
        )}
        aria-live="polite"
      >
        {isDirty && (
          <>
            <span className="size-1.5 rounded-full bg-amber-300" aria-hidden />
            Unsaved changes
          </>
        )}
      </p>
      {children}
      {onReset && (
        <Button
          type="button"
          variant="ghost"
          size="sm"
          onClick={onReset}
          disabled={isSaving}
        >
          Reset
        </Button>
      )}
      {onCancel && isDirty && (
        <Button
          type="button"
          variant="outline"
          size="sm"
          onClick={onCancel}
          disabled={isSaving}
        >
          Cancel
        </Button>
      )}
      {onSave && (
        <Button
          type={submit ? "submit" : "button"}
          variant="default"
          size="sm"
          onClick={submit ? undefined : onSave}
          disabled={isSaving || !isDirty}
        >
          {isSaving ? "Saving..." : saveLabel}
        </Button>
      )}
    </div>
  );
}
