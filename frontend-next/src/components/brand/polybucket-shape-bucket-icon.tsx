import { cn } from "@/lib/utils";

export function PolybucketShapeBucketIcon({ className }: { className?: string }) {
  return (
    <svg
      viewBox="0 0 48 48"
      fill="none"
      xmlns="http://www.w3.org/2000/svg"
      className={cn("polybucket-shape-icon", className)}
      aria-hidden
    >
      <path
        d="M8 38 L14 34 L28 37 L34 41 L8 38 Z"
        fill="#1E3340"
        fillOpacity={0.55}
      />
      <path d="M11 36 L19 14 L29 14 L37 36 Z" fill="#C84A28" />
      <path d="M19 14 L24 10 L29 14 L24 36 Z" fill="#E86B2C" />
      <path d="M11 36 L19 14 L24 36 Z" fill="#A83B22" />
      <path d="M24 36 L29 14 L37 36 Z" fill="#F08A3A" />
      <path d="M17 8 L22 12 L19 14 L14 10 Z" fill="#F5C45A" />
      <path d="M22 8 L27 12 L24 14 L19 10 Z" fill="#5EC4C9" />
      <circle cx="25.5" cy="7" r="2.25" fill="#F0E8DC" />
      <path d="M15 11 L18.5 5 L21 11 Z" fill="#9B3D6E" />
      <path
        d="M10 15 C 11 6, 37 6, 38 15"
        stroke="#F08A3A"
        strokeWidth={1.5}
        strokeLinecap="round"
        strokeOpacity={0.85}
      />
    </svg>
  );
}