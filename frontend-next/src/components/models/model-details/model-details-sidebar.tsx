"use client";

import type { CSSProperties } from "react";
import Link from "next/link";
import { UserAvatar } from "@/components/layout/user-avatar";
import { Card, CardContent, CardHeader, CardTitle } from "@/components/primitives/card";
import { Button } from "@/components/primitives/button";
import { formatNumber } from "@/lib/utils/modelUtils";
import { useModelSidebarCards, PluginBoundary } from "@/lib/plugins";
import type { ModelReactionResult } from "@/lib/services/modelReactionsService";
import {
  getModelReactionsState,
  type ModelWithReactions,
} from "@/lib/types/modelReactions";
import { ModelReactions } from "./model-reactions";
import { LicenseTypes } from "@/lib/api/client";
import { Badge } from "@/components/ui/badge";
import { Download, Pencil, Trash2, Share2, GitCommitHorizontal } from "lucide-react";
import { AddToCollectionPopover } from "./add-to-collection-popover";
import type { ModelModerationStatus } from "@/lib/services/modelModerationService";

const CATEGORY_COLOR = /^#(?:[0-9A-Fa-f]{3}|[0-9A-Fa-f]{6})$/;
const CATEGORY_BADGE_DARK_TEXT = "#1c1420";

function expandCategoryColor(color: string): string {
  if (color.length === 4) {
    return `#${color[1]}${color[1]}${color[2]}${color[2]}${color[3]}${color[3]}`;
  }
  return color;
}

function relativeLuminance(hex: string): number {
  const channels = [1, 3, 5].map((start) => Number.parseInt(hex.slice(start, start + 2), 16));
  const linear = channels.map((channel) => {
    const share = channel / 255;
    return share <= 0.04045 ? share / 12.92 : ((share + 0.055) / 1.055) ** 2.4;
  });
  return 0.2126 * linear[0] + 0.7152 * linear[1] + 0.0722 * linear[2];
}

function contrastRatio(first: number, second: number): number {
  const lighter = Math.max(first, second);
  const darker = Math.min(first, second);
  return (lighter + 0.05) / (darker + 0.05);
}

function categoryBadgeStyle(color?: string | null): CSSProperties | undefined {
  const value = color?.trim() ?? "";
  if (!CATEGORY_COLOR.test(value)) {
    return undefined;
  }

  const hex = expandCategoryColor(value);
  const background = relativeLuminance(hex);
  const darkText = relativeLuminance(CATEGORY_BADGE_DARK_TEXT);
  const text =
    contrastRatio(1, background) >= contrastRatio(darkText, background)
      ? "#ffffff"
      : CATEGORY_BADGE_DARK_TEXT;

  return {
    backgroundColor: hex,
    color: text,
    boxShadow: "inset 0 0 0 1px rgba(255, 255, 255, 0.22)",
  };
}

const LICENSE_LABELS: Record<string, string> = {
  [LicenseTypes.MIT]: "MIT License",
  [LicenseTypes.GPLv3]: "GPL v3",
  [LicenseTypes.Apache2]: "Apache 2.0",
  [LicenseTypes.CCBy4]: "CC BY 4.0",
  [LicenseTypes.CCBySA4]: "CC BY-SA 4.0",
  [LicenseTypes.CCByND4]: "CC BY-ND 4.0",
  [LicenseTypes.CCByNC4]: "CC BY-NC 4.0",
  [LicenseTypes.CCByNCSA4]: "CC BY-NC-SA 4.0",
  [LicenseTypes.CCByNCND4]: "CC BY-NC-ND 4.0",
  [LicenseTypes.BSD]: "BSD License",
};

interface ModelDetailsSidebarProps {
  model: ModelWithReactions;
  isOwner: boolean;
  isFederated: boolean;
  isAuthenticated: boolean;
  canDownload: boolean;
  isDownloadingArchive?: boolean;
  isDeleting: boolean;
  onDownload: () => void;
  onDelete: () => void;
  onShare: () => void;
  onEdit?: () => void;
  onCreateVersion?: () => void;
  versioningDisabled?: boolean;
  onReactionUpdate?: (result: ModelReactionResult) => void;
  showAddToCollection?: boolean;
  showShare?: boolean;
  moderationStatus?: ModelModerationStatus | null;
}

function ModerationNotice({ status }: { status: ModelModerationStatus }) {
  if (status.status === "Pending") {
    return (
      <div className="rounded-lg border border-amber-500/30 bg-amber-500/10 p-3">
        <p className="text-sm font-semibold text-amber-200">Under moderation review</p>
        <p className="mt-1 text-sm text-white/80">
          This model is not public yet. It is under moderation review.
        </p>
      </div>
    );
  }

  if (status.status === "Approved" && status.reviewedByUsername) {
    const approvedOn = status.reviewedAt
      ? new Date(status.reviewedAt).toLocaleString()
      : null;
    return (
      <div className="rounded-lg border border-white/10 bg-white/5 p-3">
        <p className="text-sm text-white/80">
          {approvedOn
            ? `Approved on ${approvedOn} by ${status.reviewedByUsername}.`
            : `Approved by ${status.reviewedByUsername}.`}
        </p>
      </div>
    );
  }

  return null;
}

