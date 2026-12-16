"use client";

import { useRef, useState } from "react";
import { Github, KeyRound, LogIn, Lock, Mail, Plug, ShieldCheck } from "lucide-react";
import {
  AdminEmptyState,
  AdminField,
  AdminNotice,
  AdminPageHeader,
  AdminSection,
  AdminSectionFooter,
  AdminSubheading,
  AdminToggle,
  StatusPill,
} from "@/components/admin/kit";
import Link from "next/link";
import { Input } from "@/components/primitives/input";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
import {
  getAuthenticationSettings,
  updateAuthenticationSettings,
  getOAuthProviders,
} from "@/lib/services/adminService";
import { useAdminQuery } from "@/lib/hooks/use-admin-query";
import { useAdminMutation } from "@/lib/hooks/use-admin-mutation";
import type { AuthenticationSettings as AuthSettingsType } from "@/lib/api/client";
import { LoginMethod } from "@/lib/api/client";
import {
  ListRowSkeleton,
  SettingsSectionsSkeleton,
} from "@/components/ui/skeletons";

const providerIcons: Record<string, React.ComponentType<{ className?: string }>> = {
  Google: Mail,
  GitHub: Github,
};

function getProviderIcon(name?: string) {
  if (!name) return Lock;
  for (const [key, Icon] of Object.entries(providerIcons)) {
    if (name.toLowerCase().includes(key.toLowerCase())) return Icon;
  }
  return Lock;
}

