"use client";

import { useCallback } from "react";
import { fetchLikeHistory } from "@/lib/services/userLikedModelsService";
import { ProfileHistoryChart, type HistoryDayWindow } from "./profile-history-chart";

interface LikeHistoryChartProps {
  userId: string;
}

export function LikeHistoryChart({ userId }: LikeHistoryChartProps) {
  const load = useCallback(
    async (days: HistoryDayWindow) => {
      const result = await fetchLikeHistory(userId, days);
      return result.points.map((p) => ({ date: p.date, value: p.likeCount }));
    },
    [userId]
  );

  return (
    <ProfileHistoryChart
      title="Likes over time"
      trace="likes"
      unitLabel="liked models"
      errorMessage="Could not load like history."
      load={load}
    />
  );
}
