"use client";

import Link from "next/link";
import {
  Box,
  Boxes,
  Files,
  HardDrive,
  PieChart,
  RefreshCw,
  Trophy,
  Upload,
  Clock,
  ShieldAlert,
} from "lucide-react";
import { Button } from "@/components/primitives/button";
import { StatCard } from "@/components/admin/stat-card";
import { SetupChecklist } from "@/components/admin/setup-checklist";
import {
  AdminEmptyState,
  AdminErrorState,
  AdminNotice,
  AdminPageHeader,
  AdminSection,
} from "@/components/admin/kit";
import { DashboardSkeleton } from "@/components/ui/skeletons";
import { useAdminQuery } from "@/lib/hooks/use-admin-query";
import { formatDate } from "@/lib/utils/format";
import { getAdminModelStatistics } from "@/lib/services/adminService";
import { cn } from "@/lib/utils";

const PAGE_HEADER = {
  eyebrow: "Admin / Overview",
  title: "Analytics Dashboard",
  description: "How your library is growing and what needs your attention.",
};

interface VisibilitySlice {
  key: string;
  label: string;
  count: number;
  bar: string;
  dot: string;
}

function percentOf(part: number, total: number): number {
  if (total <= 0) return 0;
  return (part / total) * 100;
}

function Definition({
  term,
  children,
  hint,
}: {
  term: string;
  children: React.ReactNode;
  hint?: string;
}) {
  return (
    <div className="flex items-baseline justify-between gap-4 py-3">
      <dt className="min-w-0">
        <span className="text-sm text-white/80">{term}</span>
        {hint && <span className="block text-xs text-white/45">{hint}</span>}
      </dt>
      <dd className="shrink-0 text-right text-sm font-medium tabular-nums text-white">
        {children}
      </dd>
    </div>
  );
}

