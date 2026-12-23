"use client";

import { useState, useCallback, useEffect } from "react";
import { Copy, Network, RefreshCw } from "lucide-react";
import { AdminField, AdminNotice, AdminSection, AdminSectionFooter, AdminSectionSkeleton, AdminToggle } from "@/components/admin/kit";
import { Input } from "@/components/primitives/input";
import {
  getSiteSettings,
  updateSiteSettingsMerged,
  mergeSiteSettingsPatch,
} from "@/lib/services/adminService";
import type { SiteSettingsData } from "@/lib/services/siteSettingsTypes";
import { toast } from "sonner";
import { getEmailSettings } from "@/lib/services/emailService";
import Link from "next/link";
import { Button } from "@/components/primitives/button";
import { maskInviteCode } from "@/lib/federation/maskInviteCode";
import { buildFederationInviteLink } from "@/lib/federation/inviteLink";
import { regenerateFederationInviteCode } from "@/lib/services/adminService";

type FederationInstanceSectionProps = {
  onFederationEnabledChange?: (enabled: boolean) => void;
};

export function FederationInstanceSection({
  onFederationEnabledChange,
}: FederationInstanceSectionProps) {
  const [base, setBase] = useState<SiteSettingsData | null>(null);
  const [form, setForm] = useState<SiteSettingsData | null>(null);
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [missingPublicUrl, setMissingPublicUrl] = useState(false);
  const [publicBaseUrl, setPublicBaseUrl] = useState("");
  const [regeneratingCode, setRegeneratingCode] = useState(false);

  const load = useCallback(async () => {
    try {
      setLoading(true);
      const settings = await getSiteSettings();
      setBase(settings ?? {});
      setForm(settings ?? {});
    } catch {
      toast.error("Failed to load federation settings");
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    load();
  }, [load]);

  useEffect(() => {
    onFederationEnabledChange?.(form?.enableFederation ?? false);
  }, [form?.enableFederation, onFederationEnabledChange]);

  useEffect(() => {
    if (!form?.enableFederation) {
      setMissingPublicUrl(false);
      setPublicBaseUrl("");
      return;
    }
    let cancelled = false;
    getEmailSettings()
      .then((email) => {
        if (!cancelled) {
          const url = email.publicBaseUrl?.trim() ?? "";
          setPublicBaseUrl(url);
          setMissingPublicUrl(!url);
        }
      })
      .catch(() => {
        if (!cancelled) {
          setMissingPublicUrl(false);
        }
      });
    return () => {
      cancelled = true;
    };
  }, [form?.enableFederation]);

  const patch = (updates: Partial<SiteSettingsData>) => {
    setForm((prev) => (prev ? mergeSiteSettingsPatch(prev, updates) : prev));
  };

  const isDirty =
    base && form ? JSON.stringify(base) !== JSON.stringify(form) : false;

  const copyInviteCode = async () => {
    const code = form?.federationInviteCode?.trim();
    if (!code) return;
    try {
      await navigator.clipboard.writeText(code);
      toast.success("Invite code copied");
    } catch {
      toast.error("Failed to copy invite code");
    }
  };

  const copyInviteLink = async () => {
    const code = form?.federationInviteCode?.trim();
    const link = buildFederationInviteLink(publicBaseUrl, code ?? "");
    if (!link) return;
    try {
      await navigator.clipboard.writeText(link);
      toast.success("Invite link copied");
    } catch {
      toast.error("Failed to copy invite link");
    }
  };

  const regenerateInviteCode = async () => {
    setRegeneratingCode(true);
    try {
      const result = await regenerateFederationInviteCode();
      patch({ federationInviteCode: result.federationInviteCode });
      setBase((prev) =>
        prev ? { ...prev, federationInviteCode: result.federationInviteCode } : prev
      );
      toast.success("Invite code regenerated");
    } catch {
      toast.error("Failed to regenerate invite code");
    } finally {
      setRegeneratingCode(false);
    }
  };

  const save = async () => {
    if (!form) return;
    if (form.enableFederation && !form.instanceName?.trim()) {
      toast.error("Instance name is required when federation is enabled.");
      return;
    }
    setSaving(true);
    try {
      const result = await updateSiteSettingsMerged(form);
      if (result?.success) {
        setBase(form);
        toast.success("Federation settings saved");
      } else {
        toast.error(result?.message ?? "Failed to save");
      }
    } catch {
      toast.error("Failed to save federation settings");
    } finally {
      setSaving(false);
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
      icon={Network}
      title="This instance"
      description="How this PolyBucket node identifies itself in the federation network"
    >
      <AdminToggle
        label="Enable federation"
        description="Allow peering with other PolyBucket instances"
        checked={form.enableFederation ?? false}
        onCheckedChange={(v) => patch({ enableFederation: v })}
      />
      {missingPublicUrl && (
        <AdminNotice tone="warning" title="Public site URL missing" className="my-2">
          Peer instances need a public site URL. Set it in{" "}
          <Link href="/admin/system?tab=email" className="underline hover:text-white">
            Admin → System (Email)
          </Link>{" "}
          (or configure Instance:BaseUrl on the server). Until then, catalog and
          handshake peer endpoints return 503.
        </AdminNotice>
      )}
      <AdminField label="Instance name">
        <Input
          variant="glass"
          value={form.instanceName ?? ""}
          onChange={(e) => patch({ instanceName: e.target.value })}
          className="text-white"
        />
      </AdminField>
      <AdminField label="Instance description">
        <Input
          variant="glass"
          value={form.instanceDescription ?? ""}
          onChange={(e) => patch({ instanceDescription: e.target.value })}
          className="text-white"
        />
      </AdminField>
      <AdminField label="Admin contact email">
        <Input
          variant="glass"
          type="email"
          value={form.adminContact ?? ""}
          onChange={(e) => patch({ adminContact: e.target.value })}
          className="text-white"
        />
      </AdminField>
      {form.enableFederation && (
        <AdminField
          label="Federation invite code"
          description="Federation is invite-only. Share an invite link or code with another admin so they can pair their instance with yours."
        >
          <div className="flex items-center gap-2">
            <Input
              variant="glass"
              readOnly
              aria-label="Federation invite code"
              value={maskInviteCode(form.federationInviteCode ?? "")}
              className="font-mono text-white"
            />
            <Button
              type="button"
              variant="outline"
              size="icon"
              onClick={copyInviteCode}
              disabled={!form.federationInviteCode?.trim()}
              aria-label="Copy invite code"
            >
              <Copy className="size-4" />
            </Button>
            <Button
              type="button"
              variant="outline"
              size="sm"
              onClick={copyInviteLink}
              disabled={!form.federationInviteCode?.trim() || !publicBaseUrl}
              aria-label="Copy invite link"
            >
              <Copy className="size-4" />
              Link
            </Button>
            <Button
              type="button"
              variant="outline"
              size="icon"
              onClick={regenerateInviteCode}
              disabled={regeneratingCode}
              aria-label="Regenerate invite code"
            >
              <RefreshCw className="size-4" />
            </Button>
          </div>
        </AdminField>
      )}
      <AdminSectionFooter onSave={save} isSaving={saving} isDirty={isDirty} />
    </AdminSection>
  );
}
