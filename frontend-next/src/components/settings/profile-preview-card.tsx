"use client";

import * as React from "react";
import Link from "next/link";
import {
  ExternalLink,
  Globe,
  Instagram,
  Mail,
  MapPin,
  Twitter,
  Youtube,
  type LucideIcon,
} from "lucide-react";
import { StatusPill } from "@/components/admin/kit";
import { cn } from "@/lib/utils";

export interface ProfilePreviewLinks {
  websiteUrl?: string;
  twitterUrl?: string;
  instagramUrl?: string;
  youtubeUrl?: string;
}

interface ProfilePreviewCardProps {
  avatar: React.ReactNode;
  username: string;
  bio?: string;
  country?: string;
  email?: string;
  showEmail?: boolean;
  isPublic?: boolean;
  links: ProfilePreviewLinks;
  className?: string;
}

const LINK_ICONS: { key: keyof ProfilePreviewLinks; icon: LucideIcon; label: string }[] = [
  { key: "websiteUrl", icon: Globe, label: "Website" },
  { key: "twitterUrl", icon: Twitter, label: "Twitter" },
  { key: "instagramUrl", icon: Instagram, label: "Instagram" },
  { key: "youtubeUrl", icon: Youtube, label: "YouTube" },
];

function displayHost(url: string): string | null {
  try {
    const parsed = new URL(url);
    const path = parsed.pathname.replace(/\/$/, "");
    return `${parsed.hostname.replace(/^www\./, "")}${path}`;
  } catch {
    return null;
  }
}

export function ProfilePreviewCard({
  avatar,
  username,
  bio,
  country,
  email,
  showEmail = false,
  isPublic = true,
  links,
  className,
}: ProfilePreviewCardProps) {
  const visibleLinks = LINK_ICONS.flatMap(({ key, icon, label }) => {
    const url = links[key]?.trim();
    const host = url ? displayHost(url) : null;
    return host ? [{ key, icon, label, host }] : [];
  });

  return (
    <section
      aria-label="Profile preview"
      className={cn("overflow-hidden rounded-xl glass-bg", className)}
    >
      <div className="admin-plate relative h-20 bg-gradient-to-br from-primary/25 via-primary/5 to-transparent">
        <div className="admin-plate-grid" aria-hidden />
        <p className="absolute left-4 top-3 flex items-center gap-2 font-mono text-[11px] uppercase tracking-[0.16em] text-white/55">
          <span
            className="size-1.5 rounded-full bg-primary shadow-[0_0_8px_var(--primary)] motion-safe:animate-pulse"
            aria-hidden
          />
          Live preview
        </p>
      </div>
      <div className="relative px-5 pb-5">
        <div className="-mt-10 flex items-end justify-between gap-3">
          <div className="rounded-full ring-4 ring-black/40">{avatar}</div>
          <StatusPill tone={isPublic ? "success" : "neutral"} className="mb-1">
            {isPublic ? "Public" : "Private"}
          </StatusPill>
        </div>

        <p className="mt-3 truncate text-lg font-semibold tracking-tight text-white">
          @{username}
        </p>

        {bio?.trim() ? (
          <p className="mt-2 whitespace-pre-line text-pretty break-words text-sm leading-relaxed text-white/75">
            {bio}
          </p>
        ) : (
          <p className="mt-2 text-sm italic text-white/35">
            Add a bio so people know what you make.
          </p>
        )}

        {(country?.trim() || (showEmail && email)) && (
          <ul className="mt-4 space-y-1.5 text-sm text-white/60">
            {country?.trim() && (
              <li className="flex items-center gap-2">
                <MapPin className="size-3.5 shrink-0" aria-hidden />
                <span className="truncate">{country}</span>
              </li>
            )}
            {showEmail && email && (
              <li className="flex items-center gap-2">
                <Mail className="size-3.5 shrink-0" aria-hidden />
                <span className="truncate">{email}</span>
              </li>
            )}
          </ul>
        )}

        {visibleLinks.length > 0 && (
          <ul className="mt-4 flex flex-wrap gap-1.5" aria-label="Links">
            {visibleLinks.map(({ key, icon: Icon, label, host }) => (
              <li
                key={key}
                title={label}
                className="flex max-w-full items-center gap-1.5 rounded-full bg-white/[0.06] px-2.5 py-1 text-xs text-white/75 ring-1 ring-inset ring-white/10"
              >
                <Icon className="size-3 shrink-0" aria-hidden />
                <span className="truncate">{host}</span>
              </li>
            ))}
          </ul>
        )}

        <Link
          href={`/profile/${encodeURIComponent(username)}`}
          className="mt-5 inline-flex items-center gap-1.5 text-xs font-medium text-white/60 underline-offset-4 transition-colors hover:text-white hover:underline"
        >
          Open my profile page
          <ExternalLink className="size-3" aria-hidden />
        </Link>
      </div>
    </section>
  );
}
