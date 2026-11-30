"use client";

import * as React from "react";
import {
  Tabs,
  TabsContent,
  TabsList,
  TabsTrigger,
} from "@/components/primitives/tabs";
import { cn } from "@/lib/utils";

export const AdminTabs = Tabs;

export function AdminTabsList({
  className,
  ...props
}: React.ComponentProps<typeof TabsList>) {
  return (
    <div className="mb-6 w-full min-w-0 overflow-x-auto">
      <TabsList
        variant="default"
        className={cn(
          "h-auto w-max min-w-full justify-start gap-1 rounded-none border-b border-white/10 bg-transparent p-0 text-white/60",
          className
        )}
        {...props}
      />
    </div>
  );
}

export function AdminTabsTrigger({
  className,
  ...props
}: React.ComponentProps<typeof TabsTrigger>) {
  return (
    <TabsTrigger
      variant="default"
      className={cn(
        "-mb-px rounded-none border-b-2 border-transparent bg-transparent px-3.5 py-2.5 text-sm text-white/60 transition-colors hover:text-white data-[state=active]:border-primary data-[state=active]:bg-transparent data-[state=active]:text-white data-[state=active]:shadow-none",
        className
      )}
      {...props}
    />
  );
}

export function AdminTabsContent({
  className,
  ...props
}: React.ComponentProps<typeof TabsContent>) {
  return (
    <TabsContent
      variant="default"
      className={cn("mt-0 space-y-6", className)}
      {...props}
    />
  );
}
