"use client";

import { useState, useCallback, useEffect } from "react";
import { Globe } from "lucide-react";
import {
  AdminErrorState,
  AdminField,
  AdminSection,
  AdminSectionFooter,
  AdminSectionSkeleton,
  AdminSubheading,
  AdminToggle,
} from "@/components/admin/kit";
import { Input } from "@/components/primitives/input";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
import {
  getSiteSettings,
  updateSiteSettingsMerged,
  mergeSiteSettingsPatch,
} from "@/lib/services/adminService";
import type { SiteSettingsData } from "@/lib/services/siteSettingsTypes";
import { toast } from "sonner";

const LANGUAGES = [
  { value: "en", label: "English" },
  { value: "es", label: "Spanish" },
  { value: "fr", label: "French" },
  { value: "de", label: "German" },
];

export function SiteSettingsSection() {
  const [base, setBase] = useState<SiteSettingsData | null>(null);
  const [form, setForm] = useState<SiteSettingsData | null>(null);
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const load = useCallback(async () => {
    try {
      setLoading(true);
      setError(null);
      const settings = await getSiteSettings();
      setBase(settings ?? {});
      setForm(settings ?? {});
    } catch {
      setError("Failed to load site settings");
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    load();
  }, [load]);

  const patch = (updates: Partial<SiteSettingsData>) => {
    setForm((prev) => (prev ? mergeSiteSettingsPatch(prev, updates) : prev));
  };

  const isDirty =
    base && form ? JSON.stringify(base) !== JSON.stringify(form) : false;

  const save = async () => {
    if (!form) return;
    setSaving(true);
    try {
      const result = await updateSiteSettingsMerged(form);
      if (result?.success) {
        setBase(form);
        toast.success("Site settings saved");
      } else {
        toast.error(result?.message ?? "Failed to save site settings");
      }
    } catch {
      toast.error("Failed to save site settings");
    } finally {
      setSaving(false);
    }
  };

  if (loading) {
    return <AdminSectionSkeleton rows={4} />;
  }

  if (!form) {
    return (
      <AdminErrorState
        message={error ?? "Site settings are unavailable."}
        onRetry={load}
      />
    );
  }

  return (
    <AdminSection
      icon={Globe}
      title="Site identity & access"
      description="What visitors see, and who is allowed in."
    >
      <AdminSubheading>Identity</AdminSubheading>
      <AdminField label="Site name" description="Shown in browser titles and emails.">
        <Input
          variant="glass"
          value={form.siteName ?? ""}
          onChange={(e) => patch({ siteName: e.target.value })}
          className="text-white"
        />
      </AdminField>
      <AdminField
        label="Site description"
        description="A short tagline for your instance."
      >
        <Input
          variant="glass"
          value={form.siteDescription ?? ""}
          onChange={(e) => patch({ siteDescription: e.target.value })}
          className="text-white"
        />
      </AdminField>
      <AdminField
        label="Contact email"
        description="Where visitors can reach whoever runs this instance."
      >
        <Input
          variant="glass"
          type="email"
          value={form.contactEmail ?? ""}
          onChange={(e) => patch({ contactEmail: e.target.value })}
          placeholder="hello@example.com"
          className="text-white placeholder:text-white/40"
        />
      </AdminField>
      <AdminField
        label="Default language"
        description="The language new visitors see first."
      >
        <Select
          value={form.defaultLanguage ?? "en"}
          onValueChange={(v) => patch({ defaultLanguage: v })}
        >
          <SelectTrigger variant="glass" className="w-full text-white">
            <SelectValue />
          </SelectTrigger>
          <SelectContent variant="glass">
            {LANGUAGES.map((l) => (
              <SelectItem key={l.value} value={l.value}>
                {l.label}
              </SelectItem>
            ))}
          </SelectContent>
        </Select>
      </AdminField>

      <AdminSubheading>Access</AdminSubheading>
      <AdminToggle
        label="Allow public browsing"
        description="Turn this off to make visitors sign in before they can see anything."
        checked={form.allowPublicBrowsing ?? true}
        onCheckedChange={(v) => patch({ allowPublicBrowsing: v })}
      />
      <AdminToggle
        label="Allow user registration"
        description="Let new people create their own accounts. When off, you add users by hand."
        checked={form.allowUserRegistration ?? false}
        onCheckedChange={(v) => patch({ allowUserRegistration: v })}
      />

      <AdminSubheading>Admin preferences</AdminSubheading>
      <AdminToggle
        label="Disable email subsystem"
        description="Stops all outgoing email, even when SMTP is configured."
        checked={form.disableEmailSettings ?? false}
        onCheckedChange={(v) => patch({ disableEmailSettings: v })}
      />
      <AdminToggle
        label="Show advanced options in admin"
        description="Adds the advanced model policies block under Models → Configuration."
        checked={form.showAdvancedOptions ?? false}
        onCheckedChange={(v) => patch({ showAdvancedOptions: v })}
      />
      <AdminSectionFooter onSave={save} isSaving={saving} isDirty={isDirty} />
    </AdminSection>
  );
}
