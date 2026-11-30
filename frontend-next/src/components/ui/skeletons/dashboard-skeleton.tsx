import { Skeleton } from "@/components/ui/glass/skeleton";

export function DashboardSkeleton() {
  return (
    <div className="space-y-6">
      <header className="admin-plate mb-6 pb-6">
        <div className="admin-plate-grid" aria-hidden />
        <div className="relative">
          <Skeleton className="mb-3 h-3 w-32" />
          <h2 className="text-balance text-2xl font-semibold tracking-tight text-white sm:text-3xl">
            Analytics Dashboard
          </h2>
          <Skeleton className="mt-2 h-4 w-72 max-w-full" />
        </div>
      </header>
      <section aria-label="Model Statistics Overview">
        <h3 className="mb-3 font-mono text-[11px] uppercase tracking-[0.14em] text-white/45">
          Model Statistics Overview
        </h3>
        <div className="grid grid-cols-1 gap-4 sm:grid-cols-2 xl:grid-cols-4">
          {[1, 2, 3, 4].map((i) => (
            <div key={i} className="rounded-xl glass-bg p-4">
              <Skeleton className="h-3 w-24" />
              <Skeleton className="mt-4 h-8 w-20" />
              <Skeleton className="mt-2 h-3 w-28" />
            </div>
          ))}
        </div>
      </section>
      <div className="grid grid-cols-1 gap-6 lg:grid-cols-5">
        <div className="rounded-xl glass-bg p-5 lg:col-span-3">
          <Skeleton className="h-5 w-40" />
          <Skeleton className="mt-6 h-3 w-full rounded-full" />
          <div className="mt-5 grid grid-cols-3 gap-3">
            {[1, 2, 3].map((i) => (
              <Skeleton key={i} className="h-16 w-full rounded-lg" />
            ))}
          </div>
        </div>
        <div className="rounded-xl glass-bg p-5 lg:col-span-2">
          <Skeleton className="h-5 w-32" />
          <div className="mt-6 space-y-4">
            {[1, 2, 3].map((i) => (
              <Skeleton key={i} className="h-5 w-full" />
            ))}
          </div>
        </div>
      </div>
    </div>
  );
}
