"use client";

import { useState } from "react";
import { Trash2 } from "lucide-react";
import { Button } from "@/components/primitives/button";
import { Input } from "@/components/primitives/input";
import { AdminFormField } from "@/components/admin/kit";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from "@/components/ui/dialog";

export const BULK_DELETE_CONFIRM_PHRASE = "DELETE ALL";

type AdminBulkDeleteDialogProps = {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  title: string;
  stepOneDescription: string;
  confirmPhrase?: string;
  onConfirm: (adminPassword: string) => Promise<void>;
  confirmButtonLabel?: string;
};

export function AdminBulkDeleteDialog({
  open,
  onOpenChange,
  title,
  stepOneDescription,
  confirmPhrase = BULK_DELETE_CONFIRM_PHRASE,
  onConfirm,
  confirmButtonLabel = "Delete All",
}: AdminBulkDeleteDialogProps) {
  const [step, setStep] = useState<1 | 2>(1);
  const [confirmText, setConfirmText] = useState("");
  const [password, setPassword] = useState("");
  const [loading, setLoading] = useState(false);

  const confirmTextMatch = confirmText.trim() === confirmPhrase;

  const reset = () => {
    setStep(1);
    setConfirmText("");
    setPassword("");
    setLoading(false);
  };

  const handleOpenChange = (next: boolean) => {
    if (!next) {
      reset();
    }
    onOpenChange(next);
  };

  const handleConfirm = async () => {
    if (!password.trim()) return;
    setLoading(true);
    try {
      await onConfirm(password);
      reset();
      onOpenChange(false);
    } finally {
      setLoading(false);
    }
  };

  return (
    <Dialog open={open} onOpenChange={handleOpenChange}>
      <DialogContent variant="glass">
        <DialogHeader>
          <DialogTitle>{title}</DialogTitle>
          <DialogDescription>
            {step === 1
              ? stepOneDescription
              : "Enter your admin password to confirm this destructive action."}
          </DialogDescription>
        </DialogHeader>
        {step === 1 ? (
          <AdminFormField label="Confirmation text">
            <Input
              variant="glass"
              value={confirmText}
              onChange={(e) => setConfirmText(e.target.value)}
              placeholder={confirmPhrase}
              className="font-mono text-white"
            />
          </AdminFormField>
        ) : (
          <AdminFormField label="Admin password">
            <Input
              variant="glass"
              type="password"
              value={password}
              onChange={(e) => setPassword(e.target.value)}
              placeholder="Enter admin password"
              autoComplete="current-password"
              className="text-white"
            />
          </AdminFormField>
        )}
        <DialogFooter>
          <Button variant="outline" onClick={() => handleOpenChange(false)}>
            Cancel
          </Button>
          {step === 1 ? (
            <Button
              variant="destructive"
              onClick={() => setStep(2)}
              disabled={!confirmTextMatch}
            >
              Next
            </Button>
          ) : (
            <Button
              variant="destructive"
              onClick={handleConfirm}
              disabled={loading || !password.trim()}
            >
              {loading ? "Deleting..." : confirmButtonLabel}
            </Button>
          )}
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}

type BulkDeleteOperationRowProps = {
  title: string;
  description: string;
  buttonLabel: string;
  dialogTitle: string;
  dialogStepOneDescription: string;
  onConfirm: (adminPassword: string) => Promise<void>;
  successMessage?: string;
  errorMessage?: string;
};

export function BulkDeleteOperationRow({
  title,
  description,
  buttonLabel,
  dialogTitle,
  dialogStepOneDescription,
  onConfirm,
}: BulkDeleteOperationRowProps) {
  const [open, setOpen] = useState(false);

  return (
    <>
      <div className="flex flex-wrap items-center justify-between gap-x-6 gap-y-3 border-b border-white/[0.07] py-4 last:border-b-0">
        <div className="min-w-0 flex-1 basis-64">
          <p className="text-sm font-medium text-white">{title}</p>
          <p className="mt-0.5 text-pretty text-[13px] text-white/55">{description}</p>
        </div>
        <Button
          variant="destructive"
          size="sm"
          onClick={() => setOpen(true)}
          className="shrink-0 text-white"
        >
          <Trash2 className="size-4" />
          {buttonLabel}
        </Button>
      </div>
      <AdminBulkDeleteDialog
        open={open}
        onOpenChange={setOpen}
        title={dialogTitle}
        stepOneDescription={dialogStepOneDescription}
        onConfirm={onConfirm}
      />
    </>
  );
}
