"use client";

import { useEffect, useState } from "react";
import { HardDrive } from "lucide-react";
import { toast } from "sonner";
import { Button } from "@/components/primitives/button";
import {
  StorageSettingsForm,
  buildStorageRequest,
} from "@/components/admin/storage-settings-form";
import {
  AdminNotice,
  AdminSection,
  AdminSectionSkeleton,
  StatusPill,
} from "@/components/admin/kit";
import {
  formFromStorageSettings,
  getStorageApiErrorMessage,
  getStorageSettings,
  testStorageConfiguration,
  updateStorageSettings,
  type StorageSettings,
  type UpdateStorageSettingsRequest,
} from "@/lib/services/storageService";

export function StorageSettingsSection() {
  const [settings, setSettings] = useState<StorageSettings | null>(null);
  const [form, setForm] = useState<UpdateStorageSettingsRequest | null>(null);
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [testing, setTesting] = useState(false);
  const [testResult, setTestResult] = useState<{
    success: boolean;
    message: string;
  } | null>(null);

  useEffect(() => {
    getStorageSettings()
      .then((s) => {
        setSettings(s);
        setForm(formFromStorageSettings(s));
      })
      .catch(() => toast.error("Could not load storage settings"))
      .finally(() => setLoading(false));
  }, []);

  if (loading) {
    return <AdminSectionSkeleton rows={4} />;
  }

  if (!form) {
    return (
      <AdminNotice tone="danger" title="Storage settings are unavailable">
        The API did not return storage settings. Check that it is running, then reload this page.
      </AdminNotice>
    );
  }

  const handleFormChange = (next: UpdateStorageSettingsRequest) => {
    setForm(next);
    setTestResult(null);
  };

  const handleSave = async () => {
    setSaving(true);
    try {
      const updated = await updateStorageSettings(buildStorageRequest(form));
      setSettings(updated);
      setForm(formFromStorageSettings(updated));
      toast.success("Storage settings saved. Restart the API container to apply.");
    } catch (e) {
      toast.error(getStorageApiErrorMessage(e, "Could not save storage settings"));
    } finally {
      setSaving(false);
    }
  };

  const handleTest = async () => {
    setTesting(true);
    setTestResult(null);
    try {
      const result = await testStorageConfiguration(buildStorageRequest(form));
      setTestResult({ success: result.success, message: result.message });
      if (result.success) {
        toast.success(result.message);
      } else {
        toast.error(result.message);
      }
    } catch (e) {
      const message = getStorageApiErrorMessage(e, "Storage test failed");
      setTestResult({ success: false, message });
      toast.error(message);
    } finally {
      setTesting(false);
    }
  };

  const configured = Boolean(settings?.isConfigured);

  return (
    <AdminSection
      icon={HardDrive}
      title="Object storage"
      description="Where model files and images are kept. Works with MinIO, Silo, or SeaweedFS."
      status={
        <StatusPill tone={configured ? "success" : "warning"}>
          {configured ? "Configured" : "Not configured"}
        </StatusPill>
      }
    >
      <div className="space-y-5 pt-5">
        {settings?.validationErrors && settings.validationErrors.length > 0 && (
          <AdminNotice tone="warning" title="Fix these before saving">
            <ul className="list-disc space-y-0.5 pl-4">
              {settings.validationErrors.map((message) => (
                <li key={message}>{message}</li>
              ))}
            </ul>
          </AdminNotice>
        )}
        <StorageSettingsForm
          form={form}
          onChange={handleFormChange}
          hasStoredSecretKey={settings?.hasSecretKey}
          showProviderPrompt={!form.provider}
        />
        {testResult && (
          <AdminNotice tone={testResult.success ? "success" : "danger"}>
            {testResult.message}
          </AdminNotice>
        )}
      </div>

      <div className="-mx-5 -mb-5 mt-5 flex flex-wrap items-center gap-3 border-t border-white/[0.08] bg-black/15 px-5 py-3">
        <p className="mr-auto text-xs text-white/50">
          Changes take effect after you restart the API container.
        </p>
        <Button
          type="button"
          variant="outline"
          size="sm"
          onClick={handleTest}
          disabled={testing || !form.provider}
        >
          {testing ? "Testing…" : "Test connection"}
        </Button>
        <Button
          type="button"
          variant="default"
          size="sm"
          onClick={handleSave}
          disabled={saving || !form.provider}
        >
          {saving ? "Saving…" : "Save"}
        </Button>
      </div>
    </AdminSection>
  );
}
