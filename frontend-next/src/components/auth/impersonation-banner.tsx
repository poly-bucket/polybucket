"use client";

import { useState } from "react";
import { UserRound } from "lucide-react";
import { useAuth } from "@/contexts/AuthContext";
import { stopImpersonation } from "@/lib/auth/impersonation";
import { Button } from "@/components/primitives/button";

export function ImpersonationBanner() {
  const { user } = useAuth();
  const [pending, setPending] = useState(false);
  const [error, setError] = useState<string | null>(null);

  if (!user?.impersonatorId) {
    return null;
  }

  const viewedName = user.username?.trim() || "this user";
  const adminName = user.impersonatorUsername?.trim();
  const returnLabel = adminName ? `Return to ${adminName}` : "Return to your account";

  const handleReturn = async () => {
    setPending(true);
    setError(null);
    try {
      await stopImpersonation();
    } catch (err) {
      setError(err instanceof Error ? err.message : "Could not return to your account.");
      setPending(false);
    }
  };

  return (
    <div
      className="border-b border-sky-400/30 bg-sky-500/15 px-4 py-3 text-sm text-sky-50"
      role="region"
      aria-label="Viewing another account"
    >
      <div className="mx-auto flex max-w-7xl flex-wrap items-center gap-3">
        <UserRound className="h-4 w-4 shrink-0" />
        <p className="flex-1">
          You are viewing the site as {viewedName}. This session is for testing.
          {error ? ` ${error}` : ""}
        </p>
        <Button
          size="sm"
          variant="outline"
          onClick={handleReturn}
          disabled={pending}
          className="border-sky-300/40 bg-transparent text-sky-50 hover:bg-sky-500/20"
        >
          {pending ? "Returning…" : returnLabel}
        </Button>
      </div>
    </div>
  );
}
