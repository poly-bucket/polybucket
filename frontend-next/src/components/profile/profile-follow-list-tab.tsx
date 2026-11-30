"use client";

import { useCallback, useEffect, useState } from "react";
import Link from "next/link";
import { Compass, User, Users } from "lucide-react";
import { UserAvatar } from "@/components/layout/user-avatar";
import { Button } from "@/components/primitives/button";
import { ProfileFollowListSkeleton } from "@/components/ui/skeletons";
import { SimplePagination } from "@/components/collections/simple-pagination";
import { formatDate } from "@/lib/utils/format";
import { useUserLocale } from "@/lib/locale/user-locale";
import {
  fetchUserFollowers,
  fetchUserFollowing,
  type UserFollowListItem,
} from "@/lib/services/userFollowService";
import { ProfileEmptyState } from "./profile-empty-state";

const PAGE_SIZE = 20;

interface ProfileFollowListTabProps {
  username: string;
  mode: "followers" | "following";
  page: number;
  isOwnProfile?: boolean;
  onPageChange: (page: number) => void;
}

export function ProfileFollowListTab({
  username,
  mode,
  page,
  isOwnProfile = false,
  onPageChange,
}: ProfileFollowListTabProps) {
  const { timeZone } = useUserLocale();
  const [users, setUsers] = useState<UserFollowListItem[]>([]);
  const [totalPages, setTotalPages] = useState(1);
  const [totalCount, setTotalCount] = useState(0);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const load = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const fetcher = mode === "followers" ? fetchUserFollowers : fetchUserFollowing;
      const response = await fetcher(username, page, PAGE_SIZE);
      setUsers(response.users);
      setTotalPages(response.totalPages);
      setTotalCount(response.totalCount);
    } catch {
      setError(`Failed to load ${mode}.`);
      setUsers([]);
      setTotalCount(0);
    } finally {
      setLoading(false);
    }
  }, [username, mode, page]);

  useEffect(() => {
    load();
  }, [load]);

  if (loading) {
    return <ProfileFollowListSkeleton />;
  }

  const Icon = mode === "followers" ? Users : User;

  if (error) {
    return <ProfileEmptyState icon={Icon} tone="error" title={error} />;
  }

  if (users.length === 0) {
    if (mode === "followers") {
      return (
        <ProfileEmptyState
          icon={Icon}
          title="No followers yet"
          description={
            isOwnProfile
              ? "When people follow you, they appear here."
              : `Nobody follows @${username} yet.`
          }
        />
      );
    }
    return (
      <ProfileEmptyState
        icon={Icon}
        title="No following yet"
        description={
          isOwnProfile
            ? "Follow makers to see their profiles here."
            : `@${username} does not follow anyone yet.`
        }
        action={
          isOwnProfile ? (
            <Button variant="glass" size="sm" asChild>
              <Link href="/search">
                <Compass className="mr-1 h-4 w-4" />
                Find makers
              </Link>
            </Button>
          ) : undefined
        }
      />
    );
  }

  return (
    <div>
      <p className="mb-3 font-mono text-xs tabular-nums text-white/50">
        {totalCount} {mode === "followers" ? (totalCount === 1 ? "follower" : "followers") : "following"}
      </p>
      <ul className="grid gap-2 sm:grid-cols-2 lg:grid-cols-3">
        {users.map((user) => (
          <li key={user.id}>
            <Link
              href={`/profile/${user.username}`}
              className="group flex items-center gap-3 rounded-lg border border-white/10 bg-white/[0.04] px-3 py-2.5 transition-colors hover:border-white/20 hover:bg-white/10 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-white/60"
            >
              <UserAvatar username={user.username} avatar={user.avatar} size="sm" />
              <span className="min-w-0 truncate font-medium text-white">@{user.username}</span>
              {user.followedAt ? (
                <span className="ml-auto shrink-0 font-mono text-[11px] tabular-nums text-white/45 group-hover:text-white/65">
                  since {formatDate(user.followedAt, { timeZone })}
                </span>
              ) : null}
            </Link>
          </li>
        ))}
      </ul>
      <SimplePagination
        page={page}
        totalPages={totalPages}
        totalCount={totalCount}
        onPageChange={onPageChange}
      />
    </div>
  );
}
