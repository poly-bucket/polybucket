"use client";

import React, { useState, useEffect, useCallback, useMemo, useRef } from "react";
import { useRouter } from "next/navigation";
import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import { toast } from "sonner";
import { useAuth } from "@/contexts/AuthContext";
import { linkModelCategories, uploadModel } from "@/lib/services/modelsService";
import {
  DEFAULT_MAX_FILES_PER_UPLOAD,
  getExtensionsByCategory,
  admitUploadFiles,
  getModelUploadConfig,
  isFileTypeAllowed,
  partitionUploadFilesByAllowance,
} from "@/lib/services/fileTypeSettingsService";
import {
  parseModelMarkdown,
  isMarkdownFile,
  generateMarkdownTemplate,
} from "@/lib/utils/markdownParser";
import {
  extractZipFile,
  isValidZipFile,
  convertToFiles,
} from "@/lib/utils/zipExtractor";
import type { FileTypeSettingsData } from "@/lib/api/client";
import { PrivacySettings } from "@/lib/api/client";
import ThumbnailGenerator from "./thumbnail-generator";
import { getUploadDefaults } from "@/lib/services/contentDefaultsService";
import { fetchSiteAccessPolicy } from "@/lib/bff/fetchSiteAccessPolicy";
import { mayAccessModelUpload } from "@/lib/auth/uploadAccess";
import {
  createUploadedFile,
  formatFileSize,
  getUploadFileType,
  setThumbnailSelection,
} from "./upload-shared";
import type { UploadedFile } from "./file-queue";
import { UploadWizardShell } from "./upload/upload-wizard-shell";
import { UploadWizardSkeleton } from "@/components/ui/skeletons";
import { UploadComposeStep } from "./upload/upload-compose-step";
import { UploadReviewStep } from "./upload/upload-review-step";
import { useUploadWizard } from "./upload/use-upload-wizard";
import {
  createModelMetadataSchema,
  defaultModelMetadataRules,
  parseLicenseDefault,
  parsePrivacyDefault,
  uploadBundleHasImage,
  type ModelMetadataFormValues,
  type ModelMetadataRules,
} from "@/lib/models/model-metadata";
import { useUnsavedChanges } from "@/hooks/use-unsaved-changes";
import { validateGeneratedThumbnailBlob } from "@/lib/models/generated-thumbnail";

function buildInitialMetadata(): ModelMetadataFormValues {
  const localUploadDefaults = getUploadDefaults();
  return {
    name: "",
    description: "",
    privacy: parsePrivacyDefault(localUploadDefaults.privacy),
    license: parseLicenseDefault(localUploadDefaults.license),
    aiGenerated: localUploadDefaults.aiGenerated,
    wip: localUploadDefaults.workInProgress,
    nsfw: localUploadDefaults.nsfw,
    isRemix: localUploadDefaults.remix,
    remixUrl: "",
  };
}

