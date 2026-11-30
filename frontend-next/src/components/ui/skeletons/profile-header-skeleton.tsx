"use client";

import { Card } from "@/components/primitives/card";
import { ModelBrowseModelSkeleton } from "@/components/models/model-browse-model";
import { ModelBrowseGrid } from "@/components/models/model-browse-grid";
import { Skeleton } from "@/components/ui/glass/skeleton";
import { useModelBrowseLayout } from "@/lib/layout/use-model-browse-layout";
import { CollectionCardSkeletonGrid } from "./collection-card-skeleton";

const STAT_WIDTHS = ["w-16", "w-24", "w-14", "w-20", "w-20", "w-24"];
const TAB_WIDTHS = ["w-24", "w-28", "w-20", "w-28", "w-28"];

export function ProfileHeaderSkeleton() {
  return (
    <Card variant="glass" className="gap-0 border-white/15 p-0" aria-hidden="true">
      <div className="profile-header-grid" />
      <div className="relative flex flex-col gap-4 p-5 sm:flex-row sm:gap-5">
        <div className="shrink-0 self-start rounded-xl bg-black/25 p-1.5 ring-1 ring-white/10">
          <Skeleton className="h-20 w-20 rounded-lg" />
        </div>
        <div className="flex min-w-0 flex-1 flex-col gap-2">
          <div className="flex items-start justify-between gap-3">
            <Skeleton className="h-7 w-48" />
            <Skeleton className="h-8 w-28 rounded-md" />
          </div>
          <Skeleton className="h-4 w-full max-w-md" />
          <div className="mt-1 flex flex-wrap gap-4">
            <Skeleton className="h-3.5 w-36" />
            <Skeleton className="h-3.5 w-40" />
            <Skeleton className="h-3.5 w-24" />
          </div>
        </div>
      </div>
      <div className="relative flex flex-wrap items-center gap-x-3 gap-y-2 border-t border-white/10 bg-black/15 px-4 py-3">
        {STAT_WIDTHS.map((width, i) => (
          <Skeleton key={i} className={`h-5 ${width}`} />
        ))}
      </div>
    </Card>
  );
}

export function ProfileTabStripSkeleton() {
  return (
    <div
      className="mb-5 mt-6 flex gap-1 overflow-hidden border-b border-white/10 pb-3 pt-2"
      aria-hidden="true"
    >
      {TAB_WIDTHS.map((width, i) => (
        <Skeleton key={i} className={`mx-3 h-5 shrink-0 ${width}`} />
      ))}
    </div>
  );
}

export function ProfileTabToolbarSkeleton() {
  return (
    <div
      className="mb-4 flex flex-col gap-2 sm:flex-row sm:items-center sm:gap-4"
      aria-hidden="true"
    >
      <Skeleton className="h-9 w-full rounded-md sm:max-w-md" />
      <Skeleton className="h-3.5 w-16 sm:ml-auto" />
    </div>
  );
}

export function ProfileHistoryChartSkeleton() {
  return (
    <>
      <div className="flex flex-row items-baseline gap-3 sm:flex-col sm:justify-end sm:gap-2 sm:pb-1">
        <Skeleton className="h-8 w-12" />
        <Skeleton className="h-3 w-24" />
        <Skeleton className="h-3 w-20" />
      </div>
      <div className="profile-plate h-32 rounded-lg" />
    </>
  );
}

export function ProfileFollowListSkeleton({ count = 6 }: { count?: number }) {
  return (
    <ul className="grid gap-2 sm:grid-cols-2 lg:grid-cols-3" aria-hidden="true">
      {Array.from({ length: count }).map((_, i) => (
        <li
          key={i}
          className="flex items-center gap-3 rounded-lg border border-white/10 bg-white/[0.04] px-3 py-2.5"
        >
          <Skeleton className="h-8 w-8 shrink-0 rounded-full" />
          <Skeleton className="h-4 w-28" />
          <Skeleton className="ml-auto h-3 w-16" />
        </li>
      ))}
    </ul>
  );
}

function ProfileModelGridSkeleton({ count = 8 }: { count?: number }) {
  const layout = useModelBrowseLayout();
  return (
    <ModelBrowseGrid layout={layout}>
      {Array.from({ length: count }).map((_, i) => (
        <ModelBrowseModelSkeleton key={i} layout={layout} />
      ))}
    </ModelBrowseGrid>
  );
}

export function ProfilePageSkeleton({ tab }: { tab?: string | null }) {
  const renderBody = () => {
    if (tab === "followers" || tab === "following") {
      return <ProfileFollowListSkeleton />;
    }
    if (tab === "collections") {
      return (
        <>
          <ProfileTabToolbarSkeleton />
          <CollectionCardSkeletonGrid count={8} />
        </>
      );
    }
    return (
      <>
        <ProfileTabToolbarSkeleton />
        <ProfileModelGridSkeleton />
      </>
    );
  };

  return (
    <div
      className="mx-auto max-w-7xl px-4 py-4 sm:px-6 lg:px-8"
      role="status"
      aria-label="Loading profile"
    >
      <ProfileHeaderSkeleton />
      <ProfileTabStripSkeleton />
      {renderBody()}
    </div>
  );
}
