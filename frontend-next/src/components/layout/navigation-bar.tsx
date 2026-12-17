"use client";

import { useState, useRef, useSyncExternalStore } from "react";
import Link from "next/link";
import { usePathname } from "next/navigation";
import { useAuth } from "@/contexts/AuthContext";
import { useSiteBranding } from "@/contexts/SiteBrandingContext";
import { useNavItems } from "@/lib/plugins";
import { Button } from "@/components/ui/glass/button";
import { Skeleton } from "@/components/ui/glass/skeleton";
import { UserAvatar } from "./user-avatar";
import { UserMenu } from "./user-menu";
import { NotificationBell } from "./notification-bell";
import { SearchCommand, useSearchCommand } from "@/components/search/search-command";
import { ChevronDown, Search } from "lucide-react";

export const DASHBOARD_HREF = "/dashboard";

const SEARCH_FIELD_NAME = "Search models, users, collections";

const subscribeToPlatform = () => () => {};

function useIsMac() {
  return useSyncExternalStore(
    subscribeToPlatform,
    () => navigator.platform?.toUpperCase().includes("MAC") ?? false,
    () => false
  );
}

export function NavigationBar() {
  const { user, isAuthenticated, isLoading } = useAuth();
  const { siteName } = useSiteBranding();
  const pathname = usePathname();
  const navItems = useNavItems();
  const [isUserMenuOpen, setIsUserMenuOpen] = useState(false);
  const userMenuAnchorRef = useRef<HTMLButtonElement>(null);
  const search = useSearchCommand();
  const isMac = useIsMac();

  const leftItems = navItems.filter((item) => item.position === "left");
  const rightItems = navItems.filter((item) => item.position === "right");
  const isOnDashboard = pathname === DASHBOARD_HREF;

  return (
    <>
      <header className="app-header fixed left-0 right-0 top-0 z-50 glass-bg">
        <div className="mx-auto flex h-20 max-w-screen-2xl items-center gap-3 px-4 sm:gap-6 sm:px-6 lg:px-8">
          <div className="flex min-w-32 flex-1 basis-0 items-center gap-2">
            <Button
              asChild
              variant="ghost"
              className="-ml-2 h-12 min-w-0 shrink justify-start rounded-lg px-2 text-xl font-semibold tracking-tight text-white hover:bg-white/10 hover:text-white sm:text-2xl dark:hover:bg-white/10"
            >
              <Link
                href={DASHBOARD_HREF}
                title={siteName}
                aria-label={`${siteName} dashboard`}
                aria-current={isOnDashboard ? "page" : undefined}
              >
                <span className="truncate">{siteName}</span>
              </Link>
            </Button>

            {leftItems.map((item) => {
              const Icon = item.icon;
              return (
                <Button
                  key={item.id}
                  asChild
                  variant="ghost"
                  size="sm"
                  className="hidden text-white/60 hover:bg-white/10 hover:text-white lg:inline-flex dark:hover:bg-white/10"
                >
                  <Link href={item.href}>
                    <Icon strokeWidth={2} />
                    <span>{item.label}</span>
                  </Link>
                </Button>
              );
            })}
          </div>

          <Button
            type="button"
            variant="glass"
            onClick={() => search.setOpen(true)}
            aria-label={SEARCH_FIELD_NAME}
            aria-haspopup="dialog"
            aria-keyshortcuts={isMac ? "Meta+K" : "Control+K"}
            className="header-search hidden h-11 min-w-0 max-w-2xl flex-[2] basis-0 justify-start gap-2.5 rounded-xl px-3.5 text-sm font-normal text-white/85 hover:text-white focus-visible:text-white sm:flex"
          >
            <Search className="text-white/90" strokeWidth={2.25} />
            <span className="truncate">Search models, users, collections</span>
            <kbd
              aria-hidden
              className="ml-auto hidden h-6 items-center rounded-md border border-white/25 bg-black/45 px-1.5 font-mono text-[11px] font-medium tracking-wide text-white/80 shadow-[inset_0_1px_0_rgb(255_255_255/0.14)] md:inline-flex"
            >
              {isMac ? "⌘K" : "Ctrl K"}
            </kbd>
          </Button>

          <div className="flex flex-1 basis-0 items-center justify-end gap-1.5">
            <Button
              type="button"
              variant="ghost"
              size="icon-lg"
              onClick={() => search.setOpen(true)}
              aria-label="Search"
              aria-haspopup="dialog"
              className="border border-white/30 bg-[rgb(8_6_16/0.9)] text-white shadow-[inset_0_1px_0_rgb(255_255_255/0.16)] hover:border-white/50 hover:bg-[rgb(16_12_28/0.94)] hover:text-white sm:hidden dark:hover:bg-[rgb(16_12_28/0.94)]"
            >
              <Search />
            </Button>

            {isLoading ? (
              <Skeleton
                data-testid="navigation-bar-loading"
                className="h-10 w-32 rounded-md"
                aria-hidden
              />
            ) : (
              <>
                {rightItems.map((item) => {
                  const Icon = item.icon;
                  return (
                    <Button
                      key={item.id}
                      asChild
                      variant="glass"
                      className="h-10 px-3 text-white max-md:w-10 max-md:px-0"
                    >
                      <Link href={item.href} aria-label={item.label}>
                        <Icon strokeWidth={2} />
                        <span className="hidden md:inline">{item.label}</span>
                      </Link>
                    </Button>
                  );
                })}

                {isAuthenticated && <NotificationBell />}

                {isAuthenticated ? (
                  <Button
                    ref={userMenuAnchorRef}
                    type="button"
                    variant="ghost"
                    onClick={() => setIsUserMenuOpen((prev) => !prev)}
                    aria-label="Account menu"
                    aria-expanded={isUserMenuOpen}
                    className="h-10 gap-1 rounded-full px-1 hover:bg-white/10 dark:hover:bg-white/10"
                  >
                    <UserAvatar
                      userId={user?.id ?? ""}
                      username={user?.username ?? ""}
                      profilePictureUrl={user?.profilePictureUrl}
                      avatar={user?.avatar}
                      size="sm"
                    />
                    <ChevronDown className="size-3 text-white/60" strokeWidth={2} />
                  </Button>
                ) : (
                  <Button asChild variant="glass" className="h-10 px-4 text-white">
                    <Link href="/login">Sign In</Link>
                  </Button>
                )}
              </>
            )}
          </div>
        </div>
      </header>

      {isAuthenticated && (
        <UserMenu
          isOpen={isUserMenuOpen}
          onClose={() => setIsUserMenuOpen(false)}
          anchorRef={userMenuAnchorRef}
        />
      )}

      <SearchCommand open={search.open} onOpenChange={search.setOpen} />
    </>
  );
}
