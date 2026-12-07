"use client";

import { useState, useCallback, useEffect, useMemo } from "react";
import dynamic from "next/dynamic";
import { toast } from "sonner";
import type { ModelWithReactions } from "@/lib/types/modelReactions";
import { getApiConfig } from "@/lib/api/config";
import FileDropZone from "../file-drop-zone";
import FileQueue, { type UploadedFile } from "../file-queue";
import { Input } from "@/components/primitives/input";
import { Textarea } from "@/components/ui/glass/textarea";
import { Button } from "@/components/primitives/button";
import { Card, CardContent } from "@/components/primitives/card";
import { Skeleton } from "@/components/ui/glass/skeleton";
import { ImageIcon } from "lucide-react";
import {
  DEFAULT_MAX_FILES_PER_UPLOAD,
  getExtensionsByCategory,
  admitUploadFiles,
  getModelUploadConfig,
  isFileTypeAllowed,
} from "@/lib/services/fileTypeSettingsService";
import type { FileTypeSettingsData } from "@/lib/api/client";
import {
  SUPPORTED_3D_FORMATS,
  SUPPORTED_DOCUMENT_FORMATS,
  SUPPORTED_IMAGE_FORMATS,
  createUploadedFile,
  getUploadFileType,
  setThumbnailSelection,
} from "../upload-shared";

const ThumbnailGenerator = dynamic(
  () =>
    import("./thumbnail-generator").then((m) => ({
      default: m.ThumbnailGenerator,
    })),
  {
    ssr: false,
    loading: () => (
      <Skeleton className="h-64 w-full rounded-lg" />
    ),
  }
);

interface ModelVersionManagerProps {
  model: ModelWithReactions;
  onCreateVersion: () => void;
  onCancel: () => void;
  onDirtyChange?: (dirty: boolean) => void;
}