export function ModelDetailsSidebar({
  model,
  isOwner,
  isFederated,
  isAuthenticated,
  canDownload,
  isDownloadingArchive = false,
  isDeleting,
  onDownload,
  onDelete,
  onShare,
  onEdit,
  onCreateVersion,
  versioningDisabled = false,
  onReactionUpdate,
  showAddToCollection = true,
  showShare = true,
  moderationStatus = null,
}: ModelDetailsSidebarProps) {
  const downloads = model.downloads ?? 0;
  const views = model.views ?? 0;
  const authorName = model.author?.username ?? "Unknown";
  const licenseLabel =
    model.license && LICENSE_LABELS[model.license]
      ? LICENSE_LABELS[model.license]
      : model.license
        ? String(model.license)
        : "Unknown";

  const canEdit = isOwner && !isFederated;
  const canDelete = isOwner && !isFederated;
  const sidebarCards = useModelSidebarCards();

  return (
    <div className="sticky top-6 space-y-6">
      <Card variant="glass" className="border-white/20">
        <CardHeader>
          <CardTitle className="text-2xl font-bold text-white">
            {model.name ?? "Untitled Model"}
          </CardTitle>
        </CardHeader>
        <CardContent className="space-y-4">
          <div className="flex items-center gap-3">
            <UserAvatar
              userId={model.author?.id ?? model.authorId ?? ""}
              username={authorName}
              profilePictureUrl={model.author?.profilePictureUrl}
              avatar={model.author?.avatar}
              size="md"
            />
            <div>
              {model.authorId ? (
                <Link
                  href={`/profile/${model.authorId}`}
                  className="font-medium text-white hover:text-white/80"
                >
                  {authorName}
                </Link>
              ) : (
                <span className="font-medium text-white">{authorName}</span>
              )}
              <p className="text-sm text-white/60">Creator</p>
            </div>
          </div>

          {(model.categories ?? []).some((category) => category.name) && (
            <div>
              <p className="font-mono text-[11px] uppercase tracking-[0.16em] text-white/45">
                Categories
              </p>
              <div className="mt-2 flex flex-wrap gap-1.5">
                {(model.categories ?? [])
                  .filter((category) => category.name)
                  .map((category) => {
                    const badgeStyle = categoryBadgeStyle(category.color);
                    return (
                      <Badge
                        key={category.id ?? category.name}
                        variant="outline"
                        className={
                          badgeStyle
                            ? "border-transparent"
                            : "border-white/20 bg-white/10 text-white/80"
                        }
                        style={badgeStyle}
                      >
                        {category.name}
                      </Badge>
                    );
                  })}
              </div>
            </div>
          )}

          {moderationStatus && <ModerationNotice status={moderationStatus} />}

          {isFederated && (
            <div className="rounded-lg border border-purple-500/30 bg-purple-500/10 p-3">
              <div className="mb-2 flex items-center gap-2">
                <svg
                  className="h-5 w-5 text-purple-400"
                  fill="none"
                  stroke="currentColor"
                  viewBox="0 0 24 24"
                >
                  <path
                    strokeLinecap="round"
                    strokeLinejoin="round"
                    strokeWidth={2}
                    d="M3.055 11H5a2 2 0 012 2v1a2 2 0 002 2 2 2 0 012 2v2.945M8 3.935V5.5A2.5 2.5 0 0010.5 8h.5a2 2 0 012 2 2 2 0 104 0 2 2 0 012-2h1.064M15 20.488V18a2 2 0 012-2h3.064M21 12a9 9 0 11-18 0 9 9 0 0118 0z"
                  />
                </svg>
                <span className="text-sm font-semibold text-purple-300">
                  Federated Model
                </span>
              </div>
              <div className="space-y-1 text-xs text-white/60">
                {model.remoteInstanceName && (
                  <p>
                    Peer:{" "}
                    <span className="text-white/80">{model.remoteInstanceName}</span>
                  </p>
                )}
                {model.remoteSourceUrl && (
                  <p>
                    <a
                      href={model.remoteSourceUrl}
                      target="_blank"
                      rel="noopener noreferrer"
                      className="text-purple-200 underline-offset-2 hover:underline"
                    >
                      View on source instance
                    </a>
                  </p>
                )}
                {model.lastFederationSync && (
                  <p>
                    Last Synced:{" "}
                    <span className="text-white/80">
                      {new Date(model.lastFederationSync).toLocaleString()}
                    </span>
                  </p>
                )}
                <p className="pt-2 text-purple-300">
                  This model is a local copy from a federated PolyBucket
                  instance.
                </p>
              </div>
            </div>
          )}

          <div className="flex flex-wrap gap-2">
            {model.wip && (
              <span className="rounded-md bg-amber-500/20 px-2 py-0.5 text-xs text-amber-300">
                Work in Progress
              </span>
            )}
            {model.aiGenerated && (
              <span className="rounded-md bg-blue-500/20 px-2 py-0.5 text-xs text-blue-300">
                AI Generated
              </span>
            )}
            {model.nsfw && (
              <span className="rounded-md bg-red-500/20 px-2 py-0.5 text-xs text-red-300">
                NSFW
              </span>
            )}
            {model.isFeatured && (
              <span className="rounded-md bg-green-500/20 px-2 py-0.5 text-xs text-green-300">
                Featured
              </span>
            )}
          </div>

          {onReactionUpdate && (
            <ModelReactions
              modelId={model.id!}
              reactions={getModelReactionsState(model)}
              isOwner={isOwner}
              isFederated={isFederated}
              isAuthenticated={isAuthenticated}
              onUpdate={onReactionUpdate}
            />
          )}

          <div className="space-y-3">
            <Button
              variant="glass"
              className="w-full"
              onClick={onDownload}
              disabled={!canDownload || isDownloadingArchive}
            >
              <Download className="h-5 w-5" />
              Download ({formatNumber(downloads)})
            </Button>

            {isOwner && (
              <>
                <Button
                  variant="outline"
                  className="w-full"
                  onClick={onEdit}
                  disabled={isFederated || !onEdit}
                  title={
                    isFederated
                      ? "Federated models cannot be edited locally"
                      : "Edit model details, versions, and settings"
                  }
                >
                  <Pencil className="h-5 w-5" />
                  Edit Model
                </Button>
                <Button
                  variant="outline"
                  className="w-full"
                  onClick={onCreateVersion}
                  disabled={isFederated || !onCreateVersion}
                  title={
                    isFederated
                      ? "Federated models cannot be versioned locally"
                      : versioningDisabled
                        ? "Model versioning is disabled on this site"
                        : "Create a new model version"
                  }
                >
                  <GitCommitHorizontal className="h-5 w-5" />
                  New Version
                </Button>
                <Button
                  variant="destructive"
                  className="w-full"
                  onClick={onDelete}
                  disabled={!canDelete || isDeleting}
                  title={
                    !canDelete
                      ? "Federated models cannot be edited locally"
                      : undefined
                  }
                >
                  <Trash2 className="h-5 w-5" />
                  {isDeleting ? "Deleting..." : "Delete Model"}
                </Button>
              </>
            )}

            {showAddToCollection && isAuthenticated && !isFederated && model.id && (
              <AddToCollectionPopover modelId={model.id} />
            )}

            {showShare && (
              <Button variant="outline" className="w-full" onClick={onShare}>
                <Share2 className="h-4 w-4" />
                Share
              </Button>
            )}
          </div>
        </CardContent>
      </Card>

      <Card variant="glass" className="border-white/20">
        <CardHeader>
          <CardTitle className="text-white">Statistics</CardTitle>
        </CardHeader>
        <CardContent>
          <div className="space-y-3">
            <div className="flex justify-between">
              <span className="text-white/60">Views</span>
              <span className="font-semibold text-white">
                {formatNumber(views)}
              </span>
            </div>
            <div className="flex justify-between">
              <span className="text-white/60">Downloads</span>
              <span className="font-semibold text-white">
                {formatNumber(downloads)}
              </span>
            </div>
            <div className="flex justify-between">
              <span className="text-white/60">Published</span>
              <span className="font-semibold text-white">
                {model.createdAt
                  ? new Date(model.createdAt).toLocaleDateString()
                  : "—"}
              </span>
            </div>
            <div className="flex justify-between">
              <span className="text-white/60">Last Updated</span>
              <span className="font-semibold text-white">
                {model.updatedAt
                  ? new Date(model.updatedAt).toLocaleDateString()
                  : "—"}
              </span>
            </div>
          </div>
        </CardContent>
      </Card>

      <Card variant="glass" className="border-white/20">
        <CardHeader>
          <CardTitle className="text-white">License</CardTitle>
        </CardHeader>
        <CardContent>
          <div className="flex items-center gap-3">
            <div className="flex h-8 w-8 shrink-0 items-center justify-center rounded bg-blue-500/30 text-sm font-bold text-white">
              {model.license ?? "—"}
            </div>
            <div>
              <p className="font-medium text-white">{licenseLabel}</p>
              <p className="text-sm text-white/60">
                Check license terms for usage rights
              </p>
            </div>
          </div>
        </CardContent>
      </Card>

      {sidebarCards.map((card) => {
        const Component = card.component;
        return (
          <PluginBoundary key={card.id} pluginId={card.id}>
            <Component model={model} isOwner={isOwner} />
          </PluginBoundary>
        );
      })}
    </div>
  );
}
