"use client";

import { useCallback, useEffect, useState } from "react";
import Link from "next/link";
import { Compass, Heart, SearchX } from "lucide-react";
import { ModelBrowseModel, ModelBrowseModelSkeleton } from "@/components/models/model-browse-model";
import { ModelBrowseGrid } from "@/components/models/model-browse-grid";
import { Button } from "@/components/primitives/button";
import { useModelBrowseLayout } from "@/lib/layout/use-model-browse-layout";
import { useDebouncedValue } from "@/lib/hooks/use-debounced-value";
import { SimplePagination } from "@/components/collections/simple-pagination";
import { fetchUserLikedModels } from "@/lib/services/userLikedModelsService";
import type { Model, UserLikedModelListItemDto } from "@/lib/api/client";
import { ProfileTabToolbar } from "./profile-tab-toolbar";
import { ProfileEmptyState } from "./profile-empty-state";

const PAGE_SIZE = 12;
const DEBOUNCE_MS = 300;

interface ProfileLikesTabProps {
  username: string;
  page: number;
  q?: string;
  isOwnProfile?: boolean;
  onPageChange: (page: number) => void;
  onSearchChange?: (q: string) => void;
}

function mapToModel(userModel: UserLikedModelListItemDto, authorUsername: string): Model {
  return {
    ...userModel,
    author: { username: authorUsername },
    comments: [],
  } as unknown as Model;
}

export function ProfileLikesTab({
  username,
  page,
  q = "",
  isOwnProfile = false,
  onPageChange,
  onSearchChange,
}: ProfileLikesTabProps) {
  const layout = useModelBrowseLayout();
  const [models, setModels] = useState<UserLikedModelListItemDto[]>([]);
  const [totalPages, setTotalPages] = useState(1);
  const [totalCount, setTotalCount] = useState(0);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const debouncedSearch = useDebouncedValue(q, DEBOUNCE_MS);

  const load = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const response = await fetchUserLikedModels(
        username,
        page,
        PAGE_SIZE,
        debouncedSearch || undefined
      );
      setModels(response.models);
      setTotalPages(response.totalPages);
      setTotalCount(response.totalCount);
    } catch {
      setError("Failed to load liked models.");
      setModels([]);
      setTotalCount(0);
    } finally {
      setLoading(false);
    }
  }, [username, page, debouncedSearch]);

  useEffect(() => {
    load();
  }, [load]);

  const renderBody = () => {
    if (loading) {
      return (
        <ModelBrowseGrid layout={layout}>
          {Array.from({ length: PAGE_SIZE }).map((_, i) => (
            <ModelBrowseModelSkeleton key={i} layout={layout} />
          ))}
        </ModelBrowseGrid>
      );
    }

    if (error) {
      return <ProfileEmptyState icon={Heart} tone="error" title={error} />;
    }

    if (models.length === 0) {
      if (debouncedSearch) {
        return (
          <ProfileEmptyState
            icon={SearchX}
            title={`No liked models match "${debouncedSearch}"`}
            description="Check the spelling or search for a different word."
            action={
              onSearchChange ? (
                <Button variant="outline" size="sm" onClick={() => onSearchChange("")}>
                  Clear search
                </Button>
              ) : undefined
            }
          />
        );
      }
      return isOwnProfile ? (
        <ProfileEmptyState
          icon={Heart}
          title="No liked models yet"
          description="Models you like appear here."
          action={
            <Button variant="glass" size="sm" asChild>
              <Link href="/search">
                <Compass className="mr-1 h-4 w-4" />
                Browse models
              </Link>
            </Button>
          }
        />
      ) : (
        <ProfileEmptyState
          icon={Heart}
          title="No liked models yet"
          description={`@${username} has not liked public models yet.`}
        />
      );
    }

    return (
      <>
        <ModelBrowseGrid layout={layout}>
          {models.map((model) => (
            <ModelBrowseModel
              key={model.id}
              model={mapToModel(model, model.author?.username ?? "unknown")}
              layout={layout}
            />
          ))}
        </ModelBrowseGrid>
        <SimplePagination
          page={page}
          totalPages={totalPages}
          totalCount={totalCount}
          onPageChange={onPageChange}
        />
      </>
    );
  };

  return (
    <div>
      {onSearchChange ? (
        <ProfileTabToolbar
          query={q}
          onQueryChange={onSearchChange}
          placeholder="Search liked models"
          totalCount={loading || error ? undefined : totalCount}
          countNoun={{ one: "liked model", other: "liked models" }}
        />
      ) : null}
      {renderBody()}
    </div>
  );
}
