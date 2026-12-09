"use client";

import { Download, Loader2 } from "lucide-react";
import { Button } from "@/components/primitives/button";
import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from "@/components/ui/table";
import { getFileType, type ModelFileType } from "@/lib/utils/modelUtils";
import type { ModelFile } from "@/lib/api/client";
import { cn } from "@/lib/utils";

interface ModelDetailsFilesProps {
  files: ModelFile[];
  downloadingFileIds: Set<string>;
  canDownload: boolean;
  onFileDownload: (file: { id: string; name: string }) => void;
}

const tableHeadClass = "h-9 text-xs font-medium text-white/60";

function fileTypeLabel(type: ModelFileType): string {
  switch (type) {
    case "3d":
      return "3D";
    case "image":
      return "Image";
    case "pdf":
      return "PDF";
    case "markdown":
      return "Markdown";
    default:
      return "File";
  }
}

function formatFileSize(size: number | undefined): string {
  if (!size) return "—";
  if (size >= 1024 * 1024) return (size / 1024 / 1024).toFixed(1) + " MB";
  if (size >= 1024) return (size / 1024).toFixed(1) + " KB";
  return size + " B";
}

export function ModelDetailsFileList({
  files,
  downloadingFileIds,
  canDownload,
  onFileDownload,
}: ModelDetailsFilesProps) {
  const normalizedFiles = files.map((file, index) => ({
    id: file.id ?? index.toString(),
    name: file.name ?? `file-${index}`,
    size: file.size,
    mimeType: file.mimeType,
  }));

  if (normalizedFiles.length === 0) {
    return <p className="text-white/60">No files attached to this model.</p>;
  }

  return (
    <Table>
      <TableHeader>
        <TableRow className="border-white/10 hover:bg-transparent">
          <TableHead className={cn(tableHeadClass, "min-w-[12rem]")}>Name</TableHead>
          <TableHead className={cn(tableHeadClass, "w-24")}>Type</TableHead>
          <TableHead className={cn(tableHeadClass, "w-24 text-right")}>
            Size
          </TableHead>
          <TableHead className={cn(tableHeadClass, "w-12")}>
            <span className="sr-only">Download</span>
          </TableHead>
        </TableRow>
      </TableHeader>
      <TableBody>
        {normalizedFiles.map((file) => {
          const fileType = getFileType(file.name);
          const isDownloading = downloadingFileIds.has(file.id);
          return (
            <TableRow
              key={file.id}
              className="border-white/10 hover:bg-white/5"
            >
              <TableCell className="max-w-[min(100%,24rem)] truncate font-medium text-white">
                <span title={file.name}>{file.name}</span>
              </TableCell>
              <TableCell className="text-white/70">{fileTypeLabel(fileType)}</TableCell>
              <TableCell className="text-right text-white/70 tabular-nums">
                {formatFileSize(file.size)}
              </TableCell>
              <TableCell className="text-right">
                <Button
                  type="button"
                  variant="ghost"
                  size="icon-sm"
                  className="text-white/80 hover:bg-white/10 hover:text-white"
                  onClick={() => onFileDownload(file)}
                  disabled={isDownloading || !canDownload}
                  aria-label={
                    isDownloading ? `Downloading ${file.name}` : `Download ${file.name}`
                  }
                >
                  {isDownloading ? (
                    <Loader2 className="size-4 animate-spin" />
                  ) : (
                    <Download className="size-4" />
                  )}
                </Button>
              </TableCell>
            </TableRow>
          );
        })}
      </TableBody>
    </Table>
  );
}