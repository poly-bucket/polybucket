"use client";

import { useEffect, useMemo, useState } from "react";
import { FileType2, Pencil } from "lucide-react";
import {
  AdminBulkBar,
  AdminEmptyState,
  AdminErrorState,
  AdminFormField,
  AdminNotice,
  AdminSearchInput,
  AdminSection,
  AdminSheetBody,
  AdminSheetFooter,
  AdminSheetHeader,
  AdminSubheading,
  AdminTableFooter,
  AdminToggle,
  AdminToolbar,
  adminCheckboxClass,
  adminTableCellClass,
  adminTableHeadClass,
  adminTableRowClass,
} from "@/components/admin/kit";
import { Button } from "@/components/primitives/button";
import { Input } from "@/components/primitives/input";
import { Switch } from "@/components/primitives/switch";
import {
  Sheet,
  SheetContent,
  SheetDescription,
  SheetTitle,
} from "@/components/ui/sheet";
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
import { Badge } from "@/components/ui/badge";
import { Textarea } from "@/components/ui/glass/textarea";
import {
  getFileSettings,
  updateFileSettings,
  bulkUpdateFileSettings,
  setFileTypeUploadLimits,
  syncAllowedFileTypes,
} from "@/lib/services/adminService";
import { useAdminQuery } from "@/lib/hooks/use-admin-query";
import { useAdminMutation } from "@/lib/hooks/use-admin-mutation";
import type { FileTypeSettingsData } from "@/lib/api/client";
import {
  BulkUpdateFileSettingsCommand,
  SetFileTypeUploadLimitsCommand,
  UpdateFileSettingsCommand,
} from "@/lib/api/client";
import { TableRowsSkeleton } from "@/components/ui/skeletons";
import { formatDate } from "@/lib/utils/format";
import { toast } from "sonner";
import { ApiClientFactory } from "@/lib/api/clientFactory";
import {
  buildUpdateFileSettingsCommand,
  bytesToDisplayMb,
  displayMbToBytes,
  FILE_TYPE_CATEGORY_OPTIONS,
  formatBytes,
  validateFileTypeForm,
  getFileTypeDisableConfirmReason,
  typeFileLimitHint,
} from "@/lib/utils/file-type-settings-utils";
import { cn } from "@/lib/utils";
import { AdminScrollTable } from "./admin-scroll-table";

const PAGE_SIZE_OPTIONS = [10, 20, 50, 100] as const;

const colLg = "hidden lg:table-cell";
const colXl = "hidden xl:table-cell";

type EditFormState = {
  displayName: string;
  enabled: boolean;
  maxSizeMb: string;
  limitFilesOfType: boolean;
  maxPerUpload: string;
  mimeType: string;
  description: string;
  requiresPreview: boolean;
  isCompressible: boolean;
  category: string;
  priority: string;
  isDefault: boolean;
};

function maxPerUploadFromForm(form: EditFormState): number | undefined {
  if (!form.limitFilesOfType) return undefined;
  const parsed = parseInt(form.maxPerUpload, 10);
  return Number.isNaN(parsed) ? undefined : parsed;
}

function boolBadge(value?: boolean) {
  return value ? (
    <Badge variant="outline" className="border-emerald-400/40 text-emerald-300">
      Yes
    </Badge>
  ) : (
    <Badge variant="outline" className="border-white/20 text-white/50">
      No
    </Badge>
  );
}

