"use client";

import { useCallback } from "react";
import { fetchFollowerHistory } from "@/lib/services/userFollowService";
import { ProfileHistoryChart, type HistoryDayWindow } from "./profile-history-chart";

interface FollowerHistoryChartProps {
  userId: string;
}

export function FollowerHistoryChart({ userId }: FollowerHistoryChartProps) {
  const load = useCallback(
    async (days: HistoryDayWindow) => {
      const result = await fetchFollowerHistory(userId, days);
      return result.points.map((p) => ({ date: p.date, value: p.followerCount }));
    },
    [userId]
  );

  return (
    <ProfileHistoryChart
      title="Followers over time"
      trace="followers"
      unitLabel="followers"
      errorMessage="Could not load follower history."
      load={load}
    />
  );
}
