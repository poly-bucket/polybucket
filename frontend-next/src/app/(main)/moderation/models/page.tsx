"use client";

import { useState } from "react";
import {
  AdminTabs,
  AdminTabsContent,
  AdminTabsList,
  AdminTabsTrigger,
} from "@/components/admin/kit";
import { ApprovedModelsList } from "@/components/moderation/approved-models-list";
import { ModelQueueTab } from "@/components/moderation/model-queue-tab";
import { RejectedModelsList } from "@/components/moderation/rejected-models-list";

const REVIEW_TABS = [
  { value: "queue", label: "Queue", dot: "bg-[#e4b15a]" },
  { value: "approved", label: "Approved", dot: "bg-[#8fbfa8]" },
  { value: "rejected", label: "Rejected", dot: "bg-[#d4a0a6]" },
] as const;

export default function ModerationModelsPage() {
  const [queueCount, setQueueCount] = useState<number | null>(null);

  return (
    <AdminTabs defaultValue="queue">
      <AdminTabsList aria-label="Model review">
        {REVIEW_TABS.map((tab) => (
          <AdminTabsTrigger key={tab.value} value={tab.value} className="min-h-10 gap-2">
            <span className={`size-1.5 rounded-full ${tab.dot}`} aria-hidden />
            {tab.label}
            {tab.value === "queue" && queueCount !== null ? (
              <span className="inline-flex h-[18px] min-w-[18px] items-center justify-center rounded-full bg-[#e4b15a] px-1 font-mono text-[11px] font-semibold tabular-nums leading-none text-[#24180a]">
                {queueCount}
              </span>
            ) : null}
          </AdminTabsTrigger>
        ))}
      </AdminTabsList>
      <AdminTabsContent value="queue">
        <ModelQueueTab onTotalCountChange={setQueueCount} />
      </AdminTabsContent>
      <AdminTabsContent value="approved">
        <ApprovedModelsList />
      </AdminTabsContent>
      <AdminTabsContent value="rejected">
        <RejectedModelsList />
      </AdminTabsContent>
    </AdminTabs>
  );
}
