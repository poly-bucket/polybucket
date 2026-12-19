"use client";

import { useState, useEffect, useCallback } from "react";
import { ExternalLink, KeyRound, ListChecks, RefreshCw } from "lucide-react";
import { ApiKeyPolicySection } from "@/components/admin/api-key-policy-section";
import { McpSettingsSection } from "@/components/admin/mcp-settings-section";
import Link from "next/link";
import { toast } from "sonner";
import { Button } from "@/components/primitives/button";
import { Input } from "@/components/primitives/input";
import { EmailSettingsSection } from "@/components/admin/email-settings-section";
import { StorageSettingsSection } from "@/components/admin/storage-settings-section";
import { SiteSettingsSection } from "@/components/admin/site-settings-section";
import { EmailOutboxSection } from "@/components/admin/email-outbox-section";
import {
  AdminField,
  AdminNotice,
  AdminPageHeader,
  AdminSection,
  AdminSectionFooter,
  AdminSectionSkeleton,
  AdminTabs,
  AdminTabsContent,
  AdminTabsList,
  AdminTabsTrigger,
  AdminToggle,
  StatusPill,
} from "@/components/admin/kit";
import {
  getTokenSettings,
  updateTokenSettings,
  getSetupStatus,
  getAdminApiErrorMessage,
} from "@/lib/services/adminService";
import type { TokenSettings } from "@/lib/api/client";
import { useAuth } from "@/contexts/AuthContext";
import { useTabParam } from "@/lib/hooks/use-tab-param";
import { cn } from "@/lib/utils";

const TABS = ["general", "storage", "email", "sessions", "mcp"] as const;

function SetupStatusSection({
  status,
  loading,
  onRefresh,
}: {
  status: {
    isFirstTimeSetup?: boolean;
    completedSteps?: number;
    totalSteps?: number;
  } | null;
  loading: boolean;
  onRefresh: () => void;
}) {
  const completed = status?.completedSteps ?? 0;
  const total = status?.totalSteps ?? 0;
  const percent = total > 0 ? Math.round((completed / total) * 100) : 0;
  const incomplete = Boolean(status?.isFirstTimeSetup);

  return (
    <AdminSection
      icon={ListChecks}
      title="Setup Status"
      description="Progress through the first-time setup wizard."
      status={
        loading ? null : (
          <StatusPill tone={incomplete ? "warning" : "success"}>
            {incomplete ? "Setup incomplete" : "Setup completed"}
          </StatusPill>
        )
      }
    >
      <div className="pt-4">
        <div className="mb-2 flex items-baseline justify-between text-sm">
          <span className="text-white/70">Steps completed</span>
          <span className="font-mono tabular-nums text-white">
            {completed}/{total}
          </span>
        </div>
        <div
          className="admin-ruler h-1.5 overflow-hidden rounded-full bg-white/10"
          role="progressbar"
          aria-label="Setup wizard progress"
          aria-valuemin={0}
          aria-valuemax={100}
          aria-valuenow={percent}
        >
          <div
            className={cn(
              "h-full rounded-full transition-[width] duration-500",
              incomplete ? "bg-amber-300" : "bg-emerald-400"
            )}
            style={{ width: `${percent}%` }}
          />
        </div>
        <div className="mt-5 flex flex-wrap gap-2">
          <Button asChild variant="outline" size="sm">
            <Link href="/setup">
              <ExternalLink className="size-4" />
              {incomplete ? "Continue Setup" : "Access Setup"}
            </Link>
          </Button>
          <Button variant="ghost" size="sm" onClick={onRefresh}>
            <RefreshCw className="size-4" />
            Refresh
          </Button>
        </div>
      </div>
    </AdminSection>
  );
}

