"use client";

import { useCallback, useEffect, useState } from "react";
import { Bot } from "lucide-react";
import { toast } from "sonner";
import {
  AdminField,
  AdminNotice,
  AdminSection,
  AdminSectionSkeleton,
  AdminToggle,
  StatusPill,
} from "@/components/admin/kit";
import { Input } from "@/components/primitives/input";
import {
  getAdminApiErrorMessage,
  getMcpSettings,
  updateMcpSettings,
  type IMcpPortalSettings,
} from "@/lib/services/adminService";

export function McpSettingsSection() {
  const [settings, setSettings] = useState<IMcpPortalSettings | null>(null);
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const load = useCallback(async () => {
    try {
      setLoading(true);
      setError(null);
      const result = await getMcpSettings();
      setSettings(result);
    } catch (err) {
      setSettings(null);
      setError(getAdminApiErrorMessage(err, "Failed to load MCP settings"));
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    void load();
  }, [load]);

  const statusTone = (): "success" | "warning" | "neutral" => {
    if (!settings?.deploymentEnabled) return "neutral";
    if (settings.enabled) return "success";
    return "warning";
  };

  const statusLabel = (): string => {
    if (!settings?.deploymentEnabled) return "Locked";
    if (settings.enabled) return "On";
    return "Off";
  };

  const handleToggle = async (checked: boolean) => {
    if (!settings?.canToggle) return;
    const previous = settings.enabled;
    setSettings((s) => (s ? { ...s, enabled: checked } : s));
    setSaving(true);
    setError(null);
    try {
      await updateMcpSettings(checked);
      toast.success(checked ? "MCP enabled" : "MCP disabled");
    } catch (err) {
      setSettings((s) => (s ? { ...s, enabled: previous } : s));
      setError(getAdminApiErrorMessage(err, "Failed to update MCP settings"));
    } finally {
      setSaving(false);
    }
  };

  if (loading) {
    return <AdminSectionSkeleton rows={2} />;
  }

  return (
    <AdminSection
      icon={Bot}
      title="Model Context Protocol (MCP)"
      description="Let AI agents call PolyBucket over the MCP HTTP endpoint using scoped API keys."
      status={
        settings ? (
          <StatusPill tone={statusTone()}>{statusLabel()}</StatusPill>
        ) : null
      }
    >
      {error && (
        <AdminNotice tone="warning" className="mt-3">
          {error}
        </AdminNotice>
      )}

      {settings && !settings.deploymentEnabled && (
        <AdminNotice tone="info" className="mt-3">
          MCP is not registered in this deployment. Set{" "}
          <code className="text-white/80">Mcp__Enabled=true</code> and restart
          the API before you can turn MCP on from here.
        </AdminNotice>
      )}

      {settings ? (
        <>
          <AdminToggle
            label="Enable MCP"
            description="When off, requests to the MCP path return 404 even if the API started with MCP support."
            checked={settings.enabled ?? false}
            disabled={!settings.canToggle || saving}
            onCheckedChange={(v) => void handleToggle(v)}
          />
          <AdminField
            label="Endpoint path"
            description="Configured at deploy time. Clients connect to this path on the API host."
            controlClassName="md:max-w-md"
          >
            <Input
              variant="glass"
              readOnly
              value={settings.endpointPath ?? "/mcp"}
              className="font-mono text-white"
            />
          </AdminField>
        </>
      ) : (
        !error && (
          <p className="py-6 text-sm text-white/60">MCP settings are unavailable.</p>
        )
      )}
    </AdminSection>
  );
}