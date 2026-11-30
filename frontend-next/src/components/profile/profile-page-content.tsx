"use client";

import { useEffect, useState, useCallback, useRef, type KeyboardEvent } from "react";
import { useParams, useSearchParams, useRouter } from "next/navigation";
import { notFound } from "next/navigation";
import { Lock } from "lucide-react";
import { useAuth } from "@/contexts/AuthContext";
import {
  enrichOwnProfileFromMe,
  fetchUserProfile,
  type UserProfileData,
} from "@/lib/services/userProfileService";
import { useProfileTabs, PluginBoundary } from "@/lib/plugins";
import { ProfileHeader } from "./profile-header";
import { ProfilePageSkeleton } from "@/components/ui/skeletons";
import { cn } from "@/lib/utils";

export function ProfilePageContent() {
  const params = useParams();
  const searchParams = useSearchParams();
  const router = useRouter();
  const { user: currentUser } = useAuth();
  const isAdmin =
    currentUser?.roles?.some((r) => r.toLowerCase() === "admin") ?? false;
  const idOrUsername = params?.idOrUsername as string | undefined;

  const page = Math.max(1, parseInt(searchParams.get("page") ?? "1", 10) || 1);
  const q = searchParams.get("q") ?? "";

  const profileTabs = useProfileTabs();
  const tabFromUrl = searchParams.get("tab");
  const activeTabId =
    tabFromUrl && profileTabs.some((t) => t.id === tabFromUrl)
      ? tabFromUrl
      : profileTabs[0]?.id ?? null;
  const activeTab = profileTabs.find((t) => t.id === activeTabId);

  const [profile, setProfile] = useState<UserProfileData | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const setUrlState = useCallback(
    (updates: { tab?: string; page?: number; q?: string }) => {
      const next = new URLSearchParams(searchParams.toString());
      if (updates.tab !== undefined) next.set("tab", updates.tab);
      if (updates.page !== undefined) next.set("page", String(updates.page));
      if (updates.q !== undefined) next.set("q", updates.q);
      router.replace(`?${next.toString()}`, { scroll: false });
    },
    [searchParams, router]
  );

  const applyProfile = useCallback(
    async (data: UserProfileData) => {
      const isOwn =
        !!currentUser?.id && !!data.id && currentUser.id === data.id;
      setProfile(isOwn ? await enrichOwnProfileFromMe(data) : data);
    },
    [currentUser?.id]
  );

  const refreshProfile = useCallback(() => {
    if (!idOrUsername) return;
    void (async () => {
      try {
        const data = await fetchUserProfile(idOrUsername);
        await applyProfile(data);
      } catch {
        // ignore refresh errors
      }
    })();
  }, [idOrUsername, applyProfile]);

  const handleSelectTab = useCallback(
    (tab: string) => {
      setUrlState({ tab, page: 1, q: "" });
    },
    [setUrlState]
  );

  const tabRefs = useRef<Record<string, HTMLButtonElement | null>>({});

  const handleTabKeyDown = useCallback(
    (event: KeyboardEvent<HTMLDivElement>) => {
      if (profileTabs.length === 0) return;
      const currentIndex = Math.max(
        0,
        profileTabs.findIndex((t) => t.id === activeTabId)
      );
      let nextIndex: number | null = null;
      if (event.key === "ArrowRight") nextIndex = (currentIndex + 1) % profileTabs.length;
      if (event.key === "ArrowLeft")
        nextIndex = (currentIndex - 1 + profileTabs.length) % profileTabs.length;
      if (event.key === "Home") nextIndex = 0;
      if (event.key === "End") nextIndex = profileTabs.length - 1;
      if (nextIndex === null) return;
      event.preventDefault();
      const nextTab = profileTabs[nextIndex];
      handleSelectTab(nextTab.id);
      tabRefs.current[nextTab.id]?.focus();
    },
    [profileTabs, activeTabId, handleSelectTab]
  );

  useEffect(() => {
    if (!idOrUsername) return;

    let cancelled = false;
    setLoading(true);
    setError(null);

    void (async () => {
      try {
        const data = await fetchUserProfile(idOrUsername);
        if (cancelled) return;
        await applyProfile(data);
      } catch (err: unknown) {
        if (cancelled) return;
        const status = (err as { status?: number })?.status;
        if (status === 404) {
          notFound();
        }
        const msg =
          (err as { result?: { message?: string }; message?: string })?.result
            ?.message ??
          (err as { message?: string })?.message ??
          "Failed to load user profile";
        setError(msg);
      } finally {
        if (!cancelled) {
          setLoading(false);
        }
      }
    })();

    return () => {
      cancelled = true;
    };
  }, [idOrUsername, applyProfile]);

  if (!idOrUsername) {
    notFound();
  }

  if (loading) {
    return <ProfilePageSkeleton tab={tabFromUrl} />;
  }

  if (error) {
    return (
      <div className="mx-auto flex min-h-96 max-w-7xl flex-col items-center justify-center px-4 py-8 sm:px-6 lg:px-8">
        <p className="mb-4 text-red-400">{error}</p>
        <button
          type="button"
          onClick={() => window.location.reload()}
          className="rounded-md border border-white/20 bg-white/10 px-4 py-2 text-sm text-white hover:bg-white/20"
        >
          Retry
        </button>
      </div>
    );
  }

  if (!profile) {
    notFound();
  }

  const isOwnProfile =
    !!currentUser?.id && !!profile.id && currentUser.id === profile.id;
  const hasFullProfile = profile.createdAt != null;
  const showPrivateWall =
    profile.isProfilePublic === false &&
    !isOwnProfile &&
    !(isAdmin && hasFullProfile) &&
    !hasFullProfile;

  if (showPrivateWall) {
    return (
      <div className="mx-auto max-w-2xl px-4 py-8 text-center sm:px-6 lg:px-8">
        <Lock className="mx-auto mb-4 h-16 w-16 text-white/40" />
        <h2 className="mb-2 text-xl font-semibold text-white">
          Profile is Private
        </h2>
        <p className="mb-2 text-white/80">
          {profile.message ?? "This user has chosen to keep their profile private."}
        </p>
        <p className="text-sm text-white/60">
          You can only view profiles that are set to public.
        </p>
      </div>
    );
  }
  const username = profile.username ?? "";
  const profileId = profile.id ?? "";

  return (
    <div className="mx-auto max-w-7xl px-4 py-4 sm:px-6 lg:px-8">
      {isOwnProfile && profile.isProfilePublic === false ? (
        <div className="mb-4 rounded-md border border-amber-500/40 bg-amber-500/10 px-4 py-2 text-sm text-amber-100">
          Your profile is private. Only you and site admins can view this page.
        </div>
      ) : null}
      <ProfileHeader
        profile={profile}
        isOwnProfile={isOwnProfile}
        activeTabId={activeTabId}
        onSelectTab={handleSelectTab}
        onFollowChange={refreshProfile}
      />
      <div className="mb-5 mt-6 border-b border-white/10">
        <div
          className="flex gap-1 overflow-x-auto overflow-y-hidden [scrollbar-width:none] [&::-webkit-scrollbar]:hidden"
          role="tablist"
          aria-label="Profile sections"
          onKeyDown={handleTabKeyDown}
        >
          {profileTabs.map((tab) => {
            const Icon = tab.icon;
            const badge = tab.badge?.(profile);
            const isActive = tab.id === activeTabId;
            return (
              <button
                key={tab.id}
                ref={(el) => {
                  tabRefs.current[tab.id] = el;
                }}
                id={`profile-tab-${tab.id}`}
                type="button"
                role="tab"
                aria-selected={isActive}
                aria-controls="profile-tabpanel"
                tabIndex={isActive ? 0 : -1}
                onClick={() => handleSelectTab(tab.id)}
                className={cn(
                  "relative flex items-center gap-2 whitespace-nowrap rounded-t-md px-3 pb-3 pt-2 text-sm font-medium transition-colors focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-inset focus-visible:ring-white/60",
                  isActive ? "text-white" : "text-white/55 hover:text-white"
                )}
              >
                <Icon className="h-4 w-4" aria-hidden="true" />
                {tab.label}
                {badge !== undefined && badge !== "" && (
                  <span
                    className={cn(
                      "rounded px-1.5 py-px font-mono text-[11px] tabular-nums",
                      isActive ? "bg-white/15 text-white" : "bg-white/[0.06] text-white/55"
                    )}
                  >
                    {badge}
                  </span>
                )}
                {isActive && (
                  <span
                    className="absolute inset-x-2 bottom-0 h-0.5 rounded-full bg-white"
                    aria-hidden="true"
                  />
                )}
              </button>
            );
          })}
        </div>
      </div>
      <div
        id="profile-tabpanel"
        role="tabpanel"
        aria-labelledby={activeTabId ? `profile-tab-${activeTabId}` : undefined}
        className="min-h-96"
      >
        {activeTab &&
          (() => {
            const TabComponent = activeTab.component;
            return (
              <PluginBoundary pluginId={activeTab.id}>
                <TabComponent
                  userId={profileId}
                  username={username}
                  profile={profile}
                />
              </PluginBoundary>
            );
          })()}
      </div>
    </div>
  );
}
