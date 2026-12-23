"use client";

import { useState, useRef, useEffect, useCallback } from "react";
import {
  Plus,
  Pencil,
  Trash2,
  Activity,
  Handshake,
  Link2,
  Network,
  RefreshCw,
  Download,
  Package,
} from "lucide-react";
import {
  AdminEmptyState,
  AdminErrorState,
  AdminFormField,
  AdminNotice,
  AdminPageHeader,
  AdminSection,
  AdminTabs,
  AdminTabsContent,
  AdminTabsList,
  AdminTabsTrigger,
  AdminToggle,
  StatusPill,
  adminTableCellClass,
  adminTableHeadClass,
  adminTableRowClass,
  type AdminTone,
} from "@/components/admin/kit";
import { useTabParam } from "@/lib/hooks/use-tab-param";
import { Button } from "@/components/primitives/button";
import { Input } from "@/components/primitives/input";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from "@/components/ui/dialog";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
import {
  getFederatedInstances,
  createFederatedInstance,
  updateFederatedInstance,
  deleteFederatedInstance,
  getFederationHealth,
  startFederationHandshake,
  previewFederationPeer,
  getFederationHandshakeHistory,
  syncFederatedInstance,
  type FederationHandshakeHistoryItem,
  getStagedFederatedModels,
  importFederatedModel,
  type FederatedInstanceItem,
  type UpdateFederatedInstancePayload,
  type StagedFederatedModelItem,
} from "@/lib/services/adminService";
import { useAdminQuery } from "@/lib/hooks/use-admin-query";
import { useAdminMutation } from "@/lib/hooks/use-admin-mutation";
import { formatDate } from "@/lib/utils/format";
import { CreateFederatedInstanceRequest } from "@/lib/api/client";
import { toast } from "sonner";
import { TableRowsSkeleton } from "@/components/ui/skeletons";
import { FederationInstanceSection } from "./federation-instance-section";
import { parseFederationInviteLink } from "@/lib/federation/inviteLink";
import { getEmailSettings } from "@/lib/services/emailService";

const HEALTH_COOLDOWN_MS = 10000;

function statusTone(status?: string): AdminTone {
  switch (status?.toLowerCase()) {
    case "active":
    case "synced":
    case "tokenexchanged":
    case "completed":
      return "success";
    case "pending":
    case "syncing":
    case "initiated":
    case "accepted":
      return "warning";
    case "error":
    case "failed":
    case "deleted":
    case "rejected":
    case "expired":
      return "danger";
    default:
      return "neutral";
  }
}

const IN_PROGRESS_HANDSHAKE_STATUSES = new Set(["initiated", "accepted"]);

function sortHandshakeHistory(
  items: FederationHandshakeHistoryItem[]
): FederationHandshakeHistoryItem[] {
  return [...items].sort((a, b) => {
    const aProgress = IN_PROGRESS_HANDSHAKE_STATUSES.has(a.status.toLowerCase())
      ? 0
      : 1;
    const bProgress = IN_PROGRESS_HANDSHAKE_STATUSES.has(b.status.toLowerCase())
      ? 0
      : 1;
    if (aProgress !== bProgress) {
      return aProgress - bProgress;
    }
    return new Date(b.createdAt).getTime() - new Date(a.createdAt).getTime();
  });
}

function formatFileSize(bytes: number): string {
  if (!bytes || bytes <= 0) return "0 B";
  const units = ["B", "KB", "MB", "GB"];
  let value = bytes;
  let idx = 0;
  while (value >= 1024 && idx < units.length - 1) {
    value /= 1024;
    idx++;
  }
  return `${value.toFixed(idx === 0 ? 0 : 1)} ${units[idx]}`;
}

