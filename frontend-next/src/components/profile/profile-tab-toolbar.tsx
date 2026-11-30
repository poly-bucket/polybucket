"use client";

import { Search, X } from "lucide-react";
import { Input } from "@/components/primitives/input";

interface ProfileTabToolbarProps {
  query: string;
  onQueryChange: (query: string) => void;
  placeholder: string;
  totalCount?: number;
  countNoun: { one: string; other: string };
}

export function ProfileTabToolbar({
  query,
  onQueryChange,
  placeholder,
  totalCount,
  countNoun,
}: ProfileTabToolbarProps) {
  const noun = totalCount === 1 ? countNoun.one : countNoun.other;

  return (
    <div className="mb-4 flex flex-col gap-2 sm:flex-row sm:items-center sm:gap-4">
      <div className="relative w-full sm:max-w-md">
        <Input
          variant="glass"
          type="search"
          aria-label={placeholder}
          placeholder={placeholder}
          value={query}
          onChange={(e) => onQueryChange(e.target.value)}
          icon={<Search className="h-4 w-4" />}
          className="pr-9 [&::-webkit-search-cancel-button]:hidden"
        />
        {query ? (
          <button
            type="button"
            onClick={() => onQueryChange("")}
            className="absolute right-2 top-1/2 -translate-y-1/2 rounded p-1 text-white/50 transition-colors hover:text-white focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-white/60"
            aria-label="Clear search"
          >
            <X className="h-3.5 w-3.5" />
          </button>
        ) : null}
      </div>
      {totalCount !== undefined ? (
        <p
          className="font-mono text-xs tabular-nums text-white/50 sm:ml-auto"
          aria-live="polite"
        >
          {totalCount} {noun}
        </p>
      ) : null}
    </div>
  );
}
