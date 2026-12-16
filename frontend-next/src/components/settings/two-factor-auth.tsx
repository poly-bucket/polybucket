"use client";

import { useState, useEffect } from "react";
import { useRef } from "react";
import { Eye, EyeOff, CheckCircle, X } from "lucide-react";
import QRCode from "react-qr-code";
import { Button } from "@/components/primitives/button";
import { Input } from "@/components/primitives/input";
import { AdminErrorState, AdminNotice, StatusPill } from "@/components/admin/kit";
import { cn } from "@/lib/utils";
import { Skeleton } from "@/components/ui/glass/skeleton";
import {
  twoFactorAuthService,
  type TwoFactorAuthStatus,
  type InitializeTwoFactorAuthResponse,
} from "@/services/twoFactorAuthService";

function Dialog({
  open,
  onClose,
  title,
  children,
  className,
}: {
  open: boolean;
  onClose: () => void;
  title: string;
  children: React.ReactNode;
  className?: string;
}) {
  const dialogRef = useRef<HTMLDivElement>(null);

  useEffect(() => {
    const handleEscape = (e: KeyboardEvent) => {
      if (e.key === "Escape") onClose();
    };
    if (open) window.addEventListener("keydown", handleEscape);
    return () => window.removeEventListener("keydown", handleEscape);
  }, [open, onClose]);

  if (!open) return null;

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center">
      <div
        className="absolute inset-0 bg-black/40 backdrop-blur-sm"
        onClick={onClose}
        aria-hidden
      />
      <div
        ref={dialogRef}
        role="dialog"
        aria-modal="true"
        aria-labelledby="dialog-title"
        className={cn(
          "relative z-50 mx-4 w-full max-w-md rounded-xl border border-white/20 bg-zinc-950/95 p-6 shadow-xl backdrop-blur-md",
          className
        )}
      >
        <h3 id="dialog-title" className="mb-4 text-lg font-semibold text-white">
          {title}
        </h3>
        {children}
      </div>
    </div>
  );
}

