"use client";

import { useState, useEffect, useCallback, useMemo } from "react";
import {
  Plus,
  Pencil,
  Trash2,
  ChevronDown,
  Copy,
  MoreHorizontal,
  Lock,
  Search,
  ShieldQuestion,
  Users,
} from "lucide-react";
import { Button } from "@/components/primitives/button";
import { Input } from "@/components/primitives/input";
import { Switch } from "@/components/primitives/switch";
import { Textarea } from "@/components/ui/glass/textarea";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from "@/components/ui/dialog";
import {
  Sheet,
  SheetContent,
  SheetDescription,
  SheetTitle,
} from "@/components/ui/sheet";
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuTrigger,
} from "@/components/ui/dropdown-menu";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
import {
  getRoles,
  getAllPermissions,
  createRole,
  updateRole,
  deleteRole,
  assignPermissionsToRole,
  removePermissionsFromRole,
} from "@/lib/services/adminService";
import { toast } from "sonner";
import type { RoleDto, PermissionCatalogItemDto } from "@/lib/api/client";
import { TableRowsSkeleton } from "@/components/ui/skeletons";
import {
  CreateRoleRequest,
  UpdateRoleRequest,
  AssignPermissionsToRoleRequest,
  RemovePermissionsFromRoleRequest,
} from "@/lib/api/client";
import { useDebouncedValue } from "@/lib/hooks/use-debounced-value";
import { RegistrationDefaultsSection } from "./registration-defaults-section";
import {
  AdminColorInput,
  AdminEmptyState,
  AdminErrorState,
  AdminFormField,
  AdminNotice,
  AdminPageHeader,
  AdminSearchInput,
  AdminSheetBody,
  AdminSheetFooter,
  AdminSheetHeader,
  AdminTableFooter,
  AdminToolbar,
  StatusPill,
} from "@/components/admin/kit";
import { cn } from "@/lib/utils";

const DEFAULT_COLOR = "#3B82F6";

type RoleFormState = {
  name: string;
  description: string;
  priority: number;
  color: string;
  initialPermissions: string[];
};

const EMPTY_FORM: RoleFormState = {
  name: "",
  description: "",
  priority: 100,
  color: DEFAULT_COLOR,
  initialPermissions: [],
};

function groupPermissionsByCategory(
  permissions: PermissionCatalogItemDto[]
): Map<string, PermissionCatalogItemDto[]> {
  const map = new Map<string, PermissionCatalogItemDto[]>();
  for (const p of permissions) {
    if (!p.name) continue;
    const cat = p.category ?? "Other";
    const list = map.get(cat) ?? [];
    list.push(p);
    map.set(cat, list);
  }
  return map;
}