function InstancesTab({
  federationEnabled,
  onOpenCatalog,
}: {
  federationEnabled: boolean;
  onOpenCatalog: (instanceId: string) => void;
}) {
  const {
    data: instances,
    isLoading,
    error,
    refetch,
  } = useAdminQuery(getFederatedInstances);

  const createMutation = useAdminMutation(
    (r: CreateFederatedInstanceRequest) => createFederatedInstance(r),
    { onSuccess: refetch, successMessage: "Instance added" }
  );
  const updateMutation = useAdminMutation(
    ([id, r]: [string, UpdateFederatedInstancePayload]) =>
      updateFederatedInstance(id, r),
    { onSuccess: refetch, successMessage: "Instance updated" }
  );
  const deleteMutation = useAdminMutation(
    (id: string) => deleteFederatedInstance(id),
    { onSuccess: refetch, successMessage: "Instance deleted" }
  );

  const [addOpen, setAddOpen] = useState(false);
  const [editTarget, setEditTarget] = useState<FederatedInstanceItem | null>(null);
  const [deleteTarget, setDeleteTarget] = useState<FederatedInstanceItem | null>(null);
  const [healthInstanceId, setHealthInstanceId] = useState<string | null>(null);
  const [syncingInstanceId, setSyncingInstanceId] = useState<string | null>(null);
  const healthCooldownRef = useRef<Record<string, number>>({});

  const [addForm, setAddForm] = useState({
    name: "",
    baseUrl: "",
    description: "",
    publicKey: "",
    sharedSecret: "",
    isEnabled: true,
  });
  const [editForm, setEditForm] = useState({
    name: "",
    baseUrl: "",
    description: "",
    isEnabled: true,
    syncMode: "Manual",
    syncInterval: "Default",
    autoImportNewModels: false,
  });

  const canRunHealthCheck = (id: string) => {
    const last = healthCooldownRef.current[id];
    return !last || Date.now() - last > HEALTH_COOLDOWN_MS;
  };

  const runHealthCheck = async (instance: FederatedInstanceItem) => {
    if (!instance.id) return;
    if (!canRunHealthCheck(instance.id)) {
      toast.error("Please wait 10 seconds between health checks");
      return;
    }
    setHealthInstanceId(instance.id);
    healthCooldownRef.current[instance.id] = Date.now();
    try {
      const res = await getFederationHealth(instance.id);
      if (res.isReachable) {
        toast.success(`Healthy: ${res.responseTimeMs ?? 0}ms`);
      } else {
        toast.error(res.errorMessage ?? "Instance unreachable");
      }
    } catch {
      toast.error("Health check failed");
    } finally {
      setHealthInstanceId(null);
    }
  };

  const runSync = async (instance: FederatedInstanceItem) => {
    if (!instance.id) return;
    setSyncingInstanceId(instance.id);
    try {
      const res = await syncFederatedInstance(instance.id);
      toast.success(
        `Synced ${res.discoveredCount} models (${res.importedCount} imported, ${res.updatedCount} updated, ${res.deletedCount} deleted${res.failedCount > 0 ? `, ${res.failedCount} failed` : ""})`
      );
      await refetch();
    } catch {
      toast.error("Catalog sync failed");
    } finally {
      setSyncingInstanceId(null);
    }
  };

  const handleCreate = async () => {
    if (!addForm.name.trim() || !addForm.baseUrl.trim()) return;
    await createMutation.mutate(
      new CreateFederatedInstanceRequest({
        name: addForm.name.trim(),
        baseUrl: addForm.baseUrl.trim(),
        description: addForm.description.trim() || undefined,
        publicKey: addForm.publicKey.trim() || undefined,
        sharedSecret: addForm.sharedSecret.trim() || undefined,
        isEnabled: addForm.isEnabled,
      })
    );
    setAddOpen(false);
    setAddForm({
      name: "",
      baseUrl: "",
      description: "",
      publicKey: "",
      sharedSecret: "",
      isEnabled: true,
    });
  };

  const handleUpdate = async () => {
    if (!editTarget?.id) return;
    await updateMutation.mutate([
      editTarget.id,
      {
        name: editForm.name.trim(),
        baseUrl: editForm.baseUrl.trim(),
        description: editForm.description.trim() || undefined,
        isEnabled: editForm.isEnabled,
        syncMode: editForm.syncMode,
        syncInterval: editForm.syncInterval === "Default" ? "" : editForm.syncInterval,
        autoImportNewModels: editForm.autoImportNewModels,
      },
    ]);
    setEditTarget(null);
  };

  const handleDelete = async () => {
    if (!deleteTarget?.id) return;
    await deleteMutation.mutate(deleteTarget.id);
    setDeleteTarget(null);
  };

  const openEdit = (inst: FederatedInstanceItem) => {
    setEditTarget(inst);
    setEditForm({
      name: inst.name ?? "",
      baseUrl: inst.baseUrl ?? "",
      description: inst.description ?? "",
      isEnabled: inst.isEnabled ?? true,
      syncMode: inst.syncMode || "Manual",
      syncInterval: inst.syncInterval || "Default",
      autoImportNewModels: inst.autoImportNewModels ?? false,
    });
  };

  const list = instances ?? [];

  return (
    <AdminSection
      icon={Network}
      title="Federated Instances"
      description="Manage connected federation instances"
      actions={
        <Button
          variant="default"
          size="sm"
          onClick={() => setAddOpen(true)}
          disabled={!federationEnabled}
        >
          <Plus className="size-4" />
          Add Instance
        </Button>
      }
      bodyClassName="space-y-4 pt-4"
    >
      {!federationEnabled && (
        <AdminNotice tone="info">
          Enable federation above to add or change peer instances.
        </AdminNotice>
      )}
      {error && <AdminErrorState message={error} onRetry={refetch} />}

      {isLoading ? (
        <TableRowsSkeleton variant="default" rows={5} />
      ) : list.length === 0 ? (
        <div className="rounded-xl border border-dashed border-white/15">
          <AdminEmptyState
            icon={Network}
            title="No federated instances"
            description="Add a peer instance to share catalogs with another PolyBucket server."
          />
        </div>
      ) : (
        <div className="overflow-x-auto rounded-xl border border-white/10 bg-black/10">
          <table className="w-full text-sm">
            <thead className="bg-black/15">
              <tr className="border-b border-white/[0.08]">
                <th className={adminTableHeadClass}>Name</th>
                <th className={adminTableHeadClass}>Base URL</th>
                <th className={adminTableHeadClass}>Status</th>
                <th className={adminTableHeadClass}>Sync Mode</th>
                <th className={adminTableHeadClass}>Last Sync</th>
                <th className={adminTableHeadClass}>Next Sync</th>
                <th className={`${adminTableHeadClass} text-right`}>
                  <span className="sr-only">Actions</span>
                </th>
              </tr>
            </thead>
            <tbody>
              {list.map((inst) => {
                const isActive =
                  inst.isEnabled !== false &&
                  inst.status?.toLowerCase() === "active";
                const isSyncing = syncingInstanceId === inst.id;
                return (
                  <tr key={inst.id} className={adminTableRowClass}>
                    <td className={`${adminTableCellClass} font-medium text-white`}>
                      {inst.name}
                    </td>
                    <td className={`${adminTableCellClass} font-mono text-sm text-white/75`}>
                      {inst.baseUrl}
                    </td>
                    <td className={adminTableCellClass}>
                      <StatusPill
                        tone={
                          inst.isEnabled === false
                            ? "neutral"
                            : statusTone(inst.status)
                        }
                      >
                        {inst.isEnabled === false
                          ? "Disabled"
                          : inst.status ?? "Unknown"}
                      </StatusPill>
                    </td>
                    <td className={`${adminTableCellClass} text-sm text-white/75`}>
                      {inst.syncMode ?? "Manual"}
                      {inst.syncMode === "Automatic" && inst.syncInterval
                        ? ` (${inst.syncInterval})`
                        : ""}
                    </td>
                    <td className={`${adminTableCellClass} text-sm text-white/55`}>
                      {inst.lastSyncAt ? formatDate(inst.lastSyncAt) : "Never"}
                    </td>
                    <td className={`${adminTableCellClass} text-sm text-white/55`}>
                      {inst.nextSyncAt ? formatDate(inst.nextSyncAt) : "—"}
                    </td>
                    <td className={`${adminTableCellClass} text-right`}>
                      <div className="flex justify-end gap-1">
                        <Button
                          variant="ghost"
                          size="icon"
                          title="Sync catalog now"
                          aria-label={`Sync ${inst.name}`}
                          onClick={() => runSync(inst)}
                          disabled={!federationEnabled || !isActive || isSyncing}
                          className="text-white/80 hover:text-white"
                        >
                          <RefreshCw
                            className={`h-4 w-4 ${isSyncing ? "animate-spin" : ""}`}
                          />
                        </Button>
                        <Button
                          variant="ghost"
                          size="icon"
                          title="View staged catalog"
                          aria-label={`View catalog for ${inst.name}`}
                          onClick={() => inst.id && onOpenCatalog(inst.id)}
                          disabled={!federationEnabled || !inst.id}
                          className="text-white/80 hover:text-white"
                        >
                          <Package className="h-4 w-4" />
                        </Button>
                        <Button
                          variant="ghost"
                          size="icon"
                          title="Health check"
                          aria-label={`Check health of ${inst.name}`}
                          onClick={() => runHealthCheck(inst)}
                          disabled={
                            healthInstanceId === inst.id ||
                            !canRunHealthCheck(inst.id ?? "")
                          }
                          className="text-white/80 hover:text-white"
                        >
                          <Activity className="h-4 w-4" />
                        </Button>
                        <Button
                          variant="ghost"
                          size="icon"
                          aria-label={`Edit ${inst.name}`}
                          onClick={() => openEdit(inst)}
                          disabled={!federationEnabled}
                          className="text-white/80 hover:text-white"
                        >
                          <Pencil className="h-4 w-4" />
                        </Button>
                        <Button
                          variant="ghost"
                          size="icon"
                          aria-label={`Delete ${inst.name}`}
                          onClick={() => setDeleteTarget(inst)}
                          disabled={!federationEnabled}
                          className="text-red-400 hover:text-red-300"
                        >
                          <Trash2 className="h-4 w-4" />
                        </Button>
                      </div>
                    </td>
                  </tr>
                );
              })}
            </tbody>
          </table>
        </div>
      )}

      <Dialog open={addOpen} onOpenChange={setAddOpen}>
        <DialogContent variant="glass" className="sm:max-w-md">
          <DialogHeader>
            <DialogTitle>Add Federated Instance</DialogTitle>
            <DialogDescription>
              Add a remote instance to connect with.
            </DialogDescription>
          </DialogHeader>
          <div className="space-y-4">
            <AdminFormField label="Name">
              <Input
                variant="glass"
                value={addForm.name}
                onChange={(e) => setAddForm((p) => ({ ...p, name: e.target.value }))}
                placeholder="Instance name"
                className="text-white"
              />
            </AdminFormField>
            <AdminFormField label="Base URL">
              <Input
                variant="glass"
                value={addForm.baseUrl}
                onChange={(e) =>
                  setAddForm((p) => ({ ...p, baseUrl: e.target.value }))
                }
                placeholder="https://example.com"
                className="text-white"
              />
            </AdminFormField>
            <AdminFormField label="Description">
              <Input
                variant="glass"
                value={addForm.description}
                onChange={(e) =>
                  setAddForm((p) => ({ ...p, description: e.target.value }))
                }
                placeholder="Optional"
                className="text-white"
              />
            </AdminFormField>
            <AdminFormField label="Public Key">
              <Input
                variant="glass"
                value={addForm.publicKey}
                onChange={(e) =>
                  setAddForm((p) => ({ ...p, publicKey: e.target.value }))
                }
                placeholder="Optional"
                className="text-white"
              />
            </AdminFormField>
            <AdminFormField label="Shared Secret">
              <Input
                variant="glass"
                type="password"
                value={addForm.sharedSecret}
                onChange={(e) =>
                  setAddForm((p) => ({ ...p, sharedSecret: e.target.value }))
                }
                placeholder="Write-only, never displayed"
                className="text-white"
              />
            </AdminFormField>
            <AdminToggle
              label="Enabled"
              checked={addForm.isEnabled}
              onCheckedChange={(v: boolean) =>
                setAddForm((p) => ({ ...p, isEnabled: v }))
              }
            />
          </div>
          <DialogFooter>
            <Button variant="outline" onClick={() => setAddOpen(false)}>
              Cancel
            </Button>
            <Button
              variant="default"
              onClick={handleCreate}
              disabled={
                createMutation.isLoading ||
                !addForm.name.trim() ||
                !addForm.baseUrl.trim()
              }
            >
              {createMutation.isLoading ? "Adding..." : "Add"}
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>

      <Dialog
        open={!!editTarget}
        onOpenChange={(open) => !open && setEditTarget(null)}
      >
        <DialogContent variant="glass" className="sm:max-w-md">
          <DialogHeader>
            <DialogTitle>Edit Instance</DialogTitle>
            <DialogDescription>
              Update instance configuration and sync schedule.
            </DialogDescription>
          </DialogHeader>
          <div className="space-y-4">
            <AdminFormField label="Name">
              <Input
                variant="glass"
                value={editForm.name}
                onChange={(e) =>
                  setEditForm((p) => ({ ...p, name: e.target.value }))
                }
                className="text-white"
              />
            </AdminFormField>
            <AdminFormField label="Base URL">
              <Input
                variant="glass"
                value={editForm.baseUrl}
                onChange={(e) =>
                  setEditForm((p) => ({ ...p, baseUrl: e.target.value }))
                }
                className="text-white"
              />
            </AdminFormField>
            <AdminFormField label="Description">
              <Input
                variant="glass"
                value={editForm.description}
                onChange={(e) =>
                  setEditForm((p) => ({ ...p, description: e.target.value }))
                }
                className="text-white"
              />
            </AdminFormField>
            <AdminFormField label="Sync Mode">
              <Select
                value={editForm.syncMode}
                onValueChange={(v) =>
                  setEditForm((p) => ({ ...p, syncMode: v }))
                }
              >
                <SelectTrigger className="text-white">
                  <SelectValue />
                </SelectTrigger>
                <SelectContent variant="glass">
                  <SelectItem value="Manual">Manual</SelectItem>
                  <SelectItem value="Automatic">Automatic</SelectItem>
                </SelectContent>
              </Select>
            </AdminFormField>
            {editForm.syncMode === "Automatic" && (
              <AdminFormField label="Sync Interval">
                <Select
                  value={editForm.syncInterval}
                  onValueChange={(v) =>
                    setEditForm((p) => ({ ...p, syncInterval: v }))
                  }
                >
                  <SelectTrigger className="text-white">
                    <SelectValue />
                  </SelectTrigger>
                  <SelectContent variant="glass">
                    <SelectItem value="Default">Default interval</SelectItem>
                    <SelectItem value="Daily">Daily</SelectItem>
                    <SelectItem value="Weekly">Weekly</SelectItem>
                    <SelectItem value="Monthly">Monthly</SelectItem>
                  </SelectContent>
                </Select>
              </AdminFormField>
            )}
            <AdminToggle
              label="Auto-import new models"
              checked={editForm.autoImportNewModels}
              onCheckedChange={(v: boolean) =>
                setEditForm((p) => ({ ...p, autoImportNewModels: v }))
              }
            />
            <AdminToggle
              label="Enabled"
              checked={editForm.isEnabled}
              onCheckedChange={(v: boolean) =>
                setEditForm((p) => ({ ...p, isEnabled: v }))
              }
            />
          </div>
          <DialogFooter>
            <Button variant="outline" onClick={() => setEditTarget(null)}>
              Cancel
            </Button>
            <Button
              variant="default"
              onClick={handleUpdate}
              disabled={updateMutation.isLoading}
            >
              {updateMutation.isLoading ? "Saving..." : "Save"}
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>

      <Dialog
        open={!!deleteTarget}
        onOpenChange={(open) => !open && setDeleteTarget(null)}
      >
        <DialogContent variant="glass">
          <DialogHeader>
            <DialogTitle>Delete Instance</DialogTitle>
            <DialogDescription>
              Are you sure you want to delete &quot;{deleteTarget?.name}&quot;?
            </DialogDescription>
          </DialogHeader>
          <DialogFooter>
            <Button variant="outline" onClick={() => setDeleteTarget(null)}>
              Cancel
            </Button>
            <Button
              variant="destructive"
              onClick={handleDelete}
              disabled={deleteMutation.isLoading}
            >
              {deleteMutation.isLoading ? "Deleting..." : "Delete"}
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </AdminSection>
  );
}

