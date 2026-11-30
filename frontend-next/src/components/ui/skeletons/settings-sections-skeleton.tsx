import { Skeleton } from "@/components/ui/glass/skeleton";
import { cn } from "@/lib/utils";

export interface SettingsSectionsSkeletonProps {
  sections?: number;
  togglesPerSection?: number;
  showPageTitle?: boolean;
  pageTitleWidth?: string;
  className?: string;
}

export function SettingsSectionsSkeleton({
  sections = 2,
  togglesPerSection = 4,
  showPageTitle = true,
  pageTitleWidth = "w-48",
  className,
}: SettingsSectionsSkeletonProps) {
  return (
    <div className={cn("space-y-6", className)} aria-busy="true">
      {showPageTitle && (
        <Skeleton className={cn("h-8", pageTitleWidth)} />
      )}
      {Array.from({ length: sections }).map((_, s) => (
        <div key={s} className="overflow-hidden rounded-xl glass-bg">
          <div className="flex items-start gap-4 border-b border-white/[0.08] px-5 py-4">
            <Skeleton className="size-8 shrink-0 rounded-lg" />
            <div className="flex-1 space-y-2">
              <Skeleton className="h-4 w-40" />
              <Skeleton className="h-3 w-64 max-w-full" />
            </div>
          </div>
          <div className="px-5 pb-2 pt-1">
            {Array.from({ length: togglesPerSection }).map((_, t) => (
              <div
                key={t}
                className="flex items-center justify-between gap-6 border-b border-white/[0.07] py-4 last:border-0"
              >
                <div className="flex-1 space-y-1.5">
                  <Skeleton className="h-4 w-36" />
                  <Skeleton className="h-3 w-56 max-w-full" />
                </div>
                <Skeleton className="h-5 w-9 rounded-full" />
              </div>
            ))}
          </div>
        </div>
      ))}
    </div>
  );
}
