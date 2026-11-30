"use client";

import { useCallback } from "react";
import { fetchFollowingHistory } from "@/lib/services/userFollowService";
import { ProfileHistoryChart, type HistoryDayWindow } from "./profile-history-chart";

interface FollowingHistoryChartProps {
  userId: string;
}

export function FollowingHistoryChart({ userId }: FollowingHistoryChartProps) {
  const load = useCallback(
    async (days: HistoryDayWindow) => {
      const result = await fetchFollowingHistory(userId, days);
      return result.points.map((p) => ({ date: p.date, value: p.followingCount }));
    },
    [userId]
  );

  return (
    <ProfileHistoryChart
      title="Following over time"
      trace="following"
      unitLabel="following"
      errorMessage="Could not load following history."
      load={load}
    />
  );
}
