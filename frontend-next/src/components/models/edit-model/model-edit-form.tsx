"use client";

import { useEffect, useMemo, useState, useRef, type CSSProperties } from "react";
import { useForm, Controller } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import { toast } from "sonner";
import {
  LicenseTypes,
  PrivacySettings,
  UpdateModelRequest,
} from "@/lib/api/client";
import { fetchSiteAccessPolicy } from "@/lib/bff/fetchSiteAccessPolicy";
import {
  MODEL_CATEGORIES,
  createModelMetadataSchema,
  defaultModelMetadataRules,
  type ModelMetadataFormValues,
  type ModelMetadataRules,
} from "@/lib/models/model-metadata";
import type { ModelWithReactions } from "@/lib/types/modelReactions";
import { ApiClientFactory } from "@/lib/api/clientFactory";
import { Input } from "@/components/primitives/input";
import { Textarea } from "@/components/ui/glass/textarea";
import { Button } from "@/components/primitives/button";
import { Switch } from "@/components/primitives/switch";
import { SettingsField } from "@/components/settings/settings-field";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
import { cn } from "@/lib/utils";
import { X } from "lucide-react";

type EditModelFormData = ModelMetadataFormValues;

const LICENSE_OPTIONS: { value: LicenseTypes; label: string }[] = [
  { value: LicenseTypes.MIT, label: "MIT License — anyone can use, change, and share" },
  { value: LicenseTypes.GPLv3, label: "GPL v3 — shared copies stay under GPL" },
  { value: LicenseTypes.Apache2, label: "Apache 2.0 — use and change, with a patent grant" },
  { value: LicenseTypes.CCBy4, label: "CC BY 4.0 — use and share if you give credit" },
  { value: LicenseTypes.CCBySA4, label: "CC BY-SA 4.0 — credit, and keep the same license" },
  { value: LicenseTypes.CCByND4, label: "CC BY-ND 4.0 — share with credit, without changes" },
  { value: LicenseTypes.CCByNC4, label: "CC BY-NC 4.0 — credit, and not for sale" },
  { value: LicenseTypes.CCByNCSA4, label: "CC BY-NC-SA 4.0 — credit, same license, not for sale" },
  { value: LicenseTypes.CCByNCND4, label: "CC BY-NC-ND 4.0 — credit, no changes, not for sale" },
  { value: LicenseTypes.BSD, label: "BSD License — use and share with the license notice" },
];

const MODEL_PROPERTIES = [
  { name: "aiGenerated" as const, label: "AI Generated", hint: "Shown on the listing" },
  { name: "wip" as const, label: "Work in Progress", hint: "Marks the model unfinished" },
  { name: "nsfw" as const, label: "NSFW", hint: "Hidden from safe feeds" },
  { name: "isRemix" as const, label: "Remix of another model", hint: "Credit the model this one is based on" },
];

function sameMembers(left: string[], right: string[]) {
  if (left.length !== right.length) return false;
  const a = [...left].sort();
  const b = [...right].sort();
  return a.every((value, index) => value === b[index]);
}

function namesFrom(items: { name?: string | null }[] | null | undefined) {
  return items?.map((item) => item.name ?? "").filter(Boolean) ?? [];
}

interface ModelEditFormProps {
  model: ModelWithReactions;
  onSave: (model: ModelWithReactions) => void;
  onCancel: () => void;
  onDirtyChange?: (dirty: boolean) => void;
}