export function AuthTab() {
  const {
    data: authSettings,
    isLoading: loadingAuth,
    error: authError,
    refetch: refetchAuth,
  } = useAdminQuery(getAuthenticationSettings);

  const {
    data: oauthProviders,
    isLoading: loadingOAuth,
    error: oauthError,
  } = useAdminQuery(getOAuthProviders);

  const saveFailedRef = useRef(false);

  const updateMutation = useAdminMutation(
    (s: AuthSettingsType) => updateAuthenticationSettings(s),
    {
      onSuccess: () => {
        saveFailedRef.current = false;
        void refetchAuth();
      },
      onError: () => {
        saveFailedRef.current = true;
      },
      successMessage: "Authentication settings saved",
    }
  );

  const [form, setForm] = useState<Partial<AuthSettingsType>>({});
  const [dirty, setDirty] = useState(false);

  const merged = { ...authSettings, ...form };

  const handleChange = (updates: Partial<AuthSettingsType>) => {
    setForm((p) => ({ ...p, ...updates }));
    setDirty(true);
  };

  const handleSave = async () => {
    if (!merged) return;
    saveFailedRef.current = false;
    await updateMutation.mutate({
      ...merged,
    } as AuthSettingsType);
    if (saveFailedRef.current) return;
    setDirty(false);
    setForm({});
  };

  const isLoading = loadingAuth;
  const error = authError ?? oauthError;

  if (isLoading) {
    return (
      <SettingsSectionsSkeleton
        sections={2}
        togglesPerSection={4}
        pageTitleWidth="w-52"
      />
    );
  }

  return (
    <div className="space-y-6">
      <AdminPageHeader
        eyebrow="Admin / Security"
        title="Authentication"
        description="Choose how people sign in, how strong their passwords must be, and which outside providers are allowed."
      />

      {error && <AdminNotice tone="danger">{error}</AdminNotice>}

      <AdminSection
        icon={LogIn}
        title="Login Configuration"
        description="How users can sign in"
      >
        {merged && (
          <>
            <AdminField
              label="Login method"
              description="Allow email, username, or both"
            >
              <Select
                value={merged.loginMethod ?? LoginMethod.Email}
                onValueChange={(v) =>
                  handleChange({
                    loginMethod: v as LoginMethod,
                    allowEmailLogin:
                      v === LoginMethod.Email || v === LoginMethod.Both,
                    allowUsernameLogin:
                      v === LoginMethod.Username || v === LoginMethod.Both,
                  })
                }
              >
                <SelectTrigger variant="glass" className="w-full text-white">
                  <SelectValue />
                </SelectTrigger>
                <SelectContent variant="glass">
                  <SelectItem value={LoginMethod.Email}>Email only</SelectItem>
                  <SelectItem value={LoginMethod.Username}>
                    Username only
                  </SelectItem>
                  <SelectItem value={LoginMethod.Both}>
                    Email or username
                  </SelectItem>
                </SelectContent>
              </Select>
            </AdminField>
            <p className="py-4 text-sm text-white/60">
              Require email verification is configured under{" "}
              <Link
                href="/admin/system?tab=email"
                className="font-medium text-primary hover:underline"
              >
                System → Email
              </Link>
              , where you can test delivery before enabling it.
            </p>
            <AdminSectionFooter
              onSave={handleSave}
              isSaving={updateMutation.isLoading}
              isDirty={dirty}
            />
          </>
        )}
      </AdminSection>

      <AdminSection
        icon={KeyRound}
        title="Password Policy"
        description="Configure password requirements and lockout"
      >
        {merged && (
          <>
            <AdminSubheading>Passwords</AdminSubheading>
            <AdminField
              label="Minimum password length"
              description="Minimum number of characters required"
              controlClassName="md:max-w-40"
            >
              <Input
                variant="glass"
                type="number"
                min={6}
                max={128}
                value={merged.passwordMinLength ?? 8}
                onChange={(e) =>
                  handleChange({
                    passwordMinLength: parseInt(e.target.value, 10) || 8,
                  })
                }
                className="text-white"
              />
            </AdminField>
            <AdminToggle
              label="Require strong passwords"
              description="Enforce uppercase, numbers, and special characters"
              checked={merged.requireStrongPasswords ?? false}
              onCheckedChange={(v) =>
                handleChange({ requireStrongPasswords: v })
              }
            />
            <AdminSubheading>Lockout</AdminSubheading>
            <AdminField
              label="Max failed login attempts"
              description="Lock account after this many failed attempts"
              controlClassName="md:max-w-40"
            >
              <Input
                variant="glass"
                type="number"
                min={0}
                value={merged.maxFailedLoginAttempts ?? 5}
                onChange={(e) =>
                  handleChange({
                    maxFailedLoginAttempts: parseInt(e.target.value, 10) || 0,
                  })
                }
                className="text-white"
              />
            </AdminField>
            <AdminField
              label="Lockout duration (minutes)"
              description="How long the account stays locked"
              controlClassName="md:max-w-40"
            >
              <Input
                variant="glass"
                type="number"
                min={0}
                value={merged.lockoutDurationMinutes ?? 15}
                onChange={(e) =>
                  handleChange({
                    lockoutDurationMinutes:
                      parseInt(e.target.value, 10) || 0,
                  })
                }
                className="text-white"
              />
            </AdminField>
            <AdminSectionFooter
              onSave={handleSave}
              isSaving={updateMutation.isLoading}
              isDirty={dirty}
            />
          </>
        )}
      </AdminSection>

      <AdminSection
        icon={ShieldCheck}
        title="OAuth Providers"
        description="Configure external login providers"
      >
        {loadingOAuth ? (
          <div className="pt-4">
            <ListRowSkeleton count={3} />
          </div>
        ) : oauthProviders && oauthProviders.length > 0 ? (
          <div className="grid gap-3 pt-4 md:grid-cols-2">
            {oauthProviders.map((p) => {
              const Icon = getProviderIcon(p.providerName);
              return (
                <div
                  key={p.providerName ?? p.pluginId ?? "unknown"}
                  className="rounded-xl border border-white/10 bg-white/[0.04] p-4"
                >
                  <div className="flex items-start justify-between gap-3">
                    <div className="flex min-w-0 items-center gap-3">
                      <span
                        className="flex size-10 shrink-0 items-center justify-center rounded-lg bg-white/10 text-white/85"
                        aria-hidden
                      >
                        <Icon className="size-5" />
                      </span>
                      <div className="min-w-0">
                        <p className="truncate font-medium text-white">
                          {p.providerName ?? p.pluginName ?? "Unknown"}
                        </p>
                        <p className="truncate text-sm text-white/50">
                          {p.pluginName && p.pluginName !== p.providerName
                            ? p.pluginName
                            : "OAuth provider"}
                        </p>
                      </div>
                    </div>
                    <StatusPill tone={p.isEnabled ? "success" : "neutral"}>
                      {p.isEnabled ? "Enabled" : "Disabled"}
                    </StatusPill>
                  </div>
                  <dl className="mt-4 space-y-1 text-sm">
                    <div className="flex justify-between gap-3">
                      <dt className="text-white/50">Client ID</dt>
                      <dd className="font-mono text-white/75">
                        {p.clientId ? "••••••••" : "Not configured"}
                      </dd>
                    </div>
                    <div className="flex justify-between gap-3">
                      <dt className="text-white/50">Redirect</dt>
                      <dd className="text-white/75">Set in plugin settings</dd>
                    </div>
                  </dl>
                  <p className="mt-3 text-xs text-white/45">
                    The client ID and secret live in the plugin configuration.{" "}
                    <Link href="/admin/plugins" className="text-primary hover:underline">
                      Open Plugins
                    </Link>
                  </p>
                </div>
              );
            })}
          </div>
        ) : (
          <AdminEmptyState
            icon={Plug}
            title="No OAuth providers installed"
            description="Install an OAuth plugin to let people sign in with Google, GitHub, or another provider."
            action={
              <Link
                href="/admin/plugins"
                className="text-sm font-medium text-primary hover:underline"
              >
                Browse plugins
              </Link>
            }
          />
        )}
      </AdminSection>
    </div>
  );
}
