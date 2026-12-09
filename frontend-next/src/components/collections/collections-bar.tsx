"use client";

import { useLayoutEffect, useRef } from "react";
import Link from "next/link";
import { ChevronLeft, ChevronRight, FolderPlus } from "lucide-react";
import type { CollectionCardData } from "./collection-card";
import { Button } from "@/components/primitives/button";
import { Skeleton } from "@/components/ui/glass/skeleton";
import { cn } from "@/lib/utils";
import { resolveModelThumbnailSrc } from "@/lib/utils/modelUtils";

export const SIDEBAR_STORAGE_KEY = "collectionsSidebarCollapsed";

interface CollectionsBarProps {
  collections: CollectionCardData[];
  isCollapsed: boolean;
  onToggle: () => void;
  loading?: boolean;
  hideOnMobile?: boolean;
}

export function CollectionsBar({
  collections,
  isCollapsed,
  onToggle,
  loading = false,
  hideOnMobile = false,
}: CollectionsBarProps) {
  const sidebarWidthReady = useRef(false);

  useLayoutEffect(() => {
    const root = document.documentElement;
    const query = window.matchMedia("(max-width: 767px)");
    let frame = 0;
    const write = () => {
      const hidden = hideOnMobile && query.matches;
      root.style.setProperty(
        "--collections-sidebar-width",
        hidden ? "0px" : isCollapsed ? "4rem" : "16rem"
      );
    };

    if (!sidebarWidthReady.current) {
      root.style.transition = "none";
      write();
      sidebarWidthReady.current = true;
      frame = requestAnimationFrame(() => {
        root.style.transition = "--collections-sidebar-width 300ms linear";
        const clearTransition = () => {
          root.style.transition = "";
          root.removeEventListener("transitionend", clearTransition);
        };
        root.addEventListener("transitionend", clearTransition);
      });
    } else {
      write();
    }

    query.addEventListener("change", write);
    return () => {
      cancelAnimationFrame(frame);
      query.removeEventListener("change", write);
    };
  }, [hideOnMobile, isCollapsed]);

  useLayoutEffect(() => {
    const root = document.documentElement;
    return () => {
      root.style.removeProperty("--collections-sidebar-width");
      root.style.removeProperty("transition");
    };
  }, []);

  return (
    <aside
      className={cn(
        "collections-sidebar flex shrink-0 flex-col border-r border-white/15 bg-white/[0.04] shadow-[var(--glass-shadow)] transition-[width] duration-300 ease-linear",
        isCollapsed ? "w-16" : "w-64",
        hideOnMobile && "max-md:hidden"
      )}
    >
      <div className="flex h-14 items-center justify-center border-b px-2">
        {!isCollapsed && (
          <span className="truncate text-sm font-medium text-white">
            Favorites
          </span>
        )}
        <Button
          variant="ghost"
          size="icon-sm"
          onClick={onToggle}
          aria-label={isCollapsed ? "Expand sidebar" : "Collapse sidebar"}
        >
          {isCollapsed ? (
            <ChevronRight className="h-4 w-4" />
          ) : (
            <ChevronLeft className="h-4 w-4" />
          )}
        </Button>
      </div>

      <div className="flex min-h-0 flex-1 flex-col overflow-y-auto overscroll-y-contain p-2">
        <Link
          href="/collections/create"
          className={cn(
            "mb-3 flex items-center gap-2 rounded-md px-3 py-2 text-sm text-white/90 transition-colors hover:bg-white/10",
            isCollapsed && "justify-center px-2"
          )}
        >
          <FolderPlus className="h-4 w-4 shrink-0" />
          {!isCollapsed && <span>New Collection</span>}
        </Link>

        {loading ? (
          <div className="space-y-2">
            {[1, 2, 3].map((i) => (
              <Skeleton key={i} className="h-12 rounded-md" />
            ))}
          </div>
        ) : (
          <div className="space-y-1">
            {collections.map((c) => (
              <Link
                key={c.id}
                href={`/collections/${c.id}`}
                aria-label={isCollapsed ? c.name : undefined}
                className={cn(
                  "flex items-center gap-2.5 rounded-md px-2 py-1.5 text-sm transition-colors hover:bg-white/10",
                  isCollapsed && "justify-center px-2"
                )}
              >
                <span className="flex size-9 shrink-0 items-center justify-center overflow-hidden rounded-md bg-white/10">
                  {c.thumbnailUrl ? (
                    <img
                      src={resolveModelThumbnailSrc(c.thumbnailUrl) ?? c.thumbnailUrl}
                      alt=""
                      className="size-full object-cover outline outline-1 -outline-offset-1 outline-white/10"
                    />
                  ) : (
                    <span className="text-sm font-semibold text-white/80">
                      {(c.name ?? "C").charAt(0).toUpperCase()}
                    </span>
                  )}
                </span>
                {!isCollapsed && (
                  <span className="flex min-w-0 flex-col">
                    <span className="truncate font-medium text-white">
                      {c.name}
                    </span>
                    <span className="text-xs tabular-nums text-white/50">
                      {c.modelCount ?? 0} models
                    </span>
                  </span>
                )}
              </Link>
            ))}
          </div>
        )}
      </div>
    </aside>
  );
}
