"use client";

import { useState, useRef } from "react";
import { Plus, Pencil, Trash2, Activity, Handshake, Link2, Network } from "lucide-react";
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
  getFederatedInstances,
  createFederatedInstance,
  updateFederatedInstance,
  deleteFederatedInstance,
  getFederationHealth,
  startFederationHandshake,
} from "@/lib/services/adminService";
import { useAdminQuery } from "@/lib/hooks/use-admin-query";
import { useAdminMutation } from "@/lib/hooks/use-admin-mutation";
import { formatDate } from "@/lib/utils/format";
import {
  CreateFederatedInstanceRequest,
  UpdateFederatedInstanceRequest,
} from "@/lib/api/client";
import { toast } from "sonner";
import type { FederatedInstanceDto } from "@/lib/api/client";
import { TableRowsSkeleton } from "@/components/ui/skeletons";
import { FederationInstanceSection } from "./federation-instance-section";

const HEALTH_COOLDOWN_MS = 10000;

function statusTone(status?: string): AdminTone {
  switch (status?.toLowerCase()) {
    case "active":
      return "success";
    case "pending":
      return "warning";
    case "error":
      return "danger";
    default:
      return "neutral";
  }
}

function InstancesTab({ federationEnabled }: { federationEnabled: boolean }) {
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
    ([id, r]: [string, UpdateFederatedInstanceRequest]) =>
      updateFederatedInstance(id, r),
    { onSuccess: refetch, successMessage: "Instance updated" }
  );
  const deleteMutation = useAdminMutation(
    (id: string) => deleteFederatedInstance(id),
    { onSuccess: refetch, successMessage: "Instance deleted" }
  );

  const [addOpen, setAddOpen] = useState(false);
  const [editTarget, setEditTarget] = useState<FederatedInstanceDto | null>(null);
  const [deleteTarget, setDeleteTarget] = useState<FederatedInstanceDto | null>(null);
  const [healthInstanceId, setHealthInstanceId] = useState<string | null>(null);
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
  });

  const canRunHealthCheck = (id: string) => {
    const last = healthCooldownRef.current[id];
    return !last || Date.now() - last > HEALTH_COOLDOWN_MS;
  };

  const runHealthCheck = async (instance: FederatedInstanceDto) => {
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
      new UpdateFederatedInstanceRequest({
        name: editForm.name.trim(),
        baseUrl: editForm.baseUrl.trim(),
        description: editForm.description.trim() || undefined,
        isEnabled: editForm.isEnabled,
      }),
    ]);
    setEditTarget(null);
  };

  const handleDelete = async () => {
    if (!deleteTarget?.id) return;
    await deleteMutation.mutate(deleteTarget.id);
    setDeleteTarget(null);
  };

  const openEdit = (inst: FederatedInstanceDto) => {
    setEditTarget(inst);
    setEditForm({
      name: inst.name ?? "",
      baseUrl: inst.baseUrl ?? "",
      description: inst.description ?? "",
      isEnabled: inst.isEnabled ?? true,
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
                <th className={adminTableHeadClass}>Last Sync</th>
                <th className={`${adminTableHeadClass} text-right`}>
                  <span className="sr-only">Actions</span>
                </th>
              </tr>
            </thead>
            <tbody>
              {list.map((inst) => (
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
                  <td className={`${adminTableCellClass} text-sm text-white/55`}>
                    {formatDate(inst.lastSyncAt)}
                  </td>
                  <td className={`${adminTableCellClass} text-right`}>
                    <div className="flex justify-end gap-1">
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
              ))}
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
              Update instance configuration.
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

function HandshakesTab({ federationEnabled }: { federationEnabled: boolean }) {
  const [initiateOpen, setInitiateOpen] = useState(false);
  const [remoteUrl, setRemoteUrl] = useState("");
  const [remoteName, setRemoteName] = useState("");
  const [remoteInviteCode, setRemoteInviteCode] = useState("");
  const [initiating, setInitiating] = useState(false);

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
      setRemoteUrl("");
      setRemoteName("");
      setRemoteInviteCode("");
    } finally {
      setInitiating(false);
    }
  };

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

      <div className="rounded-xl border border-dashed border-white/15">
        <AdminEmptyState
          icon={Handshake}
          title="Handshake history is not available yet"
          description="Initiate a handshake with the remote instance base URL and name to connect."
        />
      </div>

      <Dialog open={initiateOpen} onOpenChange={setInitiateOpen}>
        <DialogContent variant="glass">
          <DialogHeader>
            <DialogTitle>Initiate Handshake</DialogTitle>
            <DialogDescription>
              Connect with a remote federation instance. Enter the remote
              instance&apos;s base URL and optionally its name.
            </DialogDescription>
          </DialogHeader>
          <div className="space-y-4">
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
          </div>
          <DialogFooter>
            <Button variant="outline" onClick={() => setInitiateOpen(false)}>
              Cancel
            </Button>
            <Button
              variant="default"
              onClick={handleInitiate}
              disabled={initiating || !remoteUrl.trim() || !remoteInviteCode.trim()}
            >
              {initiating ? "Initiating..." : "Initiate"}
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </AdminSection>
  );
}

const FEDERATION_TABS = ["instances", "handshakes"] as const;

export function FederationTab() {
  const [federationEnabled, setFederationEnabled] = useState(false);
  const [activeTab, setActiveTab] = useTabParam("instances", FEDERATION_TABS);

  return (
    <div className="min-w-0">
      <AdminPageHeader
        eyebrow="Admin / Network"
        title="Federation"
        description="Connect this instance to other PolyBucket servers and share catalogs."
      />

      <div className="mb-6">
        <FederationInstanceSection
          onFederationEnabledChange={setFederationEnabled}
        />
      </div>

      <AdminTabs value={activeTab} onValueChange={setActiveTab} className="w-full">
        <AdminTabsList aria-label="Federation sections">
          <AdminTabsTrigger value="instances">Instances</AdminTabsTrigger>
          <AdminTabsTrigger value="handshakes">Handshakes</AdminTabsTrigger>
        </AdminTabsList>
        <AdminTabsContent value="instances">
          <InstancesTab federationEnabled={federationEnabled} />
        </AdminTabsContent>
        <AdminTabsContent value="handshakes">
          <HandshakesTab federationEnabled={federationEnabled} />
        </AdminTabsContent>
      </AdminTabs>
    </div>
  );
}
