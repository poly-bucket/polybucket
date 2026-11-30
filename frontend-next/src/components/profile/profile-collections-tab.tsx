"use client";

import { useEffect, useState, useCallback } from "react";
import Link from "next/link";
import { FolderOpen, FolderPlus, SearchX } from "lucide-react";
import { useDebouncedValue } from "@/lib/hooks/use-debounced-value";
import { Button } from "@/components/primitives/button";
import { CollectionCard, mapPublicUserCollectionDtoToCardData } from "@/components/collections/collection-card";
import { SimplePagination } from "@/components/collections/simple-pagination";
import { fetchUserCollections } from "@/lib/services/userProfileService";
import type { PublicUserCollectionListItemDto } from "@/lib/api/client";
import { CollectionCardSkeletonGrid } from "@/components/ui/skeletons";
import { ProfileTabToolbar } from "./profile-tab-toolbar";
import { ProfileEmptyState } from "./profile-empty-state";

const PAGE_SIZE = 12;
const DEBOUNCE_MS = 300;

interface ProfileCollectionsTabProps {
  username: string;
  page: number;
  q: string;
  isOwnProfile?: boolean;
  onPageChange: (page: number) => void;
  onSearchChange: (q: string) => void;
}

export function ProfileCollectionsTab({
  username,
  page,
  q,
  isOwnProfile = false,
  onPageChange,
  onSearchChange,
}: ProfileCollectionsTabProps) {
  const [collections, setCollections] = useState<PublicUserCollectionListItemDto[]>([]);
  const [totalPages, setTotalPages] = useState(1);
  const [totalCount, setTotalCount] = useState(0);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const debouncedSearch = useDebouncedValue(q, DEBOUNCE_MS);

  const loadCollections = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const response = await fetchUserCollections(
        username,
        page,
        PAGE_SIZE,
        debouncedSearch || undefined
      );
      setCollections(response.collections ?? []);
      setTotalPages(response.totalPages ?? 1);
      setTotalCount(response.totalCount ?? 0);
    } catch (err) {
      const message =
        (err as { result?: { message?: string }; message?: string })?.result?.message ??
        (err as { message?: string })?.message ??
        "Failed to load collections";
      setError(message);
      setCollections([]);
    } finally {
      setLoading(false);
    }
  }, [username, page, debouncedSearch]);

  useEffect(() => {
    loadCollections();
  }, [loadCollections]);

  const renderBody = () => {
    if (loading) {
      return <CollectionCardSkeletonGrid count={8} />;
    }

    if (error) {
      return <ProfileEmptyState icon={FolderOpen} tone="error" title={error} />;
    }

    if (collections.length === 0) {
      if (debouncedSearch) {
        return (
          <ProfileEmptyState
            icon={SearchX}
            title={`No collections match "${debouncedSearch}"`}
            description="Check the spelling or search for a different word."
            action={
              <Button variant="outline" size="sm" onClick={() => onSearchChange("")}>
                Clear search
              </Button>
            }
          />
        );
      }
      return isOwnProfile ? (
        <ProfileEmptyState
          icon={FolderOpen}
          title="You have no collections yet"
          description="Group models into a collection to share a set."
          action={
            <Button variant="glass" size="sm" asChild>
              <Link href="/collections/mine">
                <FolderPlus className="mr-1 h-4 w-4" />
                Create collection
              </Link>
            </Button>
          }
        />
      ) : (
        <ProfileEmptyState
          icon={FolderOpen}
          title="No collections found"
          description={`@${username} has not shared collections yet.`}
        />
      );
    }

    return (
      <>
        <div className="grid grid-cols-2 gap-4 sm:grid-cols-3 lg:grid-cols-4">
          {collections.map((collection) => (
            <CollectionCard
              key={collection.id}
              collection={mapPublicUserCollectionDtoToCardData(collection)}
              showOwner={false}
            />
          ))}
        </div>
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
      <ProfileTabToolbar
        query={q}
        onQueryChange={onSearchChange}
        placeholder="Search collections"
        totalCount={loading || error ? undefined : totalCount}
        countNoun={{ one: "collection", other: "collections" }}
      />
      {renderBody()}
    </div>
  );
}
