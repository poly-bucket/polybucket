import { cn } from "@/lib/utils";

const LAYER_COUNT = 7;
const BOTTOM_Y = 43;
const LAYER_PITCH = 4.2;
const BOTTOM_HALF_WIDTH = 9;
const TOP_HALF_WIDTH = 18;

const layers = Array.from({ length: LAYER_COUNT }, (_, index) => {
  const progress = index / (LAYER_COUNT - 1);
  const halfWidth = BOTTOM_HALF_WIDTH + (TOP_HALF_WIDTH - BOTTOM_HALF_WIDTH) * progress;
  return {
    index,
    y: BOTTOM_Y - index * LAYER_PITCH,
    x1: 24 - halfWidth,
    x2: 24 + halfWidth,
  };
});

export function PrintLayersMark({ className }: { className?: string }) {
  return (
    <svg
      viewBox="0 0 48 48"
      fill="none"
      strokeLinecap="round"
      className={cn("print-mark", className)}
      aria-hidden
    >
      <path
        d="M8 14.5 C 10 1.5, 38 1.5, 40 14.5"
        className="print-mark-handle"
        stroke="currentColor"
        strokeOpacity={0.5}
        strokeWidth={1.75}
        style={{ "--layer": LAYER_COUNT } as React.CSSProperties}
      />
      {layers.map((layer) => (
        <line
          key={layer.index}
          x1={layer.x1}
          x2={layer.x2}
          y1={layer.y}
          y2={layer.y}
          className="print-layer"
          data-pass={layer.index % 2 === 0 ? "forward" : "reverse"}
          stroke={layer.index === LAYER_COUNT - 1 ? "var(--primary)" : "currentColor"}
          strokeOpacity={layer.index === LAYER_COUNT - 1 ? 1 : 0.5 + layer.index * 0.07}
          strokeWidth={2.75}
          style={{ "--layer": layer.index } as React.CSSProperties}
        />
      ))}
    </svg>
  );
}