export default function ModelUploadView() {
  const router = useRouter();
  const { isAuthenticated, isLoading: authLoading } = useAuth();
  const [fileTypeSettings, setFileTypeSettings] = useState<
    FileTypeSettingsData[] | undefined
  >(undefined);
  const [maxFilesPerUpload, setMaxFilesPerUpload] = useState(
    DEFAULT_MAX_FILES_PER_UPLOAD
  );
  const [siteMaxFileSizeBytes, setSiteMaxFileSizeBytes] = useState(
    100 * 1024 * 1024
  );
  const [settingsLoading, setSettingsLoading] = useState(true);
  const [uploadedFiles, setUploadedFiles] = useState<UploadedFile[]>([]);
  const [previewFile, setPreviewFile] = useState<UploadedFile | null>(null);
  const [selectedThumbnailFileId, setSelectedThumbnailFileId] = useState<string | null>(null);
  const [categories, setCategories] = useState<string[]>([]);
  const [metadataValid, setMetadataValid] = useState(false);
  const [metadataDirty, setMetadataDirty] = useState(false);
  const [isUploading, setIsUploading] = useState(false);
  const [isExtractingZip, setIsExtractingZip] = useState(false);
  const [showThumbnailGenerator, setShowThumbnailGenerator] = useState(false);
  const [metadataRules, setMetadataRules] =
    useState<ModelMetadataRules>(defaultModelMetadataRules);
  const metadataSchemaRef = useRef(createModelMetadataSchema(metadataRules));

  const metadataForm = useForm<ModelMetadataFormValues>({
    resolver: async (values, context, options) =>
      zodResolver(metadataSchemaRef.current)(values, context, options),
    defaultValues: buildInitialMetadata(),
    mode: "onChange",
  });

  useEffect(() => {
    metadataSchemaRef.current = createModelMetadataSchema(metadataRules);
    void metadataForm.trigger();
  }, [metadataRules, metadataForm]);

  const metadataValues = metadataForm.watch();

  const default3D = [".stl", ".obj", ".fbx", ".glb", ".gltf", ".3mf", ".step", ".stp"];
  const defaultImage = [".png", ".jpg", ".jpeg", ".gif", ".webp"];
  const defaultArchive = [".zip"];
  const defaultDoc = [".pdf", ".md", ".markdown"];

  const raw3D = getExtensionsByCategory(fileTypeSettings, "3D").map((e) =>
    e.startsWith(".") ? e : `.${e}`
  );
  const rawImage = getExtensionsByCategory(fileTypeSettings, "Image").map((e) =>
    e.startsWith(".") ? e : `.${e}`
  );
  const rawZip = getExtensionsByCategory(fileTypeSettings, "Archive").map((e) =>
    e.startsWith(".") ? e : `.${e}`
  );
  const rawDoc = getExtensionsByCategory(fileTypeSettings, "Document").map((e) =>
    e.startsWith(".") ? e : `.${e}`
  );

  const supported3DFormats = raw3D.length ? raw3D : default3D;
  const supportedImageFormats = rawImage.length ? rawImage : defaultImage;
  const supportedZipFormats = rawZip.length ? rawZip : defaultArchive;
  const supportedDocFormats = rawDoc.length ? rawDoc : defaultDoc;

  const allSupportedFormats = [
    ...supported3DFormats,
    ...supportedImageFormats,
    ...supportedDocFormats,
    ...supportedZipFormats,
  ];

  const formatGroups = useMemo(
    () => [
      { label: "3D models", extensions: supported3DFormats },
      { label: "Images", extensions: supportedImageFormats },
      { label: "Documents", extensions: supportedDocFormats },
      { label: "Archives", extensions: supportedZipFormats },
    ],
    [supported3DFormats, supportedImageFormats, supportedDocFormats, supportedZipFormats]
  );

  const canAddMoreFiles = uploadedFiles.length < maxFilesPerUpload;

  const getFileType = useCallback(
    (fileName: string) => {
      return getUploadFileType(fileName, supported3DFormats, supportedImageFormats);
    },
    [supported3DFormats, supportedImageFormats]
  );

  const handleAutoTitle = useCallback(
    (title: string) => {
      metadataForm.setValue("name", title, { shouldValidate: true, shouldDirty: true });
    },
    [metadataForm]
  );

  const { applyAutoTitleIfNeeded, ...wizard } = useUploadWizard({
    fileCount: uploadedFiles.length,
    settingsLoaded: !settingsLoading,
    metadataValid,
    isFormDirty: metadataDirty,
    uploadedFileNames: uploadedFiles.map((f) => f.name),
    getFileType,
    currentTitle: metadataValues.name,
    onAutoTitle: handleAutoTitle,
  });

  useUnsavedChanges(wizard.isDirty);

  useEffect(() => {
    if (authLoading) {
      return;
    }

    let cancelled = false;
    const verifyAccess = async () => {
      try {
        const policy = await fetchSiteAccessPolicy(window.location.origin);
        if (cancelled) {
          return;
        }
        if (!mayAccessModelUpload(isAuthenticated, policy)) {
          toast.error("Sign in to upload models on this site");
          router.replace("/");
        }
      } catch {
        if (!cancelled && !isAuthenticated) {
          router.replace("/");
        }
      }
    };

    void verifyAccess();
    return () => {
      cancelled = true;
    };
  }, [isAuthenticated, authLoading, router]);

  useEffect(() => {
    const load = async () => {
      try {
        setSettingsLoading(true);
        const [uploadConfig, siteAccess] = await Promise.all([
          getModelUploadConfig(),
          fetchSiteAccessPolicy(window.location.origin),
        ]);
        if (uploadConfig.fileTypes.length) {
          setFileTypeSettings(uploadConfig.fileTypes);
        }
        setMaxFilesPerUpload(uploadConfig.maxFilesPerUpload);
        setSiteMaxFileSizeBytes(uploadConfig.siteMaxFileSizeBytes);
        setMetadataRules(siteAccess.modelMetadataRules);
        const p = String(siteAccess.defaultModelPrivacy).toLowerCase();
        if (p === "public") metadataForm.setValue("privacy", PrivacySettings.Public);
        else if (p === "private") metadataForm.setValue("privacy", PrivacySettings.Private);
        else if (p === "unlisted") metadataForm.setValue("privacy", PrivacySettings.Unlisted);
      } catch (err) {
        console.error(err);
        toast.error("Failed to load settings");
      } finally {
        setSettingsLoading(false);
      }
    };
    load();
  }, [metadataForm]);

  const applyMarkdownToForm = useCallback(
    (parsed: ReturnType<typeof parseModelMarkdown>) => {
      if (parsed.title) metadataForm.setValue("name", parsed.title, { shouldValidate: true });
      if (parsed.description)
        metadataForm.setValue("description", parsed.description, { shouldDirty: true });
      if (parsed.privacy) metadataForm.setValue("privacy", parsed.privacy);
      if (parsed.license)
        metadataForm.setValue("license", parseLicenseDefault(parsed.license));
      if (parsed.categories) setCategories(parsed.categories);
      if (parsed.aiGenerated !== undefined)
        metadataForm.setValue("aiGenerated", parsed.aiGenerated);
      if (parsed.workInProgress !== undefined)
        metadataForm.setValue("wip", parsed.workInProgress);
      if (parsed.nsfw !== undefined) metadataForm.setValue("nsfw", parsed.nsfw);
      if (parsed.remix !== undefined) metadataForm.setValue("isRemix", parsed.remix);
    },
    [metadataForm]
  );

  const processZipFile = useCallback(
    async (file: File) => {
      if (!canAddMoreFiles) {
        toast.error(
          `Maximum of ${maxFilesPerUpload} files allowed. Remove some before extracting.`
        );
        return;
      }
      const valid = await isValidZipFile(file);
      if (!valid) {
        toast.error("Invalid zip file");
        return;
      }
      setIsExtractingZip(true);
      const result = await extractZipFile(file);
      setIsExtractingZip(false);
      if (!result.success) {
        toast.error(result.error ?? "Failed to extract zip");
        return;
      }
      const extracted = convertToFiles(result.files);
      // #region agent log
      fetch("http://127.0.0.1:7425/ingest/0e4469e7-8733-4f5f-86f7-c22a81b7a59f", {
        method: "POST",
        headers: { "Content-Type": "application/json", "X-Debug-Session-Id": "4964d9" },
        body: JSON.stringify({
          sessionId: "4964d9",
          runId: "pre-fix",
          hypothesisId: "B",
          location: "model-upload-view.tsx:processZipFile",
          message: "Names after zip convert",
          data: {
            extractedNames: result.files.map((item) => item.name),
            fileNames: extracted.map((item) => item.name),
          },
          timestamp: Date.now(),
        }),
      }).catch(() => {});
      // #endregion
      const { allowed, rejected } = partitionUploadFilesByAllowance(
        fileTypeSettings,
        extracted,
        siteMaxFileSizeBytes
      );
      if (rejected.length > 0) {
        toast.error(
          `Skipped ${rejected.length} unsupported or oversize file(s): ${rejected.join(", ")}`
        );
        // #region agent log
        fetch("http://127.0.0.1:7425/ingest/0e4469e7-8733-4f5f-86f7-c22a81b7a59f", {
          method: "POST",
          headers: {
            "Content-Type": "application/json",
            "X-Debug-Session-Id": "d87db7",
          },
          body: JSON.stringify({
            sessionId: "d87db7",
            runId: "pre-fix",
            hypothesisId: "C",
            location: "model-upload-view.tsx:processZipFile",
            message: "Zip extract rejected files",
            data: { rejected, allowedCount: allowed.length },
            timestamp: Date.now(),
          }),
        }).catch(() => {});
        // #endregion
      }
      if (allowed.length === 0) {
        return;
      }
      const admission = admitUploadFiles({
        currentNames: uploadedFiles.map((uploadedFile) => uploadedFile.name),
        incoming: allowed,
        fileTypes: fileTypeSettings,
        siteMaxFiles: maxFilesPerUpload,
      });
      if (admission.message) {
        toast.warning(admission.message);
      }
      const toAdd = admission.accepted;
      if (toAdd.length === 0) {
        return;
      }
      const previousCount = uploadedFiles.length;
      const takenNames = new Set(uploadedFiles.map((uploadedFile) => uploadedFile.name));
      const newUploaded = toAdd.map((fileItem) => {
        const nextFile = createUploadedFile(fileItem, takenNames);
        takenNames.add(nextFile.name);
        return nextFile;
      });
      // #region agent log
      fetch("http://127.0.0.1:7425/ingest/0e4469e7-8733-4f5f-86f7-c22a81b7a59f", {
        method: "POST",
        headers: { "Content-Type": "application/json", "X-Debug-Session-Id": "4964d9" },
        body: JSON.stringify({
          sessionId: "4964d9",
          runId: "pre-fix",
          hypothesisId: "D",
          location: "model-upload-view.tsx:processZipFile:admitted",
          message: "Names after upload admission",
          data: { names: newUploaded.map((item) => item.name) },
          timestamp: Date.now(),
        }),
      }).catch(() => {});
      // #endregion
      setUploadedFiles((prev) => {
        const next = [...prev, ...newUploaded];
        applyAutoTitleIfNeeded(previousCount, next.map((f) => f.name));
        return next;
      });
      const firstPreview = newUploaded.find((fileItem) => getFileType(fileItem.name) !== "unknown");
      if (firstPreview && !previewFile) setPreviewFile(firstPreview);
      toast.success(`Zip extracted: ${toAdd.length} file(s) added.`);
    },
    [
      canAddMoreFiles,
      maxFilesPerUpload,
      uploadedFiles,
      previewFile,
      getFileType,
      applyAutoTitleIfNeeded,
      fileTypeSettings,
      siteMaxFileSizeBytes,
    ]
  );

  const processMarkdownFile = useCallback(
    async (file: File) => {
      try {
        const text = await file.text();
        const parsed = parseModelMarkdown(text);
        applyMarkdownToForm(parsed);
        toast.success(`Model details populated from ${file.name}`);
      } catch {
        toast.error("Failed to parse markdown file");
      }
    },
    [applyMarkdownToForm]
  );

  const handleFilesSelected = useCallback(
    async (files: File[]) => {
      const toAdd: File[] = [];
      const toProcess: File[] = [];
      const candidates: File[] = [];

      for (const file of files) {
        if (!isFileTypeAllowed(fileTypeSettings, file, siteMaxFileSizeBytes)) {
          toast.error(`File ${file.name} is not allowed or exceeds size limit`);
          continue;
        }
        const ext = file.name.toLowerCase().substring(file.name.lastIndexOf("."));
        if (supportedZipFormats.includes(ext)) {
          toProcess.push(file);
          continue;
        }
        if (isMarkdownFile(file.name)) {
          toProcess.push(file);
          continue;
        }
        candidates.push(file);
      }

      const admission = admitUploadFiles({
        currentNames: uploadedFiles.map((uploadedFile) => uploadedFile.name),
        incoming: candidates,
        fileTypes: fileTypeSettings,
        siteMaxFiles: maxFilesPerUpload,
      });
      if (admission.message) {
        toast.warning(admission.message);
      }
      toAdd.push(...admission.accepted);

      for (const file of toProcess) {
        const ext = file.name.toLowerCase().substring(file.name.lastIndexOf("."));
        if (supportedZipFormats.includes(ext)) await processZipFile(file);
        else if (isMarkdownFile(file.name)) await processMarkdownFile(file);
      }

      if (toAdd.length === 0) return;

      const previousCount = uploadedFiles.length;
      const takenNames = new Set(uploadedFiles.map((uploadedFile) => uploadedFile.name));
      const newFiles = toAdd.map((fileItem) => {
        const nextFile = createUploadedFile(fileItem, takenNames);
        takenNames.add(nextFile.name);
        return nextFile;
      });
      setUploadedFiles((prev) => {
        const next = [...prev, ...newFiles];
        applyAutoTitleIfNeeded(previousCount, next.map((f) => f.name));
        return next;
      });
      const firstPreviewable = newFiles.find((f) => getFileType(f.name) !== "unknown");
      if (firstPreviewable && !previewFile) setPreviewFile(firstPreviewable);
    },
    [
      fileTypeSettings,
      siteMaxFileSizeBytes,
      maxFilesPerUpload,
      supportedZipFormats,
      uploadedFiles,
      previewFile,
      processZipFile,
      processMarkdownFile,
      getFileType,
      applyAutoTitleIfNeeded,
    ]
  );

  useEffect(() => {
    setMetadataValid(
      metadataSchemaRef.current.safeParse(metadataValues).success
    );
  }, [metadataValues, metadataRules]);

  const handleSelectFile = (id: string) => {
    const f = uploadedFiles.find((x) => x.id === id);
    if (f) setPreviewFile(f);
  };

  const handleRemoveFile = (id: string) => {
    setUploadedFiles((prev) => {
      const next = prev.filter((x) => x.id !== id);
      if (selectedThumbnailFileId === id) {
        setSelectedThumbnailFileId(null);
      }
      if (previewFile?.id === id) setPreviewFile(next.length > 0 ? next[0] : null);
      return next;
    });
  };

  const handleClearAll = () => {
    setUploadedFiles([]);
    setPreviewFile(null);
    setSelectedThumbnailFileId(null);
  };

  const handleSelectThumbnail = (id: string) => {
    setSelectedThumbnailFileId(id);
    setUploadedFiles((prev) => setThumbnailSelection(prev, id));
  };

  const handleThumbnailGenerated = useCallback(
    async (blob: Blob, fileName: string) => {
      const validationError = await validateGeneratedThumbnailBlob(blob);
      if (validationError === "empty") {
        toast.error("Generated thumbnail was empty");
        return;
      }
      if (validationError === "invalid-png") {
        toast.error("Generated thumbnail was not a valid PNG");
        return;
      }
      const generatedFile = new File([blob], fileName, { type: "image/png" });
      const takenNames = new Set(uploadedFiles.map((uploadedFile) => uploadedFile.name));
      const generatedUploaded = createUploadedFile(generatedFile, takenNames);
      setUploadedFiles((prev) => {
        const next = [...prev, generatedUploaded];
        return setThumbnailSelection(next, generatedUploaded.id);
      });
      setSelectedThumbnailFileId(generatedUploaded.id);
      setPreviewFile(generatedUploaded);
      toast.success("Generated thumbnail added to upload queue");
    },
    [uploadedFiles]
  );

  const selectedThumbnailFile = uploadedFiles.find(
    (fileItem) => fileItem.id === selectedThumbnailFileId
  );

  useEffect(() => {
    if (
      selectedThumbnailFileId &&
      !uploadedFiles.some((fileItem) => fileItem.id === selectedThumbnailFileId)
    ) {
      setSelectedThumbnailFileId(null);
      setUploadedFiles((prev) => setThumbnailSelection(prev, null));
    }
  }, [selectedThumbnailFileId, uploadedFiles]);

  useEffect(() => {
    setUploadedFiles((prev) => setThumbnailSelection(prev, selectedThumbnailFileId));
  }, [selectedThumbnailFileId]);

  const canGenerateThumbnail = previewFile ? getFileType(previewFile.name) === "3d" : false;

  const [reviewThumbnailPreviewUrl, setReviewThumbnailPreviewUrl] = React.useState<string | null>(
    null
  );

  useEffect(() => {
    if (!selectedThumbnailFile) {
      setReviewThumbnailPreviewUrl(null);
      return;
    }
    let cancelled = false;
    const reader = new FileReader();
    reader.onload = () => {
      if (!cancelled && typeof reader.result === "string") {
        setReviewThumbnailPreviewUrl(reader.result);
      }
    };
    reader.readAsDataURL(selectedThumbnailFile.file);
    return () => {
      cancelled = true;
    };
  }, [selectedThumbnailFile]);

  const getThumbnailFileIdForUpload = () => {
    if (!selectedThumbnailFileId) return undefined;
    return uploadedFiles.find((fileItem) => fileItem.id === selectedThumbnailFileId)?.name;
  };

  const thumbnailRequirementMet = useMemo(() => {
    if (!metadataRules.requireThumbnail) {
      return true;
    }
    return uploadBundleHasImage(uploadedFiles.map((f) => f.name));
  }, [metadataRules.requireThumbnail, uploadedFiles]);

  const handleUpload = async () => {
    if (uploadedFiles.length === 0 || !metadataValid) return;
    if (!thumbnailRequirementMet) {
      toast.error("At least one image file is required for the model thumbnail");
      return;
    }
    const disallowed = uploadedFiles.filter(
      (fileItem) =>
        !isFileTypeAllowed(fileTypeSettings, fileItem.file, siteMaxFileSizeBytes)
    );
    if (disallowed.length > 0) {
      toast.error(
        `Remove unsupported or oversize files before upload: ${disallowed.map((f) => f.name).join(", ")}`
      );
      return;
    }
    const data = metadataForm.getValues();
    setIsUploading(true);
    try {
      const result = await uploadModel({
        modelData: {
          name: data.name.trim(),
          description: data.description || undefined,
          privacy: data.privacy,
          license: data.license,
          categories,
          aiGenerated: data.aiGenerated,
          workInProgress: data.wip,
          nsfw: data.nsfw,
          remix: data.isRemix,
          remixUrl: data.isRemix ? data.remixUrl : undefined,
          thumbnailFileId: getThumbnailFileIdForUpload(),
        },
        files: uploadedFiles.map((f) => f.file),
      });

      if (result.id) {
        if (categories.length > 0) {
          const { failed, skipped } = await linkModelCategories(result.id, categories);
          if (skipped > 0) {
            toast.warning(`${skipped} category name(s) were not found on the server`);
          }
          if (failed > 0) {
            toast.error(`Some categories could not be linked (${failed})`);
          }
        }
      }

      toast.success("Model uploaded successfully");
      router.push(result.id ? `/models/${result.id}` : "/");
    } catch (err) {
      toast.error(err instanceof Error ? err.message : "Upload failed");
    } finally {
      setIsUploading(false);
    }
  };

  const downloadMarkdownTemplate = () => {
    const blob = new Blob([generateMarkdownTemplate()], { type: "text/markdown" });
    const url = URL.createObjectURL(blob);
    const a = document.createElement("a");
    a.href = url;
    a.download = "model-template.md";
    a.click();
    URL.revokeObjectURL(url);
  };

  const uploadBlockers: string[] = [];
  if (!settingsLoading) {
    if (uploadedFiles.length === 0) uploadBlockers.push("At least one file is required");
    const metadataCheck = metadataSchemaRef.current.safeParse(metadataValues);
    if (!metadataCheck.success) {
      for (const issue of metadataCheck.error.issues) {
        if (!uploadBlockers.includes(issue.message)) uploadBlockers.push(issue.message);
      }
    }
  }

  const totalUploadBytes = uploadedFiles.reduce((sum, fileItem) => sum + fileItem.size, 0);
  const uploadSummary =
    uploadedFiles.length > 0
      ? `${uploadedFiles.length} ${uploadedFiles.length === 1 ? "file" : "files"} · ${formatFileSize(totalUploadBytes)}${
          wizard.currentStep === "compose" ? " · ready to review" : ""
        }`
      : undefined;

  useEffect(() => {
    window.scrollTo({ top: 0 });
  }, [wizard.currentStep]);

  const handleCancel = () => {
    if (wizard.isDirty) {
      const confirmed = window.confirm(
        "You have unsaved changes. Are you sure you want to leave?"
      );
      if (!confirmed) return;
    }
    router.push("/");
  };

  if (authLoading || !isAuthenticated) {
    return <UploadWizardSkeleton />;
  }

  return (
    <>
      <UploadWizardShell
        currentStep={wizard.currentStep}
        stepCompletion={wizard.stepCompletion}
        isStepReachable={wizard.isStepReachable}
        onStepClick={wizard.goToStep}
        canAdvance={wizard.canAdvanceFromCurrent}
        isUploading={isUploading}
        blockers={uploadBlockers}
        summary={uploadSummary}
        onBack={wizard.goBack}
        onNext={wizard.goNext}
        onUpload={handleUpload}
        onCancel={handleCancel}
      >
        {wizard.currentStep === "compose" && (
          <UploadComposeStep
            settingsLoading={settingsLoading}
            isExtractingZip={isExtractingZip}
            uploadedFiles={uploadedFiles}
            previewFileId={previewFile?.id ?? null}
            acceptFormats={allSupportedFormats}
            formatGroups={formatGroups}
            canAddMore={canAddMoreFiles}
            maxFiles={maxFilesPerUpload}
            maxFileSizeLabel={formatFileSize(siteMaxFileSizeBytes)}
            getFileType={getFileType}
            onFilesSelected={handleFilesSelected}
            onSelectFile={handleSelectFile}
            onRemoveFile={handleRemoveFile}
            onClearAll={handleClearAll}
            onDownloadMarkdownTemplate={downloadMarkdownTemplate}
            selectedThumbnailFileId={selectedThumbnailFileId}
            onSelectThumbnail={handleSelectThumbnail}
            canGenerateFrom3d={canGenerateThumbnail}
            onOpenThumbnailGenerator={() => setShowThumbnailGenerator(true)}
            suspendBackground3dPreview={showThumbnailGenerator}
            metadataForm={metadataForm}
            metadataRules={metadataRules}
            categories={categories}
            onCategoriesChange={setCategories}
            onMetadataValidityChange={setMetadataValid}
            onMetadataDirtyChange={setMetadataDirty}
          />
        )}

        {wizard.currentStep === "review" && (
          <UploadReviewStep
            metadata={metadataValues}
            categories={categories}
            files={uploadedFiles}
            getFileType={getFileType}
            thumbnailPreviewUrl={reviewThumbnailPreviewUrl}
            hasThumbnail={selectedThumbnailFileId !== null}
            onEdit={() => wizard.goToStep("compose")}
          />
        )}
      </UploadWizardShell>

      {showThumbnailGenerator && previewFile && canGenerateThumbnail && (
        <ThumbnailGenerator
          modelFile={previewFile.file}
          open={showThumbnailGenerator}
          onOpenChange={setShowThumbnailGenerator}
          onThumbnailGenerated={handleThumbnailGenerated}
        />
      )}
    </>
  );
}
