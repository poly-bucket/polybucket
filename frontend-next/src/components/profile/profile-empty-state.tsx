import type { LucideIcon } from "lucide-react";
import type { ReactNode } from "react";

interface ProfileEmptyStateProps {
  icon: LucideIcon;
  title: string;
  description?: string;
  action?: ReactNode;
  tone?: "default" | "error";
}

export function ProfileEmptyState({
  icon: Icon,
  title,
  description,
  action,
  tone = "default",
}: ProfileEmptyStateProps) {
  return (
    <div className="flex flex-col items-center rounded-xl border border-dashed border-white/15 bg-white/[0.03] px-6 py-12 text-center">
      <Icon
        className={tone === "error" ? "mb-3 h-7 w-7 text-red-300/80" : "mb-3 h-7 w-7 text-white/30"}
        aria-hidden="true"
      />
      <p className={tone === "error" ? "text-sm font-medium text-red-300" : "text-sm font-medium text-white"}>
        {title}
      </p>
      {description ? (
        <p className="mt-1 max-w-sm text-pretty text-sm text-white/60">{description}</p>
      ) : null}
      {action ? <div className="mt-4">{action}</div> : null}
    </div>
  );
}