export function RolesTab() {
  const [roles, setRoles] = useState<RoleDto[]>([]);
  const [permissions, setPermissions] = useState<PermissionCatalogItemDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [pagination, setPagination] = useState({
    page: 1,
    pageSize: 50,
    totalCount: 0,
    totalPages: 1,
  });
  const [searchTerm, setSearchTerm] = useState("");
  const debouncedSearch = useDebouncedValue(searchTerm, 400);
  const [sortBy, setSortBy] = useState<"name" | "priority">("priority");
  const [sortDescending] = useState(true);
  const [expandedRoleId, setExpandedRoleId] = useState<string | null>(null);
  const [permissionFilter, setPermissionFilter] = useState("");
  const [pendingPermissions, setPendingPermissions] = useState<
    Record<string, Set<string>>
  >({});
  const [permissionSaving, setPermissionSaving] = useState<string | null>(null);
  const [sheetMode, setSheetMode] = useState<"create" | "edit" | null>(null);
  const [deleteOpen, setDeleteOpen] = useState(false);
  const [selectedRole, setSelectedRole] = useState<RoleDto | null>(null);
  const [form, setForm] = useState<RoleFormState>({ ...EMPTY_FORM });
  const [saving, setSaving] = useState(false);

  const fetchRoles = useCallback(async () => {
    try {
      setLoading(true);
      setError(null);
      const response = await getRoles(
        pagination.page,
        pagination.pageSize,
        debouncedSearch || undefined,
        sortBy,
        sortDescending
      );
      setRoles(response.roles ?? []);
      setPagination((prev) => ({
        ...prev,
        totalCount: response.pagination?.totalCount ?? 0,
        totalPages: response.pagination?.totalPages ?? 1,
      }));
    } catch {
      setError("Failed to load roles");
      toast.error("Failed to load roles");
    } finally {
      setLoading(false);
    }
  }, [
    pagination.page,
    pagination.pageSize,
    debouncedSearch,
    sortBy,
    sortDescending,
  ]);

  const fetchPermissions = useCallback(async () => {
    try {
      const perms = await getAllPermissions();
      setPermissions(perms ?? []);
    } catch {
      setPermissions([]);
    }
  }, []);

  useEffect(() => {
    fetchRoles();
  }, [fetchRoles]);

  useEffect(() => {
    fetchPermissions();
  }, [fetchPermissions]);

  useEffect(() => {
    setPagination((prev) => ({ ...prev, page: 1 }));
  }, [debouncedSearch]);

  const groupedPermissions = useMemo(
    () => groupPermissionsByCategory(permissions),
    [permissions]
  );

  const visiblePermissionGroups = useMemo(() => {
    const needle = permissionFilter.trim().toLowerCase();
    return Array.from(groupedPermissions.entries())
      .sort(([a], [b]) => a.localeCompare(b))
      .map(([category, perms]) => {
        const matching = needle
          ? perms.filter(
              (p) =>
                (p.name ?? "").toLowerCase().includes(needle) ||
                (p.description ?? "").toLowerCase().includes(needle) ||
                category.toLowerCase().includes(needle)
            )
          : perms;
        return [category, matching, perms] as const;
      })
      .filter(([, matching]) => matching.length > 0);
  }, [groupedPermissions, permissionFilter]);

  const getEffectivePermissions = (role: RoleDto): Set<string> => {
    const pending = pendingPermissions[role.id ?? ""];
    if (pending) return pending;
    return new Set(role.permissions ?? []);
  };

  const countPermissionChanges = (role: RoleDto): number => {
    const effective = getEffectivePermissions(role);
    const original = new Set(role.permissions ?? []);
    let changes = 0;
    for (const p of effective) if (!original.has(p)) changes += 1;
    for (const p of original) if (!effective.has(p)) changes += 1;
    return changes;
  };

  const setLocalPermissions = (role: RoleDto, names: Set<string>) => {
    setPendingPermissions((prev) => ({ ...prev, [role.id ?? ""]: names }));
  };

  const togglePermissionLocal = (role: RoleDto, permissionName: string) => {
    const effective = new Set(getEffectivePermissions(role));
    if (effective.has(permissionName)) {
      effective.delete(permissionName);
    } else {
      effective.add(permissionName);
    }
    setLocalPermissions(role, effective);
  };

  const setCategoryPermissions = (
    role: RoleDto,
    perms: PermissionCatalogItemDto[],
    enabled: boolean
  ) => {
    const effective = new Set(getEffectivePermissions(role));
    for (const perm of perms) {
      if (!perm.name) continue;
      if (enabled) effective.add(perm.name);
      else effective.delete(perm.name);
    }
    setLocalPermissions(role, effective);
  };

  const discardPermissions = (role: RoleDto) => {
    setPendingPermissions((prev) => {
      const next = { ...prev };
      delete next[role.id ?? ""];
      return next;
    });
  };

  const savePermissions = async (role: RoleDto) => {
    if (!role.id) return;
    const effective = getEffectivePermissions(role);
    const original = new Set(role.permissions ?? []);
    const toAdd = [...effective].filter((p) => !original.has(p));
    const toRemove = [...original].filter((p) => !effective.has(p));

    setPermissionSaving(role.id);
    try {
      if (toAdd.length > 0) {
        await assignPermissionsToRole(
          role.id,
          new AssignPermissionsToRoleRequest({ permissionNames: toAdd })
        );
      }
      if (toRemove.length > 0) {
        await removePermissionsFromRole(
          role.id,
          new RemovePermissionsFromRoleRequest({ permissionNames: toRemove })
        );
      }
      discardPermissions(role);
      toast.success("Permissions updated");
      await fetchRoles();
    } catch {
      toast.error("Failed to update permissions");
    } finally {
      setPermissionSaving(null);
    }
  };

  const closeSheet = () => {
    setSheetMode(null);
    setSelectedRole(null);
    setForm({ ...EMPTY_FORM });
  };

  const openCreate = () => {
    setForm({ ...EMPTY_FORM });
    setSelectedRole(null);
    setSheetMode("create");
  };

  const openEdit = (role: RoleDto) => {
    setSelectedRole(role);
    setForm({
      name: role.name ?? "",
      description: role.description ?? "",
      priority: role.priority ?? 100,
      color: role.color ?? DEFAULT_COLOR,
      initialPermissions: [],
    });
    setSheetMode("edit");
  };

  const handleDuplicate = (role: RoleDto) => {
    setSelectedRole(null);
    setForm({
      name: `${role.name} (copy)`,
      description: role.description ?? "",
      priority: role.priority ?? 100,
      color: role.color ?? DEFAULT_COLOR,
      initialPermissions: role.permissions ?? [],
    });
    setSheetMode("create");
  };

  const handleCreate = async () => {
    if (!form.name.trim()) return;
    setSaving(true);
    try {
      const request = new CreateRoleRequest({
        name: form.name.trim(),
        description: form.description.trim(),
        priority: form.priority,
        color: form.color,
        isSystemRole: false,
        isDefault: false,
        initialPermissions: form.initialPermissions,
      });
      await createRole(request);
      closeSheet();
      toast.success("Role created");
      await fetchRoles();
    } catch {
      toast.error("Failed to create role");
    } finally {
      setSaving(false);
    }
  };

  const handleUpdate = async () => {
    if (!selectedRole?.id || !form.name.trim()) return;
    setSaving(true);
    try {
      const request = new UpdateRoleRequest({
        name: form.name.trim(),
        description: form.description.trim(),
        priority: form.priority,
        color: form.color,
        isDefault: selectedRole.isDefault,
        isActive: selectedRole.isActive ?? true,
      });
      await updateRole(selectedRole.id, request);
      closeSheet();
      toast.success("Role updated");
      await fetchRoles();
    } catch {
      toast.error("Failed to update role");
    } finally {
      setSaving(false);
    }
  };

  const handleDelete = async () => {
    if (!selectedRole?.id) return;
    setSaving(true);
    try {
      await deleteRole(selectedRole.id);
      setDeleteOpen(false);
      setSelectedRole(null);
      toast.success("Role deleted");
      await fetchRoles();
    } catch {
      toast.error("Failed to delete role");
    } finally {
      setSaving(false);
    }
  };

  const sheetOpen = sheetMode !== null;
  const isEditing = sheetMode === "edit";

  return (
    <div className="space-y-6">
      <AdminPageHeader
        eyebrow="Admin / Management"
        title="Roles & Permissions"
        description="Roles decide what each person can do. Higher priority roles outrank lower ones."
        actions={
          <Button variant="default" onClick={openCreate}>
            <Plus className="size-4" />
            Create Role
          </Button>
        }
      />

      <RegistrationDefaultsSection />

      <AdminToolbar>
        <AdminSearchInput
          value={searchTerm}
          onChange={setSearchTerm}
          placeholder="Search roles"
        />
        <Select
          value={sortBy}
          onValueChange={(v) => setSortBy(v as "name" | "priority")}
        >
          <SelectTrigger
            variant="glass"
            aria-label="Sort roles"
            className="w-full text-white sm:w-48"
          >
            <SelectValue />
          </SelectTrigger>
          <SelectContent variant="glass">
            <SelectItem value="priority">Sort by priority</SelectItem>
            <SelectItem value="name">Sort by name</SelectItem>
          </SelectContent>
        </Select>
      </AdminToolbar>

      {loading && (
        <div className="overflow-hidden rounded-xl glass-bg">
          <TableRowsSkeleton variant="default" rows={6} />
        </div>
      )}

      {error && !loading && (
        <AdminErrorState message={error} onRetry={() => fetchRoles()} />
      )}

      {!loading && !error && roles.length === 0 && (
        <div className="rounded-xl glass-bg">
          <AdminEmptyState
            icon={ShieldQuestion}
            title="No roles found"
            description={
              debouncedSearch
                ? "No role matches that search."
                : "Roles you add will show up here."
            }
          />
        </div>
      )}

      {!loading && !error && roles.length > 0 && (
        <div className="overflow-hidden rounded-xl glass-bg">
          <ul className="divide-y divide-white/[0.08]">
            {roles.map((role) => {
              const roleId = role.id ?? "";
              const isExpanded = expandedRoleId === role.id;
              const effectivePerms = getEffectivePermissions(role);
              const changeCount = countPermissionChanges(role);
              const savingPerms = permissionSaving === role.id;
              const panelId = `role-panel-${roleId}`;
              return (
                <li key={roleId}>
                  <div className="flex items-stretch">
                    <button
                      type="button"
                      aria-expanded={isExpanded}
                      aria-controls={panelId}
                      onClick={() => {
                        setExpandedRoleId(isExpanded ? null : role.id ?? null);
                        setPermissionFilter("");
                      }}
                      className="flex min-w-0 flex-1 items-center gap-4 px-5 py-4 text-left outline-none transition-colors hover:bg-white/[0.03] focus-visible:bg-white/[0.05] focus-visible:ring-2 focus-visible:ring-inset focus-visible:ring-ring/60"
                    >
                      <span
                        className="size-3 shrink-0 rounded-full ring-2 ring-white/20"
                        style={{ backgroundColor: role.color ?? DEFAULT_COLOR }}
                        aria-hidden
                      />
                      <span className="min-w-0 flex-1">
                        <span className="flex flex-wrap items-center gap-2">
                          <span className="font-medium text-white">{role.name}</span>
                          {role.isSystemRole && (
                            <StatusPill tone="neutral" dot={false} icon={Lock}>
                              System
                            </StatusPill>
                          )}
                          {role.isDefault && (
                            <StatusPill tone="accent" dot={false}>
                              Default for new users
                            </StatusPill>
                          )}
                          {role.isActive === false && (
                            <StatusPill tone="warning">Inactive</StatusPill>
                          )}
                        </span>
                        {role.description && (
                          <span className="mt-0.5 block truncate text-sm text-white/55">
                            {role.description}
                          </span>
                        )}
                      </span>
                      <span className="hidden shrink-0 items-center gap-5 font-mono text-xs tabular-nums text-white/55 md:flex">
                        <span className="flex items-center gap-1.5" title="Users with this role">
                          <Users className="size-3.5" aria-hidden />
                          {(role.userCount ?? 0).toLocaleString()}
                          <span className="sr-only"> users</span>
                        </span>
                        <span title="Permissions granted">
                          {role.permissions?.length ?? 0} perms
                        </span>
                        <span title="Priority">P{role.priority ?? "–"}</span>
                      </span>
                      <ChevronDown
                        className={cn(
                          "size-4 shrink-0 text-white/50 transition-transform duration-200",
                          isExpanded && "rotate-180"
                        )}
                        aria-hidden
                      />
                    </button>
                    <div className="flex items-center border-l border-white/[0.06] px-2">
                      <DropdownMenu>
                        <DropdownMenuTrigger asChild>
                          <Button
                            variant="ghost"
                            size="icon-sm"
                            aria-label={`Actions for ${role.name}`}
                            className="text-white/60 hover:text-white"
                          >
                            <MoreHorizontal className="size-4" />
                          </Button>
                        </DropdownMenuTrigger>
                        <DropdownMenuContent align="end" variant="glass">
                          <DropdownMenuItem onClick={() => openEdit(role)}>
                            <Pencil className="size-4" />
                            Edit details
                          </DropdownMenuItem>
                          <DropdownMenuItem onClick={() => handleDuplicate(role)}>
                            <Copy className="size-4" />
                            Duplicate
                          </DropdownMenuItem>
                          {role.canBeDeleted && (
                            <DropdownMenuItem
                              variant="destructive"
                              onClick={() => {
                                setSelectedRole(role);
                                setDeleteOpen(true);
                              }}
                            >
                              <Trash2 className="size-4" />
                              Delete
                            </DropdownMenuItem>
                          )}
                        </DropdownMenuContent>
                      </DropdownMenu>
                    </div>
                  </div>

                  {isExpanded && (
                    <div
                      id={panelId}
                      className="border-t border-white/[0.08] bg-black/15"
                    >
                      <div className="flex flex-wrap items-center gap-3 px-5 py-3">
                        <p className="mr-auto text-sm text-white">
                          <span className="font-mono tabular-nums">
                            {effectivePerms.size}
                          </span>{" "}
                          of {permissions.length} permissions granted
                        </p>
                        <div className="relative w-full sm:w-64">
                          <Input
                            variant="glass"
                            type="search"
                            aria-label="Filter permissions"
                            icon={<Search className="size-4" />}
                            placeholder="Filter permissions"
                            value={permissionFilter}
                            onChange={(e) => setPermissionFilter(e.target.value)}
                            className="h-8 text-white placeholder:text-white/45"
                          />
                        </div>
                      </div>

                      {visiblePermissionGroups.length === 0 ? (
                        <AdminEmptyState
                          title="No permissions match"
                          description="Try a different word."
                          className="py-8"
                        />
                      ) : (
                        <div className="space-y-5 px-5 pb-5">
                          {visiblePermissionGroups.map(([category, matching, all]) => {
                            const grantedInCategory = all.filter((p) =>
                              effectivePerms.has(p.name ?? "")
                            ).length;
                            const allGranted = grantedInCategory === all.length;
                            return (
                              <fieldset key={category}>
                                <div className="mb-2 flex items-center gap-3">
                                  <legend className="font-mono text-[11px] uppercase tracking-[0.14em] text-white/45">
                                    {category}
                                    <span className="ml-2 tabular-nums text-white/30">
                                      {grantedInCategory}/{all.length}
                                    </span>
                                  </legend>
                                  <span className="h-px flex-1 bg-white/[0.07]" aria-hidden />
                                  <button
                                    type="button"
                                    onClick={() =>
                                      setCategoryPermissions(role, all, !allGranted)
                                    }
                                    className="text-xs text-white/55 transition-colors hover:text-white"
                                  >
                                    {allGranted ? "Clear all" : "Grant all"}
                                  </button>
                                </div>
                                <div className="grid grid-cols-1 gap-2 md:grid-cols-2 xl:grid-cols-3">
                                  {matching.map((perm) => {
                                    const permName = perm.name ?? "";
                                    const checked = effectivePerms.has(permName);
                                    return (
                                      <label
                                        key={permName}
                                        className={cn(
                                          "flex cursor-pointer items-start gap-3 rounded-lg border px-3 py-2.5 transition-colors",
                                          checked
                                            ? "border-primary/30 bg-primary/10"
                                            : "border-white/[0.07] bg-white/[0.03] hover:bg-white/[0.06]"
                                        )}
                                      >
                                        <Switch
                                          checked={checked}
                                          onCheckedChange={() =>
                                            togglePermissionLocal(role, permName)
                                          }
                                          className="mt-0.5 data-[state=checked]:bg-primary"
                                        />
                                        <span className="min-w-0">
                                          <span className="block break-words text-sm text-white">
                                            {permName}
                                          </span>
                                          {perm.description && (
                                            <span className="mt-0.5 block text-xs text-white/50">
                                              {perm.description}
                                            </span>
                                          )}
                                        </span>
                                      </label>
                                    );
                                  })}
                                </div>
                              </fieldset>
                            );
                          })}
                        </div>
                      )}

                      {changeCount > 0 && (
                        <div className="sticky bottom-0 flex flex-wrap items-center gap-3 border-t border-white/[0.1] bg-neutral-950/70 px-5 py-3 backdrop-blur-md">
                          <p className="mr-auto flex items-center gap-2 text-xs text-amber-200/90">
                            <span className="size-1.5 rounded-full bg-amber-300" aria-hidden />
                            {changeCount} unsaved {changeCount === 1 ? "change" : "changes"}
                          </p>
                          <Button
                            variant="ghost"
                            size="sm"
                            onClick={() => discardPermissions(role)}
                            disabled={savingPerms}
                          >
                            Discard
                          </Button>
                          <Button
                            variant="default"
                            size="sm"
                            onClick={() => savePermissions(role)}
                            disabled={savingPerms}
                          >
                            {savingPerms ? "Saving..." : "Save Permissions"}
                          </Button>
                        </div>
                      )}
                    </div>
                  )}
                </li>
              );
            })}
          </ul>
          <AdminTableFooter
            page={pagination.page}
            pageSize={pagination.pageSize}
            totalCount={pagination.totalCount}
            totalPages={pagination.totalPages}
            noun="roles"
            onPageChange={(p) => setPagination((prev) => ({ ...prev, page: p }))}
          />
        </div>
      )}

      <Sheet
        open={sheetOpen}
        onOpenChange={(open) => {
          if (!open) closeSheet();
        }}
      >
        <SheetContent side="right" variant="glass" className="sm:max-w-md">
          <AdminSheetHeader>
            <SheetTitle>
              {isEditing ? `Edit ${selectedRole?.name ?? "role"}` : "Create Role"}
            </SheetTitle>
            <SheetDescription>
              {isEditing
                ? "Change how this role looks and where it ranks. Permissions are edited on the role itself."
                : "Name the role, then grant permissions once it exists."}
            </SheetDescription>
          </AdminSheetHeader>
          <AdminSheetBody className="pt-4">
            {!isEditing && form.initialPermissions.length > 0 && (
              <AdminNotice tone="info">
                This role starts with {form.initialPermissions.length} permissions copied
                from the role you duplicated.
              </AdminNotice>
            )}
            <AdminFormField label="Name">
              <Input
                variant="glass"
                value={form.name}
                onChange={(e) => setForm((prev) => ({ ...prev, name: e.target.value }))}
                placeholder="Curator"
                className="text-white placeholder:text-white/45"
              />
            </AdminFormField>
            <AdminFormField label="Description" optional>
              <Textarea
                variant="glass"
                rows={3}
                value={form.description}
                onChange={(e) =>
                  setForm((prev) => ({ ...prev, description: e.target.value }))
                }
                placeholder="What this role is for"
                className="text-white placeholder:text-white/45"
              />
            </AdminFormField>
            <AdminFormField
              label="Priority"
              hint="Higher numbers outrank lower ones when two roles disagree."
            >
              <Input
                variant="glass"
                type="number"
                value={form.priority}
                onChange={(e) =>
                  setForm((prev) => ({
                    ...prev,
                    priority: parseInt(e.target.value, 10) || 100,
                  }))
                }
                className="text-white"
              />
            </AdminFormField>
            <AdminFormField label="Color" hint="Shown next to the role name across the admin panel.">
              <AdminColorInput
                value={form.color}
                fallback={DEFAULT_COLOR}
                onChange={(color) => setForm((prev) => ({ ...prev, color }))}
              />
            </AdminFormField>
          </AdminSheetBody>
          <AdminSheetFooter>
            <Button variant="outline" onClick={closeSheet}>
              Cancel
            </Button>
            <Button
              variant="default"
              onClick={isEditing ? handleUpdate : handleCreate}
              disabled={saving || !form.name.trim()}
            >
              {saving
                ? isEditing
                  ? "Saving..."
                  : "Creating..."
                : isEditing
                  ? "Save changes"
                  : "Create Role"}
            </Button>
          </AdminSheetFooter>
        </SheetContent>
      </Sheet>

      <Dialog open={deleteOpen} onOpenChange={setDeleteOpen}>
        <DialogContent variant="glass">
          <DialogHeader>
            <DialogTitle>Delete Role</DialogTitle>
            <DialogDescription>
              Delete <strong>{selectedRole?.name}</strong>? This cannot be undone.
              {(selectedRole?.userCount ?? 0) > 0 &&
                ` ${selectedRole?.userCount} ${selectedRole?.userCount === 1 ? "user has" : "users have"} this role.`}
            </DialogDescription>
          </DialogHeader>
          <DialogFooter>
            <Button variant="outline" onClick={() => setDeleteOpen(false)}>
              Cancel
            </Button>
            <Button variant="destructive" onClick={handleDelete} disabled={saving}>
              {saving ? "Deleting..." : "Delete"}
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </div>
  );
}
