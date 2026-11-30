"use client";

import { useMemo, useState } from "react";
import { Plus, Pencil, Tags, Trash2 } from "lucide-react";
import {
  AdminBulkBar,
  AdminColorInput,
  AdminEmptyState,
  AdminErrorState,
  AdminFormField,
  AdminSection,
  AdminSheetBody,
  AdminSheetFooter,
  AdminSheetHeader,
  AdminTableFooter,
  adminCheckboxClass,
  adminTableCellClass,
  adminTableHeadClass,
  adminTableRowClass,
} from "@/components/admin/kit";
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
  Sheet,
  SheetContent,
  SheetDescription,
  SheetTitle,
} from "@/components/ui/sheet";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
import {
  getCategories,
  createCategory,
  updateCategory,
  deleteCategory,
  deleteCategories,
} from "@/lib/services/adminService";
import { useAdminQuery } from "@/lib/hooks/use-admin-query";
import { useAdminMutation } from "@/lib/hooks/use-admin-mutation";
import { formatDate } from "@/lib/utils/format";
import type { CategoryDto } from "@/lib/api/client";
import { CreateCategoryCommand, UpdateCategoryCommand } from "@/lib/api/client";
import { TableRowsSkeleton } from "@/components/ui/skeletons";
import { toast } from "sonner";

import { Textarea } from "@/components/ui/glass/textarea";
import { cn } from "@/lib/utils";
import { AdminScrollTable } from "./admin-scroll-table";

const PAGE_SIZE_OPTIONS = [10, 20, 50, 100] as const;
const colLg = "hidden lg:table-cell";
const colXl = "hidden xl:table-cell";
const DEFAULT_EDIT_COLOR = "#6366f1";

function colorForPicker(hex?: string | null): string {
  if (!hex?.startsWith("#")) {
    return DEFAULT_EDIT_COLOR;
  }
  if (hex.length === 4) {
    return `#${hex[1]}${hex[1]}${hex[2]}${hex[2]}${hex[3]}${hex[3]}`;
  }
  return hex.length === 7 ? hex : DEFAULT_EDIT_COLOR;
}

function ColorCell({ color }: { color?: string | null }) {
  if (!color?.trim()) {
    return <span className="text-white/40">—</span>;
  }
  return (
    <div className="flex items-center gap-2 min-w-[7rem]">
      <span
        className="size-5 shrink-0 rounded-md ring-1 ring-inset ring-white/25"
        style={{ backgroundColor: color }}
        aria-hidden
      />
      <span className="truncate font-mono text-xs text-white/65">{color}</span>
    </div>
  );
}

function IconCell({ icon }: { icon?: string | null }) {
  if (!icon?.trim()) {
    return <span className="text-white/40">—</span>;
  }
  return <i className={`${icon} text-white/80`} aria-hidden />;
}

