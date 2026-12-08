"use client";

import { LayoutGrid, List } from "lucide-react";
import { ToggleGroup, ToggleGroupItem } from "@/components/ui/glass/toggle-group";
import { ChoiceCards, type ChoiceCardOption } from "@/components/settings/choice-cards";
import {
  AdminField,
  AdminSection,
  AdminSectionFooter,
  AdminToggle,
} from "@/components/admin/kit";
import { cn } from "@/lib/utils";

export interface BrowseLayoutValues {
  dashboardViewType: string;
  cardSize: string;
  cardSpacing: string;
  gridColumns: number;
  hideCollectionsSidebarOnMobile: boolean;
}

const VIEW_TYPE_OPTIONS: ChoiceCardOption<string>[] = [
  { value: "grid", label: "Grid", icon: LayoutGrid, description: "Large thumbnails in a card grid." },
  { value: "list", label: "List", icon: List, description: "Compact rows with more detail per model." },
];

const SIZE_OPTIONS = [
  { value: "small", label: "Small" },
  { value: "medium", label: "Medium" },
  { value: "large", label: "Large" },
];

const SPACING_OPTIONS = [
  { value: "compact", label: "Compact" },
  { value: "normal", label: "Normal" },
  { value: "spacious", label: "Spacious" },
];

const COLUMN_OPTIONS = [2, 3, 4, 5, 6];

const PREVIEW_GAP: Record<string, string> = {
  compact: "gap-1",
  normal: "gap-2",
  spacious: "gap-3.5",
};

const PREVIEW_PAD: Record<string, string> = {
  small: "p-1",
  medium: "p-1.5",
  large: "p-2",
};

const PREVIEW_ROW_HEIGHT: Record<string, string> = {
  small: "h-6",
  medium: "h-8",
  large: "h-11",
};

function labelFor(options: { value: string; label: string }[], value: string) {
  return options.find((o) => o.value === value)?.label ?? value;
}

function LayoutPreview({ values }: { values: BrowseLayoutValues }) {
  const isList = values.dashboardViewType === "list";
  const gap = PREVIEW_GAP[values.cardSpacing] ?? PREVIEW_GAP.normal;
  const summary = isList
    ? `List, ${labelFor(SIZE_OPTIONS, values.cardSize).toLowerCase()} rows, ${labelFor(SPACING_OPTIONS, values.cardSpacing).toLowerCase()} spacing`
    : `${values.gridColumns} columns, ${labelFor(SIZE_OPTIONS, values.cardSize).toLowerCase()} cards, ${labelFor(SPACING_OPTIONS, values.cardSpacing).toLowerCase()} spacing`;

  return (
    <figure className="space-y-2">
      <div
        className="admin-plate relative overflow-hidden rounded-lg border border-white/10 bg-black/20 p-3"
        aria-hidden
      >
        <div className="admin-plate-grid" />
        {isList ? (
          <div className={cn("relative flex flex-col", gap)}>
            {Array.from({ length: 5 }).map((_, i) => (
              <div
                key={i}
                className={cn(
                  "flex items-center gap-2 rounded-md bg-white/[0.07] px-1.5 ring-1 ring-inset ring-white/10 transition-all duration-300",
                  PREVIEW_ROW_HEIGHT[values.cardSize] ?? PREVIEW_ROW_HEIGHT.medium
                )}
              >
                <span className="aspect-square h-[70%] rounded-sm bg-primary/35" />
                <span className="h-1.5 w-1/3 rounded-full bg-white/25" />
                <span className="ml-auto h-1.5 w-1/6 rounded-full bg-white/15" />
              </div>
            ))}
          </div>
        ) : (
          <div
            className={cn("relative grid transition-all duration-300", gap)}
            style={{ gridTemplateColumns: `repeat(${values.gridColumns}, minmax(0, 1fr))` }}
          >
            {Array.from({ length: values.gridColumns * 2 }).map((_, i) => (
              <div
                key={i}
                className={cn(
                  "rounded-md bg-white/[0.07] ring-1 ring-inset ring-white/10 transition-all duration-300",
                  PREVIEW_PAD[values.cardSize] ?? PREVIEW_PAD.medium
                )}
              >
                <span className="block aspect-square rounded-sm bg-primary/35" />
                <span className="mt-1 block h-1 w-3/4 rounded-full bg-white/25" />
                {values.cardSize !== "small" && (
                  <span className="mt-1 block h-1 w-1/2 rounded-full bg-white/15" />
                )}
              </div>
            ))}
          </div>
        )}
      </div>
      <figcaption className="font-mono text-[11px] uppercase tracking-[0.12em] text-white/45">
        Preview: {summary}
      </figcaption>
    </figure>
  );
}

