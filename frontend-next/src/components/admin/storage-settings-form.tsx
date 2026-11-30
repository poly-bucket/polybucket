"use client";

import { useEffect, useId, useState } from "react";
import { Input } from "@/components/primitives/input";
import { Switch } from "@/components/primitives/switch";
import { AdminFormField } from "@/components/admin/kit";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
import {
  formFromProviderDefaults,
  getStorageProviders,
  type StorageProviderCatalogEntry,
  type UpdateStorageSettingsRequest,
} from "@/lib/services/storageService";

const inputClass = "text-white placeholder:text-white/45";

export interface StorageSettingsFormProps {
  form: UpdateStorageSettingsRequest;
  onChange: (form: UpdateStorageSettingsRequest) => void;
  hasStoredSecretKey?: boolean;
  showProviderPrompt?: boolean;
}

function FormGroup({
  title,
  description,
  children,
}: {
  title: string;
  description?: string;
  children: React.ReactNode;
}) {
  return (
    <fieldset className="space-y-4 border-t border-white/[0.08] pt-5 first:border-t-0 first:pt-0">
      <legend className="sr-only">{title}</legend>
      <div aria-hidden>
        <p className="font-mono text-[11px] uppercase tracking-[0.14em] text-white/45">
          {title}
        </p>
        {description && (
          <p className="mt-1 text-pretty text-[13px] text-white/55">{description}</p>
        )}
      </div>
      <div className="grid gap-4 sm:grid-cols-2">{children}</div>
    </fieldset>
  );
}

function SwitchRow({
  label,
  hint,
  checked,
  onCheckedChange,
}: {
  label: string;
  hint?: string;
  checked: boolean;
  onCheckedChange: (checked: boolean) => void;
}) {
  const id = useId();
  return (
    <div className="flex items-start justify-between gap-4 rounded-lg bg-white/[0.04] px-3 py-2.5 sm:col-span-2">
      <div className="min-w-0">
        <label htmlFor={id} className="cursor-pointer text-sm text-white">
          {label}
        </label>
        {hint && <p className="mt-0.5 text-xs text-white/50">{hint}</p>}
      </div>
      <Switch id={id} checked={checked} onCheckedChange={onCheckedChange} />
    </div>
  );
}

export function StorageSettingsForm({
  form,
  onChange,
  hasStoredSecretKey = false,
  showProviderPrompt = true,
}: StorageSettingsFormProps) {
  const [providers, setProviders] = useState<StorageProviderCatalogEntry[]>([]);
  const [providersLoading, setProvidersLoading] = useState(true);

  useEffect(() => {
    getStorageProviders()
      .then((response) => setProviders(response.providers))
      .catch(() => setProviders([]))
      .finally(() => setProvidersLoading(false));
  }, []);

  const selectedProvider = providers.find((p) => p.id === form.provider);

  const handleProviderChange = (providerId: string) => {
    const entry = providers.find((p) => p.id === providerId);
    if (!entry) {
      onChange({ ...form, provider: providerId });
      return;
    }

    onChange(formFromProviderDefaults(providerId, entry.defaults));
  };

  return (
    <div className="space-y-5">
      <AdminFormField
        label="Object storage provider"
        hint={
          selectedProvider
            ? selectedProvider.description
            : showProviderPrompt
              ? "Choose MinIO, Silo, or SeaweedFS, then enter connection details for your deployment."
              : undefined
        }
      >
        <Select
          value={form.provider || undefined}
          onValueChange={handleProviderChange}
          disabled={providersLoading}
        >
          <SelectTrigger
            variant="glass"
            className="h-10 w-full text-white data-[placeholder]:text-white/50"
          >
            <SelectValue
              placeholder={
                showProviderPrompt ? "Select a provider…" : undefined
              }
            />
          </SelectTrigger>
          <SelectContent variant="glass">
            {providers.map((p) => (
              <SelectItem key={p.id} value={p.id}>
                {p.displayName}
              </SelectItem>
            ))}
          </SelectContent>
        </Select>
      </AdminFormField>

      <FormGroup
        title="Connection"
        description="How the API server reaches the bucket. Use the address on your internal network."
      >
        <AdminFormField label="Endpoint (internal)" className="sm:col-span-2">
          <Input
            className={inputClass}
            value={form.endpoint}
            placeholder="minio"
            onChange={(e) => onChange({ ...form, endpoint: e.target.value })}
          />
        </AdminFormField>
        <AdminFormField label="Port">
          <Input
            type="number"
            className={inputClass}
            value={form.port}
            onChange={(e) =>
              onChange({ ...form, port: Number(e.target.value) || 9000 })
            }
          />
        </AdminFormField>
        <AdminFormField label="Bucket">
          <Input
            className={inputClass}
            value={form.bucketName}
            onChange={(e) => onChange({ ...form, bucketName: e.target.value })}
          />
        </AdminFormField>
        <AdminFormField label="Region">
          <Input
            className={inputClass}
            value={form.region}
            onChange={(e) => onChange({ ...form, region: e.target.value })}
          />
        </AdminFormField>
        <SwitchRow
          label="Use SSL (internal endpoint)"
          checked={form.useSsl}
          onCheckedChange={(checked) => onChange({ ...form, useSsl: checked })}
        />
        <SwitchRow
          label="Path-style URLs"
          hint="Recommended for the SeaweedFS S3 gateway."
          checked={form.forcePathStyle}
          onCheckedChange={(checked) =>
            onChange({ ...form, forcePathStyle: checked })
          }
        />
      </FormGroup>

      <FormGroup
        title="Credentials"
        description="Stored encrypted in the database."
      >
        <AdminFormField label="Access key">
          <Input
            className={inputClass}
            value={form.accessKey}
            autoComplete="off"
            onChange={(e) => onChange({ ...form, accessKey: e.target.value })}
          />
        </AdminFormField>
        <AdminFormField
          label="Secret key"
          hint={hasStoredSecretKey ? "A key is stored. Leave blank to keep it." : undefined}
        >
          <Input
            type="password"
            className={inputClass}
            autoComplete="new-password"
            value={form.secretKey ?? ""}
            onChange={(e) => onChange({ ...form, secretKey: e.target.value })}
          />
        </AdminFormField>
      </FormGroup>

      <FormGroup
        title="Public address"
        description="How browsers reach the bucket for downloads and previews. This is often different from the internal endpoint."
      >
        <AdminFormField label="External endpoint">
          <Input
            className={inputClass}
            value={form.externalEndpoint ?? ""}
            placeholder="files.example.com"
            onChange={(e) =>
              onChange({ ...form, externalEndpoint: e.target.value })
            }
          />
        </AdminFormField>
        <AdminFormField label="External port">
          <Input
            type="number"
            className={inputClass}
            value={form.externalPort ?? 9000}
            onChange={(e) =>
              onChange({
                ...form,
                externalPort: Number(e.target.value) || 9000,
              })
            }
          />
        </AdminFormField>
        <SwitchRow
          label="Use SSL (external endpoint)"
          checked={form.externalUseSsl ?? false}
          onCheckedChange={(checked) =>
            onChange({ ...form, externalUseSsl: checked })
          }
        />
      </FormGroup>
    </div>
  );
}

export function buildStorageRequest(
  form: UpdateStorageSettingsRequest
): UpdateStorageSettingsRequest {
  return {
    ...form,
    endpoint: form.endpoint.trim(),
    bucketName: form.bucketName.trim(),
    accessKey: form.accessKey.trim(),
    externalEndpoint: form.externalEndpoint?.trim() || undefined,
  };
}
