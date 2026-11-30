"use client";

import { useEffect, useState } from "react";
import { useAuth } from "@/contexts/AuthContext";
import { hasAnyRole } from "@/lib/security/roles";
import { loadEffectivePermissions } from "@/lib/auth/loadEffectivePermissions";
import {
  hasModelQueuePermission,
  MODERATION_ENTRY_ROLES,
} from "@/lib/auth/modelQueueAccess";

export function roleCanEnterModeration(roles: string[] | undefined): boolean {
  return hasAnyRole(roles, [...MODERATION_ENTRY_ROLES]);
}

type AccessDecision = "pending" | "allowed" | "denied" | "fallback";

export function useModelQueueAccess(): { allowed: boolean; settled: boolean } {
  const { user, isAuthenticated, isLoading } = useAuth();
  const roleAllowed = roleCanEnterModeration(user?.roles);
  const [decision, setDecision] = useState<AccessDecision>("pending");

  useEffect(() => {
    if (isLoading) {
      return;
    }
    if (!isAuthenticated || !user?.id) {
      setDecision("fallback");
      return;
    }

    let cancelled = false;
    setDecision("pending");
    loadEffectivePermissions(user.id)
      .then((permissions) => {
        if (!cancelled) {
          setDecision(hasModelQueuePermission(permissions) ? "allowed" : "denied");
        }
      })
      .catch(() => {
        if (!cancelled) {
          setDecision("fallback");
        }
      });

    return () => {
      cancelled = true;
    };
  }, [isAuthenticated, isLoading, user?.id]);

  const settled = decision !== "pending";
  const allowed = decision === "allowed" || (decision !== "denied" && roleAllowed);
  return { allowed, settled };
}
