"use client";

import { useState, useCallback } from "react";
import {
  Sheet,
  SheetContent,
  SheetDescription,
  SheetHeader,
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
import { Button } from "@/components/primitives/button";
import { cn } from "@/lib/utils";
import type { ModelWithReactions } from "@/lib/types/modelReactions";
import { ModelEditForm } from "./model-edit-form";
import { ModelVersionManager } from "./model-version-manager";
import { VersionEditor, type ExtendedModelVersion } from "./version-editor";

export type EditModelTab = "edit" | "version" | "editVersion";

export interface EditModelSheetProps {
  model: ModelWithReactions;
  open: boolean;
  onOpenChange: (open: boolean) => void;
  initialTab?: EditModelTab;
  onModelUpdate?: (model: ModelWithReactions) => void;
  onVersionCreated?: () => void;
  onVersionUpdate?: (versionId: string, updated: ExtendedModelVersion) => void;
  canMutateVersions?: boolean;
  canViewVersionHistory?: boolean;
}

type PendingAction = { type: "close" } | { type: "mode"; tab: EditModelTab };

function modeLabel(tab: EditModelTab, canMutateVersions: boolean) {
  if (tab === "edit") return "Model details";
  if (tab === "version") return "New version";
  return canMutateVersions ? "Edit versions" : "View versions";
}

function resolveTab(
  tab: EditModelTab,
  canMutateVersions: boolean,
  canViewVersionHistory: boolean
): EditModelTab {
  if (tab === "version" && !canMutateVersions) return "edit";
  if (tab === "editVersion" && !canViewVersionHistory) return "edit";
  return tab;
}

export function EditModelSheet({
  model,
  open,
  onOpenChange,
  initialTab = "edit",
  onModelUpdate,
  onVersionCreated,
  onVersionUpdate,
  canMutateVersions = true,
  canViewVersionHistory = true,
}: EditModelSheetProps) {
  const [activeTab, setActiveTab] = useState<EditModelTab>(() =>
    resolveTab(initialTab, canMutateVersions, canViewVersionHistory)
  );
  const [isDirty, setIsDirty] = useState(false);
  const [pending, setPending] = useState<PendingAction | null>(null);
  const [wasOpen, setWasOpen] = useState(open);

  if (open !== wasOpen) {
    setWasOpen(open);
    if (open) {
      setActiveTab(resolveTab(initialTab, canMutateVersions, canViewVersionHistory));
      setIsDirty(false);
      setPending(null);
    }
  }

  const handleDirtyChange = useCallback((dirty: boolean) => {
    setIsDirty(dirty);
  }, []);

  const closeSheet = useCallback(() => {
    setIsDirty(false);
    setPending(null);
    onOpenChange(false);
  }, [onOpenChange]);

  const requestClose = useCallback(() => {
    if (isDirty) {
      setPending({ type: "close" });
      return;
    }
    closeSheet();
  }, [closeSheet, isDirty]);

  const requestMode = useCallback(
    (tab: EditModelTab) => {
      if (tab === activeTab) return;
      if (isDirty) {
        setPending({ type: "mode", tab });
        return;
      }
      setActiveTab(tab);
    },
    [activeTab, isDirty]
  );

  const handleOpenChange = useCallback(
    (nextOpen: boolean) => {
      if (nextOpen || pending) return;
      requestClose();
    },
    [pending, requestClose]
  );

  const confirmDiscard = useCallback(() => {
    const action = pending;
    setPending(null);
    setIsDirty(false);
    if (!action || action.type === "close") {
      onOpenChange(false);
      return;
    }
    setActiveTab(action.tab);
  }, [onOpenChange, pending]);

  const handleModelUpdate = useCallback(
    (updated: ModelWithReactions) => {
      setIsDirty(false);
      setPending(null);
      onModelUpdate?.(updated);
      onOpenChange(false);
    },
    [onModelUpdate, onOpenChange]
  );

  const modes: EditModelTab[] = ["edit"];
  if (canMutateVersions) modes.push("version");
  if (canViewVersionHistory) modes.push("editVersion");
  const otherModes = modes.filter((tab) => tab !== activeTab);

  return (
    <>
      <Sheet open={open} onOpenChange={handleOpenChange}>
        <SheetContent
          side="right"
          variant="glass"
          data-edit-mode={activeTab}
          overlayClassName="bg-black/40 backdrop-blur-none"
          className={cn(
            "w-full gap-0 p-0 sm:max-w-lg",
            activeTab !== "edit" && "sm:max-w-2xl"
          )}
          onPointerDownOutside={(event) => {
            if (pending) event.preventDefault();
          }}
          onEscapeKeyDown={(event) => {
            if (pending) {
              event.preventDefault();
            }
          }}
        >
          <SheetHeader className="shrink-0 space-y-1 border-b border-white/10 px-5 py-4 pr-12 text-left">
            <SheetTitle className="text-lg font-semibold tracking-tight text-white">
              {model.name ?? "Untitled model"}
            </SheetTitle>
            <SheetDescription>{modeLabel(activeTab, canMutateVersions)}</SheetDescription>
            {otherModes.length > 0 && (
              <div className="flex flex-wrap items-center gap-x-3 gap-y-1 pt-1">
                {otherModes.map((tab) => (
                  <button
                    key={tab}
                    type="button"
                    onClick={() => requestMode(tab)}
                    className="text-sm text-white/70 underline-offset-4 hover:text-white hover:underline focus-visible:rounded-sm focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-white/50"
                  >
                    {modeLabel(tab, canMutateVersions)}
                  </button>
                ))}
              </div>
            )}
          </SheetHeader>

          <div className="flex min-h-0 flex-1 flex-col">
            {activeTab === "edit" && (
              <ModelEditForm
                model={model}
                onSave={handleModelUpdate}
                onCancel={requestClose}
                onDirtyChange={handleDirtyChange}
              />
            )}
            {activeTab === "version" && canMutateVersions && (
              <ModelVersionManager
                model={model}
                onCreateVersion={onVersionCreated ?? closeSheet}
                onCancel={requestClose}
                onDirtyChange={handleDirtyChange}
              />
            )}
            {activeTab === "editVersion" && canViewVersionHistory && (
              <VersionEditor
                model={model}
                onVersionUpdate={onVersionUpdate ?? (() => {})}
                onCancel={requestClose}
                readOnly={!canMutateVersions}
              />
            )}
          </div>
        </SheetContent>
      </Sheet>

      <Dialog open={pending != null} onOpenChange={(next) => !next && setPending(null)}>
        <DialogContent variant="glass" className="sm:max-w-md">
          <DialogHeader>
            <DialogTitle>Discard unsaved changes?</DialogTitle>
            <DialogDescription>
              Your edits stay in this panel until you save them.
            </DialogDescription>
          </DialogHeader>
          <DialogFooter>
            <Button type="button" variant="outline" onClick={() => setPending(null)}>
              Keep editing
            </Button>
            <Button type="button" variant="destructive" onClick={confirmDiscard}>
              Discard
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </>
  );
}

export const EditModelModal = EditModelSheet;
