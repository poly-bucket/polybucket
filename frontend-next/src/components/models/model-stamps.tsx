import { cn } from "@/lib/utils";
import type { ModelWithReactions } from "@/lib/types/modelReactions";
import { getModelStamps } from "@/components/models/model-card-meta";

export function ModelStamps({
  model,
  className,
}: {
  model: ModelWithReactions;
  className?: string;
}) {
  const stamps = getModelStamps(model);
  if (stamps.length === 0) return null;

  return (
    <div className={cn("flex flex-wrap gap-1", className)}>
      {stamps.map((stamp) => (
        <span
          key={stamp.key}
          title={stamp.title}
          aria-label={stamp.title}
          className={cn(
            "rounded-[3px] px-1.5 py-[3px] text-[10px] font-semibold uppercase leading-none tracking-[0.16em]",
            "shadow-[inset_0_1px_0_rgba(255,255,255,0.28)] ring-1 ring-inset backdrop-blur-md",
            stamp.tone
          )}
        >
          {stamp.label}
        </span>
      ))}
    </div>
  );
}
