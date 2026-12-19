"use client";

import { useCallback, useEffect, useState } from "react";
import { KeyRound } from "lucide-react";
import { toast } from "sonner";
import {
  AdminField,
  AdminNotice,
  AdminSection,
  AdminSectionFooter,
  AdminSectionSkeleton,
  StatusPill,
} from "@/components/admin/kit";
import { Button } from "@/components/primitives/button";
import {
  API_KEY_ROLE_TIERS,
  API_KEY_SCOPE_CATALOG,
  audienceLabel,
  authLevelRank,
  type ApiKeyAuthLevel,
  type ApiKeyCreationAudience,
  type ApiKeyRoleTier,
} from "@/lib/services/apiKeyCatalog";
import {
  getApiKeyPolicy,
  updateApiKeyPolicy,
  type ApiKeyPolicyDto,
  getApiKeyErrorMessage,
} from "@/lib/services/apiKeyService";

const AUDIENCE_OPTIONS: { value: ApiKeyCreationAudience; label: string }[] = [
  { value: "off", label: "Off" },
  { value: "admins", label: "Admins only" },
  { value: "moderators", label: "Moderators and admins" },
  { value: "allUsers", label: "Everyone" },
];

const AUTH_LEVEL_OPTIONS: { value: ApiKeyAuthLevel; label: string }[] = [
  { value: "read", label: "Read" },
  { value: "write", label: "Write" },
  { value: "admin", label: "Admin" },
];

export function ApiKeyPolicySection() {
  const [policy, setPolicy] = useState<ApiKeyPolicyDto | null>(null);
  const [baseline, setBaseline] = useState<ApiKeyPolicyDto | null>(null);
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const load = useCallback(async () => {
    try {
      setLoading(true);
      setError(null);
      const result = await getApiKeyPolicy();
      setPolicy(result);
      setBaseline(result);
    } catch (err) {
      setPolicy(null);
      setBaseline(null);
      setError(getApiKeyErrorMessage(err, "Failed to load API key policy"));
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    void load();
  }, [load]);

  const dirty =
    policy &&
    baseline &&
    JSON.stringify(policy) !== JSON.stringify(baseline);

  const setAudience = (creationAudience: ApiKeyCreationAudience) => {
    setPolicy((p) => (p ? { ...p, creationAudience } : p));
  };

  const setMaxAuthLevel = (tier: ApiKeyRoleTier, maxAuthLevel: ApiKeyAuthLevel) => {
    setPolicy((p) => {
      if (!p) return p;
      const ceiling = p.ceilings[tier];
      const filteredScopes = ceiling.scopes.filter((scopeId) => {
        const def = API_KEY_SCOPE_CATALOG.find((s) => s.id === scopeId);
        return def && authLevelRank(def.authLevel) <= authLevelRank(maxAuthLevel);
      });
      return {
        ...p,
        ceilings: {
          ...p.ceilings,
          [tier]: { maxAuthLevel, scopes: filteredScopes },
        },
      };
    });
  };

  const toggleScope = (tier: ApiKeyRoleTier, scopeId: string, checked: boolean) => {
    setPolicy((p) => {
      if (!p) return p;
      const ceiling = p.ceilings[tier];
      const scopes = new Set(ceiling.scopes);
      if (checked) {
        scopes.add(scopeId);
      } else {
        scopes.delete(scopeId);
      }
      return {
        ...p,
        ceilings: {
          ...p.ceilings,
          [tier]: { ...ceiling, scopes: [...scopes] },
        },
      };
    });
  };

  const handleSave = async () => {
    if (!policy) return;
    const previous = baseline;
    setSaving(true);
    setError(null);
    try {
      const saved = await updateApiKeyPolicy(policy);
      setPolicy(saved);
      setBaseline(saved);
      toast.success("API key policy saved");
    } catch (err) {
      setPolicy(previous);
      setError(getApiKeyErrorMessage(err, "Failed to save API key policy"));
    } finally {
      setSaving(false);
    }
  };

  if (loading) {
    return <AdminSectionSkeleton rows={4} />;
  }

  return (
    <AdminSection
      icon={KeyRound}
      title="API keys"
      description="Control who can create API keys and which MCP scopes each role may grant."
      status={
        policy ? (
          <StatusPill tone={policy.creationAudience === "off" ? "neutral" : "success"}>
            {audienceLabel(policy.creationAudience)}
          </StatusPill>
        ) : null
      }
    >
      {error && (
        <AdminNotice tone="warning" className="mt-3">
          {error}
        </AdminNotice>
      )}

      {policy ? (
        <>
          <AdminField label="Who can create keys" description="Applies to new keys only. Existing keys can still be revoked.">
            <div className="flex flex-wrap gap-2">
              {AUDIENCE_OPTIONS.map((opt) => (
                <Button
                  key={opt.value}
                  type="button"
                  variant={policy.creationAudience === opt.value ? "default" : "outline"}
                  size="sm"
                  disabled={saving}
                  onClick={() => setAudience(opt.value)}
                >
                  {opt.label}
                </Button>
              ))}
            </div>
          </AdminField>

          {API_KEY_ROLE_TIERS.map((tier) => {
            const ceiling = policy.ceilings[tier];
            return (
              <AdminField
                key={tier}
                label={`${tier} ceiling`}
                description="Maximum auth level and scopes users at this tier may put on a key."
              >
                <div className="space-y-3">
                  <div className="flex flex-wrap gap-2">
                    {AUTH_LEVEL_OPTIONS.map((opt) => (
                      <Button
                        key={opt.value}
                        type="button"
                        variant={ceiling.maxAuthLevel === opt.value ? "default" : "outline"}
                        size="sm"
                        disabled={saving}
                        onClick={() => setMaxAuthLevel(tier, opt.value)}
                      >
                        {opt.label}
                      </Button>
                    ))}
                  </div>
                  <ul className="space-y-2">
                    {API_KEY_SCOPE_CATALOG.map((scope) => {
                      const disabled =
                        authLevelRank(scope.authLevel) > authLevelRank(ceiling.maxAuthLevel);
                      const checked = ceiling.scopes.includes(scope.id);
                      return (
                        <li key={scope.id} className="flex items-center gap-2 text-sm text-white/80">
                          <input
                            type="checkbox"
                            className="size-4 rounded border-white/20 bg-white/5"
                            checked={checked}
                            disabled={disabled || saving}
                            onChange={(e) => toggleScope(tier, scope.id, e.target.checked)}
                            aria-label={scope.label}
                          />
                          <span className={disabled ? "text-white/40" : undefined}>{scope.label}</span>
                          <span className="text-xs uppercase text-white/40">{scope.authLevel}</span>
                        </li>
                      );
                    })}
                  </ul>
                </div>
              </AdminField>
            );
          })}

          <AdminSectionFooter>
            <Button type="button" disabled={!dirty || saving} onClick={() => void handleSave()}>
              {saving ? "Saving…" : "Save policy"}
            </Button>
          </AdminSectionFooter>
        </>
      ) : (
        !error && <p className="py-6 text-sm text-white/60">API key policy is unavailable.</p>
      )}
    </AdminSection>
  );
}