"use client";

import { useEffect, useState, useCallback } from "react";
import Link from "next/link";
import { Box, SearchX, Upload } from "lucide-react";
import { ModelBrowseModel, ModelBrowseModelSkeleton } from "@/components/models/model-browse-model";
import { ModelBrowseGrid } from "@/components/models/model-browse-grid";
import { Button } from "@/components/primitives/button";
import { useModelBrowseLayout } from "@/lib/layout/use-model-browse-layout";
import { useDebouncedValue } from "@/lib/hooks/use-debounced-value";
import { SimplePagination } from "@/components/collections/simple-pagination";
import { fetchUserModels } from "@/lib/services/userProfileService";
import type { Model } from "@/lib/api/client";
import type { UserModelListItemDto } from "@/lib/api/client";
import { ProfileTabToolbar } from "./profile-tab-toolbar";
import { ProfileEmptyState } from "./profile-empty-state";

const PAGE_SIZE = 12;
const DEBOUNCE_MS = 300;

interface ProfileModelsTabProps {
  username: string;
  profileUsername: string;
  page: number;
  q?: string;
  isOwnProfile?: boolean;
  onPageChange: (page: number) => void;
  onSearchChange?: (q: string) => void;
}

function mapToModel(userModel: UserModelListItemDto, authorUsername: string): Model {
  return {
    ...userModel,
    author: { username: authorUsername },
    comments: [],
  } as unknown as Model;
}

export function ProfileModelsTab({
  username,
  profileUsername,
  page,
  q = "",
  isOwnProfile = false,
  onPageChange,
  onSearchChange,
}: ProfileModelsTabProps) {
  const layout = useModelBrowseLayout();
  const [models, setModels] = useState<UserModelListItemDto[]>([]);
  const [totalPages, setTotalPages] = useState(1);
  const [totalCount, setTotalCount] = useState(0);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const debouncedSearch = useDebouncedValue(q, DEBOUNCE_MS);

  const loadModels = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const response = await fetchUserModels(
        username,
        page,
        PAGE_SIZE,
        debouncedSearch || undefined
      );
      setModels(response.models ?? []);
      setTotalPages(response.totalPages ?? 1);
      setTotalCount(response.totalCount ?? 0);
    } catch (err) {
      const message =
        (err as { result?: { message?: string }; message?: string })?.result?.message ??
        (err as { message?: string })?.message ??
        "Failed to load models";
      setError(message);
      setModels([]);
    } finally {
      setLoading(false);
    }
  }, [username, page, debouncedSearch]);

  useEffect(() => {
    loadModels();
  }, [loadModels]);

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
      return <ProfileEmptyState icon={Box} tone="error" title={error} />;
    }

    if (models.length === 0) {
      if (debouncedSearch) {
        return (
          <ProfileEmptyState
            icon={SearchX}
            title={`No models match "${debouncedSearch}"`}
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
          icon={Box}
          title="You have not uploaded models yet"
          description="Upload a model to show it on your profile."
          action={
            <Button variant="glass" size="sm" asChild>
              <Link href="/models/upload">
                <Upload className="mr-1 h-4 w-4" />
                Upload model
              </Link>
            </Button>
          }
        />
      ) : (
        <ProfileEmptyState
          icon={Box}
          title="No models found"
          description={`@${profileUsername} has not shared models yet.`}
        />
      );
    }

    const modelsForCard = models.map((m) => mapToModel(m, profileUsername));

    return (
      <>
        <ModelBrowseGrid layout={layout}>
          {modelsForCard.map((model) => (
            <ModelBrowseModel key={model.id} model={model} layout={layout} />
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
          placeholder="Search models"
          totalCount={loading || error ? undefined : totalCount}
          countNoun={{ one: "model", other: "models" }}
        />
      ) : null}
      {renderBody()}
    </div>
  );
}