export function FileTypesSection() {
  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = useState<number>(20);
  const [searchInput, setSearchInput] = useState("");
  const [searchTerm, setSearchTerm] = useState<string | undefined>(undefined);
  const [categoryFilter, setCategoryFilter] = useState<string>("All");
  const [selectedIds, setSelectedIds] = useState<Set<string>>(new Set());
  const [storageMaxBytes, setStorageMaxBytes] = useState<number | undefined>();
  const [siteMaxFilesPerUpload, setSiteMaxFilesPerUpload] = useState<
    number | undefined
  >();
  const [limitDialog, setLimitDialog] = useState<"selected" | "all" | null>(
    null
  );
  const [limitValue, setLimitValue] = useState("10");
  const [clearAllOpen, setClearAllOpen] = useState(false);

  const [editTarget, setEditTarget] = useState<FileTypeSettingsData | null>(null);
  const [editForm, setEditForm] = useState<EditFormState | null>(null);
  const [disableConfirm, setDisableConfirm] = useState<{
    ft: FileTypeSettingsData;
    nextEnabled: boolean;
    reason: string;
  } | null>(null);

  useEffect(() => {
    const t = setTimeout(() => {
      setSearchTerm(searchInput.trim() || undefined);
      setPage(1);
    }, 300);
    return () => clearTimeout(t);
  }, [searchInput]);

  useEffect(() => {
    ApiClientFactory.getApiClient()
      .getFileConfig_GetFileConfig()
      .then((cfg) => {
        setStorageMaxBytes(cfg.maxTotalFileSize);
        setSiteMaxFilesPerUpload(cfg.maxFilesPerUpload);
      })
      .catch(() => undefined);
  }, []);

  const categoryQuery =
    categoryFilter === "All" ? undefined : categoryFilter;

  const {
    data: fileSettings,
    isLoading,
    error,
    refetch,
  } = useAdminQuery(
    () => getFileSettings(page, pageSize, searchTerm, categoryQuery),
    [page, pageSize, searchTerm, categoryQuery]
  );

  const updateMutation = useAdminMutation(
    (cmd: UpdateFileSettingsCommand) => updateFileSettings(cmd),
    { onSuccess: refetch, successMessage: "File type updated" }
  );

  const bulkMutation = useAdminMutation(
    (cmd: BulkUpdateFileSettingsCommand) => bulkUpdateFileSettings(cmd),
    { onSuccess: refetch, showToast: false }
  );

  const syncMutation = useAdminMutation(
    async () => syncAllowedFileTypes(),
    { onSuccess: refetch, successMessage: "Allowed file types synced" }
  );

  const fileTypes = fileSettings?.fileTypes ?? [];
  const totalCount = fileSettings?.totalCount ?? 0;
  const totalPages = fileSettings?.totalPages ?? 1;
  const tabCategories = fileSettings?.categories ?? [];

  const pageIds = useMemo(
    () => fileTypes.map((ft) => ft.id).filter(Boolean) as string[],
    [fileTypes]
  );

  const allOnPageSelected =
    pageIds.length > 0 && pageIds.every((id) => selectedIds.has(id));

  const someOnPageSelected =
    pageIds.some((id) => selectedIds.has(id)) && !allOnPageSelected;

  const validation = editForm
    ? validateFileTypeForm({
        displayName: editForm.displayName,
        maxSizeMb: editForm.maxSizeMb,
        limitFilesOfType: editForm.limitFilesOfType,
        maxPerUpload: editForm.maxPerUpload,
        mimeType: editForm.mimeType,
        description: editForm.description,
        storageMaxBytes,
      })
    : { valid: true };

  const toggleSelectAllOnPage = () => {
    setSelectedIds((prev) => {
      const next = new Set(prev);
      if (allOnPageSelected) {
        pageIds.forEach((id) => next.delete(id));
      } else {
        pageIds.forEach((id) => next.add(id));
      }
      return next;
    });
  };

  const toggleRowSelection = (id: string) => {
    setSelectedIds((prev) => {
      const next = new Set(prev);
      if (next.has(id)) next.delete(id);
      else next.add(id);
      return next;
    });
  };

  const openEdit = (ft: FileTypeSettingsData) => {
    setEditTarget(ft);
    setEditForm({
      displayName: ft.displayName ?? "",
      enabled: ft.enabled ?? true,
      maxSizeMb: bytesToDisplayMb(ft.maxFileSizeBytes),
      limitFilesOfType: ft.maxPerUpload != null,
      maxPerUpload: ft.maxPerUpload != null ? String(ft.maxPerUpload) : "",
      mimeType: ft.mimeType ?? "",
      description: ft.description ?? "",
      requiresPreview: ft.requiresPreview ?? false,
      isCompressible: ft.isCompressible ?? true,
      category: ft.category ?? "3D",
      priority: String(ft.priority ?? 0),
      isDefault: ft.isDefault ?? false,
    });
  };

  const closeEditSheet = () => {
    setEditTarget(null);
    setEditForm(null);
  };

  const applyEnabledChange = async (
    ft: FileTypeSettingsData,
    enabled: boolean
  ) => {
    const cmd = buildUpdateFileSettingsCommand(ft, { enabled });
    await updateMutation.mutate(cmd);
  };

  const needsDisableConfirm = (
    ft: FileTypeSettingsData,
    nextEnabled: boolean
  ): string | null =>
    getFileTypeDisableConfirmReason(ft, nextEnabled, fileTypes);

  const requestEnabledChange = (
    ft: FileTypeSettingsData,
    nextEnabled: boolean
  ) => {
    const reason = needsDisableConfirm(ft, nextEnabled);
    if (reason) {
      setDisableConfirm({ ft, nextEnabled, reason });
      return;
    }
    void applyEnabledChange(ft, nextEnabled);
  };

  const handleSave = async () => {
    if (!editTarget || !editForm || !validation.valid) return;
    if (editTarget.enabled && !editForm.enabled) {
      const reason = needsDisableConfirm(editTarget, false);
      if (reason) {
        setDisableConfirm({ ft: editTarget, nextEnabled: false, reason });
        return;
      }
    }
    const maxFileSizeBytes = displayMbToBytes(parseFloat(editForm.maxSizeMb));
    const cmd = buildUpdateFileSettingsCommand(editTarget, {
      displayName: editForm.displayName.trim(),
      enabled: editForm.enabled,
      maxFileSizeBytes,
      maxPerUpload: maxPerUploadFromForm(editForm),
      mimeType: editForm.mimeType.trim(),
      description: editForm.description.trim(),
      requiresPreview: editForm.requiresPreview,
      isCompressible: editForm.isCompressible,
      category: editForm.category.trim(),
      priority: parseInt(editForm.priority, 10) || 0,
      isDefault: editForm.isDefault,
    });
    await updateMutation.mutate(cmd);
    closeEditSheet();
  };

  const setLimitsMutation = useAdminMutation(
    (cmd: SetFileTypeUploadLimitsCommand) => setFileTypeUploadLimits(cmd),
    { onSuccess: refetch }
  );

  const applyTypeLimit = async (
    scope: "selected" | "all",
    maxPerUpload: number | null
  ) => {
    const ids = scope === "selected" ? Array.from(selectedIds) : [];
    if (scope === "selected" && ids.length === 0) return;
    const result = await setLimitsMutation.mutate(
      new SetFileTypeUploadLimitsCommand({
        applyToAll: scope === "all",
        ids,
        maxPerUpload: maxPerUpload ?? undefined,
      })
    );
    if (scope === "selected") setSelectedIds(new Set());
    if (!result) return;
    if (result.failedCount === 0) {
      toast.success(
        maxPerUpload == null
          ? `Cleared the type file limit on ${result.updatedCount} file type(s)`
          : `Set the type file limit to ${maxPerUpload} on ${result.updatedCount} file type(s)`
      );
    } else {
      toast.warning(
        `${result.updatedCount} updated, ${result.failedCount} failed`
      );
    }
  };

  const handleApplyLimitDialog = async () => {
    if (!limitDialog) return;
    const parsed = parseInt(limitValue, 10);
    if (Number.isNaN(parsed) || parsed < 1 || parsed > 1000) {
      toast.error("Max per upload must be between 1 and 1000.");
      return;
    }
    await applyTypeLimit(limitDialog, parsed);
    setLimitDialog(null);
  };

  const handleBulk = async (enabled: boolean) => {
    const ids = Array.from(selectedIds);
    if (ids.length === 0) return;
    const result = await bulkMutation.mutate(
      new BulkUpdateFileSettingsCommand({ ids, enabled })
    );
    setSelectedIds(new Set());
    if (!result) return;
    if (result.failedCount === 0) {
      toast.success(
        enabled
          ? `${result.updatedCount} file type(s) enabled`
          : `${result.updatedCount} file type(s) disabled`
      );
    } else {
      toast.warning(
        `${result.updatedCount} updated, ${result.failedCount} failed`
      );
    }
  };

  const handlePageSizeChange = (value: string) => {
    setPageSize(Number(value));
    setPage(1);
    setSelectedIds(new Set());
  };

  return (
    <AdminSection
      className="min-w-0"
      icon={FileType2}
      title="File Types"
      description="Configure allowed file types for model uploads"
      bodyClassName="space-y-4 pt-4"
    >
      {error && <AdminErrorState message={error} onRetry={refetch} />}

      {fileSettings && fileSettings.allowedFileTypesInSync === false && (
        <AdminNotice
          tone="warning"
          title="Allowed file types are out of sync"
          action={
            <Button
              variant="outline"
              size="sm"
              onClick={() => void syncMutation.mutate(undefined)}
              disabled={syncMutation.isLoading}
            >
              {syncMutation.isLoading ? "Syncing..." : "Sync now"}
            </Button>
          }
        >
          Site allowed file types are out of sync with enabled file types in
          this table. Upload config uses the file types table; sync to update
          the legacy site string.
        </AdminNotice>
      )}

      <AdminToolbar>
        <AdminSearchInput
          value={searchInput}
          onChange={setSearchInput}
          placeholder="Search file types..."
        />
        <Select value={String(pageSize)} onValueChange={handlePageSizeChange}>
          <SelectTrigger
            variant="glass"
            aria-label="File types per page"
            className="w-[140px] text-white"
          >
            <SelectValue placeholder="Page size" />
          </SelectTrigger>
          <SelectContent variant="glass">
            {PAGE_SIZE_OPTIONS.map((size) => (
              <SelectItem key={size} value={String(size)}>
                {size} per page
              </SelectItem>
            ))}
          </SelectContent>
        </Select>
      </AdminToolbar>

      <div className="flex flex-wrap gap-2">
        <Button
          variant="outline"
          size="sm"
          onClick={() => {
            setLimitValue("10");
            setLimitDialog("all");
          }}
          disabled={setLimitsMutation.isLoading}
        >
          Set type limit for all file types
        </Button>
        <Button
          variant="outline"
          size="sm"
          onClick={() => setClearAllOpen(true)}
          disabled={setLimitsMutation.isLoading}
        >
          Clear all type limits
        </Button>
      </div>

      <div role="group" aria-label="Filter by category" className="flex flex-wrap gap-1.5">
        {["All", ...tabCategories].map((cat) => (
          <Button
            key={cat}
            type="button"
            variant={categoryFilter === cat ? "default" : "ghost"}
            size="sm"
            aria-pressed={categoryFilter === cat}
            onClick={() => {
              setCategoryFilter(cat);
              setPage(1);
            }}
          >
            {cat}
          </Button>
        ))}
      </div>

      <AdminBulkBar
        count={selectedIds.size}
        noun={selectedIds.size === 1 ? "file type" : "file types"}
        onClear={() => setSelectedIds(new Set())}
      >
        <Button
          variant="default"
          size="sm"
          onClick={() => handleBulk(true)}
          disabled={bulkMutation.isLoading}
        >
          Enable selected ({selectedIds.size})
        </Button>
        <Button
          variant="outline"
          size="sm"
          onClick={() => handleBulk(false)}
          disabled={bulkMutation.isLoading}
        >
          Disable selected ({selectedIds.size})
        </Button>
        <Button
          variant="outline"
          size="sm"
          onClick={() => {
            setLimitValue("10");
            setLimitDialog("selected");
          }}
          disabled={setLimitsMutation.isLoading}
        >
          Set type limit
        </Button>
        <Button
          variant="outline"
          size="sm"
          onClick={() => void applyTypeLimit("selected", null)}
          disabled={setLimitsMutation.isLoading}
        >
          Clear type limit
        </Button>
      </AdminBulkBar>

      {isLoading ? (
        <TableRowsSkeleton variant="default" rows={6} />
      ) : fileTypes.length === 0 ? (
        <div className="rounded-xl border border-dashed border-white/15">
          <AdminEmptyState
            icon={FileType2}
            title="No file types match your filters"
            description="Clear the search or pick a different category."
            action={
              <Button
                variant="outline"
                size="sm"
                onClick={() => {
                  setSearchInput("");
                  setCategoryFilter("All");
                  setPage(1);
                }}
              >
                Clear filters
              </Button>
            }
          />
        </div>
      ) : (
        <AdminScrollTable
          tableClassName="min-w-[28rem] lg:min-w-[42rem] xl:min-w-[64rem]"
          footer={
            <AdminTableFooter
              page={page}
              pageSize={pageSize}
              totalCount={totalCount}
              totalPages={totalPages}
              noun="file types"
              onPageChange={(p) => {
                setPage(p);
                setSelectedIds(new Set());
              }}
            />
          }
        >
          <thead className="bg-black/15">
            <tr className="border-b border-white/[0.08]">
              <th className={cn(adminTableHeadClass, "w-12")}>
                <input
                  type="checkbox"
                  aria-label="Select all file types on this page"
                  checked={allOnPageSelected}
                  ref={(el) => {
                    if (el) el.indeterminate = someOnPageSelected;
                  }}
                  onChange={toggleSelectAllOnPage}
                  className={adminCheckboxClass}
                />
              </th>
              <th className={adminTableHeadClass}>Extension</th>
              <th className={adminTableHeadClass}>Display Name</th>
              <th className={adminTableHeadClass}>Enabled</th>
              <th className={cn(adminTableHeadClass, colLg)}>Max Size</th>
              <th className={cn(adminTableHeadClass, colLg)}>Max / Upload</th>
              <th className={cn(adminTableHeadClass, "min-w-[10rem]", colXl)}>Description</th>
              <th className={cn(adminTableHeadClass, colLg)}>Preview</th>
              <th className={cn(adminTableHeadClass, colLg)}>Compress</th>
              <th className={adminTableHeadClass}>Category</th>
              <th className={cn(adminTableHeadClass, colXl)}>MIME</th>
              <th className={cn(adminTableHeadClass, "min-w-[8rem]", colXl)}>Created by</th>
              <th className={cn(adminTableHeadClass, colXl)}>Created</th>
              <th className={cn(adminTableHeadClass, "text-right")}>
                <span className="sr-only">Actions</span>
              </th>
            </tr>
          </thead>
          <tbody>
            {fileTypes.map((ft) => {
              const rowId = ft.id ?? "";
              const createdByTitle = [ft.createdByUsername, ft.createdByEmail]
                .filter(Boolean)
                .join(" · ");
              return (
                <tr key={rowId} className={adminTableRowClass}>
                  <td className={adminTableCellClass}>
                    <input
                      type="checkbox"
                      aria-label={`Select ${ft.fileExtension}`}
                      checked={rowId ? selectedIds.has(rowId) : false}
                      disabled={!rowId}
                      onChange={() => rowId && toggleRowSelection(rowId)}
                      className={adminCheckboxClass}
                    />
                  </td>
                  <td className={cn(adminTableCellClass, "font-mono text-white")}>
                    {ft.fileExtension}
                  </td>
                  <td className={cn(adminTableCellClass, "text-white")}>
                    {ft.displayName ?? ft.fileExtension}
                  </td>
                  <td className={adminTableCellClass}>
                    <Switch
                      aria-label={`Enable ${ft.fileExtension}`}
                      checked={ft.enabled ?? true}
                      onCheckedChange={(v) => requestEnabledChange(ft, v)}
                      className="data-[state=checked]:bg-primary"
                    />
                  </td>
                  <td
                    className={cn(
                      adminTableCellClass,
                      "font-mono text-sm tabular-nums text-white/60",
                      colLg
                    )}
                  >
                    {formatBytes(ft.maxFileSizeBytes)}
                  </td>
                  <td
                    className={cn(
                      adminTableCellClass,
                      "font-mono text-sm tabular-nums text-white/60",
                      colLg
                    )}
                  >
                    {ft.maxPerUpload != null ? ft.maxPerUpload : "No limit"}
                  </td>
                  <td
                    className={cn(
                      adminTableCellClass,
                      "max-w-xs truncate text-sm text-white/65",
                      colXl
                    )}
                    title={ft.description || undefined}
                  >
                    {ft.description?.trim() ? ft.description : "—"}
                  </td>
                  <td className={cn(adminTableCellClass, colLg)}>
                    {boolBadge(ft.requiresPreview)}
                  </td>
                  <td className={cn(adminTableCellClass, colLg)}>
                    {boolBadge(ft.isCompressible)}
                  </td>
                  <td className={cn(adminTableCellClass, "text-sm text-white/80")}>
                    {ft.category || "—"}
                  </td>
                  <td
                    className={cn(
                      adminTableCellClass,
                      "max-w-[8rem] truncate font-mono text-xs text-white/55",
                      colXl
                    )}
                    title={ft.mimeType || undefined}
                  >
                    {ft.mimeType ?? "—"}
                  </td>
                  <td
                    className={cn(adminTableCellClass, "text-sm", colXl)}
                    title={createdByTitle || undefined}
                  >
                    <div className="text-white">{ft.createdByUsername || "Unknown"}</div>
                    {ft.createdByEmail ? (
                      <div className="max-w-[8rem] truncate text-xs text-white/50">
                        {ft.createdByEmail}
                      </div>
                    ) : null}
                  </td>
                  <td
                    className={cn(
                      adminTableCellClass,
                      "whitespace-nowrap text-sm text-white/55",
                      colXl
                    )}
                  >
                    {formatDate(ft.createdAt)}
                  </td>
                  <td className={cn(adminTableCellClass, "text-right")}>
                    <Button
                      variant="ghost"
                      size="icon"
                      aria-label={`Edit ${ft.fileExtension}`}
                      onClick={() => openEdit(ft)}
                      className="text-white/70 hover:text-white"
                    >
                      <Pencil className="size-4" />
                    </Button>
                  </td>
                </tr>
              );
            })}
          </tbody>
        </AdminScrollTable>
      )}

      <Sheet
        open={!!editTarget && !!editForm}
        onOpenChange={(open) => {
          if (!open) closeEditSheet();
        }}
      >
        <SheetContent side="right" variant="glass" className="sm:max-w-md">
          <AdminSheetHeader>
            <SheetTitle>Edit File Type</SheetTitle>
            <SheetDescription>
              Update file type configuration for uploads.
            </SheetDescription>
          </AdminSheetHeader>
          {editForm && editTarget && (
            <AdminSheetBody className="pb-4 pt-4">
              <AdminSubheading className="pt-0">Identity</AdminSubheading>
              <AdminFormField label="Extension">
                <Input
                  variant="glass"
                  value={editTarget.fileExtension ?? ""}
                  readOnly
                  className="font-mono text-white/70"
                />
              </AdminFormField>
              <AdminFormField
                label="Display name"
                hint="Shown in upload UI and admin lists."
                error={validation.displayName}
              >
                <Input
                  variant="glass"
                  value={editForm.displayName}
                  onChange={(e) =>
                    setEditForm((p) =>
                      p ? { ...p, displayName: e.target.value } : p
                    )
                  }
                  className={cn(
                    "text-white",
                    validation.displayName && "border-red-500/50"
                  )}
                />
              </AdminFormField>
              <AdminFormField label="MIME type" error={validation.mimeType}>
                <Input
                  variant="glass"
                  value={editForm.mimeType}
                  onChange={(e) =>
                    setEditForm((p) =>
                      p ? { ...p, mimeType: e.target.value } : p
                    )
                  }
                  className="font-mono text-sm text-white"
                />
              </AdminFormField>
              <AdminFormField
                label="Description"
                optional
                error={validation.description}
              >
                <Textarea
                  variant="glass"
                  value={editForm.description}
                  onChange={(e) =>
                    setEditForm((p) =>
                      p ? { ...p, description: e.target.value } : p
                    )
                  }
                  rows={3}
                  className="text-white"
                />
              </AdminFormField>

              <AdminSubheading>Limits</AdminSubheading>
              <div className="grid gap-4 sm:grid-cols-2">
                <AdminFormField
                  label="Max file size (MB)"
                  hint={
                    editForm.maxSizeMb
                      ? `≈ ${displayMbToBytes(parseFloat(editForm.maxSizeMb) || 0).toLocaleString()} bytes`
                      : "Stored as bytes on the server."
                  }
                  error={validation.maxSizeMb}
                >
                  <Input
                    variant="glass"
                    type="number"
                    step="0.01"
                    min="0"
                    value={editForm.maxSizeMb}
                    onChange={(e) =>
                      setEditForm((p) =>
                        p ? { ...p, maxSizeMb: e.target.value } : p
                      )
                    }
                    className="text-white"
                  />
                </AdminFormField>
                <div className="space-y-3">
                  <AdminToggle
                    label="Limit files of this type"
                    description={
                      editForm.limitFilesOfType
                        ? "Files of this extension in one upload cannot exceed this number."
                        : typeFileLimitHint(false, "", siteMaxFilesPerUpload)
                    }
                    checked={editForm.limitFilesOfType}
                    onCheckedChange={(v) =>
                      setEditForm((p) =>
                        p ? { ...p, limitFilesOfType: v } : p
                      )
                    }
                  />
                  {editForm.limitFilesOfType ? (
                    <AdminFormField
                      label="Max per upload"
                      hint={typeFileLimitHint(
                        true,
                        editForm.maxPerUpload,
                        siteMaxFilesPerUpload
                      )}
                      error={validation.maxPerUpload}
                    >
                      <Input
                        variant="glass"
                        type="number"
                        min={1}
                        max={1000}
                        value={editForm.maxPerUpload}
                        onChange={(e) =>
                          setEditForm((p) =>
                            p ? { ...p, maxPerUpload: e.target.value } : p
                          )
                        }
                        className="text-white"
                      />
                    </AdminFormField>
                  ) : null}
                </div>
              </div>

              <AdminSubheading>Upload picker</AdminSubheading>
              <div className="grid gap-4 sm:grid-cols-2">
                <AdminFormField label="Category" hint="Groups types in the upload picker.">
                  <Select
                    value={editForm.category}
                    onValueChange={(v) =>
                      setEditForm((p) => (p ? { ...p, category: v } : p))
                    }
                  >
                    <SelectTrigger variant="glass" className="w-full text-white">
                      <SelectValue />
                    </SelectTrigger>
                    <SelectContent variant="glass">
                      {FILE_TYPE_CATEGORY_OPTIONS.map((c) => (
                        <SelectItem key={c} value={c}>
                          {c}
                        </SelectItem>
                      ))}
                    </SelectContent>
                  </Select>
                </AdminFormField>
                <AdminFormField
                  label="Priority"
                  hint="Lower numbers appear first within a category."
                >
                  <Input
                    variant="glass"
                    type="number"
                    value={editForm.priority}
                    onChange={(e) =>
                      setEditForm((p) =>
                        p ? { ...p, priority: e.target.value } : p
                      )
                    }
                    className="text-white"
                  />
                </AdminFormField>
              </div>

              <AdminSubheading>Behavior</AdminSubheading>
              <div>
                <AdminToggle
                  label="Enabled"
                  description="When on, this type is included in upload config (GetFileConfig)."
                  checked={editForm.enabled}
                  onCheckedChange={(v) =>
                    setEditForm((p) => (p ? { ...p, enabled: v } : p))
                  }
                />
                <AdminToggle
                  label="Requires preview"
                  description="Upload flow may require a preview or thumbnail for this type."
                  checked={editForm.requiresPreview}
                  onCheckedChange={(v) =>
                    setEditForm((p) =>
                      p ? { ...p, requiresPreview: v } : p
                    )
                  }
                />
                <AdminToggle
                  label="Is compressible"
                  description="When site compression is enabled, large files of this type may be compressed."
                  checked={editForm.isCompressible}
                  onCheckedChange={(v) =>
                    setEditForm((p) =>
                      p ? { ...p, isCompressible: v } : p
                    )
                  }
                />
                <AdminToggle
                  label="Default type"
                  description="Seeded defaults; disabling may affect expected formats."
                  checked={editForm.isDefault}
                  onCheckedChange={(v) =>
                    setEditForm((p) => (p ? { ...p, isDefault: v } : p))
                  }
                />
              </div>

              <dl className="space-y-1 rounded-lg border border-white/10 bg-white/[0.04] p-3 text-xs text-white/60">
                <div className="flex justify-between gap-3">
                  <dt>Created</dt>
                  <dd className="text-right text-white/75">{formatDate(editTarget.createdAt)}</dd>
                </div>
                <div className="flex justify-between gap-3">
                  <dt>Created by</dt>
                  <dd className="text-right text-white/75">
                    {editTarget.createdByUsername ?? "Unknown"}
                    {editTarget.createdByEmail
                      ? ` (${editTarget.createdByEmail})`
                      : ""}
                  </dd>
                </div>
                {editTarget.updatedAt ? (
                  <div className="flex justify-between gap-3">
                    <dt>Updated</dt>
                    <dd className="text-right text-white/75">{formatDate(editTarget.updatedAt)}</dd>
                  </div>
                ) : null}
                {editTarget.updatedByUsername ? (
                  <div className="flex justify-between gap-3">
                    <dt>Updated by</dt>
                    <dd className="text-right text-white/75">{editTarget.updatedByUsername}</dd>
                  </div>
                ) : null}
              </dl>
            </AdminSheetBody>
          )}
          <AdminSheetFooter>
            <Button variant="outline" onClick={closeEditSheet}>
              Cancel
            </Button>
            <Button
              variant="default"
              onClick={handleSave}
              disabled={updateMutation.isLoading || !validation.valid}
            >
              {updateMutation.isLoading ? "Saving..." : "Save"}
            </Button>
          </AdminSheetFooter>
        </SheetContent>
      </Sheet>

      <Dialog
        open={!!disableConfirm}
        onOpenChange={(open) => !open && setDisableConfirm(null)}
      >
        <DialogContent variant="glass" className="sm:max-w-md">
          <DialogHeader>
            <DialogTitle>Disable file type?</DialogTitle>
            <DialogDescription>{disableConfirm?.reason}</DialogDescription>
          </DialogHeader>
          <DialogFooter>
            <Button variant="outline" onClick={() => setDisableConfirm(null)}>
              Cancel
            </Button>
            <Button
              variant="glass"
              onClick={async () => {
                if (!disableConfirm) return;
                if (editTarget && editForm && disableConfirm.ft.id === editTarget.id && !disableConfirm.nextEnabled) {
                  const maxFileSizeBytes = displayMbToBytes(parseFloat(editForm.maxSizeMb));
                  const cmd = buildUpdateFileSettingsCommand(editTarget, {
                    displayName: editForm.displayName.trim(),
                    enabled: false,
                    maxFileSizeBytes,
                    maxPerUpload: maxPerUploadFromForm(editForm),
                    mimeType: editForm.mimeType.trim(),
                    description: editForm.description.trim(),
                    requiresPreview: editForm.requiresPreview,
                    isCompressible: editForm.isCompressible,
                    category: editForm.category.trim(),
                    priority: parseInt(editForm.priority, 10) || 0,
                    isDefault: editForm.isDefault,
                  });
                  await updateMutation.mutate(cmd);
                  closeEditSheet();
                } else {
                  await applyEnabledChange(
                    disableConfirm.ft,
                    disableConfirm.nextEnabled
                  );
                }
                setDisableConfirm(null);
              }}
            >
              Disable anyway
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>

      <Dialog
        open={limitDialog != null}
        onOpenChange={(open) => {
          if (!open) setLimitDialog(null);
        }}
      >
        <DialogContent variant="glass" className="sm:max-w-md">
          <DialogHeader>
            <DialogTitle>
              {limitDialog === "all"
                ? "Set type limit for all file types"
                : "Set type limit"}
            </DialogTitle>
            <DialogDescription>
              {limitDialog === "all"
                ? "This number becomes the type file limit for every file type."
                : `This number becomes the type file limit for ${selectedIds.size} selected file type(s).`}
            </DialogDescription>
          </DialogHeader>
          <AdminFormField
            label="Max per upload"
            hint={typeFileLimitHint(true, limitValue, siteMaxFilesPerUpload)}
          >
            <Input
              variant="glass"
              type="number"
              min={1}
              max={1000}
              value={limitValue}
              onChange={(e) => setLimitValue(e.target.value)}
              className="text-white"
            />
          </AdminFormField>
          <DialogFooter>
            <Button variant="outline" onClick={() => setLimitDialog(null)}>
              Cancel
            </Button>
            <Button
              variant="default"
              onClick={() => void handleApplyLimitDialog()}
              disabled={setLimitsMutation.isLoading}
            >
              {setLimitsMutation.isLoading ? "Saving..." : "Apply"}
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>

      <Dialog open={clearAllOpen} onOpenChange={setClearAllOpen}>
        <DialogContent variant="glass" className="sm:max-w-md">
          <DialogHeader>
            <DialogTitle>Clear all type limits?</DialogTitle>
            <DialogDescription>
              Every file type will have no extra quota. The site file limit still caps each upload.
            </DialogDescription>
          </DialogHeader>
          <DialogFooter>
            <Button variant="outline" onClick={() => setClearAllOpen(false)}>
              Cancel
            </Button>
            <Button
              variant="default"
              onClick={() => {
                setClearAllOpen(false);
                void applyTypeLimit("all", null);
              }}
              disabled={setLimitsMutation.isLoading}
            >
              Clear all type limits
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </AdminSection>
  );
}