export function SystemTab() {
  const { refreshUserFromMe } = useAuth();
  const [activeTab, setActiveTab] = useTabParam("general", TABS);
  const [tokenSettings, setTokenSettings] = useState<TokenSettings | null>(null);
  const [setupStatus, setSetupStatus] = useState<{
    isFirstTimeSetup?: boolean;
    completedSteps?: number;
    totalSteps?: number;
  } | null>(null);
  const [loading, setLoading] = useState(true);
  const [savingToken, setSavingToken] = useState(false);
  const [tokenDirty, setTokenDirty] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [tokenError, setTokenError] = useState<string | null>(null);

  const fetchData = useCallback(async () => {
    try {
      setLoading(true);
      setError(null);
      setTokenError(null);

      const [tokenResult, statusResult] = await Promise.allSettled([
        getTokenSettings(),
        getSetupStatus(),
      ]);

      if (statusResult.status === "fulfilled") {
        setSetupStatus(statusResult.value ?? null);
      } else {
        setError(
          getAdminApiErrorMessage(
            statusResult.reason,
            "Failed to load setup status"
          )
        );
      }

      if (tokenResult.status === "fulfilled") {
        setTokenSettings(tokenResult.value ?? null);
      } else {
        setTokenSettings(null);
        setTokenError(
          getAdminApiErrorMessage(
            tokenResult.reason,
            "Failed to load token settings"
          )
        );
      }
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    void refreshUserFromMe().finally(() => {
      void fetchData();
    });
  }, [fetchData, refreshUserFromMe]);

  const handleTokenChange = (updates: Partial<TokenSettings>) => {
    setTokenSettings((prev) =>
      prev ? ({ ...prev, ...updates } as TokenSettings) : null
    );
    setTokenDirty(true);
  };

  const saveToken = async () => {
    if (!tokenSettings) return;
    setSavingToken(true);
    setTokenError(null);
    try {
      await updateTokenSettings(tokenSettings);
      setTokenDirty(false);
      toast.success("Token settings saved");
    } catch (err) {
      setTokenError(
        getAdminApiErrorMessage(err, "Failed to save token settings")
      );
    } finally {
      setSavingToken(false);
    }
  };

  return (
    <div className="min-w-0">
      <AdminPageHeader
        eyebrow="Admin / Configuration"
        title="System Settings"
        description="Name your instance, connect storage and email, and decide how long people stay signed in."
      />

      {error && (
        <AdminNotice tone="danger" className="mb-6">
          {error}
        </AdminNotice>
      )}

      <AdminTabs value={activeTab} onValueChange={setActiveTab}>
        <AdminTabsList aria-label="System settings sections">
          <AdminTabsTrigger value="general">General</AdminTabsTrigger>
          <AdminTabsTrigger value="storage">Storage</AdminTabsTrigger>
          <AdminTabsTrigger value="email">Email</AdminTabsTrigger>
          <AdminTabsTrigger value="sessions">Sessions</AdminTabsTrigger>
          <AdminTabsTrigger value="mcp">MCP</AdminTabsTrigger>
        </AdminTabsList>

        <AdminTabsContent value="general">
          <SiteSettingsSection />
          <SetupStatusSection
            status={setupStatus}
            loading={loading}
            onRefresh={() => void fetchData()}
          />
        </AdminTabsContent>

        <AdminTabsContent value="storage">
          <StorageSettingsSection />
        </AdminTabsContent>

        <AdminTabsContent value="email">
          <EmailSettingsSection />
          <EmailOutboxSection />
        </AdminTabsContent>

        <AdminTabsContent value="sessions">
          {loading ? (
            <AdminSectionSkeleton rows={3} />
          ) : (
            <AdminSection
              icon={KeyRound}
              title="Token Settings"
              description="How long sign-in sessions last before people have to sign in again."
            >
              {tokenError && (
                <AdminNotice tone="warning" className="mt-3">
                  {tokenError}
                </AdminNotice>
              )}
              {tokenSettings ? (
                <>
                  <AdminField
                    label="Access token expiry (hours)"
                    description="How long one access token stays valid. A shorter window limits the damage if a token leaks."
                    controlClassName="md:max-w-40"
                  >
                    <Input
                      variant="glass"
                      type="number"
                      min={1}
                      value={tokenSettings.accessTokenExpiryHours ?? ""}
                      onChange={(e) =>
                        handleTokenChange({
                          accessTokenExpiryHours: parseInt(e.target.value, 10) || undefined,
                        })
                      }
                      className="text-white"
                    />
                  </AdminField>
                  <AdminField
                    label="Refresh token expiry (days)"
                    description="How long someone can stay signed in without visiting."
                    controlClassName="md:max-w-40"
                  >
                    <Input
                      variant="glass"
                      type="number"
                      min={1}
                      value={tokenSettings.refreshTokenExpiryDays ?? ""}
                      onChange={(e) =>
                        handleTokenChange({
                          refreshTokenExpiryDays: parseInt(e.target.value, 10) || undefined,
                        })
                      }
                      className="text-white"
                    />
                  </AdminField>
                  <AdminToggle
                    label="Enable refresh tokens"
                    description="Keep people signed in across visits. Turn off to end every session when its access token expires."
                    checked={tokenSettings.enableRefreshTokens ?? false}
                    onCheckedChange={(v) =>
                      handleTokenChange({ enableRefreshTokens: v })
                    }
                  />
                  <AdminSectionFooter
                    onSave={saveToken}
                    isSaving={savingToken}
                    isDirty={tokenDirty}
                  />
                </>
              ) : (
                !tokenError && (
                  <p className="py-6 text-sm text-white/60">
                    Token settings are unavailable.
                  </p>
                )
              )}
            </AdminSection>
          )}
        </AdminTabsContent>

        <AdminTabsContent value="mcp">
          <div className="space-y-6">
            <McpSettingsSection />
            <ApiKeyPolicySection />
          </div>
        </AdminTabsContent>
      </AdminTabs>
    </div>
  );
}