export function CategoriesSection() {
  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = useState<number>(20);
  const [selectedIds, setSelectedIds] = useState<Set<string>>(new Set());
  const [bulkDeleteOpen, setBulkDeleteOpen] = useState(false);

  const {
    data: categoriesData,
    isLoading,
    error,
    refetch,
  } = useAdminQuery(
    () => getCategories(page, pageSize, undefined),
    [page, pageSize]
  );

  const createMutation = useAdminMutation(
    (cmd: CreateCategoryCommand) => createCategory(cmd),
    { onSuccess: refetch, successMessage: "Category created" }
  );
  const updateMutation = useAdminMutation(
    ([id, cmd]: [string, UpdateCategoryCommand]) => updateCategory(id, cmd),
    { onSuccess: refetch, successMessage: "Category updated" }
  );
  const deleteMutation = useAdminMutation(
    (id: string) => deleteCategory(id),
    { onSuccess: refetch, successMessage: "Category deleted" }
  );
  const bulkDeleteMutation = useAdminMutation(
    (ids: string[]) => deleteCategories(ids),
    { onSuccess: refetch, showToast: false }
  );

  const [createOpen, setCreateOpen] = useState(false);
  const [createName, setCreateName] = useState("");
  const [editTarget, setEditTarget] = useState<CategoryDto | null>(null);
  const [editName, setEditName] = useState("");
  const [editDescription, setEditDescription] = useState("");
  const [editColor, setEditColor] = useState(DEFAULT_EDIT_COLOR);
  const [deleteTarget, setDeleteTarget] = useState<CategoryDto | null>(null);

  const categories = categoriesData?.categories ?? [];
  const totalCount = categoriesData?.totalCount ?? 0;
  const totalPages = categoriesData?.totalPages ?? 1;

  const pageIds = useMemo(
    () => categories.map((c) => c.id).filter(Boolean) as string[],
    [categories]
  );

  const allOnPageSelected =
    pageIds.length > 0 && pageIds.every((id) => selectedIds.has(id));

  const someOnPageSelected =
    pageIds.some((id) => selectedIds.has(id)) && !allOnPageSelected;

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
      if (next.has(id)) {
        next.delete(id);
      } else {
        next.add(id);
      }
      return next;
    });
  };

  const closeCreateSheet = () => {
    setCreateOpen(false);
    setCreateName("");
  };

  const handleCreate = async () => {
    const name = createName.trim();
    if (!name) return;
    await createMutation.mutate(new CreateCategoryCommand({ name }));
    closeCreateSheet();
  };

  const closeEditSheet = () => {
    setEditTarget(null);
    setEditName("");
    setEditDescription("");
    setEditColor(DEFAULT_EDIT_COLOR);
  };

  const handleUpdate = async () => {
    if (!editTarget?.id || !editName.trim()) return;
    await updateMutation.mutate([
      editTarget.id,
      new UpdateCategoryCommand({
        id: editTarget.id,
        name: editName.trim(),
        description: editDescription.trim(),
        color: editColor.trim(),
      }),
    ]);
    closeEditSheet();
  };

  const handleDelete = async () => {
    if (!deleteTarget?.id) return;
    await deleteMutation.mutate(deleteTarget.id);
    setDeleteTarget(null);
  };

  const handleBulkDelete = async () => {
    const ids = Array.from(selectedIds);
    if (ids.length === 0) return;

    const result = await bulkDeleteMutation.mutate(ids);
    setBulkDeleteOpen(false);
    setSelectedIds(new Set());

    if (!result) return;

    if (result.failedCount === 0) {
      toast.success(
        result.deletedCount === 1
          ? "1 category deleted"
          : `${result.deletedCount} categories deleted`
      );
    } else if (result.deletedCount === 0) {
      toast.error("No categories could be deleted");
    } else {
      toast.warning(
        `${result.deletedCount} deleted, ${result.failedCount} could not be deleted`
      );
    }
  };

  const openEdit = (c: CategoryDto) => {
    setEditTarget(c);
    setEditName(c.name ?? "");
    setEditDescription(c.description ?? "");
    setEditColor(colorForPicker(c.color));
  };

  const handlePageSizeChange = (value: string) => {
    setPageSize(Number(value));
    setPage(1);
    setSelectedIds(new Set());
  };

  return (
    <AdminSection
      className="min-w-0"
      icon={Tags}
      title="Categories"
      description="Manage model categories for organization and filtering"
      actions={
        <Button variant="default" size="sm" onClick={() => setCreateOpen(true)}>
          <Plus className="size-4" />
          Create Category
        </Button>
      }
      bodyClassName="space-y-4 pt-4"
    >
      {error && <AdminErrorState message={error} onRetry={refetch} />}

      <div className="flex flex-wrap items-center justify-between gap-3">
        <div className="min-w-0 flex-1">
          <AdminBulkBar
            count={selectedIds.size}
            noun={selectedIds.size === 1 ? "category" : "categories"}
            onClear={() => setSelectedIds(new Set())}
          >
            <Button
              variant="destructive"
              size="sm"
              onClick={() => setBulkDeleteOpen(true)}
              disabled={bulkDeleteMutation.isLoading}
            >
              <Trash2 className="size-4" />
              Delete selected ({selectedIds.size})
            </Button>
          </AdminBulkBar>
        </div>
        <Select value={String(pageSize)} onValueChange={handlePageSizeChange}>
          <SelectTrigger
            variant="glass"
            aria-label="Categories per page"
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
      </div>

      {isLoading ? (
        <TableRowsSkeleton variant="default" rows={5} />
      ) : categories.length === 0 ? (
        <div className="rounded-xl border border-dashed border-white/15">
          <AdminEmptyState
            icon={Tags}
            title="No categories yet"
            description="Categories let people browse and filter models. Create a few before you invite users, such as Miniatures, Props, or Tools."
            action={
              <Button variant="default" size="sm" onClick={() => setCreateOpen(true)}>
                <Plus className="size-4" />
                Create your first category
              </Button>
            }
          />
        </div>
      ) : (
        <AdminScrollTable
          tableClassName="min-w-[28rem] lg:min-w-[40rem] xl:min-w-[52rem]"
          footer={
            <AdminTableFooter
              page={page}
              pageSize={pageSize}
              totalCount={totalCount}
              totalPages={totalPages}
              noun="categories"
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
                  aria-label="Select all categories on this page"
                  checked={allOnPageSelected}
                  ref={(el) => {
                    if (el) {
                      el.indeterminate = someOnPageSelected;
                    }
                  }}
                  onChange={toggleSelectAllOnPage}
                  className={adminCheckboxClass}
                />
              </th>
              <th className={adminTableHeadClass}>Name</th>
              <th className={adminTableHeadClass}>Color</th>
              <th className={adminTableHeadClass}>Icon</th>
              <th className={cn(adminTableHeadClass, colLg)}>Description</th>
              <th className={cn(adminTableHeadClass, colXl)}>Created by</th>
              <th className={cn(adminTableHeadClass, colXl)}>Created</th>
              <th className={cn(adminTableHeadClass, "text-right")}>
                <span className="sr-only">Actions</span>
              </th>
            </tr>
          </thead>
          <tbody>
            {categories.map((c) => {
              const rowId = c.id ?? "";
              const createdByTitle = [c.createdByUsername, c.createdByEmail]
                .filter(Boolean)
                .join(" · ");
              return (
                <tr key={rowId} className={adminTableRowClass}>
                  <td className={adminTableCellClass}>
                    <input
                      type="checkbox"
                      aria-label={`Select ${c.name}`}
                      checked={rowId ? selectedIds.has(rowId) : false}
                      disabled={!rowId}
                      onChange={() => rowId && toggleRowSelection(rowId)}
                      className={adminCheckboxClass}
                    />
                  </td>
                  <td className={cn(adminTableCellClass, "font-medium text-white")}>
                    {c.name}
                  </td>
                  <td className={adminTableCellClass}>
                    <ColorCell color={c.color} />
                  </td>
                  <td className={adminTableCellClass}>
                    <IconCell icon={c.icon} />
                  </td>
                  <td
                    className={cn(
                      adminTableCellClass,
                      "max-w-xs truncate text-sm text-white/65",
                      colLg
                    )}
                    title={c.description || undefined}
                  >
                    {c.description?.trim() ? c.description : "—"}
                  </td>
                  <td
                    className={cn(adminTableCellClass, "text-sm", colXl)}
                    title={createdByTitle || undefined}
                  >
                    <div className="text-white">{c.createdByUsername || "Unknown"}</div>
                    {c.createdByEmail ? (
                      <div className="max-w-[10rem] truncate text-xs text-white/50">
                        {c.createdByEmail}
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
                    {formatDate(c.createdAt)}
                  </td>
                  <td className={cn(adminTableCellClass, "text-right")}>
                    <div className="flex justify-end gap-1">
                      <Button
                        variant="ghost"
                        size="icon"
                        aria-label={`Edit ${c.name}`}
                        onClick={() => openEdit(c)}
                        className="text-white/70 hover:text-white"
                      >
                        <Pencil className="size-4" />
                      </Button>
                      <Button
                        variant="ghost"
                        size="icon"
                        aria-label={`Delete ${c.name}`}
                        onClick={() => setDeleteTarget(c)}
                        className="text-red-300/80 hover:text-red-300"
                      >
                        <Trash2 className="size-4" />
                      </Button>
                    </div>
                  </td>
                </tr>
              );
            })}
          </tbody>
        </AdminScrollTable>
      )}

      <Sheet
        open={createOpen}
        onOpenChange={(open) => {
          if (open) setCreateOpen(true);
          else closeCreateSheet();
        }}
      >
        <SheetContent side="right" variant="glass" className="sm:max-w-md">
          <AdminSheetHeader>
            <SheetTitle>Create Category</SheetTitle>
            <SheetDescription>
              Name the category. You can add a color and description afterwards.
            </SheetDescription>
          </AdminSheetHeader>
          <AdminSheetBody className="pt-4">
            <AdminFormField label="Name">
              <Input
                variant="glass"
                value={createName}
                onChange={(e) => setCreateName(e.target.value)}
                placeholder="Category name"
                className="text-white placeholder:text-white/50"
              />
            </AdminFormField>
          </AdminSheetBody>
          <AdminSheetFooter>
            <Button variant="outline" onClick={closeCreateSheet}>
              Cancel
            </Button>
            <Button
              variant="default"
              onClick={handleCreate}
              disabled={createMutation.isLoading || !createName.trim()}
            >
              {createMutation.isLoading ? "Creating..." : "Create Category"}
            </Button>
          </AdminSheetFooter>
        </SheetContent>
      </Sheet>

      <Sheet
        open={!!editTarget}
        onOpenChange={(open) => {
          if (!open) closeEditSheet();
        }}
      >
        <SheetContent side="right" variant="glass" className="sm:max-w-md">
          <AdminSheetHeader>
            <SheetTitle>Edit Category</SheetTitle>
            <SheetDescription>
              Update the category name, description, and color.
            </SheetDescription>
          </AdminSheetHeader>
          <AdminSheetBody className="pt-4">
            <AdminFormField label="Name">
              <Input
                variant="glass"
                value={editName}
                onChange={(e) => setEditName(e.target.value)}
                placeholder="Category name"
                className="text-white placeholder:text-white/50"
              />
            </AdminFormField>
            <AdminFormField label="Description" optional>
              <Textarea
                variant="glass"
                value={editDescription}
                onChange={(e) => setEditDescription(e.target.value)}
                placeholder="Describe this category"
                rows={4}
                className="text-white placeholder:text-white/50"
              />
            </AdminFormField>
            <div className="space-y-1.5">
              <span className="block text-sm font-medium text-white">Color</span>
              <AdminColorInput
                value={editColor}
                onChange={setEditColor}
                fallback={DEFAULT_EDIT_COLOR}
              />
            </div>
          </AdminSheetBody>
          <AdminSheetFooter>
            <Button variant="outline" onClick={closeEditSheet}>
              Cancel
            </Button>
            <Button
              variant="default"
              onClick={handleUpdate}
              disabled={updateMutation.isLoading || !editName.trim()}
            >
              {updateMutation.isLoading ? "Saving..." : "Save"}
            </Button>
          </AdminSheetFooter>
        </SheetContent>
      </Sheet>

      <Dialog
        open={!!deleteTarget}
        onOpenChange={(open) => !open && setDeleteTarget(null)}
      >
        <DialogContent variant="glass">
          <DialogHeader>
            <DialogTitle>Delete Category</DialogTitle>
            <DialogDescription>
              Are you sure you want to delete &quot;{deleteTarget?.name}&quot;?
              This cannot be undone.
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

      <Dialog open={bulkDeleteOpen} onOpenChange={setBulkDeleteOpen}>
        <DialogContent variant="glass">
          <DialogHeader>
            <DialogTitle>Delete selected categories</DialogTitle>
            <DialogDescription>
              Delete {selectedIds.size} selected{" "}
              {selectedIds.size === 1 ? "category" : "categories"}? Categories
              in use by models will not be removed.
            </DialogDescription>
          </DialogHeader>
          <DialogFooter>
            <Button variant="outline" onClick={() => setBulkDeleteOpen(false)}>
              Cancel
            </Button>
            <Button
              variant="destructive"
              onClick={handleBulkDelete}
              disabled={bulkDeleteMutation.isLoading}
            >
              {bulkDeleteMutation.isLoading ? "Deleting..." : "Delete selected"}
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </AdminSection>
  );
}
