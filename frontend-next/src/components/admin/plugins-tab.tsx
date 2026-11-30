"use client";

import { Puzzle, ChevronDown, ChevronUp, RefreshCw } from "lucide-react";
import {
  AdminEmptyState,
  AdminPageHeader,
  AdminSection,
  AdminTabs,
  AdminTabsContent,
  AdminTabsList,
  AdminTabsTrigger,
  StatusPill,
} from "@/components/admin/kit";
import { useTabParam } from "@/lib/hooks/use-tab-param";
import { cn } from "@/lib/utils";
import { Button } from "@/components/primitives/button";
import { getPlugins } from "@/lib/plugins/registry";
import { reloadPlugins } from "@/lib/services/adminService";
import { MarketplacePluginsSection } from "@/components/admin/marketplace-plugins-section";
import { useState } from "react";
import { toast } from "sonner";

const PLUGIN_TABS = ["installed", "marketplace"] as const;

export function PluginsTab() {
  const [activeTab, setActiveTab] = useTabParam("installed", PLUGIN_TABS);
  const plugins = getPlugins();
  const [expandedId, setExpandedId] = useState<string | null>(null);
  const [reloading, setReloading] = useState(false);

  const handleReload = async () => {
    if (!window.confirm("Reload all server plugins? This may briefly interrupt plugin features.")) {
      return;
    }
    setReloading(true);
    try {
      await reloadPlugins();
      toast.success("Plugins reloaded");
    } catch {
      toast.error("Failed to reload plugins");
    } finally {
      setReloading(false);
    }
  };

  return (
    <div className="min-w-0">
      <AdminPageHeader
        eyebrow="Admin / Extensions"
        title="Plugins"
        description="See what is loaded on this instance and browse plugins you can add."
      />

      <AdminTabs value={activeTab} onValueChange={setActiveTab} className="w-full">
        <AdminTabsList aria-label="Plugin sections">
          <AdminTabsTrigger value="installed">Installed</AdminTabsTrigger>
          <AdminTabsTrigger value="marketplace">Marketplace</AdminTabsTrigger>
        </AdminTabsList>
        <AdminTabsContent value="installed">
          <AdminSection
            icon={Puzzle}
            title="Installed Plugins"
            description="Plugins loaded in this instance"
            actions={
              <Button
                variant="outline"
                size="sm"
                onClick={handleReload}
                disabled={reloading}
              >
                <RefreshCw className={cn("size-4", reloading && "animate-spin")} />
                {reloading ? "Reloading…" : "Reload plugins"}
              </Button>
            }
            bodyClassName="pt-4"
          >
            {plugins.length === 0 ? (
              <div className="rounded-xl border border-dashed border-white/15">
                <AdminEmptyState
                  icon={Puzzle}
                  title="No plugins installed"
                  description="The core plugin provides default functionality."
                />
              </div>
            ) : (
              <ul className="space-y-3">
                {plugins.map((plugin) => {
                  const isExpanded = expandedId === plugin.id;
                  const panelId = `plugin-panel-${plugin.id}`;
                  return (
                    <li
                      key={plugin.id}
                      className="overflow-hidden rounded-xl border border-white/10 bg-white/[0.04]"
                    >
                      <div className="flex items-center justify-between gap-3 p-4">
                        <div className="flex min-w-0 items-center gap-3">
                          <span
                            className="flex size-10 shrink-0 items-center justify-center rounded-lg bg-white/10 text-white/85"
                            aria-hidden
                          >
                            <Puzzle className="size-5" />
                          </span>
                          <div className="min-w-0">
                            <p className="truncate font-medium text-white">
                              {plugin.name}
                            </p>
                            <p className="truncate font-mono text-xs text-white/50">
                              {plugin.id}
                              {plugin.version && ` v${plugin.version}`}
                            </p>
                          </div>
                        </div>
                        <div className="flex shrink-0 items-center gap-2">
                          <StatusPill tone="success">Active</StatusPill>
                          <Button
                            variant="ghost"
                            size="icon"
                            aria-label={`${isExpanded ? "Hide" : "Show"} details for ${plugin.name}`}
                            aria-expanded={isExpanded}
                            aria-controls={panelId}
                            onClick={() =>
                              setExpandedId(isExpanded ? null : plugin.id)
                            }
                          >
                            {isExpanded ? (
                              <ChevronUp className="size-4" />
                            ) : (
                              <ChevronDown className="size-4" />
                            )}
                          </Button>
                        </div>
                      </div>
                      {isExpanded && (
                        <div
                          id={panelId}
                          className="space-y-1 border-t border-white/[0.08] bg-black/15 px-4 py-3 text-sm text-white/70"
                        >
                          <p>
                            Plugins are loaded at startup. Enable/disable
                            requires a server restart.
                          </p>
                          {plugin.contributions.adminNavItems &&
                            plugin.contributions.adminNavItems.length > 0 && (
                              <p>
                                Contributes{" "}
                                {plugin.contributions.adminNavItems.length} admin
                                nav item(s).
                              </p>
                            )}
                        </div>
                      )}
                    </li>
                  );
                })}
              </ul>
            )}
          </AdminSection>
        </AdminTabsContent>
        <AdminTabsContent value="marketplace">
          <MarketplacePluginsSection />
        </AdminTabsContent>
      </AdminTabs>
    </div>
  );
}
