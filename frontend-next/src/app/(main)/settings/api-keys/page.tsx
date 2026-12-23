"use client";

import { useCallback, useEffect, useMemo, useState } from "react";
import { KeyRound } from "lucide-react";
import { toast } from "sonner";
import {
  AdminField,
  AdminNotice,
  AdminPageHeader,
  AdminSection,
  AdminSectionFooter,
  AdminSectionSkeleton,
} from "@/components/admin/kit";
import { Button } from "@/components/primitives/button";
import { Input } from "@/components/primitives/input";
import { authLevelRank, parseAuthLevel } from "@/lib/services/apiKeyCatalog";
import {
  createApiKey,
  getApiKeyErrorMessage,
  getApiKeyOptions,
  listApiKeys,
  revokeApiKey,
  type ApiKeySummaryDto,
  type ApiKeyUserOptionsDto,
  type CreateApiKeyResponseDto,
} from "@/lib/services/apiKeyService";

function groupScopesByAuth(options: ApiKeyUserOptionsDto) {
  const groups = new Map<string, typeof options.scopes>();
  for (const scope of options.scopes) {
    const key = scope.authLevel;
    const list = groups.get(key) ?? [];
    list.push(scope);
    groups.set(key, list);
  }
  return [...groups.entries()].sort(
    (a, b) => authLevelRank(parseAuthLevel(a[0])) - authLevelRank(parseAuthLevel(b[0]))
  );
}