export function DashboardTab() {
  const { data: statistics, isLoading, error, refetch } = useAdminQuery(
    () => getAdminModelStatistics(),
    []
  );

  if (isLoading) {
    return <DashboardSkeleton />;
  }

  const refreshButton = (
    <Button
      variant="outline"
      size="sm"
      onClick={() => refetch()}
      aria-label="Refresh statistics"
    >
      <RefreshCw className="size-4" />
      Refresh
    </Button>
  );

  if (error) {
    return (
      <div className="space-y-6">
        <AdminPageHeader {...PAGE_HEADER} />
        <AdminErrorState message={error} onRetry={() => refetch()} />
      </div>
    );
  }

  const totalModels = statistics?.totalModels ?? 0;
  const slices: VisibilitySlice[] = [
    {
      key: "public",
      label: "Public",
      count: statistics?.publicModels ?? 0,
      bar: "bg-emerald-400",
      dot: "bg-emerald-400",
    },
    {
      key: "unlisted",
      label: "Unlisted",
      count: statistics?.unlistedModels ?? 0,
      bar: "bg-amber-300",
      dot: "bg-amber-300",
    },
    {
      key: "private",
      label: "Private",
      count: statistics?.privateModels ?? 0,
      bar: "bg-sky-400",
      dot: "bg-sky-400",
    },
  ];
  const visibilityTotal = slices.reduce((sum, s) => sum + s.count, 0);
  const pendingReview = statistics?.pendingReviewModels ?? 0;
  const flagged = statistics?.flaggedModels ?? 0;
  const aiGenerated = statistics?.aiGeneratedModels ?? 0;
  const topUploaders = statistics?.topUploaders?.slice(0, 5) ?? [];
  const fileTypes = statistics?.fileTypeDistribution?.slice(0, 8) ?? [];
  const maxUploads = Math.max(1, ...topUploaders.map((u) => u.modelCount ?? 0));

  return (
    <div className="space-y-6">
      <AdminPageHeader {...PAGE_HEADER} actions={refreshButton} />

      {(pendingReview > 0 || flagged > 0) && (
        <AdminNotice
          tone="warning"
          title="Moderation needs attention"
          action={
            <Button asChild variant="outline" size="sm">
              <Link href="/moderation/models">Open model queue</Link>
            </Button>
          }
        >
          {[
            pendingReview > 0 &&
              `${pendingReview.toLocaleString()} ${pendingReview === 1 ? "model is" : "models are"} waiting for review`,
            flagged > 0 &&
              `${flagged.toLocaleString()} ${flagged === 1 ? "model is" : "models are"} flagged`,
          ]
            .filter(Boolean)
            .join(" and ")}
          .
        </AdminNotice>
      )}

      <SetupChecklist />

      <section aria-labelledby="admin-stats-heading">
        <h3
          id="admin-stats-heading"
          className="mb-3 font-mono text-[11px] uppercase tracking-[0.14em] text-white/45"
        >
          Model Statistics Overview
        </h3>
        <div className="grid grid-cols-1 gap-4 sm:grid-cols-2 xl:grid-cols-4">
          <StatCard
            icon={Boxes}
            value={totalModels.toLocaleString()}
            label="Total Models"
            hint={`${(statistics?.publicModels ?? 0).toLocaleString()} public`}
            colorClass="text-sky-300"
          />
          <StatCard
            icon={HardDrive}
            value={statistics?.totalFileSizeFormatted ?? "0 B"}
            label="Total Storage Used"
            hint={`${(statistics?.averageFileSizeMB ?? 0).toFixed(2)} MB per file on average`}
            colorClass="text-emerald-300"
          />
          <StatCard
            icon={Files}
            value={(statistics?.totalFiles ?? 0).toLocaleString()}
            label="Total Files"
            hint="Across every model"
            colorClass="text-violet-300"
          />
          <StatCard
            icon={Box}
            value={(statistics?.averageFilesPerModel ?? 0).toFixed(1)}
            label="Avg Files/Model"
            hint={
              aiGenerated > 0
                ? `${aiGenerated.toLocaleString()} AI-generated`
                : "No AI-generated models"
            }
            colorClass="text-amber-300"
          />
        </div>
      </section>

      <div className="grid grid-cols-1 gap-6 lg:grid-cols-5">
        <AdminSection
          className="lg:col-span-3"
          icon={PieChart}
          title="Model Distribution"
          description="Who can see the models on this instance."
        >
          {visibilityTotal === 0 ? (
            <AdminEmptyState
              icon={Upload}
              title="No models yet"
              description="Once people upload models, you will see how they break down by visibility here."
              action={
                <Button asChild variant="outline" size="sm">
                  <Link href="/models/upload">Upload a model</Link>
                </Button>
              }
            />
          ) : (
            <div className="space-y-5 pt-3">
              <div
                className="flex h-3 w-full gap-0.5 overflow-hidden rounded-full bg-white/10"
                role="img"
                aria-label={slices
                  .map((s) => `${s.count} ${s.label.toLowerCase()}`)
                  .join(", ")}
              >
                {slices
                  .filter((s) => s.count > 0)
                  .map((s) => (
                    <div
                      key={s.key}
                      className={cn("h-full first:rounded-l-full last:rounded-r-full", s.bar)}
                      style={{ width: `${percentOf(s.count, visibilityTotal)}%` }}
                    />
                  ))}
              </div>
              <ul className="grid grid-cols-1 gap-3 sm:grid-cols-3">
                {slices.map((s) => (
                  <li key={s.key} className="rounded-lg bg-white/[0.04] px-3 py-2.5">
                    <p className="flex items-center gap-2 text-xs text-white/60">
                      <span className={cn("size-2 rounded-full", s.dot)} aria-hidden />
                      {s.label}
                    </p>
                    <p className="mt-1 flex items-baseline gap-2">
                      <span className="text-xl font-semibold tabular-nums text-white">
                        {s.count.toLocaleString()}
                      </span>
                      <span className="font-mono text-xs tabular-nums text-white/45">
                        {percentOf(s.count, visibilityTotal).toFixed(0)}%
                      </span>
                    </p>
                  </li>
                ))}
              </ul>
              <dl className="divide-y divide-white/[0.07] border-t border-white/[0.07]">
                <Definition term="AI-generated" hint="Models marked as AI-generated by their authors">
                  {aiGenerated.toLocaleString()}
                </Definition>
                <Definition term="Awaiting review" hint="Waiting in the moderation queue">
                  {pendingReview.toLocaleString()}
                </Definition>
              </dl>
            </div>
          )}
        </AdminSection>

        <AdminSection
          className="lg:col-span-2"
          icon={Clock}
          title="Recent Activity"
          description="The latest movement in the library."
        >
          <dl className="divide-y divide-white/[0.07]">
            <Definition term="Last model uploaded">
              {formatDate(statistics?.lastModelUploaded)}
            </Definition>
            <Definition term="Last model updated">
              {formatDate(statistics?.lastModelUpdated)}
            </Definition>
            <Definition term="Average file size">
              {statistics?.averageFileSizeMB?.toFixed(2) ?? "0"} MB
            </Definition>
          </dl>
        </AdminSection>
      </div>

      {fileTypes.length > 0 && (
        <AdminSection
          icon={Files}
          title="File Type Distribution"
          description="Which formats take up the most room."
        >
          <ul className="divide-y divide-white/[0.06]">
            {fileTypes.map((fileType, index) => {
              const percentage = fileType.percentage ?? 0;
              return (
                <li
                  key={`filetype-${index}-${fileType.fileExtension ?? "unknown"}`}
                  className="grid grid-cols-[4.5rem_minmax(0,1fr)_auto] items-center gap-4 py-3"
                >
                  <span className="truncate font-mono text-sm uppercase text-white">
                    {(fileType.fileExtension ?? "Unknown").replace(/^\./, "")}
                  </span>
                  <div
                    className="h-2 overflow-hidden rounded-full bg-white/10"
                    role="img"
                    aria-label={`${percentage.toFixed(1)} percent of files`}
                  >
                    <div
                      className="h-full rounded-full bg-violet-400/80"
                      style={{ width: `${Math.min(100, percentage)}%` }}
                    />
                  </div>
                  <span className="text-right text-xs tabular-nums text-white/55">
                    <span className="text-white/80">
                      {(fileType.count ?? 0).toLocaleString()} files
                    </span>
                    <span className="mx-1.5 text-white/25">·</span>
                    {fileType.totalSizeFormatted}
                    <span className="ml-2 font-mono text-white/40">
                      {percentage.toFixed(1)}%
                    </span>
                  </span>
                </li>
              );
            })}
          </ul>
        </AdminSection>
      )}

      {topUploaders.length > 0 && (
        <AdminSection
          icon={Trophy}
          title="Top Uploaders"
          description="The members who have shared the most models."
        >
          <ol className="divide-y divide-white/[0.06]">
            {topUploaders.map((uploader, index) => (
              <li
                key={uploader.userId}
                className="grid grid-cols-[1.5rem_minmax(0,1fr)_auto] items-center gap-4 py-3"
              >
                <span className="font-mono text-xs tabular-nums text-white/40">
                  {index + 1}
                </span>
                <div className="min-w-0">
                  <Link
                    href={`/profile/${uploader.username}`}
                    className="truncate text-sm font-medium text-white hover:underline"
                  >
                    {uploader.username}
                  </Link>
                  <div className="mt-1.5 h-1 max-w-48 overflow-hidden rounded-full bg-white/10">
                    <div
                      className="h-full rounded-full bg-sky-400/80"
                      style={{
                        width: `${percentOf(uploader.modelCount ?? 0, maxUploads)}%`,
                      }}
                    />
                  </div>
                </div>
                <span className="text-right text-xs tabular-nums text-white/55">
                  <span className="text-white/80">
                    {(uploader.modelCount ?? 0).toLocaleString()} models
                  </span>
                  <span className="mx-1.5 text-white/25">·</span>
                  {uploader.totalFileSizeFormatted}
                </span>
              </li>
            ))}
          </ol>
        </AdminSection>
      )}

      {pendingReview === 0 && flagged === 0 && totalModels > 0 && (
        <p className="flex items-center gap-2 text-xs text-white/45">
          <ShieldAlert className="size-3.5" aria-hidden />
          Nothing is waiting in the moderation queue.
        </p>
      )}
    </div>
  );
}
