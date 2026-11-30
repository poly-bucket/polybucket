"use client";

import { useId, type CSSProperties, type ReactNode } from "react";
import { cn } from "@/lib/utils";

const VIEW_BOX = { x: 40, y: 20, width: 880, height: 980 };
const RIM_REGION = "0,-800 1000,-800 1000,306 852,306 704,357 660,370 362,370 318,357 170,306 0,306";
const TAIL_LENGTH = 170;

type FallingShape = {
  cx: number;
  cy: number;
  radius: number;
  color: string;
  render: (cx: number, cy: number, r: number, color: string) => ReactNode;
};

function regularPolygon(cx: number, cy: number, r: number, sides: number, color: string) {
  const points = Array.from({ length: sides }, (_, i) => {
    const rad = ((360 / sides) * i - 90) * (Math.PI / 180);
    return `${(cx + r * Math.cos(rad)).toFixed(2)},${(cy + r * Math.sin(rad)).toFixed(2)}`;
  }).join(" ");
  return <polygon points={points} fill={color} />;
}

const square = (cx: number, cy: number, r: number, color: string) => (
  <rect x={cx - r} y={cy - r} width={r * 2} height={r * 2} rx={6} fill={color} />
);
const circle = (cx: number, cy: number, r: number, color: string) => <circle cx={cx} cy={cy} r={r} fill={color} />;
const triangle = (cx: number, cy: number, r: number, color: string) => regularPolygon(cx, cy, r, 3, color);
const diamond = (cx: number, cy: number, r: number, color: string) => regularPolygon(cx, cy, r, 4, color);
const pentagon = (cx: number, cy: number, r: number, color: string) => regularPolygon(cx, cy, r, 5, color);
const hexagon = (cx: number, cy: number, r: number, color: string) => regularPolygon(cx, cy, r, 6, color);

const FALLING_SHAPES: FallingShape[] = [
  { cx: 342, cy: 174, radius: 24, color: "#f4eee4", render: square },
  { cx: 612, cy: 160, radius: 26, color: "#5ecfe5", render: circle },
  { cx: 452, cy: 166, radius: 32, color: "#fdc24f", render: triangle },
  { cx: 706, cy: 168, radius: 28, color: "#fd622b", render: hexagon },
  { cx: 540, cy: 150, radius: 22, color: "#e8402f", render: diamond },
  { cx: 398, cy: 158, radius: 20, color: "#5ecfe5", render: hexagon },
  { cx: 662, cy: 172, radius: 25, color: "#fdc24f", render: pentagon },
  { cx: 496, cy: 176, radius: 23, color: "#f4eee4", render: hexagon },
  { cx: 312, cy: 150, radius: 22, color: "#fd622b", render: pentagon },
  { cx: 578, cy: 168, radius: 26, color: "#b8283a", render: hexagon },
];

function Tail({ cx, cy, radius, gradientId }: { cx: number; cy: number; radius: number; gradientId: string }) {
  const core = radius * 0.4;
  return (
    <>
      <polygon
        points={`${cx - radius},${cy} ${cx + radius},${cy} ${cx + 1.5},${cy - TAIL_LENGTH} ${cx - 1.5},${cy - TAIL_LENGTH}`}
        fill={`url(#${gradientId})`}
        opacity={0.45}
      />
      <polygon
        points={`${cx - core},${cy} ${cx + core},${cy} ${cx + 1},${cy - TAIL_LENGTH * 0.75} ${cx - 1},${cy - TAIL_LENGTH * 0.75}`}
        fill={`url(#${gradientId})`}
      />
    </>
  );
}

export function PolybucketAnimatedMark({
  className,
  priority = false,
}: {
  className?: string;
  priority?: boolean;
}) {
  const baseId = useId().replace(/:/g, "");
  const clipId = `bucket-mouth-${baseId}`;

  return (
    <div className={cn("relative inline-block leading-none", className)} aria-hidden>
      <img
        src="/brand/logo-mark-full.svg"
        alt=""
        width={VIEW_BOX.width}
        height={VIEW_BOX.height}
        decoding="async"
        loading={priority ? "eager" : "lazy"}
        className="block h-full w-auto"
      />
      <svg
        viewBox={`${VIEW_BOX.x} ${VIEW_BOX.y} ${VIEW_BOX.width} ${VIEW_BOX.height}`}
        className="pointer-events-none absolute inset-0 h-full w-full overflow-visible"
      >
        <defs>
          <clipPath id={clipId}>
            <polygon points={RIM_REGION} />
          </clipPath>
          {FALLING_SHAPES.map((shape, index) => (
            <linearGradient key={index} id={`bucket-tail-${baseId}-${index}`} x1="0" y1="1" x2="0" y2="0">
              <stop offset="0" stopColor={shape.color} stopOpacity={0.9} />
              <stop offset="1" stopColor={shape.color} stopOpacity={0} />
            </linearGradient>
          ))}
        </defs>
        <g clipPath={`url(#${clipId})`} className="bucket-contents">
          {FALLING_SHAPES.map((shape, index) => (
            <g key={index} className="bucket-shape" style={{ "--shape": index } as CSSProperties}>
              <Tail
                cx={shape.cx}
                cy={shape.cy}
                radius={shape.radius}
                gradientId={`bucket-tail-${baseId}-${index}`}
              />
              {shape.render(shape.cx, shape.cy, shape.radius, shape.color)}
            </g>
          ))}
        </g>
      </svg>
    </div>
  );
}
