"use client";

import {
  Card,
  CardContent,
  CardHeader,
} from "@/components/primitives/card";
import {
  Tabs,
  TabsContent,
  TabsList,
  TabsTrigger,
} from "@/components/primitives/tabs";
import type { ModelFile } from "@/lib/api/client";
import { ModelDetailsDescription } from "./model-details-description";
import { ModelDetailsFileList } from "./model-details-files";

interface ModelDetailsDescriptionFilesTabsProps {
  description: string | null | undefined;
  files: ModelFile[];
  downloadingFileIds: Set<string>;
  canDownload: boolean;
  onFileDownload: (file: { id: string; name: string }) => void;
}

export function ModelDetailsDescriptionFilesTabs({
  description,
  files,
  downloadingFileIds,
  canDownload,
  onFileDownload,
}: ModelDetailsDescriptionFilesTabsProps) {
  const fileCount = files?.length ?? 0;

  return (
    <Card variant="glass" className="border-white/20">
      <Tabs defaultValue="description">
        <CardHeader className="pb-0">
          <TabsList
            variant="glass"
            className="grid w-full grid-cols-2"
            aria-label="Model description and files"
          >
            <TabsTrigger variant="glass" value="description">
              Description
            </TabsTrigger>
            <TabsTrigger variant="glass" value="files">
              Files{fileCount > 0 ? ` (${fileCount})` : ""}
            </TabsTrigger>
          </TabsList>
        </CardHeader>
        <CardContent>
          <TabsContent value="description" variant="glass" className="mt-0">
            <ModelDetailsDescription description={description} />
          </TabsContent>
          <TabsContent value="files" variant="glass" className="mt-0">
            <ModelDetailsFileList
              files={files}
              downloadingFileIds={downloadingFileIds}
              canDownload={canDownload}
              onFileDownload={onFileDownload}
            />
          </TabsContent>
        </CardContent>
      </Tabs>
    </Card>
  );
}