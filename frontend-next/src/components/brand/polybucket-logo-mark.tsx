import { cn } from "@/lib/utils";

export type PolybucketLogoVariant = "full" | "mark";

const SOURCES: Record<PolybucketLogoVariant, { src: string; width: number; height: number }> = {
  full: { src: "/brand/logo-mark-full.svg", width: 880, height: 980 },
  mark: { src: "/brand/logo-mark.svg", width: 720, height: 750 },
};

export function PolybucketLogoMark({
  className,
  variant = "full",
  priority = false,
}: {
  className?: string;
  variant?: PolybucketLogoVariant;
  priority?: boolean;
}) {
  const { src, width, height } = SOURCES[variant];

  return (
    <img
      src={src}
      alt=""
      width={width}
      height={height}
      decoding="async"
      loading={priority ? "eager" : "lazy"}
      className={cn("h-auto w-auto max-w-full object-contain", className)}
    />
  );
}