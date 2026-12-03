"use client";

import { useState, useEffect, useMemo, useCallback, useId, useRef } from "react";
import { Eye, EyeOff, Globe, ImageUp, KeyRound, Link2, Lock, LockOpen, RefreshCw, Sparkles } from "lucide-react";
import { Card, CardContent, CardFooter } from "@/components/ui/glass/card";
import { Input } from "@/components/ui/glass/input";
import { Button } from "@/components/ui/glass/button";
import { Label } from "@/components/ui/glass/label";
import { Alert } from "@/components/ui/glass/alert";
import { Textarea } from "@/components/ui/glass/textarea";
import { RadioGroup, RadioGroupItem } from "@/components/ui/glass/radio-group";
import { ToggleGroup, ToggleGroupItem } from "@/components/ui/glass/toggle-group";
import { cn } from "@/lib/utils";
import {
  minidenticonSvg,
  svgToDataUrl,
  maxCollectionAvatarSvgLength,
  resolvedImageSrcFromAvatarField,
} from "@/lib/avatar/minidenticon";

export interface CollectionFormValues {
  name: string;
  description: string;
  visibility: "Public" | "Private" | "Unlisted";
  password?: string;
  /** Raw SVG from minidenticon, sent to API */
  avatar?: string;
}

interface CollectionFormProps {
  initialValues?: Partial<CollectionFormValues>;
  onSubmit: (values: CollectionFormValues) => Promise<void>;
  submitLabel: string;
  isSubmitting: boolean;
  onCancel: () => void;
}

const NAME_MAX_LENGTH = 100;
const DESCRIPTION_MAX_LENGTH = 500;

const VISIBILITY_OPTIONS = [
  {
    value: "Public" as const,
    label: "Public",
    description: "Anyone can browse it",
    icon: Globe,
  },
  {
    value: "Unlisted" as const,
    label: "Unlisted",
    description: "Only people with the link",
    icon: Link2,
  },
  {
    value: "Private" as const,
    label: "Private",
    description: "Only you",
    icon: EyeOff,
  },
];

function randomSalt(): string {
  const chars =
    "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789";
  let result = "";
  for (let i = 0; i < 8; i++) {
    result += chars.charAt(Math.floor(Math.random() * chars.length));
  }
  return result;
}

function initialIconMode(
  initialAvatar: string | undefined
): "upload" | "generate" {
  return initialAvatar?.trim() ? "upload" : "generate";
}

function PasswordVisibilityIcon({ visible }: { visible: boolean }) {
  const iconClass =
    "absolute inset-0 size-4 transition-[opacity,transform,filter] duration-300 ease-[cubic-bezier(0.2,0,0,1)] motion-reduce:transition-none";
  return (
    <span className="relative size-4">
      <Eye
        aria-hidden
        className={cn(
          iconClass,
          visible ? "scale-[0.25] opacity-0 blur-[4px]" : "scale-100 opacity-100 blur-none"
        )}
      />
      <EyeOff
        aria-hidden
        className={cn(
          iconClass,
          visible ? "scale-100 opacity-100 blur-none" : "scale-[0.25] opacity-0 blur-[4px]"
        )}
      />
    </span>
  );
}

function SeedLockIcon({ locked }: { locked: boolean }) {
  const iconClass =
    "absolute inset-0 size-4 transition-[opacity,transform,filter] duration-300 ease-[cubic-bezier(0.2,0,0,1)] motion-reduce:transition-none";
  return (
    <span className="relative size-4">
      <Lock
        aria-hidden
        className={cn(
          iconClass,
          locked ? "scale-100 opacity-100 blur-none" : "scale-[0.25] opacity-0 blur-[4px]"
        )}
      />
      <LockOpen
        aria-hidden
        className={cn(
          iconClass,
          locked ? "scale-[0.25] opacity-0 blur-[4px]" : "scale-100 opacity-100 blur-none"
        )}
      />
    </span>
  );
}

