"use client";

import * as React from "react";
import { SheetFooter, SheetHeader } from "@/components/ui/sheet";
import { cn } from "@/lib/utils";

export function AdminSheetHeader({
  className,
  ...props
}: React.ComponentProps<typeof SheetHeader>) {
  return (
    <SheetHeader
      className={cn("border-b border-white/10 px-5 py-4 pr-12", className)}
      {...props}
    />
  );
}

export function AdminSheetBody({
  className,
  ...props
}: React.ComponentProps<"div">) {
  return (
    <div
      className={cn("flex-1 space-y-5 overflow-y-auto px-5 py-1", className)}
      {...props}
    />
  );
}

export function AdminSheetFooter({
  className,
  ...props
}: React.ComponentProps<typeof SheetFooter>) {
  return (
    <SheetFooter
      className={cn(
        "flex-row items-center justify-end gap-2 border-t border-white/10 bg-black/15 px-5 py-3",
        className
      )}
      {...props}
    />
  );
}
