"use client";

import { useState, useEffect, useCallback } from "react";
import Link from "next/link";
import {
  RefreshCw,
  Ban,
  ShieldCheck,
  Plus,
  Eye,
  EyeOff,
  Copy,
  MailCheck,
  KeyRound,
  CheckCircle2,
  MoreHorizontal,
  Pencil,
  UserRound,
  Users,
  TriangleAlert,
} from "lucide-react";
import { Button } from "@/components/primitives/button";
import { Input } from "@/components/primitives/input";
import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from "@/components/ui/table";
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
  DropdownMenuSeparator,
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
  getUsers,
  banUser,
  unbanUser,
  createUser,
  getAllRolesUnpaginated,
} from "@/lib/services/adminService";
import {
  generatePasswordResetLink,
  getAccountApiErrorMessage,
  markUserEmailVerified,
  resolvePasswordResetLinkUrl,
} from "@/lib/services/accountEmailService";
import { useDebouncedValue } from "@/lib/hooks/use-debounced-value";
import { formatDate } from "@/lib/utils/format";
import { toast } from "sonner";
import type { UserListItemDto, RoleDto } from "@/lib/api/client";
import { TableRowsSkeleton } from "@/components/ui/skeletons";
import { BanUserRequest, CreateUserCommand } from "@/lib/api/client";
import { UserAvatar } from "@/components/layout/user-avatar";
import {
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
  RolePill,
  StatusPill,
  adminTableCellClass,
  adminTableHeadClass,
  adminTableRowClass,
} from "@/components/admin/kit";
import { cn } from "@/lib/utils";
import { EditUserSheet } from "@/components/admin/edit-user-sheet";
import {
  canImpersonateListedUser,
  fetchImpersonationEnabled,
  startImpersonation,
} from "@/lib/auth/impersonation";

const EMPTY_BAN_DIALOG = {
  open: false,
  user: null,
  isBan: true,
  reason: "",
} as const;