export function CollectionForm({
  initialValues,
  onSubmit,
  submitLabel,
  isSubmitting,
  onCancel,
}: CollectionFormProps) {
  const visibilityId = useId();
  const fileInputRef = useRef<HTMLInputElement>(null);
  const [name, setName] = useState(initialValues?.name ?? "");
  const [description, setDescription] = useState(
    initialValues?.description ?? ""
  );
  const [visibility, setVisibility] = useState<
    "Public" | "Private" | "Unlisted"
  >(initialValues?.visibility ?? "Private");
  const [password, setPassword] = useState(initialValues?.password ?? "");
  const [showPassword, setShowPassword] = useState(false);
  const [error, setError] = useState("");
  const [iconMode, setIconMode] = useState<"upload" | "generate">(() =>
    initialIconMode(initialValues?.avatar)
  );
  const [uploadedAvatar, setUploadedAvatar] = useState(
    () => initialValues?.avatar?.trim() ?? ""
  );
  const [uploadedName, setUploadedName] = useState("");
  const [collectionSalt, setCollectionSalt] = useState(() => randomSalt());
  const [isSeedLocked, setIsSeedLocked] = useState(false);
  const [lockedNameSeed, setLockedNameSeed] = useState("");

  const trimmedName = name.trim();
  const effectiveNameSeed =
    iconMode === "generate" && isSeedLocked ? lockedNameSeed : trimmedName;

  const generatedAvatarSvg = useMemo(() => {
    if (iconMode !== "generate" || !collectionSalt || !effectiveNameSeed) {
      return "";
    }
    return minidenticonSvg(`${effectiveNameSeed}-${collectionSalt}`, 50, 50);
  }, [effectiveNameSeed, collectionSalt, iconMode]);

  const generatedPreviewSrc = useMemo(
    () => (generatedAvatarSvg ? svgToDataUrl(generatedAvatarSvg) : ""),
    [generatedAvatarSvg]
  );

  const uploadedPreviewSrc = useMemo(() => {
    if (!uploadedAvatar) return "";
    return (
      resolvedImageSrcFromAvatarField(uploadedAvatar) ?? svgToDataUrl(uploadedAvatar)
    );
  }, [uploadedAvatar]);

  const activePreviewSrc =
    iconMode === "upload" ? uploadedPreviewSrc : generatedPreviewSrc;

  const reshuffleSalt = useCallback(() => {
    if (isSeedLocked) return;
    setIconMode("generate");
    setCollectionSalt(randomSalt());
  }, [isSeedLocked]);

  const toggleSeedLock = useCallback(() => {
    if (iconMode !== "generate") return;
    if (isSeedLocked) {
      setIsSeedLocked(false);
      setLockedNameSeed("");
      return;
    }
    setLockedNameSeed(trimmedName);
    setIsSeedLocked(true);
  }, [iconMode, isSeedLocked, trimmedName]);

  const handleUploadedFileChange = useCallback(
    (e: React.ChangeEvent<HTMLInputElement>) => {
      const file = e.target.files?.[0];
      if (!file) {
        return;
      }
      const reader = new FileReader();
      reader.onload = () => {
        const result = reader.result;
        if (typeof result !== "string") {
          setError("Could not read that image. Try a PNG, JPG, or SVG.");
          return;
        }
        setError("");
        setUploadedAvatar(result);
        setUploadedName(file.name);
        setIconMode("upload");
      };
      reader.onerror = () => {
        setError("Could not read that image. Try a PNG, JPG, or SVG.");
      };
      reader.readAsDataURL(file);
      e.target.value = "";
    },
    []
  );

  useEffect(() => {
    if (initialValues == null) return;
    setName(initialValues.name ?? "");
    setDescription(initialValues.description ?? "");
    setVisibility(initialValues.visibility ?? "Private");
    setPassword(initialValues.password ?? "");
    const next = initialValues.avatar?.trim() ?? "";
    setUploadedAvatar(next);
    setUploadedName("");
    setIconMode(initialIconMode(initialValues.avatar));
    setIsSeedLocked(false);
    setLockedNameSeed("");
  }, [
    initialValues?.name,
    initialValues?.description,
    initialValues?.visibility,
    initialValues?.password,
    initialValues?.avatar,
  ]);

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setError("");
    if (!name.trim()) {
      setError("Enter a collection name.");
      return;
    }
    const payloadAvatar =
      iconMode === "upload"
        ? uploadedAvatar || undefined
        : generatedAvatarSvg || undefined;
    if (
      payloadAvatar &&
      payloadAvatar.length > maxCollectionAvatarSvgLength
    ) {
      setError("That icon is too large. Generate a new pattern, or choose a smaller image.");
      return;
    }
    try {
      await onSubmit({
        name: name.trim(),
        description: description.trim(),
        visibility,
        password: visibility === "Unlisted" ? password.trim() || undefined : undefined,
        avatar: payloadAvatar,
      });
    } catch {
      setError("Could not save this collection. Try again.");
    }
  };

  const nameDescribedBy = "collection-name-count";
  const descriptionDescribedBy = "collection-description-count";

  return (
    <Card variant="glass">
      <form onSubmit={handleSubmit}>
        <CardContent className="flex flex-col gap-8">
          {error && <Alert>{error}</Alert>}

          <div className="flex flex-col items-center gap-6 sm:flex-row sm:items-start">
            <figure className="flex shrink-0 flex-col items-center gap-2">
              <div className="size-24 overflow-hidden rounded-lg bg-black/30 shadow-[0_1px_1px_rgba(0,0,0,0.24),0_14px_28px_-16px_rgba(0,0,0,0.75)] outline outline-1 outline-white/10">
                {activePreviewSrc ? (
                  <img
                    src={activePreviewSrc}
                    alt=""
                    className={cn(
                      "size-full",
                      iconMode === "generate"
                        ? "[image-rendering:pixelated]"
                        : "object-cover"
                    )}
                  />
                ) : (
                  <div className="size-full bg-[linear-gradient(135deg,rgba(255,255,255,0.05),transparent_55%)]" />
                )}
              </div>
              {iconMode === "generate" && (
                <div className="flex items-center gap-1.5">
                  <Button
                    type="button"
                    variant="glass"
                    size="icon-sm"
                    aria-label={isSeedLocked ? "Unlock icon seed" : "Lock icon seed"}
                    aria-pressed={isSeedLocked}
                    onClick={toggleSeedLock}
                    className={cn(isSeedLocked && "border-primary/60 text-primary")}
                  >
                    <SeedLockIcon locked={isSeedLocked} />
                  </Button>
                  <Button
                    type="button"
                    variant="glass"
                    size="icon-sm"
                    aria-label="New pattern"
                    onClick={reshuffleSalt}
                    disabled={isSeedLocked}
                  >
                    <RefreshCw />
                  </Button>
                </div>
              )}
              <figcaption className="font-mono text-[11px] uppercase tracking-[0.14em] text-white/40">
                Mark
              </figcaption>
            </figure>

            <div className="min-w-0 w-full flex-1 space-y-4">
              <div className="space-y-2">
                <div className="flex items-baseline justify-between gap-3">
                  <Label htmlFor="collection-name">
                    Collection name
                    <span aria-hidden="true" className="text-white/50">
                      {" "}
                      *
                    </span>
                  </Label>
                  <p
                    id={nameDescribedBy}
                    className="font-mono text-[11px] tabular-nums text-white/40"
                  >
                    {name.length}/{NAME_MAX_LENGTH}
                  </p>
                </div>
                <Input
                  id="collection-name"
                  value={name}
                  onChange={(e) => setName(e.target.value)}
                  placeholder="Weekend prints"
                  maxLength={NAME_MAX_LENGTH}
                  required
                  aria-describedby={nameDescribedBy}
                  autoComplete="off"
                />
              </div>

              <div className="space-y-2">
                <ToggleGroup
                  type="single"
                  aria-label="Collection mark"
                  value={iconMode}
                  onValueChange={(next) => {
                    if (next === "generate" || next === "upload") {
                      setIconMode(next);
                    }
                  }}
                  className="grid w-full grid-cols-2 sm:inline-flex sm:w-fit"
                >
                  <ToggleGroupItem value="generate" className="w-full sm:w-auto">
                    <Sparkles aria-hidden />
                    Generated
                  </ToggleGroupItem>
                  <ToggleGroupItem value="upload" className="w-full sm:w-auto">
                    <ImageUp aria-hidden />
                    Upload image
                  </ToggleGroupItem>
                </ToggleGroup>
                <p className="text-pretty text-xs leading-relaxed text-white/50">
                  {iconMode === "generate"
                    ? isSeedLocked
                      ? "This pattern stays while you edit the name."
                      : "The pattern follows the name. Refresh draws a new one."
                    : "Use your own image as the collection mark."}
                </p>
                {iconMode === "upload" && (
                  <Button
                    type="button"
                    variant="glass"
                    className="h-auto w-full justify-start gap-3 border-dashed px-3 py-3 text-left"
                    onClick={() => fileInputRef.current?.click()}
                  >
                    <ImageUp aria-hidden />
                    <span className="min-w-0">
                      <span className="block truncate text-sm font-medium">
                        {uploadedName || "Choose image"}
                      </span>
                      <span className="block text-xs font-normal text-white/50">
                        {uploadedName
                          ? "Choose a different image"
                          : "PNG, JPG, GIF, or SVG"}
                      </span>
                    </span>
                  </Button>
                )}
                <input
                  ref={fileInputRef}
                  type="file"
                  accept="image/*,.svg"
                  className="sr-only"
                  tabIndex={-1}
                  aria-label="Choose image"
                  onChange={handleUploadedFileChange}
                />
              </div>
            </div>
          </div>

          <div className="space-y-2">
            <div className="flex items-baseline justify-between gap-3">
              <div className="flex items-baseline gap-1.5">
                <Label htmlFor="collection-description">Description</Label>
                <span className="text-xs font-normal text-white/45">Optional</span>
              </div>
              <p
                id={descriptionDescribedBy}
                className="font-mono text-[11px] tabular-nums text-white/40"
              >
                {description.length}/{DESCRIPTION_MAX_LENGTH}
              </p>
            </div>
            <Textarea
              id="collection-description"
              value={description}
              onChange={(e) => setDescription(e.target.value)}
              placeholder="What belongs in this collection"
              maxLength={DESCRIPTION_MAX_LENGTH}
              rows={4}
              aria-describedby={descriptionDescribedBy}
              className="text-white placeholder:text-white/45 focus-visible:scale-100"
            />
          </div>

          <div className="space-y-2.5">
            <p className="text-sm font-medium text-white">Who can open it</p>
            <RadioGroup
              aria-label="Who can open it"
              value={visibility}
              onValueChange={(next) =>
                setVisibility(next as "Public" | "Private" | "Unlisted")
              }
              className="grid gap-2 sm:grid-cols-3"
            >
              {VISIBILITY_OPTIONS.map((option) => {
                const Icon = option.icon;
                const itemId = `${visibilityId}-${option.value}`;
                const selected = visibility === option.value;
                return (
                  <label
                    key={option.value}
                    htmlFor={itemId}
                    className={cn(
                      "flex cursor-pointer items-start gap-2.5 rounded-lg border p-3 transition-[border-color,background-color] duration-200",
                      selected
                        ? "border-primary/70 bg-primary/10"
                        : "border-white/10 bg-white/[0.03] hover:border-white/25 hover:bg-white/[0.05]"
                    )}
                  >
                    <RadioGroupItem id={itemId} value={option.value} className="mt-0.5" />
                    <span className="min-w-0">
                      <span className="flex items-center gap-1.5 text-sm font-medium text-white">
                        <Icon className="size-3.5 text-white/70" aria-hidden />
                        {option.label}
                      </span>
                      <span className="mt-0.5 block text-pretty text-[13px] leading-snug text-white/55">
                        {option.description}
                      </span>
                    </span>
                  </label>
                );
              })}
            </RadioGroup>
          </div>

          {visibility === "Unlisted" && (
            <div className="space-y-2 motion-safe:animate-in motion-safe:fade-in motion-safe:slide-in-from-top-1 motion-safe:duration-200">
              <div className="flex items-baseline gap-1.5">
                <Label htmlFor="collection-password">Password</Label>
                <span className="text-xs font-normal text-white/45">Optional</span>
              </div>
              <div className="relative">
                <Input
                  id="collection-password"
                  type={showPassword ? "text" : "password"}
                  value={password}
                  onChange={(e) => setPassword(e.target.value)}
                  placeholder="Ask for a password"
                  maxLength={100}
                  autoComplete="new-password"
                  spellCheck={false}
                  icon={<KeyRound className="size-4" aria-hidden />}
                  aria-describedby="collection-password-hint"
                  className="pr-11"
                />
                <button
                  type="button"
                  aria-label={showPassword ? "Hide password" : "Show password"}
                  aria-pressed={showPassword}
                  onClick={() => setShowPassword((current) => !current)}
                  className="absolute right-0.5 top-1/2 z-10 flex size-9 -translate-y-1/2 items-center justify-center rounded-md text-white/55 transition-[color,background-color,transform] duration-200 ease-[cubic-bezier(0.2,0,0,1)] before:absolute before:-inset-0.5 before:content-[''] hover:bg-white/10 hover:text-white focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring/60 active:scale-[0.96] motion-reduce:transition-none"
                >
                  <PasswordVisibilityIcon visible={showPassword} />
                </button>
              </div>
              <p id="collection-password-hint" className="text-pretty text-xs leading-relaxed text-white/50">
                People with the link need this password to open the collection.
              </p>
            </div>
          )}
        </CardContent>

        <CardFooter className="mt-6 flex-col-reverse gap-2 border-t border-white/10 pt-6 sm:flex-row sm:justify-end">
          <Button
            type="button"
            variant="glass"
            onClick={onCancel}
            disabled={isSubmitting}
            className="w-full sm:w-auto"
          >
            Cancel
          </Button>
          <Button
            type="submit"
            variant="default"
            disabled={isSubmitting || !name.trim()}
            className="w-full sm:w-auto"
          >
            {isSubmitting ? "Saving..." : submitLabel}
          </Button>
        </CardFooter>
      </form>
    </Card>
  );
}
