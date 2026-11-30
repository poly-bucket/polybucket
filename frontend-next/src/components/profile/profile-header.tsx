"use client";

import type { ReactNode } from "react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { useEffect, useState } from "react";
import {
  Calendar,
  MapPin,
  User,
  Link2,
  Twitter,
  Youtube,
  Instagram,
  Settings,
  Mail,
  Clock,
} from "lucide-react";
import { toast } from "sonner";
import { Button } from "@/components/primitives/button";
import { Card } from "@/components/primitives/card";
import { UserAvatar } from "@/components/layout/user-avatar";
import { formatNumber } from "@/lib/utils/modelUtils";
import { formatDate } from "@/lib/utils/format";
import { useUserLocale } from "@/lib/locale/user-locale";
import type { UserProfileData } from "@/lib/services/userProfileService";
import { safeExternalHref } from "@/lib/security/safeUrl";
import { followUser, unfollowUser } from "@/lib/services/userFollowService";
import { useAuth } from "@/contexts/AuthContext";
import { cn } from "@/lib/utils";

interface ProfileHeaderProps {
  profile: UserProfileData;
  isOwnProfile: boolean;
  activeTabId?: string | null;
  onSelectTab?: (tabId: string) => void;
  onFollowChange?: () => void;
}

function SocialLink({
  href,
  label,
  children,
}: {
  href: string | undefined | null;
  label: string;
  children: ReactNode;
}) {
  const safe = safeExternalHref(href);
  if (!safe) return null;
  return (
    <a
      href={safe}
      target="_blank"
      rel="noopener noreferrer"
      className="rounded p-1 text-white/55 transition-colors hover:bg-white/10 hover:text-white focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-white/60"
      aria-label={label}
    >
      {children}
    </a>
  );
}

function StatButton({
  count,
  label,
  tabId,
  isActive,
  onSelectTab,
}: {
  count?: number;
  label: string;
  tabId?: string;
  isActive?: boolean;
  onSelectTab?: (tabId: string) => void;
}) {
  const content = (
    <>
      <span
        className={cn(
          "font-mono text-base font-semibold tabular-nums",
          isActive ? "text-white" : "text-white/90"
        )}
      >
        {formatNumber(count)}
      </span>
      <span className={cn("text-xs", isActive ? "text-white" : "text-white/55")}>{label}</span>
    </>
  );

  if (!onSelectTab || !tabId) {
    return <div className="flex items-baseline gap-1.5 px-2 py-1">{content}</div>;
  }

  return (
    <button
      type="button"
      aria-current={isActive ? "true" : undefined}
      className={cn(
        "flex items-baseline gap-1.5 rounded-md px-2 py-1 transition-colors focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-white/60",
        isActive ? "bg-white/10" : "hover:bg-white/[0.07]"
      )}
      onClick={() => onSelectTab(tabId)}
    >
      {content}
    </button>
  );
}

function MetaItem({ icon: Icon, children }: { icon: typeof Calendar; children: ReactNode }) {
  return (
    <div className="flex items-center gap-1.5">
      <Icon className="h-3.5 w-3.5 text-white/40" aria-hidden="true" />
      <span>{children}</span>
    </div>
  );
}

