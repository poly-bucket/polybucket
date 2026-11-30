"use client";

import * as React from "react";
import { cn } from "@/lib/utils";

interface AdminPageHeaderProps {
  title: string;
  eyebrow?: string;
  description?: React.ReactNode;
  actions?: React.ReactNode;
  className?: string;
  children?: React.ReactNode;
}

export function AdminPageHeader({
  title,
  eyebrow,
  description,
  actions,
  className,
  children,
}: AdminPageHeaderProps) {
  return (
    <header className={cn("admin-plate mb-6 pb-6", className)}>
      <div className="admin-plate-grid" aria-hidden />
      <div className="relative flex flex-wrap items-end justify-between gap-x-6 gap-y-4">
        <div className="min-w-0 max-w-2xl">
          {eyebrow && (
            <p className="mb-2 flex items-center gap-2 font-mono text-[11px] uppercase tracking-[0.16em] text-white/50">
              <span
                className="size-1.5 rounded-full bg-primary shadow-[0_0_8px_var(--primary)]"
                aria-hidden
              />
              {eyebrow}
            </p>
          )}
          <h2 className="text-balance text-2xl font-semibold tracking-tight text-white sm:text-3xl">
            {title}
          </h2>
          {description && (
            <p className="mt-1.5 text-pretty text-sm text-white/65">
              {description}
            </p>
          )}
        </div>
        {actions && (
          <div className="flex flex-wrap items-center gap-2">{actions}</div>
        )}
      </div>
      {children && <div className="relative mt-5">{children}</div>}
    </header>
  );
}