export function TwoFactorAuth() {
  const [status, setStatus] = useState<TwoFactorAuthStatus | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);

  const [showInitDialog, setShowInitDialog] = useState(false);
  const [initData, setInitData] = useState<InitializeTwoFactorAuthResponse | null>(null);
  const [initLoading, setInitLoading] = useState(false);

  const [showEnableDialog, setShowEnableDialog] = useState(false);
  const [enableToken, setEnableToken] = useState("");
  const [enableLoading, setEnableLoading] = useState(false);
  const [showToken, setShowToken] = useState(false);

  const [enabledBackupCodes, setEnabledBackupCodes] = useState<string[]>([]);
  const [showBackupCodesDialog, setShowBackupCodesDialog] = useState(false);
  const [copiedIndex, setCopiedIndex] = useState<number | null>(null);

  const [showDisableDialog, setShowDisableDialog] = useState(false);
  const [disableLoading, setDisableLoading] = useState(false);

  const loadStatus = async () => {
    try {
      setLoading(true);
      setError(null);
      const data = await twoFactorAuthService.getStatus();
      setStatus(data);
    } catch (err) {
      setError("Failed to load 2FA status");
      console.error("Error loading 2FA status:", err);
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    loadStatus();
  }, []);

  const handleInitialize = async () => {
    try {
      setInitLoading(true);
      setError(null);
      const data = await twoFactorAuthService.initialize();
      setInitData(data);
      setShowInitDialog(true);
    } catch (err) {
      setError("Failed to initialize 2FA");
      console.error("Error initializing 2FA:", err);
    } finally {
      setInitLoading(false);
    }
  };

  const handleEnable = async () => {
    if (!enableToken.trim()) {
      setError("Please enter a valid 2FA token");
      return;
    }
    try {
      setEnableLoading(true);
      setError(null);
      const response = await twoFactorAuthService.enable(enableToken);
      if (response.success) {
        setSuccess("Two-factor authentication enabled successfully");
        setShowEnableDialog(false);
        setEnableToken("");
        if (response.backupCodes?.length) {
          setEnabledBackupCodes(response.backupCodes);
          setShowBackupCodesDialog(true);
        }
        await loadStatus();
      } else {
        setError(response.message || "Failed to enable 2FA");
      }
    } catch (err) {
      setError("Failed to enable 2FA. Please check your token and try again.");
      console.error("Error enabling 2FA:", err);
    } finally {
      setEnableLoading(false);
    }
  };

  const handleDisable = async () => {
    try {
      setDisableLoading(true);
      setError(null);
      await twoFactorAuthService.disable();
      setSuccess("Two-factor authentication disabled successfully");
      setShowDisableDialog(false);
      await loadStatus();
    } catch (err) {
      setError("Failed to disable 2FA");
      console.error("Error disabling 2FA:", err);
    } finally {
      setDisableLoading(false);
    }
  };

  const copyCode = async (text: string, index: number) => {
    try {
      await navigator.clipboard.writeText(text);
      setCopiedIndex(index);
      setTimeout(() => setCopiedIndex(null), 2000);
    } catch {
      console.error("Failed to copy");
    }
  };

  const copyAllCodes = async () => {
    if (!enabledBackupCodes.length) return;
    try {
      await navigator.clipboard.writeText(enabledBackupCodes.join("\n"));
      setSuccess("All backup codes copied to clipboard");
    } catch {
      console.error("Failed to copy");
    }
  };

  if (loading) {
    return (
      <div className="space-y-4" aria-busy="true" aria-label="Loading">
        <div className="grid gap-4 sm:grid-cols-3">
          <Skeleton className="h-10" />
          <Skeleton className="h-10" />
          <Skeleton className="h-10" />
        </div>
        <Skeleton className="h-8 w-32" />
      </div>
    );
  }

  if (!status) {
    return (
      <AdminErrorState
        message="Could not load your two-factor authentication status."
        onRetry={() => void loadStatus()}
      />
    );
  }

  const dismissButton = (onDismiss: () => void) => (
    <button
      type="button"
      onClick={onDismiss}
      aria-label="Dismiss message"
      className="flex size-6 items-center justify-center rounded text-white/50 transition-colors hover:text-white"
    >
      <X className="size-3.5" />
    </button>
  );

  return (
    <div className="space-y-5">
      {error && (
        <AdminNotice tone="danger" action={dismissButton(() => setError(null))}>
          {error}
        </AdminNotice>
      )}
      {success && (
        <AdminNotice tone="success" action={dismissButton(() => setSuccess(null))}>
          {success}
        </AdminNotice>
      )}

      <dl className="grid gap-4 sm:grid-cols-3">
        <div>
          <dt className="font-mono text-[11px] uppercase tracking-[0.14em] text-white/45">Status</dt>
          <dd className="mt-1.5">
            <StatusPill tone={status.isEnabled ? "success" : status.isInitialized ? "warning" : "neutral"}>
              {status.isEnabled ? "On" : status.isInitialized ? "Set up, not turned on" : "Off"}
            </StatusPill>
          </dd>
        </div>
        {status.isEnabled && status.enabledAt && (
          <div>
            <dt className="font-mono text-[11px] uppercase tracking-[0.14em] text-white/45">Turned on</dt>
            <dd className="mt-1.5 text-sm text-white">
              {new Date(status.enabledAt).toLocaleDateString()}
            </dd>
          </div>
        )}
        {status.isEnabled && (
          <div>
            <dt className="font-mono text-[11px] uppercase tracking-[0.14em] text-white/45">Backup codes left</dt>
            <dd
              className={cn(
                "mt-1.5 font-mono text-sm tabular-nums",
                status.remainingBackupCodes <= 2 ? "text-amber-200" : "text-white"
              )}
            >
              {status.remainingBackupCodes}
            </dd>
          </div>
        )}
      </dl>

      <div className="flex flex-wrap gap-2 border-t border-white/[0.07] pt-4">
        {!status.isInitialized ? (
          <Button variant="default" onClick={handleInitialize} disabled={initLoading} size="sm">
            {initLoading ? "Setting up..." : "Set up 2FA"}
          </Button>
        ) : !status.isEnabled ? (
          <>
            <Button variant="default" onClick={() => setShowEnableDialog(true)} size="sm">
              Enable 2FA
            </Button>
            <Button variant="outline" onClick={handleInitialize} disabled={initLoading} size="sm">
              {initLoading ? "Refreshing..." : "Refresh QR Code"}
            </Button>
          </>
        ) : (
          <>
            <Button variant="destructive" onClick={() => setShowDisableDialog(true)} size="sm">
              Disable 2FA
            </Button>
            <Button variant="outline" onClick={handleInitialize} disabled={initLoading} size="sm">
              {initLoading ? "Refreshing..." : "Refresh QR Code"}
            </Button>
          </>
        )}
      </div>

      <Dialog
        open={showInitDialog}
        onClose={() => setShowInitDialog(false)}
        title="Setup Two-Factor Authentication"
      >
        {initData && (
          <div className="space-y-4">
            <p className="text-sm text-white/70">
              Scan this QR code with your authenticator app (Google Authenticator, Authy, or Microsoft Authenticator):
            </p>
            <div className="flex justify-center p-4 bg-white rounded-lg">
              <QRCode value={initData.qrCodeUrl} size={200} level="M" />
            </div>
            <p className="break-all font-mono text-sm text-white">{initData.secretKey}</p>
            <p className="text-xs text-white/60">
              After scanning, click &quot;Enable 2FA&quot; and enter the 6-digit code.
            </p>
            <div className="flex gap-2 justify-end">
              <Button variant="outline" onClick={() => setShowInitDialog(false)} size="sm">
                Close
              </Button>
              <Button
                size="sm"
                onClick={() => {
                  setShowInitDialog(false);
                  setShowEnableDialog(true);
                }}
              >
                Enable 2FA
              </Button>
            </div>
          </div>
        )}
      </Dialog>

      <Dialog
        open={showEnableDialog}
        onClose={() => setShowEnableDialog(false)}
        title="Enable Two-Factor Authentication"
      >
        <div className="space-y-4">
          <p className="text-sm text-white/70">
            Enter the 6-digit code from your authenticator app:
          </p>
          <div className="relative">
            <Input
              variant="glass"
              type={showToken ? "text" : "password"}
              value={enableToken}
              onChange={(e) => setEnableToken(e.target.value.replace(/\D/g, "").slice(0, 6))}
              placeholder="000000"
              maxLength={6}
              className="pr-10"
            />
            <button
              type="button"
              onClick={() => setShowToken(!showToken)}
              className="absolute right-3 top-1/2 -translate-y-1/2 text-white/60 hover:text-white"
            >
              {showToken ? <EyeOff className="h-4 w-4" /> : <Eye className="h-4 w-4" />}
            </button>
          </div>
          <div className="flex gap-2 justify-end">
            <Button variant="outline" onClick={() => setShowEnableDialog(false)} size="sm">
              Cancel
            </Button>
            <Button
              size="sm"
              onClick={handleEnable}
              disabled={enableLoading || enableToken.length !== 6}
            >
              {enableLoading ? "Enabling..." : "Enable 2FA"}
            </Button>
          </div>
        </div>
      </Dialog>

      <Dialog
        open={showBackupCodesDialog}
        onClose={() => setShowBackupCodesDialog(false)}
        title="Backup Codes"
      >
        <div className="space-y-4">
          <p className="text-sm text-white/70">
            Save these backup codes in a secure location. You can use them to access your account if you lose your authenticator device. Each code can only be used once.
          </p>
          <div className="grid grid-cols-2 gap-2">
            {enabledBackupCodes.map((code, i) => (
              <button
                key={i}
                type="button"
                onClick={() => copyCode(code, i)}
                className="flex items-center justify-between rounded-md border border-white/20 bg-white/5 px-3 py-2 text-sm font-mono text-white hover:bg-white/10"
              >
                {code}
                {copiedIndex === i && <CheckCircle className="h-4 w-4 text-green-400" />}
              </button>
            ))}
          </div>
          <div className="flex gap-2 justify-end">
            <Button variant="outline" onClick={copyAllCodes} size="sm">
              Copy All
            </Button>
            <Button size="sm" onClick={() => setShowBackupCodesDialog(false)}>
              I&apos;ve Saved My Codes
            </Button>
          </div>
        </div>
      </Dialog>

      <Dialog
        open={showDisableDialog}
        onClose={() => setShowDisableDialog(false)}
        title="Disable Two-Factor Authentication"
      >
        <div className="space-y-4">
          <p className="text-sm text-white/70">
            Disabling two-factor authentication will reduce the security of your account. Are you sure?
          </p>
          <div className="flex gap-2 justify-end">
            <Button variant="outline" onClick={() => setShowDisableDialog(false)} size="sm">
              Cancel
            </Button>
            <Button variant="destructive" onClick={handleDisable} disabled={disableLoading} size="sm">
              {disableLoading ? "Disabling..." : "Disable 2FA"}
            </Button>
          </div>
        </div>
      </Dialog>
    </div>
  );
}
