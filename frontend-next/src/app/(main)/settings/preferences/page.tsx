"use client";

import { useEffect, useMemo, useState } from "react";
import { Globe2, Monitor, Moon, Palette, Printer, Sun } from "lucide-react";
import { toast } from "sonner";
import { useUserSettings } from "@/contexts/UserSettingsContext";
import type { UserSettingsData } from "@/lib/services/userSettingsService";
import {
  AdminField,
  AdminPageHeader,
  AdminSection,
  AdminSectionFooter,
  AdminTabs,
  AdminTabsContent,
  AdminTabsList,
  AdminTabsTrigger,
  AdminToggle,
} from "@/components/admin/kit";
import { BrowseLayoutSection } from "@/components/settings/browse-layout-section";
import { ToggleGroup, ToggleGroupItem } from "@/components/ui/glass/toggle-group";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
import { LayoutPreferencesSkeleton } from "@/components/ui/skeletons";
import { ApiClientFactory } from "@/lib/api/clientFactory";
import type { PrinterListItemDto } from "@/lib/api/client";
import { useTabParam } from "@/lib/hooks/use-tab-param";

const TABS = ["general", "layout"] as const;

const LANGUAGE_OPTIONS = [{ value: "en", label: "English" }];

const THEME_OPTIONS = [
  { value: "dark", label: "Dark", icon: Moon },
  { value: "light", label: "Light", icon: Sun },
  { value: "system", label: "System", icon: Monitor },
];

const MEASUREMENT_OPTIONS = [
  { value: "metric", label: "Metric (mm)" },
  { value: "imperial", label: "Imperial (in)" },
];

const TIME_ZONE_OPTIONS = [
  "UTC",
  "America/New_York",
  "America/Chicago",
  "America/Denver",
  "America/Los_Angeles",
  "Europe/London",
  "Europe/Paris",
  "Asia/Tokyo",
  "Australia/Sydney",
];

const NO_PRINTER = "none";

interface Preferences {
  language: string;
  theme: string;
  timeZone: string;
  measurementSystem: string;
  defaultPrinterId: string;
  autoRotateModels: boolean;
  dashboardViewType: string;
  cardSize: string;
  cardSpacing: string;
  gridColumns: number;
  hideCollectionsSidebarOnMobile: boolean;
}

type SectionId = "regional" | "display" | "printing" | "layout";

const SECTION_KEYS: Record<SectionId, (keyof Preferences)[]> = {
  regional: ["language", "timeZone", "measurementSystem"],
  display: ["theme", "autoRotateModels"],
  printing: ["defaultPrinterId"],
  layout: [
    "dashboardViewType",
    "cardSize",
    "cardSpacing",
    "gridColumns",
    "hideCollectionsSidebarOnMobile",
  ],
};

const SECTION_LABELS: Record<SectionId, string> = {
  regional: "Regional settings",
  display: "Display settings",
  printing: "Printing settings",
  layout: "Layout preferences",
};

function fromSettings(settings: UserSettingsData): Preferences {
  return {
    language: settings.language ?? "en",
    theme: settings.theme ?? "dark",
    timeZone: settings.timeZone ?? "UTC",
    measurementSystem: settings.measurementSystem ?? "metric",
    defaultPrinterId: settings.defaultPrinterId ?? "",
    autoRotateModels: settings.autoRotateModels ?? false,
    dashboardViewType: settings.dashboardViewType ?? "grid",
    cardSize: settings.cardSize ?? "medium",
    cardSpacing: settings.cardSpacing ?? "normal",
    gridColumns: settings.gridColumns ?? 4,
    hideCollectionsSidebarOnMobile: settings.hideCollectionsSidebarOnMobile ?? true,
  };
}

function pick(source: Preferences, keys: (keyof Preferences)[]): Partial<Preferences> {
  return Object.fromEntries(keys.map((key) => [key, source[key]])) as Partial<Preferences>;
}

