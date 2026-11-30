"use client";

import { useState, useEffect, useCallback } from "react";
import { Check, Palette, Pipette, RotateCcw, SwatchBook as Swatches } from "lucide-react";
import {
  AdminColorInput,
  AdminEmptyState,
  AdminNotice,
  AdminPageHeader,
  AdminSection,
  AdminSectionFooter,
  AdminSubheading,
  StatusPill,
} from "@/components/admin/kit";
import { cn } from "@/lib/utils";
import { Button } from "@/components/primitives/button";
import {
  getPresetThemes,
  activatePresetTheme,
  getThemeConfiguration,
  updateThemeConfiguration,
  resetThemeToDefault,
} from "@/lib/services/adminService";
import { FontAwesomeSettingsSection } from "@/components/admin/fontawesome-settings-section";
import type { ThemeDto } from "@/lib/api/client";
import { useAdminQuery } from "@/lib/hooks/use-admin-query";
import { useAdminMutation } from "@/lib/hooks/use-admin-mutation";
import {
  applySiteThemeColors,
  extensibleConfigToSiteTheme,
  siteThemeToExtensibleConfig,
  themeColorsFromDto,
} from "@/lib/theme/apply-site-theme";
import { ThemeTabSkeleton } from "@/components/ui/skeletons";

const COLOR_CONFIG_LABELS: Record<string, string> = {
  primaryColor: "Primary",
  primaryLightColor: "Primary light",
  primaryDarkColor: "Primary dark",
  secondaryColor: "Secondary",
  secondaryLightColor: "Secondary light",
  secondaryDarkColor: "Secondary dark",
  accentColor: "Accent",
  accentLightColor: "Accent light",
  accentDarkColor: "Accent dark",
  backgroundPrimaryColor: "Background primary",
  backgroundSecondaryColor: "Background secondary",
  backgroundTertiaryColor: "Background tertiary",
};

const COLOR_GROUPS = [
  { label: "Primary", prefix: "primary" },
  { label: "Secondary", prefix: "secondary" },
  { label: "Accent", prefix: "accent" },
  { label: "Background", prefix: "background" },
];

