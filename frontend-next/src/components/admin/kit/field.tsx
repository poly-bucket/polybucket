"use client";

import * as React from "react";
import { Input } from "@/components/primitives/input";
import { Switch } from "@/components/primitives/switch";
import { Textarea } from "@/components/ui/glass/textarea";
import { Select, SelectTrigger } from "@/components/ui/select";
import { cn } from "@/lib/utils";

function withControlId(
  children: React.ReactNode,
  id: string,
  describedBy?: string
): React.ReactNode {
  if (!React.isValidElement(children)) return children;
  const element = children as React.ReactElement<Record<string, unknown>>;
  if (element.type === Select) {
    return React.cloneElement(
      element,
      undefined,
      React.Children.map(element.props.children as React.ReactNode, (child) =>
        React.isValidElement(child) && child.type === SelectTrigger
          ? React.cloneElement(child as React.ReactElement<Record<string, unknown>>, {
              id,
              ...(describedBy ? { "aria-describedby": describedBy } : {}),
            })
          : child
      )
    );
  }
  if (element.type !== Input && element.type !== Textarea) return children;
  if (element.props.id) return children;
  return React.cloneElement(element, {
    id,
    ...(describedBy && !element.props["aria-describedby"]
      ? { "aria-describedby": describedBy }
      : {}),
  });
}

interface AdminFieldProps {
  label: string;
  description?: React.ReactNode;
  error?: string;
  optional?: boolean;
  layout?: "split" | "stacked";
  children?: React.ReactNode;
  className?: string;
  controlClassName?: string;
}

export function AdminField({
  label,
  description,
  error,
  optional = false,
  layout = "split",
  children,
  className,
  controlClassName,
}: AdminFieldProps) {
  const id = React.useId();
  const descriptionId = description ? `${id}-description` : undefined;

  return (
    <div
      className={cn(
        "grid gap-x-10 gap-y-2 border-b border-white/[0.07] py-4 last:border-b-0",
        layout === "split" && "md:grid-cols-[minmax(0,1fr)_minmax(0,24rem)]",
        className
      )}
    >
      <div className="min-w-0">
        <label htmlFor={id} className="text-sm font-medium text-white">
          {label}
          {optional && (
            <span className="ml-1.5 text-xs font-normal text-white/40">
              Optional
            </span>
          )}
        </label>
        {description && (
          <p
            id={descriptionId}
            className="mt-0.5 text-pretty text-[13px] leading-relaxed text-white/55"
          >
            {description}
          </p>
        )}
      </div>
      <div className={cn("min-w-0", controlClassName)}>
        {withControlId(children, id, descriptionId)}
        {error && (
          <p role="alert" className="mt-1.5 text-xs text-red-300">
            {error}
          </p>
        )}
      </div>
    </div>
  );
}

interface AdminToggleProps {
  label: string;
  description?: React.ReactNode;
  checked: boolean;
  onCheckedChange: (checked: boolean) => void;
  disabled?: boolean;
  badge?: React.ReactNode;
  className?: string;
}

export function AdminToggle({
  label,
  description,
  checked,
  onCheckedChange,
  disabled = false,
  badge,
  className,
}: AdminToggleProps) {
  const id = React.useId();
  const descriptionId = description ? `${id}-description` : undefined;

  return (
    <div
      className={cn(
        "flex items-start justify-between gap-6 border-b border-white/[0.07] py-4 last:border-b-0",
        disabled && "opacity-70",
        className
      )}
    >
      <div className="min-w-0 flex-1">
        <div className="flex flex-wrap items-center gap-2">
          <label
            htmlFor={id}
            className={cn(
              "text-sm font-medium text-white",
              !disabled && "cursor-pointer"
            )}
          >
            {label}
          </label>
          {badge}
        </div>
        {description && (
          <p
            id={descriptionId}
            className="mt-0.5 text-pretty text-[13px] leading-relaxed text-white/55"
          >
            {description}
          </p>
        )}
      </div>
      <Switch
        id={id}
        checked={checked}
        onCheckedChange={onCheckedChange}
        disabled={disabled}
        aria-describedby={descriptionId}
        className="mt-0.5 data-[state=checked]:bg-primary"
      />
    </div>
  );
}

interface AdminFormFieldProps {
  label: string;
  hint?: React.ReactNode;
  error?: string;
  optional?: boolean;
  children: React.ReactNode;
  className?: string;
}

export function AdminFormField({
  label,
  hint,
  error,
  optional = false,
  children,
  className,
}: AdminFormFieldProps) {
  const id = React.useId();
  const hintId = hint ? `${id}-hint` : undefined;

  return (
    <div className={cn("space-y-1.5", className)}>
      <label htmlFor={id} className="block text-sm font-medium text-white">
        {label}
        {optional && (
          <span className="ml-1.5 text-xs font-normal text-white/40">
            Optional
          </span>
        )}
      </label>
      {withControlId(children, id, hintId)}
      {hint && !error && (
        <p id={hintId} className="text-pretty text-xs text-white/50">
          {hint}
        </p>
      )}
      {error && (
        <p role="alert" className="text-xs text-red-300">
          {error}
        </p>
      )}
    </div>
  );
}

interface AdminColorInputProps {
  value: string;
  onChange: (value: string) => void;
  fallback?: string;
  id?: string;
  label?: string;
  className?: string;
}

function normalizeHex(value: string, fallback: string): string {
  const trimmed = value.trim();
  if (/^#[0-9a-fA-F]{6}$/.test(trimmed)) return trimmed;
  if (/^#[0-9a-fA-F]{3}$/.test(trimmed)) {
    return `#${trimmed[1]}${trimmed[1]}${trimmed[2]}${trimmed[2]}${trimmed[3]}${trimmed[3]}`;
  }
  return fallback;
}

export function AdminColorInput({
  value,
  onChange,
  fallback = "#6366f1",
  id,
  label,
  className,
}: AdminColorInputProps) {
  return (
    <div className={cn("flex items-center gap-2", className)}>
      <input
        type="color"
        aria-label={label ? `Pick ${label} color` : "Pick a color"}
        value={normalizeHex(value, fallback)}
        onChange={(e) => onChange(e.target.value)}
        className="size-9 shrink-0 cursor-pointer rounded-md border border-white/20 bg-transparent p-0.5"
      />
      <Input
        id={id}
        variant="glass"
        aria-label={label ? `${label} hex value` : undefined}
        value={value}
        onChange={(e) => onChange(e.target.value)}
        placeholder={fallback}
        spellCheck={false}
        className="font-mono text-sm text-white"
      />
    </div>
  );
}