export function ProfileHeader({
  profile,
  isOwnProfile,
  activeTabId,
  onSelectTab,
  onFollowChange,
}: ProfileHeaderProps) {
  const router = useRouter();
  const { isAuthenticated } = useAuth();
  const { timeZone } = useUserLocale();
  const [isFollowing, setIsFollowing] = useState(profile.isFollowedByCurrentUser ?? false);
  const [followPending, setFollowPending] = useState(false);

  useEffect(() => {
    setIsFollowing(profile.isFollowedByCurrentUser ?? false);
  }, [profile.isFollowedByCurrentUser, profile.id]);

  const displayName =
    profile.firstName && profile.lastName
      ? `${profile.firstName} ${profile.lastName}`
      : profile.username ?? "User";

  const rolesLabel = (() => {
    const fromList = profile.roles?.map((r) => r.trim()).filter(Boolean);
    if (fromList?.length) {
      return fromList.join(", ");
    }
    const single = profile.roleName?.trim();
    return single || null;
  })();

  const showStats =
    profile.totalModels != null ||
    profile.totalCollections != null ||
    profile.totalFollowers != null ||
    profile.totalFollowing != null ||
    profile.totalLikes != null ||
    profile.totalDownloads != null;

  const hasSocials = [
    profile.websiteUrl,
    profile.twitterUrl,
    profile.instagramUrl,
    profile.youtubeUrl,
  ].some((url) => safeExternalHref(url));

  const handleFollowClick = async () => {
    if (!profile.id) return;
    if (!isAuthenticated) {
      router.push("/login");
      return;
    }
    setFollowPending(true);
    try {
      if (isFollowing) {
        await unfollowUser(profile.id);
        setIsFollowing(false);
        toast.success("Unfollowed");
      } else {
        await followUser(profile.id);
        setIsFollowing(true);
        toast.success("Following");
      }
      onFollowChange?.();
    } catch {
      toast.error(isFollowing ? "Could not unfollow" : "Could not follow");
    } finally {
      setFollowPending(false);
    }
  };

  const stat = (tabId: string, label: string, count?: number) => (
    <StatButton
      count={count}
      label={label}
      tabId={tabId}
      isActive={activeTabId === tabId}
      onSelectTab={onSelectTab}
    />
  );

  return (
    <Card variant="glass" className="gap-0 border-white/15 p-0">
      <div className="profile-header-grid" aria-hidden="true" />
      {profile.isBanned && (
        <div className="relative mx-5 mt-5 rounded-md border border-red-500/50 bg-red-500/10 px-4 py-2 text-sm text-red-400">
          This account is suspended
        </div>
      )}
      <div className="relative flex flex-col gap-4 p-5 sm:flex-row sm:gap-5">
        <div className="shrink-0 self-start rounded-xl bg-black/25 p-1.5 ring-1 ring-white/10">
          <UserAvatar
            userId={profile.id ?? ""}
            username={profile.username ?? ""}
            profilePictureUrl={profile.profilePictureUrl}
            avatar={profile.avatar}
            size="lg"
            className="h-20 w-20"
          />
        </div>
        <div className="min-w-0 flex-1">
          <div className="flex flex-col gap-3 sm:flex-row sm:items-start sm:justify-between">
            <div className="min-w-0">
              <h1 className="truncate text-2xl font-semibold tracking-tight text-balance text-white">
                {displayName}
              </h1>
              {profile.firstName && profile.lastName && profile.username && (
                <p className="font-mono text-sm text-white/60">@{profile.username}</p>
              )}
            </div>
            <div className="flex shrink-0 flex-wrap gap-2">
              {!isOwnProfile && profile.isProfilePublic !== false && (
                <Button
                  type="button"
                  variant={isFollowing ? "outline" : "glass"}
                  size="sm"
                  disabled={followPending}
                  onClick={handleFollowClick}
                >
                  {isFollowing ? "Following" : "Follow"}
                </Button>
              )}
              {isOwnProfile && (
                <Button variant="outline" size="sm" asChild>
                  <Link href="/settings">
                    <Settings className="mr-1 h-4 w-4" />
                    Edit Profile
                  </Link>
                </Button>
              )}
            </div>
          </div>
          {profile.bio && (
            <p className="mt-2 line-clamp-3 max-w-prose text-pretty text-sm text-white/85">
              {profile.bio}
            </p>
          )}
          <div className="mt-3 flex flex-wrap items-center gap-x-4 gap-y-1.5 text-xs text-white/60">
            {profile.country && <MetaItem icon={MapPin}>{profile.country}</MetaItem>}
            <MetaItem icon={Calendar}>
              Member since {formatDate(profile.createdAt, { timeZone })}
            </MetaItem>
            {profile.lastLoginAt && (
              <MetaItem icon={Clock}>
                Last active {formatDate(profile.lastLoginAt, { timeZone })}
              </MetaItem>
            )}
            {profile.email && (
              <MetaItem icon={Mail}>
                <a
                  href={`mailto:${profile.email}`}
                  className="text-blue-300 transition-colors hover:text-blue-200"
                >
                  {profile.email}
                </a>
              </MetaItem>
            )}
            {rolesLabel && <MetaItem icon={User}>Role(s): {rolesLabel}</MetaItem>}
          </div>
        </div>
      </div>
      {(showStats || hasSocials) && (
        <div className="relative flex flex-wrap items-center gap-x-1 gap-y-1 border-t border-white/10 bg-black/15 px-3 py-2 sm:px-4">
          {showStats && (
            <>
              {stat("models", "Models", profile.totalModels)}
              {stat("collections", "Collections", profile.totalCollections)}
              {stat("likes", "Likes", profile.totalLikes)}
              {stat("followers", "Followers", profile.totalFollowers)}
              {stat("following", "Following", profile.totalFollowing)}
              <StatButton count={profile.totalDownloads} label="Downloads" />
            </>
          )}
          {hasSocials && (
            <div className="ml-auto flex items-center gap-1">
              <SocialLink href={profile.websiteUrl} label="Website">
                <Link2 className="h-4 w-4" />
              </SocialLink>
              <SocialLink href={profile.twitterUrl} label="Twitter">
                <Twitter className="h-4 w-4" />
              </SocialLink>
              <SocialLink href={profile.instagramUrl} label="Instagram">
                <Instagram className="h-4 w-4" />
              </SocialLink>
              <SocialLink href={profile.youtubeUrl} label="YouTube">
                <Youtube className="h-4 w-4" />
              </SocialLink>
            </div>
          )}
        </div>
      )}
    </Card>
  );
}