export default function ApiKeysSettingsPage() {
  const [options, setOptions] = useState<ApiKeyUserOptionsDto | null>(null);
  const [keys, setKeys] = useState<ApiKeySummaryDto[]>([]);
  const mcpPath = "/mcp";
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [name, setName] = useState("");
  const [expiresAt, setExpiresAt] = useState("");
  const [selectedScopes, setSelectedScopes] = useState<string[]>([]);
  const [created, setCreated] = useState<CreateApiKeyResponseDto | null>(null);

  const minExpiresAtLocal = useMemo(() => {
    const now = new Date();
    const offsetMs = now.getTimezoneOffset() * 60_000;
    return new Date(now.getTime() - offsetMs).toISOString().slice(0, 16);
  }, []);

  const load = useCallback(async () => {
    try {
      setLoading(true);
      setError(null);
      const [opt, keyList] = await Promise.all([getApiKeyOptions(), listApiKeys()]);
      setOptions(opt);
      setKeys(keyList);
    } catch (err) {
      setError(getApiKeyErrorMessage(err, "Failed to load API keys"));
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    void load();
  }, [load]);

  const scopeGroups = useMemo(
    () => (options ? groupScopesByAuth(options) : []),
    [options]
  );

  const toggleScope = (scopeId: string, checked: boolean) => {
    setSelectedScopes((prev) => {
      const set = new Set(prev);
      if (checked) {
        set.add(scopeId);
      } else {
        set.delete(scopeId);
      }
      return [...set];
    });
  };

  const handleCreate = async () => {
    if (!name.trim() || selectedScopes.length === 0) {
      toast.error("Name and at least one scope are required");
      return;
    }
    setSaving(true);
    setError(null);
    try {
      const result = await createApiKey({
        name: name.trim(),
        scopes: selectedScopes,
        expiresAt: expiresAt ? new Date(expiresAt).toISOString() : null,
      });
      setCreated(result);
      setName("");
      setExpiresAt("");
      setSelectedScopes([]);
      toast.success("API key created");
      const keyList = await listApiKeys();
      setKeys(keyList);
    } catch (err) {
      setError(getApiKeyErrorMessage(err, "Failed to create API key"));
    } finally {
      setSaving(false);
    }
  };

  const handleRevoke = async (id: string) => {
    setSaving(true);
    try {
      await revokeApiKey(id);
      toast.success("API key revoked");
      setKeys(await listApiKeys());
    } catch (err) {
      toast.error(getApiKeyErrorMessage(err, "Failed to revoke API key"));
    } finally {
      setSaving(false);
    }
  };

  if (loading) {
    return (
      <div className="min-w-0">
        <AdminPageHeader title="API keys" description="Keys for MCP and HTTP API access." />
        <AdminSectionSkeleton rows={3} />
      </div>
    );
  }

  return (
    <div className="min-w-0">
      <AdminPageHeader
        title="API keys"
        description="Create scoped keys for MCP agents and automation."
      />

      <div className="space-y-6">
      {error && (
        <AdminNotice tone="warning">
          {error}
        </AdminNotice>
      )}

      {options && !options.canCreate && (
        <AdminNotice tone="info">
          An administrator has turned off API keys for your role.
        </AdminNotice>
      )}

      {created && (
        <AdminSection icon={KeyRound} title="New key — copy now" description="The secret is shown only once.">
          <div className="space-y-3 font-mono text-sm text-white/90">
            <p>
              <span className="text-white/50">Key: </span>
              {created.key}
            </p>
            <p className="break-all">
              <span className="text-white/50">Secret: </span>
              {created.secret}
            </p>
            <p className="break-all">
              <span className="text-white/50">Bearer: </span>
              {created.bearerToken}
            </p>
            <p className="text-white/60 text-xs font-sans">
              MCP endpoint path: <code>{mcpPath}</code> — use the bearer value in{" "}
              <code>Authorization</code> when connecting your MCP client.
            </p>
          </div>
          <AdminSectionFooter>
            <Button type="button" variant="outline" size="sm" onClick={() => setCreated(null)}>
              Dismiss
            </Button>
          </AdminSectionFooter>
        </AdminSection>
      )}

      {options?.canCreate && (
        <AdminSection icon={KeyRound} title="Create key" description="Choose scopes allowed for your role.">
          <AdminField label="Name">
            <Input variant="glass" value={name} onChange={(e) => setName(e.target.value)} />
          </AdminField>
          <AdminField label="Expires (optional)" description="Leave empty for no expiry.">
            <Input
              variant="glass"
              type="datetime-local"
              min={minExpiresAtLocal}
              value={expiresAt}
              onChange={(e) => setExpiresAt(e.target.value)}
            />
          </AdminField>
          <AdminField label="Scopes">
            <div className="space-y-4">
              {scopeGroups.map(([level, scopes]) => (
                <div key={level}>
                  <p className="mb-2 text-xs font-medium uppercase tracking-wide text-white/50">{level}</p>
                  <ul className="space-y-2">
                    {scopes.map((scope) => (
                      <li key={scope.id} className="flex items-start gap-2 text-sm text-white/80">
                        <input
                          type="checkbox"
                          className="mt-1 size-4 rounded border-white/20 bg-white/5"
                          checked={selectedScopes.includes(scope.id)}
                          onChange={(e) => toggleScope(scope.id, e.target.checked)}
                          aria-label={scope.label}
                        />
                        <span>
                          <span className="font-medium text-white">{scope.label}</span>
                          {scope.mcpTools.length > 0 && (
                            <span className="mt-0.5 block text-xs text-white/45">
                              Tools: {scope.mcpTools.join(", ")}
                            </span>
                          )}
                        </span>
                      </li>
                    ))}
                  </ul>
                </div>
              ))}
            </div>
          </AdminField>
          <AdminSectionFooter>
            <Button type="button" disabled={saving} onClick={() => void handleCreate()}>
              {saving ? "Creating…" : "Create API key"}
            </Button>
          </AdminSectionFooter>
        </AdminSection>
      )}

      <AdminSection icon={KeyRound} title="Your keys" description="Revoked keys stay listed for audit.">
        {keys.length === 0 ? (
          <p className="py-4 text-sm text-white/60">No API keys yet.</p>
        ) : (
          <ul className="divide-y divide-white/10">
            {keys.map((key) => (
              <li key={key.id} className="flex flex-col gap-2 py-4 sm:flex-row sm:items-center sm:justify-between">
                <div>
                  <p className="font-medium text-white">{key.name}</p>
                  <p className="font-mono text-xs text-white/50">{key.key}</p>
                  <p className="mt-1 text-xs text-white/60">
                    Scopes: {(key.effectiveScopes.length ? key.effectiveScopes : key.scopes).join(", ") || "none"}
                    {key.effectiveScopes.length !== key.scopes.length && key.scopes.length > 0 && (
                      <span className="text-amber-400/80"> (policy reduced)</span>
                    )}
                  </p>
                  <p className="text-xs text-white/40">
                    {key.revokedAt
                      ? "Revoked"
                      : key.isActive
                        ? `Last used ${key.lastUsedAt ? new Date(key.lastUsedAt).toLocaleString() : "never"}`
                        : "Inactive"}
                  </p>
                </div>
                {!key.revokedAt && key.isActive && (
                  <Button
                    type="button"
                    variant="outline"
                    size="sm"
                    disabled={saving}
                    onClick={() => void handleRevoke(key.id)}
                  >
                    Revoke
                  </Button>
                )}
              </li>
            ))}
          </ul>
        )}
      </AdminSection>
      </div>
    </div>
  );
}