export function ThemeTab() {
  const {
    data: themeListResponse,
    isLoading: loadingThemes,
    error: themesError,
    refetch: refetchThemes,
  } = useAdminQuery(getPresetThemes);

  const { data: config, refetch: refetchConfig } = useAdminQuery(
    getThemeConfiguration
  );

  const themeList = themeListResponse?.themes ?? [];
  const activeTheme = themeListResponse?.activeTheme ?? null;

  const setThemeMutation = useAdminMutation(
    async (theme: ThemeDto) => {
      if (theme.id === undefined) {
        throw new Error("Theme ID is missing");
      }
      await activatePresetTheme(theme.id);
      const siteColors = themeColorsFromDto(theme.colors);
      if (siteColors) {
        applySiteThemeColors(siteColors);
      }
    },
    {
      onSuccess: () => {
        refetchThemes();
        refetchConfig();
      },
      successMessage: "Theme applied",
    }
  );

  const updateConfigMutation = useAdminMutation(
    (c: Record<string, unknown>) => updateThemeConfiguration(c),
    {
      onSuccess: () => {
        refetchConfig();
      },
      successMessage: "Theme configuration updated",
    }
  );

  const resetMutation = useAdminMutation(
    async () => {
      await resetThemeToDefault();
      const defaultTheme =
        themeList.find((t) => t.isDefault) ?? themeList[0] ?? null;
      if (defaultTheme?.id !== undefined) {
        await activatePresetTheme(defaultTheme.id);
        const siteColors = themeColorsFromDto(defaultTheme.colors);
        if (siteColors) {
          applySiteThemeColors(siteColors);
        }
      }
    },
    {
      onSuccess: () => {
        refetchThemes();
        refetchConfig();
      },
      successMessage: "Theme reset to defaults",
    }
  );

  const [localConfig, setLocalConfig] = useState<Record<string, string>>({});

  useEffect(() => {
    const fromExtensible = config && typeof config === "object"
      ? extensibleConfigToSiteTheme(config)
      : null;
    if (fromExtensible) {
      setLocalConfig(siteThemeToExtensibleConfig(fromExtensible));
      return;
    }
    const fromActive = themeColorsFromDto(activeTheme?.colors);
    if (fromActive) {
      setLocalConfig(siteThemeToExtensibleConfig(fromActive));
    }
  }, [config, activeTheme]);

  const handleColorChange = useCallback((key: string, hex: string) => {
    setLocalConfig((p) => {
      const next = { ...p, [key]: hex };
      const site = extensibleConfigToSiteTheme(next);
      if (site) {
        applySiteThemeColors(site);
      }
      return next;
    });
  }, []);

  const handleSaveColors = useCallback(() => {
    updateConfigMutation.mutate(localConfig as Record<string, unknown>);
  }, [localConfig, updateConfigMutation]);

  if (loadingThemes) {
    return <ThemeTabSkeleton />;
  }

  const currentName = activeTheme?.name ?? "Default";
  const colorEntries = Object.entries(localConfig).filter(([k]) =>
    k.toLowerCase().includes("color")
  );
  const colorGroups = COLOR_GROUPS.map((group) => ({
    ...group,
    entries: colorEntries.filter(([k]) => k.toLowerCase().startsWith(group.prefix)),
  }));
  const groupedKeys = new Set(colorGroups.flatMap((g) => g.entries.map(([k]) => k)));
  const otherEntries = colorEntries.filter(([k]) => !groupedKeys.has(k));

  const renderColor = (key: string, value: string) => {
    const hex = value.startsWith("#") ? value : `#${value}`;
    const label = COLOR_CONFIG_LABELS[key] ?? key;
    return (
      <div key={key} className="space-y-1.5">
        <span className="block text-[13px] text-white/65">{label}</span>
        <AdminColorInput
          value={hex}
          label={label}
          onChange={(next) => handleColorChange(key, next)}
        />
      </div>
    );
  };

  return (
    <div className="min-w-0 space-y-6">
      <AdminPageHeader
        eyebrow="Admin / Appearance"
        title="Theme"
        description="Pick a preset or tune individual colors. Changes preview live across the site."
      />

      {themesError && <AdminNotice tone="danger">{themesError}</AdminNotice>}

      <AdminSection
        icon={Palette}
        title="Active Theme"
        description="Current theme and reset options"
        actions={
          <Button
            variant="outline"
            size="sm"
            onClick={() => resetMutation.mutate(undefined)}
            disabled={resetMutation.isLoading}
          >
            <RotateCcw className="size-4" />
            {resetMutation.isLoading ? "Resetting..." : "Reset theme configuration"}
          </Button>
        }
      >
        <div className="pt-4">
          <div className="flex flex-wrap items-baseline justify-between gap-x-4">
            <p className="text-lg font-semibold text-white">{currentName}</p>
            <p className="text-sm text-white/55">
              {activeTheme?.description ?? "Site appearance"}
            </p>
          </div>
          {colorEntries.length > 0 && (
            <div
              className="mt-4 flex h-10 overflow-hidden rounded-lg ring-1 ring-inset ring-white/15"
              role="img"
              aria-label="Current palette"
            >
              {colorEntries.map(([key, value]) => (
                <span
                  key={key}
                  className="flex-1"
                  style={{ backgroundColor: value.startsWith("#") ? value : `#${value}` }}
                  title={COLOR_CONFIG_LABELS[key] ?? key}
                />
              ))}
            </div>
          )}
        </div>
      </AdminSection>

      <AdminSection
        icon={Swatches}
        title="Preset Themes"
        description="Select a theme to apply"
      >
        <div className="grid grid-cols-1 gap-3 pt-4 sm:grid-cols-2 lg:grid-cols-3">
          {themeList.map((t) => {
            const isActive = t.isActive ?? activeTheme?.id === t.id;
            return (
              <button
                key={t.id ?? t.name ?? "unknown"}
                type="button"
                onClick={() => setThemeMutation.mutate(t)}
                disabled={setThemeMutation.isLoading || t.id === undefined}
                aria-pressed={isActive}
                className={cn(
                  "group overflow-hidden rounded-xl border text-left transition-colors focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-primary disabled:opacity-60",
                  isActive
                    ? "border-primary/60 bg-white/[0.07]"
                    : "border-white/10 bg-white/[0.03] hover:border-white/25 hover:bg-white/[0.06]"
                )}
              >
                <div className="flex h-12" aria-hidden>
                  <span
                    className="flex-[2]"
                    style={{ backgroundColor: t.colors?.primary ?? "#6366f1" }}
                  />
                  <span
                    className="flex-1"
                    style={{ backgroundColor: t.colors?.secondary ?? "#8b5cf6" }}
                  />
                  <span
                    className="flex-1"
                    style={{ backgroundColor: t.colors?.accent ?? "#06b6d4" }}
                  />
                </div>
                <div className="space-y-1 p-4">
                  <div className="flex items-center justify-between gap-2">
                    <span className="truncate font-medium text-white">{t.name}</span>
                    {isActive && (
                      <StatusPill tone="accent" icon={Check}>
                        Active
                      </StatusPill>
                    )}
                  </div>
                  {t.description && (
                    <p className="line-clamp-2 text-xs text-white/55">
                      {t.description}
                    </p>
                  )}
                </div>
              </button>
            );
          })}
        </div>
        {themeList.length === 0 && (
          <AdminEmptyState
            icon={Swatches}
            title="No themes available"
            description="Preset themes appear here once the API returns them."
          />
        )}
      </AdminSection>

      <AdminSection
        icon={Pipette}
        title="Custom Colors"
        description="Override theme colors (live preview)"
      >
        {colorEntries.length === 0 ? (
          <p className="pt-4 text-sm text-white/60">
            Select a preset theme to customize colors.
          </p>
        ) : (
          <>
            {[...colorGroups, { label: "Other", prefix: "", entries: otherEntries }]
              .filter((g) => g.entries.length > 0)
              .map((g) => (
                <div key={g.label}>
                  <AdminSubheading>{g.label}</AdminSubheading>
                  <div className="grid gap-4 py-4 sm:grid-cols-2 lg:grid-cols-3">
                    {g.entries.map(([key, value]) => renderColor(key, value))}
                  </div>
                </div>
              ))}
            <AdminSectionFooter className="mt-0">
              <Button
                variant="default"
                size="sm"
                onClick={handleSaveColors}
                disabled={updateConfigMutation.isLoading}
              >
                {updateConfigMutation.isLoading ? "Saving..." : "Save Colors"}
              </Button>
            </AdminSectionFooter>
          </>
        )}
      </AdminSection>

      <FontAwesomeSettingsSection />
    </div>
  );
}