export function UsersTab() {
  const [users, setUsers] = useState<UserListItemDto[]>([]);
  const [roles, setRoles] = useState<RoleDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [searchQuery, setSearchQuery] = useState("");
  const debouncedSearch = useDebouncedValue(searchQuery, 500);
  const [pagination, setPagination] = useState({
    page: 1,
    pageSize: 20,
    totalCount: 0,
    totalPages: 1,
  });
  const [filters, setFilters] = useState({
    roleFilter: "all",
    statusFilter: "all",
    sortBy: "CreatedAt",
    sortDescending: true,
  });
  const [banDialog, setBanDialog] = useState<{
    open: boolean;
    user: UserListItemDto | null;
    isBan: boolean;
    reason: string;
  }>({ ...EMPTY_BAN_DIALOG });
  const [createSheetOpen, setCreateSheetOpen] = useState(false);
  const [createForm, setCreateForm] = useState({
    email: "",
    username: "",
    roleId: "",
  });
  const [createResult, setCreateResult] = useState<{
    password?: string;
    userId?: string;
    inviteEmailQueued?: boolean;
  } | null>(null);
  const [actionLoading, setActionLoading] = useState(false);
  const [createLoading, setCreateLoading] = useState(false);
  const [showPassword, setShowPassword] = useState(false);
  const [rowAction, setRowAction] = useState<string | null>(null);
  const [editUserId, setEditUserId] = useState<string | null>(null);
  const [impersonationEnabled, setImpersonationEnabled] = useState(false);
  const [impersonateTarget, setImpersonateTarget] = useState<UserListItemDto | null>(null);

  const fetchUsers = useCallback(async () => {
    try {
      setLoading(true);
      setError(null);
      const response = await getUsers(
        pagination.page,
        pagination.pageSize,
        debouncedSearch || undefined,
        filters.roleFilter === "all" ? undefined : filters.roleFilter,
        filters.statusFilter === "all" ? undefined : filters.statusFilter,
        filters.sortBy,
        filters.sortDescending
      );
      setUsers(response.users ?? []);
      setPagination((prev) => ({
        ...prev,
        totalCount: response.totalCount ?? 0,
        totalPages: response.totalPages ?? 1,
      }));
    } catch {
      setError("Failed to fetch users");
      toast.error("Failed to fetch users");
    } finally {
      setLoading(false);
    }
  }, [
    pagination.page,
    pagination.pageSize,
    debouncedSearch,
    filters.roleFilter,
    filters.statusFilter,
    filters.sortBy,
    filters.sortDescending,
  ]);

  const fetchRoles = useCallback(async () => {
    try {
      const allRoles = await getAllRolesUnpaginated();
      setRoles(allRoles ?? []);
    } catch {
      setRoles([]);
    }
  }, []);

  useEffect(() => {
    fetchUsers();
  }, [fetchUsers]);

  useEffect(() => {
    fetchRoles();
  }, [fetchRoles]);

  useEffect(() => {
    let active = true;
    void fetchImpersonationEnabled().then((enabled) => {
      if (active) {
        setImpersonationEnabled(enabled);
      }
    });
    return () => {
      active = false;
    };
  }, []);

  useEffect(() => {
    setPagination((prev) => ({ ...prev, page: 1 }));
  }, [debouncedSearch]);

  const closeBanDialog = () => setBanDialog({ ...EMPTY_BAN_DIALOG });

  const handleImpersonate = async () => {
    if (!impersonateTarget?.id) {
      return;
    }
    setRowAction(`${impersonateTarget.id}:impersonate`);
    try {
      await startImpersonation(impersonateTarget.id);
    } catch (err) {
      toast.error(err instanceof Error ? err.message : "Could not view the site as this user.");
      setRowAction(null);
    }
  };

  const handleBanUnban = async () => {
    if (!banDialog.user?.id) return;
    setActionLoading(true);
    try {
      if (banDialog.isBan) {
        const request = new BanUserRequest({ reason: banDialog.reason });
        await banUser(banDialog.user.id, request);
        toast.success("User banned");
      } else {
        await unbanUser(banDialog.user.id);
        toast.success("User unbanned");
      }
      closeBanDialog();
      await fetchUsers();
    } catch {
      toast.error("Failed to update user");
    } finally {
      setActionLoading(false);
    }
  };

  const handleCreateUser = async () => {
    if (!createForm.email.trim() || !createForm.username.trim() || !createForm.roleId)
      return;
    setCreateLoading(true);
    setCreateResult(null);
    try {
      const command = new CreateUserCommand({
        email: createForm.email.trim(),
        username: createForm.username.trim(),
        roleId: createForm.roleId,
      });
      const response = await createUser(command);
      setCreateResult({
        password: response.generatedPassword ?? undefined,
        userId: response.userId,
        inviteEmailQueued: response.inviteEmailQueued ?? false,
      });
      await fetchUsers();
    } catch {
      toast.error("Failed to create user");
    } finally {
      setCreateLoading(false);
    }
  };

  const closeCreateSheet = () => {
    setCreateSheetOpen(false);
    setCreateForm({
      email: "",
      username: "",
      roleId: "",
    });
    setCreateResult(null);
    setShowPassword(false);
  };

  const copyPassword = () => {
    if (createResult?.password) {
      navigator.clipboard.writeText(createResult.password);
      toast.success("Password copied to clipboard");
    }
  };

  const handleMarkVerified = async (user: UserListItemDto) => {
    if (!user.id) return;
    setRowAction(`${user.id}:verify`);
    try {
      await markUserEmailVerified(user.id);
      toast.success(`${user.username ?? "User"}'s email marked as verified`);
      await fetchUsers();
    } catch (err) {
      toast.error(getAccountApiErrorMessage(err, "Failed to mark email as verified"));
    } finally {
      setRowAction(null);
    }
  };

  const handleCopyResetLink = async (user: UserListItemDto) => {
    if (!user.id) return;
    setRowAction(`${user.id}:reset`);
    try {
      const link = await generatePasswordResetLink(user.id);
      await navigator.clipboard.writeText(
        resolvePasswordResetLinkUrl(link, window.location.origin)
      );
      toast.success("Reset link copied. It works once and expires in 24 hours.");
    } catch (err) {
      toast.error(getAccountApiErrorMessage(err, "Failed to create a reset link"));
    } finally {
      setRowAction(null);
    }
  };

  const openBanDialog = (user: UserListItemDto, isBan: boolean) => {
    setBanDialog({ open: true, user, isBan, reason: "" });
  };

  const roleColorByName = new Map(
    roles.map((role) => [role.name ?? "", role.color])
  );
  const hasActiveFilters =
    searchQuery.trim() !== "" ||
    filters.roleFilter !== "all" ||
    filters.statusFilter !== "all";

  const clearFilters = () => {
    setSearchQuery("");
    setFilters((prev) => ({ ...prev, roleFilter: "all", statusFilter: "all" }));
    setPagination((prev) => ({ ...prev, page: 1 }));
  };

  return (
    <div className="space-y-6">
      <AdminPageHeader
        eyebrow="Admin / Management"
        title="User Management"
        description="Create accounts, check who is verified, and handle bans and password resets."
        actions={
          <>
            <Button
              variant="outline"
              onClick={() => fetchUsers()}
              disabled={loading}
            >
              <RefreshCw className={cn("size-4", loading && "animate-spin")} />
              Refresh
            </Button>
            <Button variant="default" onClick={() => setCreateSheetOpen(true)}>
              <Plus className="size-4" />
              Create User
            </Button>
          </>
        }
      />

      <AdminToolbar>
        <AdminSearchInput
          value={searchQuery}
          onChange={setSearchQuery}
          placeholder="Search by username or email"
        />
        <Select
          value={filters.roleFilter}
          onValueChange={(v) => {
            setFilters((prev) => ({ ...prev, roleFilter: v }));
            setPagination((prev) => ({ ...prev, page: 1 }));
          }}
        >
          <SelectTrigger
            variant="glass"
            aria-label="Filter by role"
            className="w-full text-white sm:w-44"
          >
            <SelectValue placeholder="All roles" />
          </SelectTrigger>
          <SelectContent variant="glass">
            <SelectItem value="all">All roles</SelectItem>
            {roles.map((role) => (
              <SelectItem key={role.id} value={role.name ?? ""}>
                {role.name}
              </SelectItem>
            ))}
          </SelectContent>
        </Select>
        <Select
          value={filters.statusFilter}
          onValueChange={(v) => {
            setFilters((prev) => ({ ...prev, statusFilter: v }));
            setPagination((prev) => ({ ...prev, page: 1 }));
          }}
        >
          <SelectTrigger
            variant="glass"
            aria-label="Filter by status"
            className="w-full text-white sm:w-40"
          >
            <SelectValue placeholder="All statuses" />
          </SelectTrigger>
          <SelectContent variant="glass">
            <SelectItem value="all">All statuses</SelectItem>
            <SelectItem value="Active">Active</SelectItem>
            <SelectItem value="Banned">Banned</SelectItem>
            <SelectItem value="Inactive">Inactive</SelectItem>
          </SelectContent>
        </Select>
        {hasActiveFilters && (
          <Button variant="ghost" size="sm" onClick={clearFilters}>
            Clear filters
          </Button>
        )}
      </AdminToolbar>

      {loading && (
        <div className="overflow-hidden rounded-xl glass-bg">
          <TableRowsSkeleton variant="users" rows={6} />
        </div>
      )}

      {error && !loading && (
        <AdminErrorState message={error} onRetry={() => fetchUsers()} />
      )}

      {!loading && !error && (
        <div className="overflow-hidden rounded-xl glass-bg">
          <Table>
            <TableHeader className="bg-black/15">
              <TableRow className="border-white/[0.08] hover:bg-transparent">
                <TableHead className={adminTableHeadClass}>User</TableHead>
                <TableHead className={adminTableHeadClass}>Role</TableHead>
                <TableHead className={adminTableHeadClass}>Status</TableHead>
                <TableHead className={cn(adminTableHeadClass, "hidden lg:table-cell")}>
                  Last login
                </TableHead>
                <TableHead className={cn(adminTableHeadClass, "hidden xl:table-cell")}>
                  Joined
                </TableHead>
                <TableHead className={cn(adminTableHeadClass, "w-12")}>
                  <span className="sr-only">Actions</span>
                </TableHead>
              </TableRow>
            </TableHeader>
            <TableBody>
              {users.length === 0 ? (
                <TableRow className="hover:bg-transparent">
                  <TableCell colSpan={6} className="p-0">
                    <AdminEmptyState
                      icon={hasActiveFilters ? UserRound : Users}
                      title="No users found"
                      description={
                        hasActiveFilters
                          ? "Nothing matches these filters. Try a different search or clear the filters."
                          : "Accounts you create or that people register will show up here."
                      }
                      action={
                        hasActiveFilters ? (
                          <Button variant="outline" size="sm" onClick={clearFilters}>
                            Clear filters
                          </Button>
                        ) : undefined
                      }
                    />
                  </TableCell>
                </TableRow>
              ) : (
                users.map((user) => (
                  <TableRow
                    key={user.id}
                    className={cn(adminTableRowClass, user.isBanned && "opacity-75")}
                  >
                    <TableCell className={adminTableCellClass}>
                      <div className="flex items-center gap-3">
                        <UserAvatar
                          userId={user.id}
                          username={user.username ?? "Unknown"}
                          avatar={user.avatar}
                          size="md"
                        />
                        <div className="min-w-0">
                          <Link
                            href={`/profile/${user.username}`}
                            className="block truncate font-medium text-white hover:underline"
                          >
                            {user.username ?? "Unknown"}
                          </Link>
                          <div className="flex items-center gap-2 text-sm text-white/55">
                            <span className="truncate">{user.email ?? "No email"}</span>
                            {!user.emailVerifiedAt && (
                              <StatusPill tone="warning" dot={false} icon={TriangleAlert}>
                                Unverified
                              </StatusPill>
                            )}
                          </div>
                        </div>
                      </div>
                    </TableCell>
                    <TableCell className={adminTableCellClass}>
                      <div className="flex flex-wrap items-center gap-1.5">
                        <RolePill
                          name={user.roleName ?? "No Role"}
                          color={roleColorByName.get(user.roleName ?? "")}
                        />
                        {(user.roleNames ?? [])
                          .filter(
                            (name) =>
                              name &&
                              name.toLowerCase() !== (user.roleName ?? "").toLowerCase()
                          )
                          .map((name) => (
                            <RolePill
                              key={name}
                              name={name}
                              color={roleColorByName.get(name)}
                            />
                          ))}
                      </div>
                    </TableCell>
                    <TableCell className={adminTableCellClass}>
                      {user.isBanned ? (
                        <span title={user.banReason ?? undefined}>
                          <StatusPill tone="danger">Banned</StatusPill>
                        </span>
                      ) : (
                        <StatusPill tone="success">Active</StatusPill>
                      )}
                    </TableCell>
                    <TableCell
                      className={cn(
                        adminTableCellClass,
                        "hidden text-sm text-white/60 lg:table-cell"
                      )}
                    >
                      {formatDate(user.lastLoginAt)}
                    </TableCell>
                    <TableCell
                      className={cn(
                        adminTableCellClass,
                        "hidden text-sm text-white/60 xl:table-cell"
                      )}
                    >
                      {formatDate(user.createdAt)}
                    </TableCell>
                    <TableCell className={cn(adminTableCellClass, "text-right")}>
                      <DropdownMenu>
                        <DropdownMenuTrigger asChild>
                          <Button
                            variant="ghost"
                            size="icon-sm"
                            aria-label={`Actions for ${user.username ?? "user"}`}
                            className="text-white/60 hover:text-white"
                          >
                            <MoreHorizontal className="size-4" />
                          </Button>
                        </DropdownMenuTrigger>
                        <DropdownMenuContent align="end" variant="glass">
                          <DropdownMenuItem onClick={() => setEditUserId(user.id ?? null)}>
                            <Pencil className="size-4" />
                            Edit
                          </DropdownMenuItem>
                          {!user.emailVerifiedAt && (
                            <DropdownMenuItem
                              onClick={() => handleMarkVerified(user)}
                              disabled={rowAction === `${user.id}:verify`}
                            >
                              <MailCheck className="size-4" />
                              Mark verified
                            </DropdownMenuItem>
                          )}
                          <DropdownMenuItem
                            onClick={() => handleCopyResetLink(user)}
                            disabled={rowAction === `${user.id}:reset`}
                          >
                            <KeyRound className="size-4" />
                            Copy reset link
                          </DropdownMenuItem>
                          {impersonationEnabled &&
                            !!user.id &&
                            canImpersonateListedUser(user.roleName, user.roleNames) && (
                              <DropdownMenuItem
                                onClick={() => setImpersonateTarget(user)}
                                disabled={rowAction === `${user.id}:impersonate`}
                              >
                                <UserRound className="size-4" />
                                View as this user
                              </DropdownMenuItem>
                            )}
                          <DropdownMenuSeparator />
                          {user.isBanned ? (
                            <DropdownMenuItem onClick={() => openBanDialog(user, false)}>
                              <ShieldCheck className="size-4" />
                              Unban
                            </DropdownMenuItem>
                          ) : (
                            <DropdownMenuItem
                              variant="destructive"
                              onClick={() => openBanDialog(user, true)}
                            >
                              <Ban className="size-4" />
                              Ban
                            </DropdownMenuItem>
                          )}
                        </DropdownMenuContent>
                      </DropdownMenu>
                    </TableCell>
                  </TableRow>
                ))
              )}
            </TableBody>
          </Table>
          <AdminTableFooter
            page={pagination.page}
            pageSize={pagination.pageSize}
            totalCount={pagination.totalCount}
            totalPages={pagination.totalPages}
            noun="users"
            onPageChange={(p) => setPagination((prev) => ({ ...prev, page: p }))}
          />
        </div>
      )}

      <Dialog
        open={banDialog.open}
        onOpenChange={(open) => !open && closeBanDialog()}
      >
        <DialogContent variant="glass">
          <DialogHeader>
            <DialogTitle>
              {banDialog.isBan ? "Ban User" : "Unban User"}
            </DialogTitle>
            <DialogDescription>
              {banDialog.isBan ? (
                <>
                  <strong>{banDialog.user?.username}</strong> will be signed out
                  and unable to sign in again until you unban them. Add a reason
                  so other admins know why.
                </>
              ) : (
                <>
                  <strong>{banDialog.user?.username}</strong> will be able to
                  sign in again.
                </>
              )}
            </DialogDescription>
          </DialogHeader>
          {banDialog.isBan && (
            <AdminFormField label="Reason">
              <Input
                variant="glass"
                value={banDialog.reason}
                onChange={(e) =>
                  setBanDialog((prev) => ({ ...prev, reason: e.target.value }))
                }
                placeholder="Spam, harassment, repeated copyright violations…"
                className="text-white placeholder:text-white/45"
              />
            </AdminFormField>
          )}
          <DialogFooter>
            <Button variant="outline" onClick={closeBanDialog}>
              Cancel
            </Button>
            <Button
              variant={banDialog.isBan ? "destructive" : "default"}
              onClick={handleBanUnban}
              disabled={
                actionLoading ||
                (banDialog.isBan && !banDialog.reason.trim())
              }
            >
              {actionLoading
                ? "Processing..."
                : banDialog.isBan
                  ? "Ban User"
                  : "Unban User"}
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>

      <Dialog
        open={impersonateTarget !== null}
        onOpenChange={(open) => {
          if (!open && rowAction !== `${impersonateTarget?.id}:impersonate`) {
            setImpersonateTarget(null);
          }
        }}
      >
        <DialogContent variant="glass">
          <DialogHeader>
            <DialogTitle>
              View the site as {impersonateTarget?.username ?? "this user"}
            </DialogTitle>
            <DialogDescription>
              Pages, permissions, and actions use this account until you return to
              your account. You cannot view the site as an administrator.
            </DialogDescription>
          </DialogHeader>
          <DialogFooter>
            <Button
              variant="outline"
              onClick={() => setImpersonateTarget(null)}
              disabled={rowAction === `${impersonateTarget?.id}:impersonate`}
            >
              Cancel
            </Button>
            <Button
              onClick={handleImpersonate}
              disabled={rowAction === `${impersonateTarget?.id}:impersonate`}
            >
              {rowAction === `${impersonateTarget?.id}:impersonate`
                ? "Opening their account…"
                : "View as this user"}
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>

      <EditUserSheet
        userId={editUserId}
        roles={roles}
        open={editUserId !== null}
        onOpenChange={(open) => {
          if (!open) {
            setEditUserId(null);
          }
        }}
        onSaved={() => {
          void fetchUsers();
        }}
      />

      <Sheet open={createSheetOpen} onOpenChange={(open) => !open && closeCreateSheet()}>
        <SheetContent side="right" variant="glass" className="sm:max-w-md">
          <AdminSheetHeader>
            <SheetTitle>Create User</SheetTitle>
            <SheetDescription>
              {createResult
                ? "The account is ready."
                : "Add an email, a username, and a role. The person can fill in the rest of their profile later."}
            </SheetDescription>
          </AdminSheetHeader>
          {createResult ? (
            <>
              <AdminSheetBody className="space-y-4 pt-4">
                <AdminNotice tone="success" title="User created">
                  {createResult.inviteEmailQueued
                    ? "An invite email with a link to set their password is on its way."
                    : "Email delivery is not configured, so share the generated password with them yourself."}
                </AdminNotice>
                {!createResult.inviteEmailQueued && createResult.password && (
                  <div className="space-y-2">
                    <AdminFormField
                      label="Generated password"
                      hint="This is the only time the password is shown. Copy it now and send it over a secure channel."
                    >
                      <div className="flex items-center gap-2">
                        <Input
                          variant="glass"
                          type={showPassword ? "text" : "password"}
                          aria-label="Generated password"
                          value={createResult.password}
                          readOnly
                          className="font-mono text-white"
                        />
                        <Button
                          variant="outline"
                          size="icon"
                          onClick={() => setShowPassword(!showPassword)}
                          aria-label={showPassword ? "Hide password" : "Show password"}
                        >
                          {showPassword ? (
                            <EyeOff className="size-4" />
                          ) : (
                            <Eye className="size-4" />
                          )}
                        </Button>
                        <Button
                          variant="outline"
                          size="icon"
                          onClick={copyPassword}
                          aria-label="Copy password"
                        >
                          <Copy className="size-4" />
                        </Button>
                      </div>
                    </AdminFormField>
                  </div>
                )}
              </AdminSheetBody>
              <AdminSheetFooter>
                <Button variant="default" onClick={closeCreateSheet}>
                  <CheckCircle2 className="size-4" />
                  Done
                </Button>
              </AdminSheetFooter>
            </>
          ) : (
            <>
              <AdminSheetBody className="pt-4">
                <AdminFormField label="Email">
                  <Input
                    variant="glass"
                    type="email"
                    value={createForm.email}
                    onChange={(e) =>
                      setCreateForm((prev) => ({ ...prev, email: e.target.value }))
                    }
                    placeholder="maker@example.com"
                    autoComplete="off"
                    className="text-white placeholder:text-white/45"
                  />
                </AdminFormField>
                <AdminFormField label="Username">
                  <Input
                    variant="glass"
                    value={createForm.username}
                    onChange={(e) =>
                      setCreateForm((prev) => ({ ...prev, username: e.target.value }))
                    }
                    placeholder="maker"
                    autoComplete="off"
                    className="text-white placeholder:text-white/45"
                  />
                </AdminFormField>
                <AdminFormField
                  label="Role"
                  hint="Roles decide what the person can do. You can change it later."
                >
                  <Select
                    value={createForm.roleId}
                    onValueChange={(v) =>
                      setCreateForm((prev) => ({ ...prev, roleId: v }))
                    }
                  >
                    <SelectTrigger variant="glass" className="w-full text-white">
                      <SelectValue placeholder="Choose a role" />
                    </SelectTrigger>
                    <SelectContent variant="glass">
                      {roles.map((role) => (
                        <SelectItem key={role.id} value={role.id ?? ""}>
                          {role.name}
                        </SelectItem>
                      ))}
                    </SelectContent>
                  </Select>
                </AdminFormField>
              </AdminSheetBody>
              <AdminSheetFooter>
                <Button variant="outline" onClick={closeCreateSheet}>
                  Cancel
                </Button>
                <Button
                  variant="default"
                  onClick={handleCreateUser}
                  disabled={
                    createLoading ||
                    !createForm.email.trim() ||
                    !createForm.username.trim() ||
                    !createForm.roleId
                  }
                >
                  {createLoading ? "Creating..." : "Create User"}
                </Button>
              </AdminSheetFooter>
            </>
          )}
        </SheetContent>
      </Sheet>
    </div>
  );
}