export function ModelEditForm({
  model,
  onSave,
  onCancel,
  onDirtyChange,
}: ModelEditFormProps) {
  const initialCategories = useMemo(
    () => namesFrom(model.categories),
    [model.categories]
  );
  const initialTags = useMemo(() => namesFrom(model.tags), [model.tags]);
  const [categories, setCategories] = useState<string[]>(initialCategories);
  const [tags, setTags] = useState<string[]>(initialTags);
  const [newTag, setNewTag] = useState("");
  const [metadataRules, setMetadataRules] =
    useState<ModelMetadataRules>(defaultModelMetadataRules);
  const metadataSchemaRef = useRef(createModelMetadataSchema(metadataRules));

  useEffect(() => {
    const loadRules = async () => {
      try {
        const policy = await fetchSiteAccessPolicy(window.location.origin);
        setMetadataRules(policy.modelMetadataRules);
      } catch {
        setMetadataRules(defaultModelMetadataRules);
      }
    };
    void loadRules();
  }, []);

  const {
    register,
    handleSubmit,
    control,
    formState: { isDirty, isSubmitting, errors },
    reset,
    watch,
    trigger,
  } = useForm<EditModelFormData>({
    resolver: async (values, context, options) =>
      zodResolver(metadataSchemaRef.current)(values, context, options),
    defaultValues: {
      name: model.name ?? "",
      description: model.description ?? "",
      privacy: model.privacy ?? PrivacySettings.Public,
      license: model.license ?? LicenseTypes.MIT,
      aiGenerated: model.aiGenerated ?? false,
      wip: model.wip ?? false,
      nsfw: model.nsfw ?? false,
      isRemix: model.isRemix ?? false,
      remixUrl: model.remixUrl ?? "",
    },
  });

  useEffect(() => {
    metadataSchemaRef.current = createModelMetadataSchema(metadataRules);
    void trigger();
  }, [metadataRules, trigger]);

  const metadataDirty =
    !sameMembers(categories, initialCategories) || !sameMembers(tags, initialTags);
  const canSave = isDirty || metadataDirty;

  useEffect(() => {
    onDirtyChange?.(canSave);
  }, [canSave, onDirtyChange]);

  useEffect(() => {
    return () => onDirtyChange?.(false);
  }, [onDirtyChange]);

  const isRemix = watch("isRemix");

  const handleCategoryToggle = (category: string) => {
    setCategories((prev) =>
      prev.includes(category) ? prev.filter((c) => c !== category) : [...prev, category]
    );
  };

  const handleAddTag = () => {
    const trimmed = newTag.trim();
    if (trimmed && !tags.includes(trimmed)) {
      setTags((prev) => [...prev, trimmed]);
      setNewTag("");
    }
  };

  const handleRemoveTag = (tagToRemove: string) => {
    setTags((prev) => prev.filter((t) => t !== tagToRemove));
  };

  const onSubmit = async (data: EditModelFormData) => {
    if (!model.id) return;

    const client = ApiClientFactory.getApiClient();

    try {
      const request = UpdateModelRequest.fromJS({
        name: data.name,
        description: data.description || undefined,
        privacy: data.privacy,
        license: data.license,
        aiGenerated: data.aiGenerated,
        wip: data.wip,
        nsfw: data.nsfw,
        isRemix: data.isRemix,
        remixUrl: data.isRemix ? data.remixUrl || undefined : undefined,
      });

      const response = await client.updateModel_UpdateModel(model.id, request);
      let updatedModel: ModelWithReactions | undefined = response?.model;

      if (!updatedModel) {
        updatedModel = { ...model, ...request };
      }

      const currentTagNames = new Set(model.tags?.map((t) => t.name) ?? []);
      const desiredTagNames = new Set(tags);
      const toAdd = tags.filter((t) => !currentTagNames.has(t));
      const toRemove = (model.tags ?? []).filter((t) => t.name && !desiredTagNames.has(t.name));

      const tagResults = await Promise.allSettled([
        ...toAdd.map((tagName) => client.addTagToModel_AddTagToModel(model.id!, tagName)),
        ...toRemove.map((tag) =>
          tag.id ? client.removeTagFromModel_RemoveTagFromModel(model.id!, tag.id) : Promise.resolve()
        ),
      ]);

      const failedTagOps = tagResults.filter((r) => r.status === "rejected");
      if (failedTagOps.length > 0) {
        toast.error(`Some tag updates failed (${failedTagOps.length})`);
      }

      const currentCategoryNames = new Set(
        model.categories?.map((c) => c.name ?? "").filter(Boolean) ?? []
      );
      const desiredCategorySet = new Set(categories);
      const toRemoveCategories = (model.categories ?? []).filter(
        (c) => c.id && !desiredCategorySet.has(c.name ?? "")
      );
      const toAddCategories = categories.filter((name) => !currentCategoryNames.has(name));

      let failedCategoryOps = 0;
      try {
        const categoryResponse = await client.getCategories_GetCategories(1, 100, null);
        const nameToId = new Map(
          (categoryResponse.categories ?? []).map((c) => [c.name ?? "", c.id ?? ""])
        );

        const categoryResults = await Promise.allSettled([
          ...toRemoveCategories.map((c) =>
            c.id
              ? client.removeCategoryFromModel_RemoveCategoryFromModel(model.id!, c.id)
              : Promise.resolve()
          ),
          ...toAddCategories
            .filter((name) => nameToId.get(name))
            .map((name) =>
              client.addCategoryToModel_AddCategoryToModel(model.id!, nameToId.get(name)!)
            ),
        ]);

        failedCategoryOps = categoryResults.filter((r) => r.status === "rejected").length;
      } catch {
        failedCategoryOps = 1;
      }

      if (failedCategoryOps > 0) {
        toast.error(`Some category updates failed (${failedCategoryOps})`);
      }

      const refreshed = await client.getModelById_GetModel(model.id);
      onSave(refreshed?.model ?? updatedModel);
      reset(data);
    } catch (err) {
      toast.error(err instanceof Error ? err.message : "Failed to update model");
    }
  };

  const categoryCountLabel =
    categories.length === 0
      ? "None selected"
      : categories.length === 1
        ? "1 selected"
        : `${categories.length} selected`;

  const properties = MODEL_PROPERTIES.filter(
    (property) => property.name !== "isRemix" || metadataRules.allowModelRemixing
  );

  return (
    <form
      onSubmit={handleSubmit(onSubmit)}
      className="flex min-h-0 flex-1 flex-col"
      aria-busy={isSubmitting}
    >
      <div className="min-h-0 flex-1 overflow-y-auto px-5 py-2">
        <SettingsField label="Model title" error={errors.name?.message}>
          <Input
            {...register("name")}
            variant="glass"
            placeholder="Enter model title"
            className="w-full focus-visible:scale-100"
            aria-invalid={!!errors.name}
          />
        </SettingsField>
        <SettingsField label="Privacy" error={errors.privacy?.message}>
          <Controller
            name="privacy"
            control={control}
            render={({ field }) => (
              <Select value={field.value} onValueChange={field.onChange}>
                <SelectTrigger variant="glass" className="w-full">
                  <SelectValue placeholder="Select privacy" />
                </SelectTrigger>
                <SelectContent variant="glass">
                  <SelectItem value={PrivacySettings.Public}>
                    Public - Everyone can see this model
                  </SelectItem>
                  <SelectItem value={PrivacySettings.Private}>
                    Private - Only you can see this model
                  </SelectItem>
                  <SelectItem value={PrivacySettings.Unlisted}>
                    Unlisted - Only people with the link can see this model
                  </SelectItem>
                </SelectContent>
              </Select>
            )}
          />
        </SettingsField>

        <SettingsField label="Description" error={errors.description?.message}>
          <Textarea
            {...register("description")}
            variant="glass"
            placeholder="Describe your model..."
            rows={6}
            className="min-h-32 w-full resize-y overflow-y-auto"
            style={{ fieldSizing: "fixed", maxHeight: "16rem" } as CSSProperties}
            aria-invalid={!!errors.description}
          />
        </SettingsField>

        <SettingsField label="License" error={errors.license?.message}>
          <Controller
            name="license"
            control={control}
            render={({ field }) => (
              <Select value={field.value} onValueChange={field.onChange}>
                <SelectTrigger variant="glass" className="w-full">
                  <SelectValue placeholder="Select license" />
                </SelectTrigger>
                <SelectContent variant="glass" className="max-w-[var(--radix-select-trigger-width)]">
                  {LICENSE_OPTIONS.map((option) => (
                    <SelectItem key={option.value} value={option.value} className="whitespace-normal">
                      {option.label}
                    </SelectItem>
                  ))}
                </SelectContent>
              </Select>
            )}
          />
        </SettingsField>

        <div className="border-b border-white/10 py-3">
          <p className="mb-2 text-sm font-medium text-white">
            Categories
            <span className="ml-2 font-normal text-white/50">· {categoryCountLabel}</span>
          </p>
          <div
            className="flex flex-wrap gap-2"
            role="group"
            aria-label={`Categories, ${categoryCountLabel}`}
          >
            {MODEL_CATEGORIES.map((category) => {
              const selected = categories.includes(category);
              return (
                <button
                  key={category}
                  type="button"
                  aria-pressed={selected}
                  onClick={() => handleCategoryToggle(category)}
                  className={cn(
                    "min-h-[32px] rounded-full border px-3 py-1.5 text-sm transition-colors",
                    selected
                      ? "border-primary bg-primary text-primary-foreground"
                      : "border-white/20 bg-transparent text-white/80 hover:border-white/40"
                  )}
                >
                  {category}
                </button>
              );
            })}
          </div>
        </div>

        <div className="border-b border-white/10 py-3">
          <p className="mb-2 text-sm font-medium text-white">Tags</p>
          <div className="mb-2 flex flex-wrap gap-2" role="list" aria-live="polite">
            {tags.map((tag) => (
              <span
                key={tag}
                role="listitem"
                className="inline-flex items-center rounded-full bg-white/20 px-3 py-1 text-sm text-white"
              >
                {tag}
                <button
                  type="button"
                  onClick={() => handleRemoveTag(tag)}
                  className="ml-2 text-white/80 hover:text-white"
                  aria-label={`Remove tag ${tag}`}
                >
                  <X className="h-3.5 w-3.5" />
                </button>
              </span>
            ))}
          </div>
          <div className="relative">
            <Input
              type="text"
              value={newTag}
              onChange={(e) => setNewTag(e.target.value)}
              onKeyDown={(e) => e.key === "Enter" && (e.preventDefault(), handleAddTag())}
              variant="glass"
              placeholder="Add a tag..."
              className="w-full pr-16 focus-visible:scale-100"
            />
            <Button
              type="button"
              variant="ghost"
              className="absolute top-1/2 right-1 h-7 -translate-y-1/2 px-2 text-white/80 hover:bg-white/10 hover:text-white"
              onClick={handleAddTag}
              disabled={!newTag.trim()}
            >
              Add
            </Button>
          </div>
        </div>

        <div className="py-3">
          <p className="mb-3 text-sm font-medium text-white">Model properties</p>
          <div className="space-y-4">
            {properties.map(({ name, label, hint }) => (
              <div key={name} className="flex items-start gap-3">
                <Controller
                  name={name}
                  control={control}
                  render={({ field }) => (
                    <Switch
                      id={`model-property-${name}`}
                      className="mt-0.5"
                      checked={field.value}
                      onCheckedChange={field.onChange}
                    />
                  )}
                />
                <label htmlFor={`model-property-${name}`} className="cursor-pointer">
                  <span className="block text-sm text-white">{label}</span>
                  <span className="block text-xs text-white/55">{hint}</span>
                </label>
              </div>
            ))}
          </div>
        </div>

        {metadataRules.allowModelRemixing && isRemix && (
          <SettingsField label="Original model URL" error={errors.remixUrl?.message}>
            <Input
              {...register("remixUrl")}
              variant="glass"
              type="url"
              placeholder="https://..."
              className="w-full focus-visible:scale-100"
              aria-invalid={!!errors.remixUrl}
            />
          </SettingsField>
        )}
      </div>

      <div className="flex shrink-0 items-center justify-end gap-2 border-t border-white/10 bg-black/20 px-5 py-3">
        <Button type="button" variant="outline" onClick={onCancel} disabled={isSubmitting}>
          Cancel
        </Button>
        <Button type="submit" variant="default" disabled={!canSave || isSubmitting}>
          {isSubmitting ? "Saving..." : "Save changes"}
        </Button>
      </div>
    </form>
  );
}
