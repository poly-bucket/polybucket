"use client";

import { useState, useEffect, useCallback } from "react";
import { Boxes, FileUp } from "lucide-react";
import {
  AdminField,
  AdminNotice,
  AdminPageHeader,
  AdminSection,
  AdminSectionFooter,
  AdminSubheading,
  AdminTabs,
  AdminTabsContent,
  AdminTabsList,
  AdminTabsTrigger,
  AdminToggle,
} from "@/components/admin/kit";
import { useTabParam } from "@/lib/hooks/use-tab-param";
import { Input } from "@/components/primitives/input";
import {
  getModelConfigurationSettings,
  updateModelConfigurationSettings,
  getSiteModelSettings,
  updateSiteModelSettings,
  getSiteSettings,
} from "@/lib/services/adminService";
import type {
  ModelConfigurationSettingsData,
  SiteModelSettingsData,
} from "@/lib/api/client";
import {
  UpdateModelConfigurationSettingsCommand,
  UpdateSiteModelSettingsCommand,
} from "@/lib/api/client";
import { CategoriesSection } from "./categories-section";
import { FileTypesSection } from "./file-types-section";
import { SettingsSectionsSkeleton } from "@/components/ui/skeletons";
import { ModerationActionsSection } from "./moderation-actions-section";
import { ModelConfigurationAdvancedSection } from "./model-configuration-advanced-section";
import { BulkOperationsTab } from "./bulk-operations-tab";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
import { toast } from "sonner";
import Link from "next/link";
import { AllowedFileTypesTable } from "./allowed-file-types-table";

function formatBytes(bytes: number): string {
  if (!Number.isFinite(bytes) || bytes <= 0) return "0 B";
  const units = ["B", "KB", "MB", "GB", "TB"];
  const exponent = Math.min(
    Math.floor(Math.log(bytes) / Math.log(1024)),
    units.length - 1
  );
  const value = bytes / Math.pow(1024, exponent);
  return `${value >= 10 || exponent === 0 ? Math.round(value) : value.toFixed(1)} ${units[exponent]}`;
}

