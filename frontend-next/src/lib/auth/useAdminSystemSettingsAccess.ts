"use client";

import { useEffect, useState } from "react";
import { useAuth } from "@/contexts/AuthContext";
import { hasAdminSystemSettings } from "@/lib/auth/adminAccess";
import { loadEffectivePermissions } from "@/lib/auth/loadEffectivePermissions";

export function useAdminSystemSettingsAccess(): {
  allowed: boolean;
  settled: boolean;
} {
  const { user, isAuthenticated, isLoading } = useAuth();
  const [allowed, setAllowed] = useState(false);
  const [settled, setSettled] = useState(false);

  useEffect(() => {
    if (isLoading) {
      return;
    }
    if (!isAuthenticated || !user?.id) {
      setAllowed(false);
      setSettled(true);
      return;
    }

    let cancelled = false;
    setSettled(false);
    loadEffectivePermissions(user.id)
      .then((permissions) => {
        if (!cancelled) {
          setAllowed(hasAdminSystemSettings(permissions));
          setSettled(true);
        }
      })
      .catch(() => {
        if (!cancelled) {
          setAllowed(false);
          setSettled(true);
        }
      });

    return () => {
      cancelled = true;
    };
  }, [isAuthenticated, isLoading, user?.id]);

  return { allowed, settled };
}