function StagedCatalogTab({
  federationEnabled,
  selectedInstanceId,
  onSelectInstance,
}: {
  federationEnabled: boolean;
  selectedInstanceId: string;
  onSelectInstance: (id: string) => void;
}) {
  const { data: instances } = useAdminQuery(getFederatedInstances);
  const [models, setModels] = useState<StagedFederatedModelItem[]>([]);
  const [loading, setLoading] = useState(false);
  const [importingId, setImportingId] = useState<string | null>(null);
  const importingIdRef = useRef<string | null>(null);
  const [importingAll, setImportingAll] = useState(false);
  const importingAllRef = useRef(false);

  const list = instances ?? [];
  const activeInstanceId = selectedInstanceId || list[0]?.id || "";

  const loadCatalog = useCallback(async (instanceId: string) => {
    if (!instanceId) {
      setModels([]);
      return;
    }
    setLoading(true);
    try {
      const items = await getStagedFederatedModels(instanceId);
      setModels(items);
    } catch {
      toast.error("Failed to load staged catalog");
      setModels([]);
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    void loadCatalog(activeInstanceId);
  }, [activeInstanceId, loadCatalog]);

  const handleImportAll = async () => {
    if (!activeInstanceId || importingAllRef.current) return;
    const pending = models.filter(
      (item) =>
        !item.localModelId &&
        item.syncStatus.toLowerCase() !== "deleted" &&
        item.remoteModelId
    );
    if (pending.length === 0) return;

    importingAllRef.current = true;
    setImportingAll(true);
    try {
      let imported = 0;
      let failed = 0;
      for (const item of pending) {
        try {
          await importFederatedModel({
            instanceId: activeInstanceId,
            remoteModelId: item.remoteModelId!,
          });
          imported++;
        } catch {
          failed++;
        }
      }
      if (failed === 0) {
        toast.success(`Imported ${imported} staged model${imported === 1 ? "" : "s"}`);
      } else {
        toast.error(`Imported ${imported} of ${pending.length} staged models, ${failed} failed`);
      }
      await loadCatalog(activeInstanceId);
    } finally {
      importingAllRef.current = false;
      setImportingAll(false);
    }
  };

  const handleImport = async (item: StagedFederatedModelItem) => {
    if (!activeInstanceId || !item.remoteModelId) return;
    if (importingIdRef.current === item.id || importingAllRef.current) return;
    importingIdRef.current = item.id;
    setImportingId(item.id);
    try {
      await importFederatedModel({
        instanceId: activeInstanceId,
        remoteModelId: item.remoteModelId,
      });
      toast.success(`Imported "${item.remoteModelName}"`);
      await loadCatalog(activeInstanceId);
    } catch {
      toast.error(`Failed to import "${item.remoteModelName}"`);
    } finally {
      importingIdRef.current = null;
      setImportingId(null);
    }
  };

  return (
    <AdminSection
      icon={Package}
      title="Staged Remote Catalog"
      description="Sync stores staged rows here. Import creates library copies that appear on Recent Models."
      actions={
        <div className="flex items-center gap-2">
          {list.length > 0 && (
            <Select
              value={activeInstanceId}
              onValueChange={onSelectInstance}
            >
              <SelectTrigger className="w-56 text-white">
                <SelectValue placeholder="Select peer instance" />
              </SelectTrigger>
              <SelectContent variant="glass">
                {list.map((inst) =>
                  inst.id ? (
                    <SelectItem key={inst.id} value={inst.id}>
                      {inst.name ?? inst.baseUrl}
                    </SelectItem>
                  ) : null
                )}
              </SelectContent>
            </Select>
          )}
          <Button
            variant="outline"
            size="sm"
            onClick={() => void handleImportAll()}
            disabled={
              !activeInstanceId ||
              loading ||
              importingAll ||
              models.every(
                (item) =>
                  item.localModelId ||
                  item.syncStatus.toLowerCase() === "deleted"
              )
            }
          >
            <Download className="size-4" />
            {importingAll ? "Importing..." : "Import all"}
          </Button>
          <Button
            variant="outline"
            size="sm"
            onClick={() => void loadCatalog(activeInstanceId)}
            disabled={!activeInstanceId || loading}
          >
            <RefreshCw className={`size-4 ${loading ? "animate-spin" : ""}`} />
            Refresh
          </Button>
        </div>
      }
      bodyClassName="space-y-4 pt-4"
    >
      {loading ? (
        <TableRowsSkeleton variant="default" rows={5} />
      ) : !activeInstanceId ? (
        <div className="rounded-xl border border-dashed border-white/15">
          <AdminEmptyState
            icon={Package}
            title="No peer instance selected"
            description="Connect a peer, run Sync on the instance, then Import to add models to Recent Models."
          />
        </div>
      ) : models.length === 0 ? (
        <div className="rounded-xl border border-dashed border-white/15">
          <AdminEmptyState
            icon={Package}
            title="No staged models yet"
            description="Run Sync on the peer instance, then use Import to create library copies for Recent Models."
          />
        </div>
      ) : (
        <div className="overflow-x-auto rounded-xl border border-white/10 bg-black/10">
          <table className="w-full text-sm">
            <thead className="bg-black/15">
              <tr className="border-b border-white/[0.08]">
                <th className={adminTableHeadClass}>Model</th>
                <th className={adminTableHeadClass}>Author</th>
                <th className={adminTableHeadClass}>Size</th>
                <th className={adminTableHeadClass}>Status</th>
                <th className={adminTableHeadClass}>Last Sync</th>
                <th className={`${adminTableHeadClass} text-right`}>
                  <span className="sr-only">Actions</span>
                </th>
              </tr>
            </thead>
            <tbody>
              {models.map((item) => {
                const isImported = Boolean(item.localModelId);
                const isDeleted = item.syncStatus.toLowerCase() === "deleted";
                const isImporting = importingId === item.id;
                return (
                  <tr key={item.id} className={adminTableRowClass}>
                    <td className={`${adminTableCellClass} font-medium text-white`}>
                      <div>
                        {isImported && item.localModelId ? (
                          <a
                            href={`/models/${item.localModelId}`}
                            className="text-sky-300 hover:text-sky-200 hover:underline"
                          >
                            {item.remoteModelName}
                          </a>
                        ) : (
                          item.remoteModelName
                        )}
                      </div>
                      {item.syncError && (
                        <div className="text-xs text-red-400">
                          {item.syncError}
                        </div>
                      )}
                    </td>
                    <td className={`${adminTableCellClass} text-sm text-white/75`}>
                      {item.remoteAuthorName ?? "—"}
                    </td>
                    <td className={`${adminTableCellClass} text-sm text-white/75`}>
                      {formatFileSize(item.remoteFileSize)}
                    </td>
                    <td className={adminTableCellClass}>
                      <StatusPill
                        tone={
                          isImported && !isDeleted
                            ? "success"
                            : statusTone(item.syncStatus)
                        }
                      >
                        {isDeleted
                          ? "Deleted"
                          : isImported
                            ? "Imported"
                            : item.syncStatus}
                      </StatusPill>
                    </td>
                    <td className={`${adminTableCellClass} text-sm text-white/55`}>
                      {item.lastSyncAt ? formatDate(item.lastSyncAt) : "—"}
                    </td>
                    <td className={`${adminTableCellClass} text-right`}>
                      {!isImported && !isDeleted && (
                        <Button
                          variant="outline"
                          size="sm"
                          onClick={() => void handleImport(item)}
                          disabled={!federationEnabled || isImporting || importingAll}
                        >
                          <Download className="size-4" />
                          {isImporting ? "Importing..." : "Import"}
                        </Button>
                      )}
                    </td>
                  </tr>
                );
              })}
            </tbody>
          </table>
        </div>
      )}
    </AdminSection>
  );
}

function normalizeFederationBaseUrl(url: string): string {
  try {
    const parsed = new URL(url.trim());
    return `${parsed.protocol}//${parsed.host}${parsed.pathname.replace(/\/$/, "") || ""}`.toLowerCase();
  } catch {
    return url.trim().toLowerCase().replace(/\/$/, "");
  }
}

function isHttpsUrl(value: string): boolean {
  try {
    const parsed = new URL(value.trim());
    return parsed.protocol === "https:";
  } catch {
    return false;
  }
}

function HandshakesTab({ federationEnabled }: { federationEnabled: boolean }) {
  const [initiateOpen, setInitiateOpen] = useState(false);
  const [inviteLinkInput, setInviteLinkInput] = useState("");
  const [remoteUrl, setRemoteUrl] = useState("");
  const [remoteName, setRemoteName] = useState("");
  const [remoteInviteCode, setRemoteInviteCode] = useState("");
  const [initiating, setInitiating] = useState(false);
  const [localPublicBaseUrl, setLocalPublicBaseUrl] = useState("");
  const [previewLoading, setPreviewLoading] = useState(false);
  const [previewError, setPreviewError] = useState<string | null>(null);
  const [previewIdentity, setPreviewIdentity] = useState<{
    instanceName: string;
    software: string;
    federationEnabled: boolean;
  } | null>(null);

  const {
    data: history,
    isLoading,
    error,
    refetch,
  } = useAdminQuery(getFederationHandshakeHistory);

  const historyList = history ?? [];
  const hasInProgressHandshake = historyList.some((item) =>
    IN_PROGRESS_HANDSHAKE_STATUSES.has(item.status.toLowerCase())
  );

  useEffect(() => {
    if (!hasInProgressHandshake) {
      return;
    }
    const interval = window.setInterval(() => {
      void refetch();
    }, 3000);
    return () => window.clearInterval(interval);
  }, [hasInProgressHandshake, refetch]);

  useEffect(() => {
    let cancelled = false;
    getEmailSettings()
      .then((email) => {
        if (!cancelled) {
          setLocalPublicBaseUrl(email.publicBaseUrl?.trim() ?? "");
        }
      })
      .catch(() => {
        if (!cancelled) {
          setLocalPublicBaseUrl("");
        }
      });
    return () => {
      cancelled = true;
    };
  }, []);

  const clearPreview = useCallback(() => {
    setPreviewIdentity(null);
    setPreviewError(null);
    setPreviewLoading(false);
  }, []);

  const runPreview = useCallback(
    async (url: string) => {
      const trimmed = url.trim();
      if (!isHttpsUrl(trimmed)) {
        clearPreview();
        return;
      }
      if (
        localPublicBaseUrl &&
        normalizeFederationBaseUrl(trimmed) === normalizeFederationBaseUrl(localPublicBaseUrl)
      ) {
        setPreviewIdentity(null);
        setPreviewError("Remote URL must point at a different instance than this site.");
        setPreviewLoading(false);
        return;
      }
      setPreviewLoading(true);
      setPreviewError(null);
      setPreviewIdentity(null);
      try {
        const result = await previewFederationPeer({ remoteUrl: trimmed });
        setPreviewIdentity({
          instanceName: result.instanceName?.trim() || trimmed,
          software: result.software?.trim() || "PolyBucket",
          federationEnabled: result.federationEnabled ?? true,
        });
      } catch {
        setPreviewError("Could not preview the remote instance. Check the URL and try again.");
      } finally {
        setPreviewLoading(false);
      }
    },
    [clearPreview, localPublicBaseUrl]
  );

  const applyInviteLink = useCallback(
    (raw: string) => {
      const parsed = parseFederationInviteLink(raw);
      if (!parsed) {
        return false;
      }
      setRemoteUrl(parsed.url);
      setRemoteInviteCode(parsed.code);
      void runPreview(parsed.url);
      return true;
    },
    [runPreview]
  );

  useEffect(() => {
    const parsed = parseFederationInviteLink(window.location.href);
    if (!parsed) {
      return;
    }
    setInitiateOpen(true);
    setInviteLinkInput("");
    setRemoteUrl(parsed.url);
    setRemoteInviteCode(parsed.code);
    const { pathname, search } = window.location;
    window.history.replaceState(null, "", `${pathname}${search}`);
    void runPreview(parsed.url);
  }, [runPreview]);

  useEffect(() => {
    if (!initiateOpen) {
      return;
    }
    const trimmed = remoteUrl.trim();
    if (!trimmed || !isHttpsUrl(trimmed)) {
      clearPreview();
      return;
    }
    const timer = window.setTimeout(() => {
      void runPreview(trimmed);
    }, 400);
    return () => window.clearTimeout(timer);
  }, [remoteUrl, initiateOpen, runPreview, clearPreview]);

  const previewReady = Boolean(previewIdentity) && !previewError && !previewLoading;

  const initiateMutation = useAdminMutation(
    (r: { remoteUrl: string; remoteName?: string; remoteInviteCode: string }) =>
      startFederationHandshake(r),
    { successMessage: "Handshake initiated" }
  );

  const handleInitiate = async () => {
    if (!remoteUrl.trim() || !remoteInviteCode.trim()) return;
    setInitiating(true);
    try {
      await initiateMutation.mutate({
        remoteUrl: remoteUrl.trim(),
        remoteName: remoteName.trim() || undefined,
        remoteInviteCode: remoteInviteCode.trim(),
      });
      setInitiateOpen(false);
      setInviteLinkInput("");
      setRemoteUrl("");
      setRemoteName("");
      setRemoteInviteCode("");
      clearPreview();
      await refetch();
    } finally {
      setInitiating(false);
    }
  };

  const sortedHistory = sortHandshakeHistory(historyList);

  return (
    <AdminSection
      icon={Handshake}
      title="Handshakes"
      description="Initiate federation handshakes with remote instances"
      actions={
        <Button
          variant="default"
          size="sm"
          onClick={() => setInitiateOpen(true)}
          disabled={!federationEnabled}
        >
          <Link2 className="size-4" />
          Initiate Handshake
        </Button>
      }
      bodyClassName="space-y-4 pt-4"
    >
      {!federationEnabled && (
        <AdminNotice tone="info">
          Enable federation above to initiate handshakes.
        </AdminNotice>
      )}

      {error && <AdminErrorState message={error} onRetry={refetch} />}

      {isLoading ? (
        <TableRowsSkeleton variant="default" rows={4} />
      ) : sortedHistory.length === 0 ? (
        <div className="rounded-xl border border-dashed border-white/15">
          <AdminEmptyState
            icon={Handshake}
            title="No handshakes yet"
            description="Paste an invite link from a peer admin, or enter their public URL and invite code."
          />
        </div>
      ) : (
        <div className="overflow-x-auto rounded-xl border border-white/10 bg-black/10">
          <table className="w-full text-sm">
            <thead className="bg-black/15">
              <tr className="border-b border-white/[0.08]">
                <th className={adminTableHeadClass}>Peer</th>
                <th className={adminTableHeadClass}>Peer URL</th>
                <th className={adminTableHeadClass}>Direction</th>
                <th className={adminTableHeadClass}>Status</th>
                <th className={adminTableHeadClass}>Created</th>
                <th className={adminTableHeadClass}>Updated</th>
              </tr>
            </thead>
            <tbody>
              {sortedHistory.map((item) => (
                <tr key={item.id} className={adminTableRowClass}>
                  <td className={`${adminTableCellClass} font-medium text-white`}>
                    {item.peerName || item.peerUrl}
                  </td>
                  <td className={`${adminTableCellClass} max-w-[14rem] truncate text-white/70`}>
                    {item.peerUrl}
                  </td>
                  <td className={adminTableCellClass}>
                    <StatusPill tone="neutral">{item.direction}</StatusPill>
                  </td>
                  <td className={adminTableCellClass}>
                    <StatusPill tone={statusTone(item.status)}>{item.status}</StatusPill>
                  </td>
                  <td className={`${adminTableCellClass} text-sm text-white/55`}>
                    {formatDate(item.createdAt)}
                  </td>
                  <td className={`${adminTableCellClass} text-sm text-white/55`}>
                    {item.updatedAt ? formatDate(item.updatedAt) : "—"}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      <Dialog open={initiateOpen} onOpenChange={setInitiateOpen}>
        <DialogContent variant="glass">
          <DialogHeader>
            <DialogTitle>Initiate Handshake</DialogTitle>
            <DialogDescription>
              Federation is invite-only. Paste an invite link from the peer admin
              or enter their HTTPS public URL and invite code. Confirm the identity
              preview, then initiate the handshake.
            </DialogDescription>
          </DialogHeader>
          <div className="space-y-4">
            <AdminFormField
              label="Invite link"
              description="Paste the full link from the other admin. URL and invite code will fill in below."
            >
              <Input
                variant="glass"
                value={inviteLinkInput}
                onChange={(e) => setInviteLinkInput(e.target.value)}
                onPaste={(e) => {
                  const text = e.clipboardData.getData("text");
                  if (applyInviteLink(text)) {
                    e.preventDefault();
                    setInviteLinkInput("");
                  }
                }}
                onBlur={() => {
                  if (inviteLinkInput.trim()) {
                    applyInviteLink(inviteLinkInput);
                    setInviteLinkInput("");
                  }
                }}
                placeholder="Paste invite link"
                className="text-white"
              />
            </AdminFormField>
            <AdminFormField label="Remote instance URL">
              <Input
                variant="glass"
                value={remoteUrl}
                onChange={(e) => setRemoteUrl(e.target.value)}
                placeholder="https://remote.example.com"
                className="text-white"
              />
            </AdminFormField>
            <AdminFormField label="Remote instance name">
              <Input
                variant="glass"
                value={remoteName}
                onChange={(e) => setRemoteName(e.target.value)}
                placeholder="Optional"
                className="text-white"
              />
            </AdminFormField>
            <AdminFormField label="Remote invite code">
              <Input
                variant="glass"
                value={remoteInviteCode}
                onChange={(e) => setRemoteInviteCode(e.target.value)}
                placeholder="Code from the remote admin panel"
                className="text-white font-mono"
              />
            </AdminFormField>
            {(previewLoading || previewError || previewIdentity) && (
              <AdminNotice tone={previewError ? "warning" : previewLoading ? "info" : "success"}>
                {previewLoading && "Checking remote instance…"}
                {previewError && previewError}
                {previewIdentity && !previewError && !previewLoading && (
                  <span>
                    <span className="font-medium text-white">{previewIdentity.instanceName}</span>
                    {" · "}
                    {previewIdentity.software}
                    {" · "}
                    Federation {previewIdentity.federationEnabled ? "enabled" : "disabled"}
                  </span>
                )}
              </AdminNotice>
            )}
          </div>
          <DialogFooter>
            <Button variant="outline" onClick={() => setInitiateOpen(false)}>
              Cancel
            </Button>
            <Button
              variant="default"
              onClick={handleInitiate}
              disabled={
                initiating ||
                !remoteUrl.trim() ||
                !remoteInviteCode.trim() ||
                !previewReady
              }
            >
              {initiating ? "Initiating..." : "Initiate"}
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </AdminSection>
  );
}

const FEDERATION_TABS = ["instances", "catalog", "handshakes"] as const;

export function FederationTab() {
  const [federationEnabled, setFederationEnabled] = useState(false);
  const [activeTab, setActiveTab] = useTabParam("instances", FEDERATION_TABS);
  const [selectedCatalogInstanceId, setSelectedCatalogInstanceId] = useState("");

  const handleOpenCatalog = (instanceId: string) => {
    setSelectedCatalogInstanceId(instanceId);
    setActiveTab("catalog");
  };

  return (
    <div className="min-w-0">
      <AdminPageHeader
        eyebrow="Admin / Network"
        title="Federation"
        description="Connect this instance to specific peers by invite. Federation is private and invite-only—not an open network."
      />

      <div className="mb-6">
        <FederationInstanceSection
          onFederationEnabledChange={setFederationEnabled}
        />
      </div>

      <AdminTabs value={activeTab} onValueChange={setActiveTab} className="w-full">
        <AdminTabsList aria-label="Federation sections">
          <AdminTabsTrigger value="instances">Instances</AdminTabsTrigger>
          <AdminTabsTrigger value="catalog">Catalog</AdminTabsTrigger>
          <AdminTabsTrigger value="handshakes">Handshakes</AdminTabsTrigger>
        </AdminTabsList>
        <AdminTabsContent value="instances">
          <InstancesTab
            federationEnabled={federationEnabled}
            onOpenCatalog={handleOpenCatalog}
          />
        </AdminTabsContent>
        <AdminTabsContent value="catalog">
          <StagedCatalogTab
            federationEnabled={federationEnabled}
            selectedInstanceId={selectedCatalogInstanceId}
            onSelectInstance={setSelectedCatalogInstanceId}
          />
        </AdminTabsContent>
        <AdminTabsContent value="handshakes">
          <HandshakesTab federationEnabled={federationEnabled} />
        </AdminTabsContent>
      </AdminTabs>
    </div>
  );
}
