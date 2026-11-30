"use client";

import { useEffect, useId, useMemo, useState } from "react";
import { Area, AreaChart, ResponsiveContainer, Tooltip, XAxis, YAxis } from "recharts";
import { Card } from "@/components/primitives/card";
import { ProfileHistoryChartSkeleton } from "@/components/ui/skeletons";
import { usePrefersReducedMotion } from "@/lib/hooks/use-prefers-reduced-motion";
import { cn } from "@/lib/utils";

export type HistoryDayWindow = 7 | 30 | 90;

export type HistoryTrace = "followers" | "following" | "likes";

export interface HistoryPoint {
  date: string;
  value: number;
}

const DAY_WINDOWS: HistoryDayWindow[] = [7, 30, 90];

const EMPTY_POINTS: HistoryPoint[] = [];

type HistoryLoader = (days: HistoryDayWindow) => Promise<HistoryPoint[]>;

interface LoadedHistory {
  days: HistoryDayWindow;
  load: HistoryLoader;
  points: HistoryPoint[];
  error: string | null;
}

const TRACE_COLORS: Record<HistoryTrace, string> = {
  followers: "#60a5fa",
  following: "#a78bfa",
  likes: "#fb7185",
};

interface ProfileHistoryChartProps {
  title: string;
  trace: HistoryTrace;
  unitLabel: string;
  errorMessage: string;
  load: HistoryLoader;
}

function formatDayLabel(value: string): string {
  const date = new Date(value);
  return date.toLocaleDateString(undefined, {
    month: "short",
    day: "numeric",
    timeZone: "UTC",
  });
}

function formatDelta(delta: number, days: HistoryDayWindow): string {
  if (delta === 0) return `No change in ${days} days`;
  const sign = delta > 0 ? "+" : "−";
  return `${sign}${Math.abs(delta)} in ${days} days`;
}

export function ProfileHistoryChart({
  title,
  trace,
  unitLabel,
  errorMessage,
  load,
}: ProfileHistoryChartProps) {
  const headingId = useId();
  const gradientId = `${useId().replace(/:/g, "")}-fill`;
  const reducedMotion = usePrefersReducedMotion();
  const [days, setDays] = useState<HistoryDayWindow>(30);
  const [loaded, setLoaded] = useState<LoadedHistory | null>(null);
  const color = TRACE_COLORS[trace];

  useEffect(() => {
    let cancelled = false;
    load(days)
      .then((result) => {
        if (!cancelled) {
          setLoaded({ days, load, points: result, error: null });
        }
      })
      .catch(() => {
        if (!cancelled) {
          setLoaded({ days, load, points: [], error: errorMessage });
        }
      });
    return () => {
      cancelled = true;
    };
  }, [load, days, errorMessage]);

  const loading = !loaded || loaded.days !== days || loaded.load !== load;
  const points = loading ? EMPTY_POINTS : loaded.points;
  const error = loading ? null : loaded.error;

  const summary = useMemo(() => {
    if (points.length === 0) return null;
    const first = points[0].value;
    const last = points[points.length - 1].value;
    return { current: last, delta: last - first };
  }, [points]);

  const isRising = (summary?.delta ?? 0) > 0;

  return (
    <Card
      variant="glass"
      className="gap-0 border-white/15 p-0"
      aria-labelledby={headingId}
      role="region"
    >
      <div className="flex flex-wrap items-center justify-between gap-2 px-4 pt-3 pb-2">
        <h3 id={headingId} className="text-sm font-medium text-white">
          {title}
        </h3>
        <div
          className="flex rounded-md bg-black/25 p-0.5 ring-1 ring-white/10"
          role="group"
          aria-label="Time range"
        >
          {DAY_WINDOWS.map((window) => (
            <button
              key={window}
              type="button"
              aria-pressed={days === window}
              onClick={() => setDays(window)}
              className={cn(
                "rounded px-2 py-0.5 font-mono text-[11px] tabular-nums transition-colors focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-white/60",
                days === window
                  ? "bg-white/15 text-white"
                  : "text-white/55 hover:text-white"
              )}
            >
              {window}d
            </button>
          ))}
        </div>
      </div>

      <div className="grid gap-3 px-4 pb-4 sm:grid-cols-[9rem_minmax(0,1fr)] sm:items-stretch">
        {loading ? (
          <ProfileHistoryChartSkeleton />
        ) : error ? (
          <p className="profile-plate flex h-32 items-center justify-center rounded-lg px-4 text-center text-sm text-red-300 sm:col-span-2">
            {error}
          </p>
        ) : (
          <>
            <div className="flex flex-row items-baseline gap-3 sm:flex-col sm:justify-end sm:gap-1 sm:pb-1">
              <p className="font-mono text-3xl font-semibold leading-none tabular-nums text-white">
                {summary?.current ?? 0}
              </p>
              <p className="text-xs text-white/60">{unitLabel} today</p>
              <p
                className={cn(
                  "font-mono text-[11px] tabular-nums",
                  !isRising && "text-white/50"
                )}
                style={isRising ? { color } : undefined}
              >
                {formatDelta(summary?.delta ?? 0, days)}
              </p>
            </div>
            <div className="profile-plate h-32 rounded-lg" data-trace={trace}>
              <ResponsiveContainer width="100%" height="100%">
                <AreaChart
                  data={points}
                  margin={{ top: 12, right: 12, left: 0, bottom: 4 }}
                  accessibilityLayer
                >
                  <defs>
                    <linearGradient id={gradientId} x1="0" y1="0" x2="0" y2="1">
                      <stop offset="0%" stopColor={color} stopOpacity={0.35} />
                      <stop offset="100%" stopColor={color} stopOpacity={0} />
                    </linearGradient>
                  </defs>
                  <XAxis
                    dataKey="date"
                    tickFormatter={formatDayLabel}
                    axisLine={false}
                    tickLine={false}
                    minTickGap={24}
                    tick={{ fill: "rgba(255,255,255,0.5)", fontSize: 10, fontFamily: "var(--font-mono)" }}
                  />
                  <YAxis
                    allowDecimals={false}
                    axisLine={false}
                    tickLine={false}
                    width={28}
                    tick={{ fill: "rgba(255,255,255,0.5)", fontSize: 10, fontFamily: "var(--font-mono)" }}
                  />
                  <Tooltip
                    cursor={{ stroke: "rgba(255,255,255,0.25)", strokeDasharray: "2 3" }}
                    contentStyle={{
                      backgroundColor: "rgba(15, 12, 28, 0.95)",
                      border: "1px solid rgba(255,255,255,0.15)",
                      borderRadius: "8px",
                      color: "#fff",
                      fontSize: 12,
                    }}
                    labelFormatter={(label) => formatDayLabel(String(label))}
                  />
                  <Area
                    type="stepAfter"
                    dataKey="value"
                    name={unitLabel}
                    stroke={color}
                    strokeWidth={2}
                    fill={`url(#${gradientId})`}
                    dot={false}
                    activeDot={{ r: 3, fill: color, stroke: "rgba(10,8,18,0.9)", strokeWidth: 2 }}
                    isAnimationActive={!reducedMotion}
                    animationDuration={600}
                  />
                </AreaChart>
              </ResponsiveContainer>
            </div>
          </>
        )}
      </div>
    </Card>
  );
}
