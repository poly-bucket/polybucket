"use client";

import { useState, useCallback, useEffect } from "react";
import { Sparkles } from "lucide-react";
import { AdminField, AdminNotice, AdminSection, AdminSectionFooter, AdminSectionSkeleton, AdminSubheading, AdminToggle, StatusPill } from "@/components/admin/kit";
import { Button } from "@/components/primitives/button";
import { Input } from "@/components/primitives/input";
import {
  getFontAwesomeSettings,
  updateFontAwesomeSettings,
  testFontAwesomeLicense,
  type AdminFontAwesomeSettings,
} from "@/lib/services/adminService";
import { toast } from "sonner";

export function FontAwesomeSettingsSection() {
  const [base, setBase] = useState<AdminFontAwesomeSettings | null>(null);
  const [form, setForm] = useState<AdminFontAwesomeSettings | null>(null);
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [testing, setTesting] = useState(false);

  const load = useCallback(async () => {
    try {
      setLoading(true);
      const settings = await getFontAwesomeSettings();
      setBase(settings);
      setForm(settings);
    } catch {
      toast.error("Failed to load Font Awesome settings");
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    load();
  }, [load]);

  const patch = (updates: Partial<AdminFontAwesomeSettings>) => {
    setForm((prev) => (prev ? { ...prev, ...updates } : prev));
  };

  const isDirty =
    base && form ? JSON.stringify(base) !== JSON.stringify(form) : false;

  const save = async () => {
    if (!form) return;
    setSaving(true);
    try {
      const updated = await updateFontAwesomeSettings(form);
      setBase(updated);
      setForm(updated);
      toast.success("Font Awesome settings saved");
    } catch {
      toast.error("Failed to save Font Awesome settings");
    } finally {
      setSaving(false);
    }
  };

  const testLicense = async () => {
    const key = form?.proLicenseKey?.trim();
    if (!key) {
      toast.error("Enter a license key to test");
      return;
    }
    setTesting(true);
    try {
      const result = await testFontAwesomeLicense({ licenseKey: key });
      if (result.isValid) {
        toast.success(result.message ?? "License is valid");
      } else {
        toast.error(result.message ?? "Invalid license");
      }
    } catch {
      toast.error("License test failed");
    } finally {
      setTesting(false);
    }
  };

  if (loading) {
    return <AdminSectionSkeleton rows={4} />;
  }

  if (!form) {
    return null;
  }

  return (
    <AdminSection
      icon={Sparkles}
      title="Font Awesome Pro"
      description="Optional Pro kit for richer icons across the UI"
      status={
        form.isProEnabled ? (
          <StatusPill tone={form.isLicenseValid === false ? "danger" : "success"}>
            {form.isLicenseValid === false ? "License invalid" : "Pro enabled"}
          </StatusPill>
        ) : (
          <StatusPill tone="neutral">Free icons</StatusPill>
        )
      }
    >
      <AdminSubheading>Icons</AdminSubheading>
      <AdminToggle
        label="Enable Font Awesome Pro"
        checked={form.isProEnabled ?? false}
        onCheckedChange={(v) => patch({ isProEnabled: v })}
      />
      <AdminToggle
        label="Use Pro icons"
        checked={form.useProIcons ?? true}
        onCheckedChange={(v) => patch({ useProIcons: v })}
      />
      <AdminToggle
        label="Fallback to free icons"
        checked={form.fallbackToFree ?? true}
        onCheckedChange={(v) => patch({ fallbackToFree: v })}
      />
      <AdminSubheading>License</AdminSubheading>
      <AdminField label="Pro license key">
        <Input
          variant="glass"
          type="password"
          value={form.proLicenseKey ?? ""}
          onChange={(e) => patch({ proLicenseKey: e.target.value })}
          className="text-white"
          placeholder={
            form.hasProLicenseKey && !form.proLicenseKey
              ? "Key stored — enter new value to replace"
              : "••••••••"
          }
        />
      </AdminField>
      <AdminField label="Pro kit URL">
        <Input
          variant="glass"
          value={form.proKitUrl ?? ""}
          onChange={(e) => patch({ proKitUrl: e.target.value })}
          className="text-white"
        />
      </AdminField>
      {form.isLicenseValid === false && form.licenseErrorMessage && (
        <AdminNotice tone="danger" className="mt-2">
          {form.licenseErrorMessage}
        </AdminNotice>
      )}
      <AdminSectionFooter onSave={save} isSaving={saving} isDirty={isDirty}>
        <Button variant="outline" size="sm" onClick={testLicense} disabled={testing}>
          {testing ? "Testing…" : "Test license"}
        </Button>
      </AdminSectionFooter>
    </AdminSection>
  );
}
