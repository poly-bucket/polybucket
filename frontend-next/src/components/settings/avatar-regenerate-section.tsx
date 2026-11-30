"use client";

import { type ChangeEvent, type ReactNode, useCallback, useMemo, useState } from "react";
import { ArrowRight, ImageIcon, ImageUp, Lock, LockOpen, RefreshCw, Sparkles } from "lucide-react";
import { toast } from "sonner";
import { Input } from "@/components/primitives/input";
import { Button } from "@/components/primitives/button";
import { ToggleGroup, ToggleGroupItem } from "@/components/ui/glass/toggle-group";
import { AdminSection, AdminSectionFooter } from "@/components/admin/kit";
import {
  buildGeneratedUserAvatarSavePayload,
  svgToDataUrl,
  previewUserAvatarSvg,
} from "@/lib/avatar/minidenticon";
import { regenerateUserAvatar } from "@/lib/services/avatarService";
import { useAuth } from "@/contexts/AuthContext";
import { cn } from "@/lib/utils";

type AvatarMode = "generate" | "upload";

interface AvatarRegenerateSectionProps {
  currentAvatar?: ReactNode;
  onSaved?: () => void | Promise<void>;
}

export function AvatarRegenerateSection({ currentAvatar, onSaved }: AvatarRegenerateSectionProps) {
  const { user, refreshUserFromMe } = useAuth();
  const [mode, setMode] = useState<AvatarMode>("generate");
  const [salt, setSalt] = useState("");
  const [isSaltLocked, setIsSaltLocked] = useState(false);
  const [lockedSalt, setLockedSalt] = useState("");
  const [uploadedAvatar, setUploadedAvatar] = useState("");
  const [uploadedName, setUploadedName] = useState("");
  const [saving, setSaving] = useState(false);
  const userId = user?.id ?? "";
  const effectiveSalt = mode === "generate" && isSaltLocked ? lockedSalt : salt;

  const previewSrc = useMemo(
    () => svgToDataUrl(previewUserAvatarSvg(userId, effectiveSalt || undefined)),
    [userId, effectiveSalt]
  );
  const finalPreviewSrc = mode === "upload" ? uploadedAvatar : previewSrc;
  const hasChanges =
    mode === "upload" ? Boolean(uploadedAvatar) : Boolean(effectiveSalt);

  const randomSalt = useCallback(() => {
    const chars =
      "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789";
    let result = "";
    for (let i = 0; i < 8; i++) {
      result += chars.charAt(Math.floor(Math.random() * chars.length));
    }
    return result;
  }, []);

  const handleRefreshPattern = useCallback(() => {
    if (isSaltLocked) return;
    setMode("generate");
    setSalt(randomSalt());
  }, [isSaltLocked, randomSalt]);

  const toggleSaltLock = useCallback(() => {
    if (mode !== "generate") return;
    if (isSaltLocked) {
      setIsSaltLocked(false);
      setLockedSalt("");
      return;
    }
    setLockedSalt(salt);
    setIsSaltLocked(true);
  }, [mode, isSaltLocked, salt]);

  const handleUploadChange = useCallback((e: ChangeEvent<HTMLInputElement>) => {
    const file = e.target.files?.[0];
    if (!file) return;
    const reader = new FileReader();
    reader.onload = () => {
      const result = reader.result;
      if (typeof result !== "string") {
        toast.error("Could not read selected image");
        return;
      }
      setUploadedAvatar(result);
      setUploadedName(file.name);
      setMode("upload");
    };
    reader.onerror = () => {
      toast.error("Could not read selected image");
    };
    reader.readAsDataURL(file);
    e.target.value = "";
  }, []);

  if (!userId) return null;

  const handleSave = async () => {
    setSaving(true);
    try {
      const { salt: saltForSave, avatar: generatedSvg } =
        mode === "generate"
          ? buildGeneratedUserAvatarSavePayload(userId, effectiveSalt)
          : { salt: undefined, avatar: undefined };
      const avatarForSave =
        mode === "upload" ? uploadedAvatar : generatedSvg;
      await regenerateUserAvatar(saltForSave, avatarForSave);
      await refreshUserFromMe();
      await onSaved?.();
      toast.success("Avatar saved");
    } catch (e) {
      console.error(e);
      toast.error("Could not save your avatar. Try again.");
    } finally {
      setSaving(false);
    }
  };

  return (
    <AdminSection
      icon={ImageIcon}
      title="Avatar"
      description="Use a pattern made from your account, or upload your own image."
    >
      <div className="grid gap-8 pt-5 md:grid-cols-[auto_minmax(0,1fr)]">
        <div className="flex items-center gap-4 md:flex-col md:items-start">
          {currentAvatar && (
            <>
              <figure className="flex flex-col items-center gap-2">
                <div className="opacity-70">{currentAvatar}</div>
                <figcaption className="font-mono text-[11px] uppercase tracking-[0.14em] text-white/40">
                  Current
                </figcaption>
              </figure>
              <ArrowRight
                className="size-4 shrink-0 text-white/30 md:hidden"
                aria-hidden
              />
            </>
          )}
          <figure className="flex flex-col items-center gap-2">
            <div className="size-32 overflow-hidden rounded-2xl bg-white/[0.06] ring-1 ring-primary/50 ring-offset-4 ring-offset-transparent">
              {finalPreviewSrc ? (
                <img
                  src={finalPreviewSrc}
                  alt="New avatar preview"
                  className={cn(
                    "size-full",
                    mode === "generate" ? "p-3 [image-rendering:pixelated]" : "object-cover"
                  )}
                />
              ) : (
                <div className="flex size-full items-center justify-center px-3 text-center text-xs text-white/40">
                  Choose an image to preview it
                </div>
              )}
            </div>
            <figcaption className="font-mono text-[11px] uppercase tracking-[0.14em] text-primary">
              New
            </figcaption>
          </figure>
        </div>

        <div className="min-w-0 space-y-5">
          <ToggleGroup
            type="single"
            aria-label="Avatar source"
            value={mode}
            onValueChange={(next) => next && setMode(next as AvatarMode)}
            disabled={saving}
          >
            <ToggleGroupItem value="generate">
              <Sparkles aria-hidden />
              Generated
            </ToggleGroupItem>
            <ToggleGroupItem value="upload">
              <ImageUp aria-hidden />
              Upload image
            </ToggleGroupItem>
          </ToggleGroup>

          {mode === "generate" ? (
            <div className="space-y-1.5">
              <label
                htmlFor="avatar-pattern-salt"
                className="block text-sm font-medium text-white"
              >
                Tweak the pattern
                <span className="ml-1.5 text-xs font-normal text-white/40">
                  Optional
                </span>
              </label>
              <div className="flex max-w-md items-center gap-2">
                <div className="min-w-0 flex-1">
                  <Input
                    id="avatar-pattern-salt"
                    variant="glass"
                    value={salt}
                    onChange={(e) => setSalt(e.target.value)}
                    maxLength={50}
                    placeholder="Any word or phrase"
                    className="text-white"
                    disabled={saving}
                    aria-describedby="avatar-pattern-hint"
                  />
                </div>
                <Button
                  type="button"
                  variant="glass"
                  size="icon"
                  aria-label={isSaltLocked ? "Unlock avatar seed" : "Lock avatar seed"}
                  aria-pressed={isSaltLocked}
                  onClick={toggleSaltLock}
                  disabled={saving}
                  className={cn(isSaltLocked && "border-primary/60 text-primary")}
                >
                  {isSaltLocked ? <Lock /> : <LockOpen />}
                </Button>
                <Button
                  type="button"
                  variant="glass"
                  size="icon"
                  aria-label="New avatar pattern"
                  onClick={handleRefreshPattern}
                  disabled={saving || isSaltLocked}
                >
                  <RefreshCw />
                </Button>
              </div>
              <p id="avatar-pattern-hint" className="text-xs text-white/50">
                {isSaltLocked
                  ? `Pattern locked to "${lockedSalt || "your account"}". Unlock it to try other patterns.`
                  : "The same text always makes the same pattern. Select refresh for a random one."}
              </p>
            </div>
          ) : (
            <div className="space-y-1.5">
              <label
                className={cn(
                  "flex max-w-md cursor-pointer flex-col items-center gap-2 rounded-lg border border-dashed border-white/20 bg-white/[0.03] px-4 py-6 text-center transition-colors hover:border-white/40 hover:bg-white/[0.05] focus-within:ring-[3px] focus-within:ring-ring/50",
                  saving && "pointer-events-none opacity-60"
                )}
              >
                <ImageUp className="size-5 text-white/60" aria-hidden />
                <span className="text-sm font-medium text-white">
                  {uploadedName || "Choose image"}
                </span>
                <span className="text-xs text-white/50">
                  {uploadedName ? "Select to choose a different image" : "PNG, JPG, GIF, or SVG"}
                </span>
                <input
                  type="file"
                  accept="image/*,.svg"
                  className="sr-only"
                  onChange={handleUploadChange}
                  disabled={saving}
                />
              </label>
            </div>
          )}
        </div>
      </div>

      <AdminSectionFooter isDirty={hasChanges}>
        <Button
          type="button"
          variant="default"
          size="sm"
          onClick={handleSave}
          disabled={saving || (mode === "upload" && !uploadedAvatar)}
        >
          {saving ? "Saving..." : "Save avatar"}
        </Button>
      </AdminSectionFooter>
    </AdminSection>
  );
}
