"use client";

import {
  AdminPageHeader,
  AdminTabs,
  AdminTabsContent,
  AdminTabsList,
  AdminTabsTrigger,
} from "@/components/admin/kit";
import {
  CollectionDefaultsSection,
  UploadDefaultsSection,
} from "@/components/settings/content-defaults-sections";
import { useTabParam } from "@/lib/hooks/use-tab-param";

const TABS = ["uploads", "collections"] as const;

export default function ContentDefaultsPage() {
  const [activeTab, setActiveTab] = useTabParam("uploads", TABS);

  return (
    <div className="min-w-0">
      <AdminPageHeader
        eyebrow="Settings / Content"
        title="Content defaults"
        description="Start every upload and collection with the settings you use most."
      />

      <AdminTabs value={activeTab} onValueChange={setActiveTab}>
        <AdminTabsList aria-label="Content default sections">
          <AdminTabsTrigger value="uploads">Model uploads</AdminTabsTrigger>
          <AdminTabsTrigger value="collections">Collections</AdminTabsTrigger>
        </AdminTabsList>

        <AdminTabsContent value="uploads">
          <UploadDefaultsSection />
        </AdminTabsContent>

        <AdminTabsContent value="collections">
          <CollectionDefaultsSection />
        </AdminTabsContent>
      </AdminTabs>
    </div>
  );
}
