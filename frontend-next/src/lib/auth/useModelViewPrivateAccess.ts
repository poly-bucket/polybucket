"use client";

import { useEffect, useState } from "react";
import { useAuth } from "@/contexts/AuthContext";
import { hasModelViewPrivate, hasAdminSystemSettings } from "@/lib/auth/adminAccess";
import { hasModelQueuePermission } from "@/lib/auth/modelQueueAccess";
import { loadEffectivePermissions } from "@/lib/auth/loadEffectivePermissions";

export function useStaffModelViewAccess(): {
  canViewNonPublicModels: boolean;
  settled: boolean;
} {
  const { user, isAuthenticated, isLoading } = useAuth();
  const [canViewNonPublicModels, setCanViewNonPublicModels] = useState(false);
  const [settled, setSettled] = useState(false);

  useEffect(() => {
    if (isLoading) {
      return;
    }
    if (!isAuthenticated || !user?.id) {
      setCanViewNonPublicModels(false);
      setSettled(true);
      return;
    }

    let cancelled = false;
    setSettled(false);
    loadEffectivePermissions(user.id)
      .then((permissions) => {
        if (!cancelled) {
          setCanViewNonPublicModels(
            hasModelViewPrivate(permissions)
              || hasModelQueuePermission(permissions)
              || hasAdminSystemSettings(permissions)
          );
          setSettled(true);
        }
      })
      .catch(() => {
        if (!cancelled) {
          setCanViewNonPublicModels(false);
          setSettled(true);
        }
      });

    return () => {
      cancelled = true;
    };
  }, [isAuthenticated, isLoading, user?.id]);

  return { canViewNonPublicModels, settled };
}