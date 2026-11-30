"use client";

import { useEffect, useState } from "react";
import {
  NOTIFICATIONS_CHANGED_EVENT,
  notificationsService,
} from "@/lib/services/notificationsService";
import { NOTIFICATION_POLL_INTERVAL_MS } from "@/components/layout/notification-bell";

const listeners = new Set<(count: number) => void>();
let pollTimer: number | null = null;
let refreshInFlight: Promise<void> | null = null;
let refreshQueued = false;

async function refreshPendingModelReviewCount(): Promise<void> {
  try {
    const count = await notificationsService.getUnreadCount("ModelPendingReview");
    listeners.forEach((listener) => listener(count));
  } catch {
    return;
  }
}

function requestRefresh(): void {
  if (refreshInFlight) {
    refreshQueued = true;
    return;
  }
  refreshInFlight = refreshPendingModelReviewCount().finally(() => {
    refreshInFlight = null;
    if (refreshQueued) {
      refreshQueued = false;
      requestRefresh();
    }
  });
}

function tickPendingModelReviewCount(): void {
  if (document.visibilityState !== "hidden") {
    requestRefresh();
  }
}

function ensurePolling(): void {
  if (pollTimer !== null || typeof window === "undefined") {
    return;
  }
  window.addEventListener("focus", tickPendingModelReviewCount);
  window.addEventListener(NOTIFICATIONS_CHANGED_EVENT, tickPendingModelReviewCount);
  pollTimer = window.setInterval(tickPendingModelReviewCount, NOTIFICATION_POLL_INTERVAL_MS);
}

function stopPolling(): void {
  if (typeof window === "undefined") {
    return;
  }
  window.removeEventListener("focus", tickPendingModelReviewCount);
  window.removeEventListener(NOTIFICATIONS_CHANGED_EVENT, tickPendingModelReviewCount);
  if (pollTimer !== null) {
    window.clearInterval(pollTimer);
    pollTimer = null;
  }
}

function subscribePendingModelReviewCount(listener: (count: number) => void): () => void {
  listeners.add(listener);
  ensurePolling();
  requestRefresh();
  return () => {
    listeners.delete(listener);
    if (listeners.size === 0) {
      stopPolling();
    }
  };
}

export function usePendingModelReviewCount(enabled: boolean): number {
  const [count, setCount] = useState(0);

  useEffect(() => {
    if (!enabled) {
      setCount(0);
      return;
    }
    return subscribePendingModelReviewCount(setCount);
  }, [enabled]);

  return count;
}