export function ModelVersionManager({
  model,
  onCreateVersion,
  onCancel,
  onDirtyChange,
}: ModelVersionManagerProps) {
  const defaultVersionName = `${model.name ?? "Model"} v${(model.versions?.length ?? 0) + 1}`;
  const [versionName, setVersionName] = useState(defaultVersionName);
  const [versionNotes, setVersionNotes] = useState("");
  const [uploadedFiles, setUploadedFiles] = useState<UploadedFile[]>([]);
  const [selectedThumbnailFileId, setSelectedThumbnailFileId] = useState<string | null>(null);
  const [selectedFileId, setSelectedFileId] = useState<string | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [showThumbnailGenerator, setShowThumbnailGenerator] = useState(false);
  const [fileTypeSettings, setFileTypeSettings] = useState<
    FileTypeSettingsData[] | undefined
  >(undefined);
  const [maxFilesPerUpload, setMaxFilesPerUpload] = useState(
    DEFAULT_MAX_FILES_PER_UPLOAD
  );
  const [siteMaxFileSizeBytes, setSiteMaxFileSizeBytes] = useState(
    100 * 1024 * 1024
  );

  const raw3D = getExtensionsByCategory(fileTypeSettings, "3D").map((e) =>
    e.startsWith(".") ? e : `.${e}`
  );
  const rawImage = getExtensionsByCategory(fileTypeSettings, "Image").map((e) =>
    e.startsWith(".") ? e : `.${e}`
  );
  const rawDoc = getExtensionsByCategory(fileTypeSettings, "Document").map((e) =>
    e.startsWith(".") ? e : `.${e}`
  );

  const supported3DFormats = raw3D.length ? raw3D : SUPPORTED_3D_FORMATS;
  const supportedImageFormats = rawImage.length ? rawImage : SUPPORTED_IMAGE_FORMATS;
  const supportedDocFormats = rawDoc.length ? rawDoc : SUPPORTED_DOCUMENT_FORMATS;
  const supportedFormats = useMemo(
    () => [...supported3DFormats, ...supportedImageFormats, ...supportedDocFormats],
    [supported3DFormats, supportedImageFormats, supportedDocFormats]
  );

  useEffect(() => {
    const load = async () => {
      try {
        const uploadConfig = await getModelUploadConfig();
        if (uploadConfig.fileTypes.length) {
          setFileTypeSettings(uploadConfig.fileTypes);
        }
        setMaxFilesPerUpload(uploadConfig.maxFilesPerUpload);
        setSiteMaxFileSizeBytes(uploadConfig.siteMaxFileSizeBytes);
      } catch {
        toast.error("Failed to load upload limits");
      }
    };
    load();
  }, []);

  const versionCount = model.versions?.length ?? 0;
  const draftDirty =
    versionName !== defaultVersionName ||
    versionNotes.trim().length > 0 ||
    uploadedFiles.length > 0;

  useEffect(() => {
    onDirtyChange?.(draftDirty);
  }, [draftDirty, onDirtyChange]);

  useEffect(() => {
    return () => onDirtyChange?.(false);
  }, [onDirtyChange]);
  const canAddMore = uploadedFiles.length < maxFilesPerUpload;
  const has3DFile = uploadedFiles.some(
    (fileItem) =>
      getUploadFileType(fileItem.name, supported3DFormats, supportedImageFormats) ===
      "3d"
  );
  const first3DFile = uploadedFiles.find(
    (fileItem) =>
      getUploadFileType(fileItem.name, supported3DFormats, supportedImageFormats) ===
      "3d"
  );

  const handleFilesSelected = useCallback((files: File[]) => {
    const allowed = files.filter((fileItem) =>
      isFileTypeAllowed(fileTypeSettings, fileItem, siteMaxFileSizeBytes)
    );
    const admission = admitUploadFiles({
      currentNames: uploadedFiles.map((fileItem) => fileItem.name),
      incoming: allowed,
      fileTypes: fileTypeSettings,
      siteMaxFiles: maxFilesPerUpload,
    });
    if (admission.message) {
      toast.warning(admission.message);
    }
    const takenNames = new Set(uploadedFiles.map((fileItem) => fileItem.name));
    const toAdd = admission.accepted;
    const newFiles = toAdd.map((fileItem) => {
      const nextFile = createUploadedFile(fileItem, takenNames);
      takenNames.add(nextFile.name);
      return nextFile;
    });
    setUploadedFiles((prev) => [...prev, ...newFiles]);
    if (!selectedFileId && newFiles.length > 0) {
      setSelectedFileId(newFiles[0].id);
    }
  }, [
    fileTypeSettings,
    maxFilesPerUpload,
    siteMaxFileSizeBytes,
    uploadedFiles,
    selectedFileId,
  ]);

  const handleSelectFile = useCallback((id: string) => {
    setSelectedFileId(id);
  }, []);

  const handleRemoveFile = useCallback((id: string) => {
    setUploadedFiles((prev) => prev.filter((fileItem) => fileItem.id !== id));
    if (selectedFileId === id) {
      const nextSelected = uploadedFiles.find((fileItem) => fileItem.id !== id);
      setSelectedFileId(nextSelected?.id ?? null);
    }
    if (selectedThumbnailFileId === id) {
      setSelectedThumbnailFileId(null);
    }
  }, [selectedFileId, selectedThumbnailFileId, uploadedFiles]);

  const handleClearAll = useCallback(() => {
    setUploadedFiles([]);
    setSelectedFileId(null);
    setSelectedThumbnailFileId(null);
  }, []);

  const handleThumbnailGenerated = useCallback(
    (blob: Blob, fileName: string) => {
      const file = new File([blob], fileName, { type: "image/png" });
      const admission = admitUploadFiles({
        currentNames: uploadedFiles.map((fileItem) => fileItem.name),
        incoming: [file],
        fileTypes: fileTypeSettings,
        siteMaxFiles: maxFilesPerUpload,
      });
      if (admission.accepted.length === 0) {
        toast.error(admission.message ?? "Cannot add thumbnail");
        return;
      }
      const newUploaded: UploadedFile = {
        ...createUploadedFile(file, new Set(uploadedFiles.map((fileItem) => fileItem.name))),
      };
      setUploadedFiles((prev) => setThumbnailSelection([...prev, newUploaded], newUploaded.id));
      setSelectedThumbnailFileId(newUploaded.id);
      setSelectedFileId(newUploaded.id);
      toast.success("Thumbnail generated and added to queue");
    },
    [uploadedFiles, fileTypeSettings, maxFilesPerUpload]
  );

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!model.id || !has3DFile || !versionName.trim()) return;

    setIsSubmitting(true);
    try {
      const formData = new FormData();
      formData.append("Name", versionName.trim());
      formData.append("Notes", versionNotes.trim());

      const thumbnailFile = uploadedFiles.find(
        (fileItem) =>
          fileItem.id === selectedThumbnailFileId &&
          getUploadFileType(fileItem.name, supported3DFormats, supportedImageFormats) ===
          "image"
      );
      if (thumbnailFile) {
        formData.append("ThumbnailFileId", thumbnailFile.name);
      }

      uploadedFiles.forEach((uf) => {
        formData.append("Files", uf.file);
      });

      const { baseUrl } = getApiConfig();
      const response = await fetch(`${baseUrl}/api/models/${model.id}/versions`, {
        method: "POST",
        credentials: "include",
        body: formData,
      });

      if (!response.ok) {
        const errText = await response.text();
        throw new Error(errText || `Upload failed: ${response.statusText}`);
      }

      onCreateVersion();
    } catch (err) {
      toast.error(err instanceof Error ? err.message : "Failed to create version");
    } finally {
      setIsSubmitting(false);
    }
  };

  return (
    <form onSubmit={handleSubmit} className="flex min-h-0 flex-1 flex-col">
      <div className="min-h-0 flex-1 space-y-6 overflow-y-auto px-5 py-4">
      <Card variant="glass" className="border-white/20">
        <CardContent className="pt-6">
          <p className="mb-4 text-sm text-white/70">
            Current: v{versionCount} · Creating: v{versionCount + 1}
          </p>

          <div className="grid grid-cols-1 gap-4">
            <div>
              <label htmlFor="version-name" className="block text-sm font-medium text-white mb-2">
                Version name
              </label>
              <Input
                id="version-name"
                variant="glass"
                value={versionName}
                onChange={(e) => setVersionName(e.target.value)}
                placeholder="Enter version name"
                required
                disabled={isSubmitting}
              />
            </div>
            <div>
              <label htmlFor="version-notes" className="block text-sm font-medium text-white mb-2">
                Version notes
              </label>
              <Textarea
                id="version-notes"
                variant="glass"
                value={versionNotes}
                onChange={(e) => setVersionNotes(e.target.value)}
                placeholder="Describe what's new in this version..."
                rows={4}
                className="resize-none"
                disabled={isSubmitting}
              />
            </div>
          </div>
        </CardContent>
      </Card>

      <div className="rounded-lg border border-white/20 bg-white/5 p-3 text-sm text-white/70">
        Version notes, files, and the thumbnail are saved with the version. Bill of materials and print settings stay on this device until you edit versions.
      </div>

      <div>
        <label className="block text-sm font-medium text-white mb-2">
          Files for this version
        </label>
        <FileDropZone
          onFilesSelected={handleFilesSelected}
          acceptFormats={supportedFormats}
          canAddMore={canAddMore}
          maxFiles={maxFilesPerUpload}
          variant="large"
          disabled={isSubmitting}
        />
      </div>

      {uploadedFiles.length > 0 && has3DFile && (
        <div className="flex justify-end">
          <Button
            type="button"
            variant="outline"
            size="sm"
            onClick={() => setShowThumbnailGenerator(true)}
            disabled={isSubmitting}
            aria-label="Generate thumbnail from 3D model"
          >
            <ImageIcon className="h-4 w-4 mr-2" />
            Generate Thumbnail from 3D
          </Button>
        </div>
      )}

      {uploadedFiles.length > 0 && (
        <FileQueue
          files={uploadedFiles}
          selectedFileId={selectedFileId}
          onSelectFile={handleSelectFile}
          onRemoveFile={handleRemoveFile}
          getFileType={(fileName) =>
            getUploadFileType(fileName, supported3DFormats, supportedImageFormats)
          }
          maxFiles={maxFilesPerUpload}
          onClearAll={handleClearAll}
        />
      )}

      {uploadedFiles.length > 0 && !has3DFile && (
        <div className="p-4 rounded-lg border border-amber-500/30 bg-amber-500/10 text-amber-200 text-sm">
          At least one 3D model file (.stl, .obj, .fbx, .gltf, .glb, .3mf, .step, .stp) is required.
        </div>
      )}

      {first3DFile && (
        <ThumbnailGenerator
          modelFile={first3DFile.file}
          open={showThumbnailGenerator}
          onOpenChange={setShowThumbnailGenerator}
          onThumbnailGenerated={handleThumbnailGenerated}
        />
      )}

      </div>
      <div className="flex shrink-0 items-center justify-end gap-2 border-t border-white/10 bg-black/20 px-5 py-3">
        <Button type="button" variant="outline" onClick={onCancel} disabled={isSubmitting}>
          Cancel
        </Button>
        <Button
          type="submit"
          variant="default"
          disabled={isSubmitting || !versionName.trim() || !has3DFile}
        >
          {isSubmitting ? "Creating version..." : "Create version"}
        </Button>
      </div>
    </form>
  );
}
