"use client";

import { useCallback, useEffect, useState } from "react";
import { useRouter } from "next/navigation";
import Link from "next/link";
import { AlertTriangle, Download, Trash2 } from "lucide-react";
import { toast } from "sonner";
import { useAuth } from "@/contexts/AuthContext";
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
  AdminFormField,
  AdminNotice,
  AdminPageHeader,
  AdminSection,
} from "@/components/admin/kit";
import {
  deleteAccount,
  exportAccountData,
} from "@/lib/services/dangerZoneService";
import { twoFactorAuthService } from "@/services/twoFactorAuthService";

export default function DangerZoneSettingsPage() {
  const { user, logout } = useAuth();
  const router = useRouter();
  const [exporting, setExporting] = useState(false);
  const [deleteOpen, setDeleteOpen] = useState(false);
  const [deleting, setDeleting] = useState(false);
  const [deletePassword, setDeletePassword] = useState("");
  const [deleteConfirm, setDeleteConfirm] = useState("");
  const [totp, setTotp] = useState("");
  const [backupCode, setBackupCode] = useState("");
  const [useBackup, setUseBackup] = useState(false);
  const [twoFactorEnabled, setTwoFactorEnabled] = useState(false);

  useEffect(() => {
    let cancelled = false;
    void (async () => {
      try {
        const s = await twoFactorAuthService.getStatus();
        if (!cancelled) {
          setTwoFactorEnabled(s.isEnabled);
        }
      } catch {
        if (!cancelled) {
          setTwoFactorEnabled(false);
        }
      }
    })();
    return () => {
      cancelled = true;
    };
  }, []);

  const signOutAndGoLogin = useCallback(() => {
    logout();
    router.push("/login");
  }, [logout, router]);

  const handleExport = async () => {
    setExporting(true);
    try {
      const data = await exportAccountData();
      const blob = new Blob([JSON.stringify(data, null, 2)], { type: "application/json" });
      const url = URL.createObjectURL(blob);
      const a = document.createElement("a");
      a.href = url;
      a.download = `polybucket-account-export-${new Date().toISOString().slice(0, 10)}.json`;
      a.click();
      URL.revokeObjectURL(url);
      toast.success("Download started");
    } catch (e) {
      toast.error(e instanceof Error ? e.message : "Export failed");
    } finally {
      setExporting(false);
    }
  };

  const handleDelete = async () => {
    if (!user?.username) {
      toast.error("Missing username");
      return;
    }
    if (deleteConfirm.trim() !== user.username) {
      toast.error("Confirmation must match your username exactly");
      return;
    }
    if (!deletePassword.trim()) {
      toast.error("Enter your password");
      return;
    }
    if (twoFactorEnabled) {
      if (useBackup) {
        if (!backupCode.trim()) {
          toast.error("Enter a backup code");
          return;
        }
      } else if (totp.replace(/\D/g, "").length !== 6) {
        toast.error("Enter your 6-digit authenticator code");
        return;
      }
    }

    setDeleting(true);
    try {
      await deleteAccount({
        password: deletePassword,
        twoFactorToken: useBackup ? undefined : totp.replace(/\D/g, ""),
        backupCode: useBackup ? backupCode.trim() : undefined,
      });
      toast.success("Your account has been closed");
      setDeleteOpen(false);
      signOutAndGoLogin();
    } catch (e) {
      toast.error(e instanceof Error ? e.message : "Could not delete account");
    } finally {
      setDeleting(false);
    }
  };

  const resetDeleteDialog = () => {
    setDeletePassword("");
    setDeleteConfirm("");
    setTotp("");
    setBackupCode("");
    setUseBackup(false);
  };

  const confirmMatches = !!user?.username && deleteConfirm.trim() === user.username;

  return (
    <div className="min-w-0">
      <AdminPageHeader
        eyebrow="Settings / Danger zone"
        title="Danger zone"
        description="Download a copy of your data, or close your account for good."
      />

      <div className="space-y-6">
        <AdminSection
          icon={Download}
          title="Export data"
          description="Download a JSON file with your profile and settings."
          actions={
            <Button
              type="button"
              variant="glass"
              size="sm"
              disabled={exporting}
              onClick={() => void handleExport()}
            >
              <Download className="size-4" />
              {exporting ? "Preparing…" : "Download export"}
            </Button>
          }
          className="[&>header]:border-b-0"
          bodyClassName="hidden"
        >
          {null}
        </AdminSection>

        <AdminSection
          tone="danger"
          icon={Trash2}
          title="Delete account"
          description="Permanently close your account. Your profile is anonymized and you cannot sign in again."
        >
          <div className="space-y-4 pt-4">
            <AdminNotice tone="warning">
              This cannot be undone. To keep a copy of your data, download an export first. To only sign out of your devices, use{" "}
              <Link
                href="/settings/security?tab=sessions"
                className="font-medium text-amber-100 underline underline-offset-4 hover:text-white"
              >
                Security &gt; Sessions
              </Link>
              .
            </AdminNotice>
            <Button
              type="button"
              variant="destructive"
              size="sm"
              className="bg-red-600 hover:bg-red-700"
              onClick={() => {
                resetDeleteDialog();
                setDeleteOpen(true);
              }}
            >
              <Trash2 className="size-4" />
              Delete my account
            </Button>
          </div>
        </AdminSection>
      </div>

      <Dialog
        open={deleteOpen}
        onOpenChange={(open) => {
          setDeleteOpen(open);
          if (!open) {
            resetDeleteDialog();
          }
        }}
      >
        <DialogContent className="max-h-[90vh] overflow-y-auto border-red-400/30 bg-zinc-950/95 text-white">
          <DialogHeader>
            <div className="flex items-center gap-2">
              <span className="flex size-8 items-center justify-center rounded-lg bg-red-400/15 text-red-300" aria-hidden>
                <AlertTriangle className="size-4" />
              </span>
              <DialogTitle>Delete account</DialogTitle>
            </div>
            <DialogDescription className="text-left text-white/70">
              This cannot be undone. Type your username <span className="font-mono font-medium text-white">{user?.username ?? "…"}</span> to
              confirm, then enter your password
              {twoFactorEnabled ? " and two-factor code" : ""}.
            </DialogDescription>
          </DialogHeader>

          <div className="space-y-4 py-2">
            <AdminFormField label="Confirm username">
              <Input
                variant="glass"
                value={deleteConfirm}
                onChange={(e) => setDeleteConfirm(e.target.value)}
                autoComplete="off"
                spellCheck={false}
                placeholder={user?.username ?? ""}
                className="font-mono text-white"
              />
            </AdminFormField>
            <AdminFormField label="Current password">
              <Input
                variant="glass"
                type="password"
                value={deletePassword}
                onChange={(e) => setDeletePassword(e.target.value)}
                autoComplete="current-password"
                className="text-white"
              />
            </AdminFormField>

            {twoFactorEnabled && (
              <div className="space-y-3 rounded-lg border border-white/10 bg-white/[0.03] p-3">
                {useBackup ? (
                  <AdminFormField label="Backup code">
                    <Input
                      variant="glass"
                      value={backupCode}
                      onChange={(e) => setBackupCode(e.target.value)}
                      className="font-mono text-white"
                    />
                  </AdminFormField>
                ) : (
                  <AdminFormField label="Authenticator code">
                    <Input
                      variant="glass"
                      inputMode="numeric"
                      maxLength={6}
                      value={totp}
                      onChange={(e) => setTotp(e.target.value.replace(/\D/g, "").slice(0, 6))}
                      className="font-mono tracking-widest text-white"
                    />
                  </AdminFormField>
                )}
                <button
                  type="button"
                  className="text-sm text-primary underline-offset-4 hover:underline"
                  onClick={() => setUseBackup((u) => !u)}
                >
                  {useBackup ? "Use authenticator code" : "Use a backup code instead"}
                </button>
              </div>
            )}
          </div>

          <DialogFooter className="gap-2 sm:gap-0">
            <Button type="button" variant="ghost" onClick={() => setDeleteOpen(false)}>
              Cancel
            </Button>
            <Button
              type="button"
              variant="destructive"
              className="bg-red-600 hover:bg-red-700"
              disabled={deleting || !confirmMatches}
              onClick={() => void handleDelete()}
            >
              {deleting ? "Deleting…" : "Delete account permanently"}
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </div>
  );
}