export default function PreferencesPage() {
  const { settings, updateSettings } = useUserSettings();
  const [activeTab, setActiveTab] = useTabParam("general", TABS);
  const [printers, setPrinters] = useState<PrinterListItemDto[]>([]);
  const [local, setLocal] = useState<Preferences | null>(() =>
    settings ? fromSettings(settings) : null
  );
  const [savingSection, setSavingSection] = useState<SectionId | null>(null);

  const baseline = useMemo(
    () => (settings ? fromSettings(settings) : null),
    [settings]
  );

  useEffect(() => {
    if (baseline && !local) {
      setLocal(baseline);
    }
  }, [baseline, local]);

  useEffect(() => {
    let cancelled = false;
    (async () => {
      try {
        const response = await ApiClientFactory.getApiClient().getPrinters_GetPrinters();
        if (!cancelled) {
          setPrinters(response.printers ?? []);
        }
      } catch {
        if (!cancelled) setPrinters([]);
      }
    })();
    return () => {
      cancelled = true;
    };
  }, []);

  const timeZones = useMemo(() => {
    const deviceZone =
      typeof Intl !== "undefined"
        ? Intl.DateTimeFormat().resolvedOptions().timeZone
        : undefined;
    return Array.from(
      new Set([...TIME_ZONE_OPTIONS, local?.timeZone, deviceZone].filter(Boolean) as string[])
    );
  }, [local?.timeZone]);

  const header = (
    <AdminPageHeader
      eyebrow="Settings / Display"
      title="Preferences"
      description="Set your language, units, and theme, and choose how model lists look."
    />
  );

  if (!settings || !local || !baseline) {
    return (
      <div className="min-w-0">
        {header}
        <LayoutPreferencesSkeleton />
      </div>
    );
  }

  const update = (patch: Partial<Preferences>) =>
    setLocal((prev) => (prev ? { ...prev, ...patch } : prev));

  const isDirty = (section: SectionId) =>
    SECTION_KEYS[section].some((key) => local[key] !== baseline[key]);

  const cancel = (section: SectionId) =>
    update(pick(baseline, SECTION_KEYS[section]));

  const save = async (section: SectionId) => {
    setSavingSection(section);
    try {
      const success = await updateSettings(pick(local, SECTION_KEYS[section]));
      if (success) {
        toast.success(`${SECTION_LABELS[section]} saved`);
      } else {
        toast.error(`Could not save ${SECTION_LABELS[section].toLowerCase()}. Try again.`);
      }
    } catch {
      toast.error(`Could not save ${SECTION_LABELS[section].toLowerCase()}. Try again.`);
    } finally {
      setSavingSection(null);
    }
  };

  const footer = (section: SectionId) => (
    <AdminSectionFooter
      onSave={() => void save(section)}
      onCancel={() => cancel(section)}
      isSaving={savingSection === section}
      isDirty={isDirty(section)}
    />
  );

  return (
    <div className="min-w-0">
      {header}

      <AdminTabs value={activeTab} onValueChange={setActiveTab}>
        <AdminTabsList aria-label="Preference sections">
          <AdminTabsTrigger value="general">General</AdminTabsTrigger>
          <AdminTabsTrigger value="layout">Browse layout</AdminTabsTrigger>
        </AdminTabsList>

        <AdminTabsContent value="general">
          <AdminSection
            icon={Globe2}
            title="Regional"
            description="Language, time zone, and units."
          >
            <AdminField
              label="Language"
              description="More languages will be available later."
            >
              <Select
                value={local.language}
                onValueChange={(language) => update({ language })}
              >
                <SelectTrigger variant="glass" className="w-full text-white">
                  <SelectValue />
                </SelectTrigger>
                <SelectContent variant="glass">
                  {LANGUAGE_OPTIONS.map((opt) => (
                    <SelectItem key={opt.value} value={opt.value}>
                      {opt.label}
                    </SelectItem>
                  ))}
                </SelectContent>
              </Select>
            </AdminField>
            <AdminField
              label="Time zone"
              description="Used for the dates and times you see."
            >
              <Select
                value={local.timeZone}
                onValueChange={(timeZone) => update({ timeZone })}
              >
                <SelectTrigger variant="glass" className="w-full text-white">
                  <SelectValue />
                </SelectTrigger>
                <SelectContent variant="glass">
                  {timeZones.map((tz) => (
                    <SelectItem key={tz} value={tz}>
                      {tz.replace(/_/g, " ")}
                    </SelectItem>
                  ))}
                </SelectContent>
              </Select>
            </AdminField>
            <AdminField
              label="Measurement system"
              description="Used for model dimensions and build volumes."
            >
              <ToggleGroup
                type="single"
                aria-label="Measurement system"
                value={local.measurementSystem}
                onValueChange={(measurementSystem) =>
                  measurementSystem && update({ measurementSystem })
                }
              >
                {MEASUREMENT_OPTIONS.map((opt) => (
                  <ToggleGroupItem key={opt.value} value={opt.value}>
                    {opt.label}
                  </ToggleGroupItem>
                ))}
              </ToggleGroup>
            </AdminField>
            {footer("regional")}
          </AdminSection>

          <AdminSection
            icon={Palette}
            title="Display"
            description="Theme and 3D viewer behavior."
          >
            <AdminField
              label="Theme"
              description="Light or dark mode. Site colors come from the instance theme."
            >
              <ToggleGroup
                type="single"
                aria-label="Theme"
                value={local.theme}
                onValueChange={(theme) => theme && update({ theme })}
              >
                {THEME_OPTIONS.map(({ value, label, icon: Icon }) => (
                  <ToggleGroupItem key={value} value={value}>
                    <Icon aria-hidden />
                    {label}
                  </ToggleGroupItem>
                ))}
              </ToggleGroup>
            </AdminField>
            <AdminToggle
              label="Auto-rotate models"
              description="Spin models slowly when the 3D viewer opens."
              checked={local.autoRotateModels}
              onCheckedChange={(autoRotateModels) => update({ autoRotateModels })}
            />
            {footer("display")}
          </AdminSection>

          <AdminSection
            icon={Printer}
            title="Printing"
            description="Your usual printer, used to fill in print-related details."
          >
            <AdminField
              label="Default printer"
              description={
                printers.length === 0
                  ? "No printers are available on this instance yet."
                  : "Used to fill in printer fields for you."
              }
            >
              <Select
                value={local.defaultPrinterId || NO_PRINTER}
                onValueChange={(value) =>
                  update({ defaultPrinterId: value === NO_PRINTER ? "" : value })
                }
              >
                <SelectTrigger variant="glass" className="w-full text-white">
                  <SelectValue />
                </SelectTrigger>
                <SelectContent variant="glass">
                  <SelectItem value={NO_PRINTER}>None</SelectItem>
                  {printers.flatMap((printer) =>
                    printer.id
                      ? [
                          <SelectItem key={printer.id} value={printer.id}>
                            {printer.manufacturer} {printer.model}
                          </SelectItem>,
                        ]
                      : []
                  )}
                </SelectContent>
              </Select>
            </AdminField>
            {footer("printing")}
          </AdminSection>
        </AdminTabsContent>

        <AdminTabsContent value="layout">
          <BrowseLayoutSection
            values={local}
            onChange={update}
            onSave={() => void save("layout")}
            onCancel={() => cancel("layout")}
            isDirty={isDirty("layout")}
            isSaving={savingSection === "layout"}
          />
        </AdminTabsContent>
      </AdminTabs>
    </div>
  );
}