function ConfigurationTab() {
  const [modelConfig, setModelConfig] =
    useState<ModelConfigurationSettingsData | null>(null);
  const [siteSettings, setSiteSettings] =
    useState<SiteModelSettingsData | null>(null);
  const [loading, setLoading] = useState(true);
  const [savingConfig, setSavingConfig] = useState(false);
  const [savingSite, setSavingSite] = useState(false);
  const [configDirty, setConfigDirty] = useState(false);
  const [siteDirty, setSiteDirty] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [showAdvancedOptions, setShowAdvancedOptions] = useState(false);

  const fetchData = useCallback(async () => {
    try {
      setLoading(true);
      setError(null);
      const [configRes, siteRes, site] = await Promise.all([
        getModelConfigurationSettings(),
        getSiteModelSettings(),
        getSiteSettings().catch(() => null),
      ]);
      setModelConfig(configRes.settings ?? null);
      setSiteSettings(siteRes.settings ?? null);
      setShowAdvancedOptions(site?.showAdvancedOptions ?? false);
    } catch {
      setError("Failed to load settings");
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    fetchData();
  }, [fetchData]);

  const handleConfigChange = (updates: Partial<ModelConfigurationSettingsData>) => {
    setModelConfig((prev) =>
      prev ? ({ ...prev, ...updates } as ModelConfigurationSettingsData) : null
    );
    setConfigDirty(true);
  };

  const handleSiteChange = (updates: Partial<SiteModelSettingsData>) => {
    setSiteSettings((prev) =>
      prev ? ({ ...prev, ...updates } as SiteModelSettingsData) : null
    );
    setSiteDirty(true);
  };

  const saveModelConfig = async () => {
    if (!modelConfig) return;
    setSavingConfig(true);
    try {
      const cmd = new UpdateModelConfigurationSettingsCommand({
        ...modelConfig,
        commentsDisabledMode: modelConfig.commentsDisabledMode ?? "ReadOnly",
        collectionsDisabledMode:
          modelConfig.collectionsDisabledMode ?? "ReadOnly",
      });
      await updateModelConfigurationSettings(cmd);
      setConfigDirty(false);
      toast.success("Model configuration saved");
    } catch {
      setError("Failed to save model configuration");
      toast.error("Failed to save model configuration");
    } finally {
      setSavingConfig(false);
    }
  };

  const syncDerivedAllowedFileTypes = useCallback((derived: string) => {
    setSiteSettings((prev) =>
      prev ? ({ ...prev, allowedFileTypes: derived } as SiteModelSettingsData) : null
    );
  }, []);

  const saveSiteSettings = async () => {
    if (!siteSettings) return;
    setSavingSite(true);
    try {
      const cmd = new UpdateSiteModelSettingsCommand({
        ...siteSettings,
        allowedFileTypes: siteSettings.allowedFileTypes ?? "",
        defaultModelPrivacy: siteSettings.defaultModelPrivacy ?? "Public",
      });
      await updateSiteModelSettings(cmd);
      setSiteDirty(false);
      toast.success("Site model settings saved");
    } catch {
      setError("Failed to save site model settings");
      toast.error("Failed to save site model settings");
    } finally {
      setSavingSite(false);
    }
  };

  if (loading) {
    return <SettingsSectionsSkeleton sections={2} togglesPerSection={5} />;
  }

  return (
    <div className="space-y-6">
      {error && <AdminNotice tone="danger">{error}</AdminNotice>}

      <AdminSection
        icon={Boxes}
        title="Model Configuration"
        description="Upload behavior and content rules (moderation workflow is under Moderation → Settings)"
      >
        {modelConfig && (
          <>
            <AdminSubheading>Uploads and access</AdminSubheading>
            <AdminToggle
              label="Allow anonymous uploads"
              description="Unauthenticated users can upload models"
              checked={modelConfig.allowAnonUploads ?? false}
              onCheckedChange={(v) =>
                handleConfigChange({ allowAnonUploads: v })
              }
            />
            <AdminToggle
              label="Allow anonymous downloads"
              description="Unauthenticated users can download public models"
              checked={modelConfig.allowAnonDownloads ?? false}
              onCheckedChange={(v) =>
                handleConfigChange({ allowAnonDownloads: v })
              }
            />
            <AdminToggle
              label="Enable model versioning"
              description="Allow multiple versions per model"
              checked={modelConfig.enableModelVersioning ?? false}
              onCheckedChange={(v) =>
                handleConfigChange({ enableModelVersioning: v })
              }
            />
            <AdminSubheading>Limits</AdminSubheading>
            <AdminField label="Site-wide model limit" controlClassName="md:max-w-40">
              <Input
                variant="glass"
                type="number"
                value={modelConfig.limitTotalModels ?? ""}
                onChange={(e) =>
                  handleConfigChange({
                    limitTotalModels: parseInt(e.target.value, 10) || undefined,
                  })
                }
                className="text-white"
              />
            </AdminField>
            <AdminField label="Max models per user" controlClassName="md:max-w-40">
              <Input
                variant="glass"
                type="number"
                value={modelConfig.maxModelsPerUser ?? ""}
                onChange={(e) =>
                  handleConfigChange({
                    maxModelsPerUser: parseInt(e.target.value, 10) || undefined,
                  })
                }
                className="text-white"
              />
            </AdminField>
            <AdminField label="Min description length" controlClassName="md:max-w-40">
              <Input
                variant="glass"
                type="number"
                value={modelConfig.minDescriptionLength ?? ""}
                onChange={(e) =>
                  handleConfigChange({
                    minDescriptionLength: parseInt(e.target.value, 10) || undefined,
                  })
                }
                className="text-white"
              />
            </AdminField>
            <AdminField label="Max description length" controlClassName="md:max-w-40">
              <Input
                variant="glass"
                type="number"
                value={modelConfig.maxDescriptionLength ?? ""}
                onChange={(e) =>
                  handleConfigChange({
                    maxDescriptionLength: parseInt(e.target.value, 10) || undefined,
                  })
                }
                className="text-white"
              />
            </AdminField>
            <AdminField label="Max tags per model" controlClassName="md:max-w-40">
              <Input
                variant="glass"
                type="number"
                value={modelConfig.maxTagsPerModel ?? ""}
                onChange={(e) =>
                  handleConfigChange({
                    maxTagsPerModel: parseInt(e.target.value, 10) || undefined,
                  })
                }
                className="text-white"
              />
            </AdminField>
            <AdminField label="Max categories per model" controlClassName="md:max-w-40">
              <Input
                variant="glass"
                type="number"
                value={modelConfig.maxCategoriesPerModel ?? ""}
                onChange={(e) =>
                  handleConfigChange({
                    maxCategoriesPerModel: parseInt(e.target.value, 10) || undefined,
                  })
                }
                className="text-white"
              />
            </AdminField>
            <AdminSubheading>Content rules</AdminSubheading>
            <AdminToggle
              label="Allow NSFW content"
              checked={modelConfig.allowNSFWContent ?? false}
              onCheckedChange={(v) =>
                handleConfigChange({ allowNSFWContent: v })
              }
            />
            <AdminToggle
              label="Allow AI-generated content"
              checked={modelConfig.allowAIGeneratedContent ?? true}
              onCheckedChange={(v) =>
                handleConfigChange({ allowAIGeneratedContent: v })
              }
            />
            <AdminSubheading>Required when uploading</AdminSubheading>
            <AdminToggle
              label="Require model description"
              checked={modelConfig.requireModelDescription ?? true}
              onCheckedChange={(v) =>
                handleConfigChange({ requireModelDescription: v })
              }
            />
            <AdminToggle
              label="Require model tags"
              checked={modelConfig.requireModelTags ?? false}
              onCheckedChange={(v) =>
                handleConfigChange({ requireModelTags: v })
              }
            />
            <AdminToggle
              label="Require thumbnail"
              checked={modelConfig.requireThumbnail ?? false}
              onCheckedChange={(v) =>
                handleConfigChange({ requireThumbnail: v })
              }
            />
            <AdminToggle
              label="Require category selection"
              checked={modelConfig.requireCategorySelection ?? false}
              onCheckedChange={(v) =>
                handleConfigChange({ requireCategorySelection: v })
              }
            />
            <AdminToggle
              label="Require license selection"
              checked={modelConfig.requireLicenseSelection ?? true}
              onCheckedChange={(v) =>
                handleConfigChange({ requireLicenseSelection: v })
              }
            />
            <AdminSubheading>Community features</AdminSubheading>
            <AdminToggle
              label="Enable comments"
              checked={modelConfig.enableModelComments ?? true}
              onCheckedChange={(v) =>
                handleConfigChange({ enableModelComments: v })
              }
            />
            {!(modelConfig.enableModelComments ?? true) && (
              <AdminField
                label="When comments are disabled"
                description="Read-only shows existing comments without user posting. Hidden removes comments from the site."
              >
                <Select
                  value={modelConfig.commentsDisabledMode ?? "ReadOnly"}
                  onValueChange={(v) =>
                    handleConfigChange({ commentsDisabledMode: v })
                  }
                >
                  <SelectTrigger variant="glass">
                    <SelectValue />
                  </SelectTrigger>
                  <SelectContent variant="glass">
                    <SelectItem value="ReadOnly">Read-only</SelectItem>
                    <SelectItem value="Hidden">Hidden</SelectItem>
                  </SelectContent>
                </Select>
              </AdminField>
            )}
            <AdminToggle
              label="Enable likes"
              checked={modelConfig.enableModelLikes ?? true}
              onCheckedChange={(v) =>
                handleConfigChange({ enableModelLikes: v })
              }
            />
            <AdminToggle
              label="Enable downloads"
              checked={modelConfig.enableModelDownloads ?? true}
              onCheckedChange={(v) =>
                handleConfigChange({ enableModelDownloads: v })
              }
            />
            <AdminToggle
              label="Enable collections"
              checked={modelConfig.enableModelCollections ?? true}
              onCheckedChange={(v) =>
                handleConfigChange({ enableModelCollections: v })
              }
            />
            {!(modelConfig.enableModelCollections ?? true) && (
              <AdminField
                label="When collections are disabled"
                description="Read-only keeps existing collections visible. Hidden blocks collection pages and tools."
              >
                <Select
                  value={modelConfig.collectionsDisabledMode ?? "ReadOnly"}
                  onValueChange={(v) =>
                    handleConfigChange({ collectionsDisabledMode: v })
                  }
                >
                  <SelectTrigger variant="glass">
                    <SelectValue />
                  </SelectTrigger>
                  <SelectContent variant="glass">
                    <SelectItem value="ReadOnly">Read-only</SelectItem>
                    <SelectItem value="Hidden">Hidden</SelectItem>
                  </SelectContent>
                </Select>
              </AdminField>
            )}
            {showAdvancedOptions && (
              <ModelConfigurationAdvancedSection
                config={modelConfig}
                onChange={handleConfigChange}
              />
            )}
            <AdminSectionFooter
              onSave={saveModelConfig}
              isSaving={savingConfig}
              isDirty={configDirty}
            />
          </>
        )}
      </AdminSection>

      <AdminSection
        icon={FileUp}
        title="Site Model Settings"
        description="File upload and site-wide model settings"
      >
        {siteSettings && (
          <>
            <AdminSubheading>Files</AdminSubheading>
            <AdminField
              label="Max file size (bytes)"
              description={`Maximum file size for uploads${
                siteSettings.maxFileSizeBytes
                  ? `. Currently ${formatBytes(siteSettings.maxFileSizeBytes)}.`
                  : "."
              }`}
              controlClassName="md:max-w-56"
            >
              <Input
                variant="glass"
                type="number"
                value={siteSettings.maxFileSizeBytes ?? ""}
                onChange={(e) =>
                  handleSiteChange({
                    maxFileSizeBytes: parseInt(e.target.value, 10) || undefined,
                  })
                }
                className="text-white"
              />
            </AdminField>
            <AdminField label="Max files per upload" description="Maximum number of files in one upload. Each file type can add its own quota." controlClassName="md:max-w-40">
              <Input
                variant="glass"
                type="number"
                value={siteSettings.maxFilesPerUpload ?? ""}
                onChange={(e) =>
                  handleSiteChange({
                    maxFilesPerUpload: parseInt(e.target.value, 10) || undefined,
                  })
                }
                className="text-white"
              />
            </AdminField>
            <AllowedFileTypesTable
              onDerivedAllowedFileTypesChange={syncDerivedAllowedFileTypes}
            />
            <AdminToggle
              label="Enable file compression"
              checked={siteSettings.enableFileCompression ?? false}
              onCheckedChange={(v) =>
                handleSiteChange({ enableFileCompression: v })
              }
            />
            <AdminToggle
              label="Auto-generate previews"
              checked={siteSettings.autoGeneratePreviews ?? false}
              onCheckedChange={(v) =>
                handleSiteChange({ autoGeneratePreviews: v })
              }
            />
            <AdminSubheading>Visibility</AdminSubheading>
            <AdminField
              label="Default privacy (new uploads on site)"
              description="Site default before per-model overrides"
            >
              <Select
                value={siteSettings.defaultModelPrivacy ?? "Public"}
                onValueChange={(v) =>
                  handleSiteChange({ defaultModelPrivacy: v })
                }
              >
                <SelectTrigger variant="glass">
                  <SelectValue />
                </SelectTrigger>
                <SelectContent variant="glass">
                  <SelectItem value="Public">Public</SelectItem>
                  <SelectItem value="Private">Private</SelectItem>
                  <SelectItem value="Unlisted">Unlisted</SelectItem>
                </SelectContent>
              </Select>
            </AdminField>
            <AdminToggle
              label="Allow public browsing"
              description="When off, the site requires sign-in to browse"
              checked={siteSettings.allowPublicBrowsing ?? true}
              onCheckedChange={(v) =>
                handleSiteChange({ allowPublicBrowsing: v })
              }
            />
            <AdminToggle
              label="Require login for upload"
              checked={siteSettings.requireLoginForUpload ?? false}
              onCheckedChange={(v) =>
                handleSiteChange({ requireLoginForUpload: v })
              }
            />
            <p className="text-sm text-white/50">
              Moderation workflow toggles live in{" "}
              <Link href="/moderation/settings" className="text-primary hover:underline">
                Moderation → Settings
              </Link>
              .
            </p>
            <AdminSectionFooter
              onSave={saveSiteSettings}
              isSaving={savingSite}
              isDirty={siteDirty}
            />
          </>
        )}
      </AdminSection>
    </div>
  );
}

const MODEL_TABS = [
  "configuration",
  "categories",
  "file-types",
  "moderation",
  "bulk",
] as const;

export function ModelsTab() {
  const [activeTab, setActiveTab] = useTabParam("configuration", MODEL_TABS);

  return (
    <div className="min-w-0">
      <AdminPageHeader
        eyebrow="Admin / Content"
        title="Model Settings"
        description="Decide what people can upload, how it is organized, and which files are accepted."
      />

      <AdminTabs value={activeTab} onValueChange={setActiveTab} className="w-full min-w-0">
        <AdminTabsList aria-label="Model settings sections">
          <AdminTabsTrigger value="configuration">Configuration</AdminTabsTrigger>
          <AdminTabsTrigger value="categories">Categories</AdminTabsTrigger>
          <AdminTabsTrigger value="file-types">File Types</AdminTabsTrigger>
          <AdminTabsTrigger value="moderation">Moderation</AdminTabsTrigger>
          <AdminTabsTrigger value="bulk">Bulk Operations</AdminTabsTrigger>
        </AdminTabsList>
        <AdminTabsContent value="configuration">
          <ConfigurationTab />
        </AdminTabsContent>
        <AdminTabsContent value="categories">
          <CategoriesSection />
        </AdminTabsContent>
        <AdminTabsContent value="file-types">
          <FileTypesSection />
        </AdminTabsContent>
        <AdminTabsContent value="moderation">
          <ModerationActionsSection />
        </AdminTabsContent>
        <AdminTabsContent value="bulk">
          <BulkOperationsTab />
        </AdminTabsContent>
      </AdminTabs>
    </div>
  );
}