interface BrowseLayoutSectionProps {
  values: BrowseLayoutValues;
  onChange: (patch: Partial<BrowseLayoutValues>) => void;
  onSave: () => void;
  onCancel: () => void;
  isDirty: boolean;
  isSaving: boolean;
}

export function BrowseLayoutSection({
  values,
  onChange,
  onSave,
  onCancel,
  isDirty,
  isSaving,
}: BrowseLayoutSectionProps) {
  const isList = values.dashboardViewType === "list";

  return (
    <AdminSection
      icon={LayoutGrid}
      title="Model browse layout"
      description="How models appear on the dashboard, in search, in My Models, on profiles, and in collections."
    >
      <div className="grid gap-x-8 lg:grid-cols-[minmax(0,1fr)_18rem]">
        <div className="min-w-0">
          <AdminField label="View type" layout="stacked">
            <ChoiceCards
              label="View type"
              value={values.dashboardViewType}
              options={VIEW_TYPE_OPTIONS}
              onValueChange={(dashboardViewType) => onChange({ dashboardViewType })}
            />
          </AdminField>
          <AdminField
            label={isList ? "Row density" : "Card size"}
            description={isList ? "How tall each row is." : "How much detail each card shows."}
          >
            <ToggleGroup
              type="single"
              aria-label={isList ? "Row density" : "Card size"}
              value={values.cardSize}
              onValueChange={(cardSize) => cardSize && onChange({ cardSize })}
            >
              {SIZE_OPTIONS.map((opt) => (
                <ToggleGroupItem key={opt.value} value={opt.value}>
                  {opt.label}
                </ToggleGroupItem>
              ))}
            </ToggleGroup>
          </AdminField>
          <AdminField label="Spacing" description="The space between items.">
            <ToggleGroup
              type="single"
              aria-label="Spacing"
              value={values.cardSpacing}
              onValueChange={(cardSpacing) => cardSpacing && onChange({ cardSpacing })}
            >
              {SPACING_OPTIONS.map((opt) => (
                <ToggleGroupItem key={opt.value} value={opt.value}>
                  {opt.label}
                </ToggleGroupItem>
              ))}
            </ToggleGroup>
          </AdminField>
          {!isList && (
            <AdminField
              label="Grid columns"
              description="Used on large screens. Smaller screens show fewer columns."
            >
              <ToggleGroup
                type="single"
                aria-label="Grid columns"
                value={String(values.gridColumns)}
                onValueChange={(next) => next && onChange({ gridColumns: Number(next) })}
              >
                {COLUMN_OPTIONS.map((n) => (
                  <ToggleGroupItem
                    key={n}
                    value={String(n)}
                    aria-label={`${n} columns`}
                    className="w-9 px-0 font-mono tabular-nums"
                  >
                    {n}
                  </ToggleGroupItem>
                ))}
              </ToggleGroup>
            </AdminField>
          )}
          <AdminToggle
            label="Hide favorites on mobile"
            description="Hide the favorites bar on small screens. The dashboard and collection pages then use the full width."
            checked={values.hideCollectionsSidebarOnMobile}
            onCheckedChange={(hideCollectionsSidebarOnMobile) =>
              onChange({ hideCollectionsSidebarOnMobile })
            }
          />
        </div>
        <div className="min-w-0 py-4 lg:sticky lg:top-6 lg:self-start">
          <LayoutPreview values={values} />
        </div>
      </div>

      <AdminSectionFooter
        onSave={onSave}
        onCancel={onCancel}
        isSaving={isSaving}
        isDirty={isDirty}
        saveLabel="Save layout"
      />
    </AdminSection>
  );
}
