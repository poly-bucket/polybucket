"use client";

import { useCallback, useEffect, useState } from "react";
import { Input } from "@/components/primitives/input";
import { Button } from "@/components/primitives/button";
import { Download, Link2, Store } from "lucide-react";
import {
  AdminEmptyState,
  AdminSearchInput,
  AdminSection,
  AdminToolbar,
} from "@/components/admin/kit";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
import { TableRowsSkeleton } from "@/components/ui/skeletons";
import { DataTablePagination } from "@/components/primitives/pagination";
import {
  browseMarketplacePlugins,
  getMarketplaceBaseUrl,
  installMarketplacePlugin,
  updateMarketplaceBaseUrl,
  type MarketplaceCatalogItem,
} from "@/lib/services/pluginsAdminService";
import { toast } from "sonner";

export function MarketplacePluginsSection() {
  const [baseUrl, setBaseUrl] = useState("");
  const [baseUrlDraft, setBaseUrlDraft] = useState("");
  const [search, setSearch] = useState("");
  const [targetFilter, setTargetFilter] = useState("");
  const [page, setPage] = useState(1);
  const [pageSize] = useState(10);
  const [totalPages, setTotalPages] = useState(1);
  const [plugins, setPlugins] = useState<MarketplaceCatalogItem[]>([]);
  const [loading, setLoading] = useState(true);
  const [installingId, setInstallingId] = useState<string | null>(null);

  const loadBaseUrl = useCallback(async () => {
    const url = await getMarketplaceBaseUrl();
    setBaseUrl(url);
    setBaseUrlDraft(url);
  }, []);

  const loadCatalog = useCallback(async () => {
    setLoading(true);
    try {
      const data = await browseMarketplacePlugins({
        page,
        pageSize,
        search: search.trim() || undefined,
        target: targetFilter || undefined,
      });
      setPlugins(data.plugins);
      setTotalPages(Math.max(1, data.totalPages));
    } catch (error) {
      toast.error(error instanceof Error ? error.message : "Failed to load marketplace catalog");
      setPlugins([]);
    } finally {
      setLoading(false);
    }
  }, [page, pageSize, search, targetFilter]);

  useEffect(() => {
    loadBaseUrl().catch(() => undefined);
  }, [loadBaseUrl]);

  useEffect(() => {
    loadCatalog().catch(() => undefined);
  }, [loadCatalog]);

  const handleSaveBaseUrl = async () => {
    try {
      const saved = await updateMarketplaceBaseUrl(baseUrlDraft.trim());
      setBaseUrl(saved);
      toast.success("Marketplace URL saved");
      await loadCatalog();
    } catch (error) {
      toast.error(error instanceof Error ? error.message : "Failed to save marketplace URL");
    }
  };

  const handleInstall = async (plugin: MarketplaceCatalogItem) => {
    setInstallingId(plugin.id);
    try {
      const result = await installMarketplacePlugin(plugin.id);
      if (result.restartRequired) {
        toast.success(`${result.message} The API will restart shortly.`);
      } else {
        toast.success(result.message);
      }
    } catch (error) {
      toast.error(error instanceof Error ? error.message : "Install failed");
    } finally {
      setInstallingId(null);
    }
  };

  return (
    <div className="space-y-6">
      <AdminSection
        icon={Link2}
        title="Marketplace connection"
        description="PolyBucket loads the plugin catalog from this standalone marketplace URL"
      >
        <div className="flex flex-col gap-3 pt-4 md:flex-row">
          <Input
            variant="glass"
            aria-label="Marketplace URL"
            value={baseUrlDraft}
            onChange={(e) => setBaseUrlDraft(e.target.value)}
            placeholder="http://localhost:5001"
            className="font-mono text-sm text-white"
          />
          <Button
            variant="default"
            onClick={handleSaveBaseUrl}
            disabled={!baseUrlDraft.trim() || baseUrlDraft.trim() === baseUrl}
          >
            Save URL
          </Button>
        </div>
        {baseUrl ? (
          <p className="mt-2 font-mono text-xs text-white/50">Active catalog: {baseUrl}</p>
        ) : null}
      </AdminSection>

      <AdminSection
        icon={Store}
        title="Browse marketplace"
        description="Install approved plugins onto this instance"
        bodyClassName="space-y-4 pt-4"
      >
        <AdminToolbar>
          <AdminSearchInput
            value={search}
            onChange={(value) => {
              setSearch(value);
              setPage(1);
            }}
            placeholder="Search plugins"
          />
          <Select
            value={targetFilter || "all"}
            onValueChange={(value) => {
              setTargetFilter(value === "all" ? "" : value);
              setPage(1);
            }}
          >
            <SelectTrigger
              variant="glass"
              aria-label="Filter by target"
              className="w-full text-white sm:w-44"
            >
              <SelectValue />
            </SelectTrigger>
            <SelectContent variant="glass">
              <SelectItem value="all">All targets</SelectItem>
              <SelectItem value="frontend">Frontend</SelectItem>
              <SelectItem value="api">API</SelectItem>
            </SelectContent>
          </Select>
        </AdminToolbar>

        {loading ? (
          <TableRowsSkeleton variant="default" rows={4} />
        ) : plugins.length === 0 ? (
          <div className="rounded-xl border border-dashed border-white/15">
            <AdminEmptyState
              icon={Store}
              title="No plugins matched your filters"
              description="Clear the search or check the marketplace URL above."
            />
          </div>
        ) : (
          <ul className="space-y-3">
            {plugins.map((plugin) => (
              <li
                key={plugin.id}
                className="flex flex-col gap-3 rounded-xl border border-white/10 bg-white/[0.04] p-4 md:flex-row md:items-center md:justify-between"
              >
                <div className="min-w-0">
                  <p className="font-medium text-white">{plugin.name}</p>
                  <p className="text-sm text-white/60">{plugin.description}</p>
                  <p className="mt-1 font-mono text-xs text-white/40">
                    v{plugin.version} · {plugin.category}
                    {plugin.targets?.length ? ` · ${plugin.targets.join(", ")}` : ""}
                  </p>
                </div>
                <Button
                  variant="default"
                  size="sm"
                  className="shrink-0"
                  disabled={installingId === plugin.id}
                  onClick={() => handleInstall(plugin)}
                >
                  <Download className="size-4" />
                  {installingId === plugin.id ? "Installing…" : "Install"}
                </Button>
              </li>
            ))}
          </ul>
        )}

        <DataTablePagination page={page} totalPages={totalPages} onPageChange={setPage} />
      </AdminSection>
    </div>
  );
}
