"use client";

import * as React from "react";
import type { LucideIcon } from "lucide-react";
import { RadioGroup, RadioGroupItem } from "@/components/ui/glass/radio-group";
import { cn } from "@/lib/utils";

export interface ChoiceCardOption<T extends string> {
  value: T;
  label: string;
  description?: string;
  icon?: LucideIcon;
}

interface ChoiceCardsProps<T extends string> {
  label: string;
  value: T;
  options: ChoiceCardOption<T>[];
  onValueChange: (value: T) => void;
  disabled?: boolean;
  className?: string;
}

export function ChoiceCards<T extends string>({
  label,
  value,
  options,
  onValueChange,
  disabled = false,
  className,
}: ChoiceCardsProps<T>) {
  const id = React.useId();

  return (
    <RadioGroup
      aria-label={label}
      value={value}
      onValueChange={(next) => onValueChange(next as T)}
      disabled={disabled}
      className={cn("grid gap-2.5 sm:grid-cols-2", className)}
    >
      {options.map((option) => {
        const Icon = option.icon;
        const itemId = `${id}-${option.value}`;
        const selected = option.value === value;
        return (
          <label
            key={option.value}
            htmlFor={itemId}
            className={cn(
              "flex cursor-pointer items-start gap-3 rounded-lg border px-3.5 py-3 transition-colors",
              selected
                ? "border-primary/60 bg-primary/10"
                : "border-white/10 bg-white/[0.03] hover:border-white/25 hover:bg-white/[0.05]",
              disabled && "cursor-not-allowed opacity-60"
            )}
          >
            <RadioGroupItem id={itemId} value={option.value} className="mt-0.5" />
            <span className="min-w-0 flex-1">
              <span className="flex items-center gap-2 text-sm font-medium text-white">
                {Icon && <Icon className="size-4 text-white/70" aria-hidden />}
                {option.label}
              </span>
              {option.description && (
                <span className="mt-0.5 block text-pretty text-[13px] leading-snug text-white/55">
                  {option.description}
                </span>
              )}
            </span>
          </label>
        );
      })}
    </RadioGroup>
  );
}
