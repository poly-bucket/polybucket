"use client";

import { useMemo, useState, useSyncExternalStore } from "react";
import { EyeOff, FolderOpen, Globe, Link2, MonitorSmartphone, Upload } from "lucide-react";
import { toast } from "sonner";
import { Input } from "@/components/primitives/input";
import { ToggleGroup, ToggleGroupItem } from "@/components/ui/glass/toggle-group";
import { ChoiceCards, type ChoiceCardOption } from "@/components/settings/choice-cards";
import {
  AdminField,
  AdminSection,
  AdminSectionFooter,
  AdminSubheading,
  AdminToggle,
  StatusPill,
} from "@/components/admin/kit";
import {
  getCollectionDefaults,
  getUploadDefaults,
  setCollectionDefaults,
  setUploadDefaults,
  type CollectionDefaults,
  type UploadDefaults,
} from "@/lib/services/contentDefaultsService";

type Visibility = UploadDefaults["privacy"];

const VISIBILITY_ICONS: Record<Visibility, typeof Globe> = {
  Public: Globe,
  Unlisted: Link2,
  Private: EyeOff,
};

const COLLECTION_VISIBILITY_OPTIONS: ChoiceCardOption<Visibility>[] = [
  { value: "Public", label: "Public", icon: Globe, description: "Anyone can find it on your profile and in search." },
  { value: "Unlisted", label: "Unlisted", icon: Link2, description: "Only people with the link can open it." },
  { value: "Private", label: "Private", icon: EyeOff, description: "Only you can see it." },
];

const DEVICE_PILL = (
  <StatusPill tone="neutral" icon={MonitorSmartphone}>
    This device only
  </StatusPill>
);

function subscribeToStorage(onChange: () => void) {
  window.addEventListener("storage", onChange);
  return () => window.removeEventListener("storage", onChange);
}

function useStoredDefaults<T>(read: () => T): T | null {
  const raw = useSyncExternalStore(
    subscribeToStorage,
    () => JSON.stringify(read()),
    () => null
  );
  return useMemo(() => (raw ? (JSON.parse(raw) as T) : null), [raw]);
}

export function UploadDefaultsSection() {
  const saved = useStoredDefaults(getUploadDefaults);
  const [draft, setDraft] = useState<UploadDefaults | null>(null);

  if (!saved) return null;

  const defaults = draft ?? saved;
  const isDirty = draft !== null && JSON.stringify(draft) !== JSON.stringify(saved);
  const update = (patch: Partial<UploadDefaults>) =>
    setDraft({ ...defaults, ...patch });

  const save = () => {
    setUploadDefaults(defaults);
    setDraft(null);
    toast.success("Upload defaults saved");
  };

  return (
    <AdminSection
      icon={Upload}
      title="Model upload defaults"
      description="These values are filled in for you each time you upload a model. You can still change them per upload."
      status={DEVICE_PILL}
    >
      <AdminField
        label="Visibility"
        description="Who can see a new model after you publish it."
      >
        <ToggleGroup
          type="single"
          aria-label="Default model visibility"
          value={defaults.privacy}
          onValueChange={(next) => next && update({ privacy: next as Visibility })}
        >
          {(["Public", "Unlisted", "Private"] as const).map((value) => {
            const Icon = VISIBILITY_ICONS[value];
            return (
              <ToggleGroupItem key={value} value={value}>
                <Icon aria-hidden />
                {value}
              </ToggleGroupItem>
            );
          })}
        </ToggleGroup>
      </AdminField>
      <AdminField
        label="License"
        description="The license name or SPDX identifier, for example MIT or CC-BY-4.0."
      >
        <Input
          variant="glass"
          value={defaults.license}
          onChange={(e) => update({ license: e.target.value })}
          placeholder="MIT"
          className="font-mono text-white"
        />
      </AdminField>

      <AdminSubheading>Labels turned on by default</AdminSubheading>
      <AdminToggle
        label="AI generated"
        description="The model was made fully or partly with AI tools."
        checked={defaults.aiGenerated}
        onCheckedChange={(v) => update({ aiGenerated: v })}
      />
      <AdminToggle
        label="Work in progress"
        description="The model is not finished and can change."
        checked={defaults.workInProgress}
        onCheckedChange={(v) => update({ workInProgress: v })}
      />
      <AdminToggle
        label="NSFW"
        description="The model contains adult content."
        checked={defaults.nsfw}
        onCheckedChange={(v) => update({ nsfw: v })}
      />
      <AdminToggle
        label="Remix"
        description="The model is based on a model by someone else."
        checked={defaults.remix}
        onCheckedChange={(v) => update({ remix: v })}
      />

      <AdminSectionFooter
        onSave={save}
        onCancel={() => setDraft(null)}
        isDirty={isDirty}
        saveLabel="Save upload defaults"
      />
    </AdminSection>
  );
}

export function CollectionDefaultsSection() {
  const saved = useStoredDefaults(getCollectionDefaults);
  const [draft, setDraft] = useState<CollectionDefaults | null>(null);

  if (!saved) return null;

  const defaults = draft ?? saved;
  const isDirty = draft !== null && draft.visibility !== saved.visibility;

  const save = () => {
    setCollectionDefaults(defaults);
    setDraft(null);
    toast.success("Collection defaults saved");
  };

  return (
    <AdminSection
      icon={FolderOpen}
      title="Collection defaults"
      description="These values are filled in for you each time you create a collection."
      status={DEVICE_PILL}
    >
      <AdminField
        label="Visibility"
        description="Who can see a new collection."
        layout="stacked"
      >
        <ChoiceCards
          label="Default collection visibility"
          value={defaults.visibility}
          options={COLLECTION_VISIBILITY_OPTIONS}
          onValueChange={(visibility) => setDraft({ visibility })}
          className="sm:grid-cols-3"
        />
      </AdminField>

      <AdminSectionFooter
        onSave={save}
        onCancel={() => setDraft(null)}
        isDirty={isDirty}
        saveLabel="Save collection defaults"
      />
    </AdminSection>
  );
}
