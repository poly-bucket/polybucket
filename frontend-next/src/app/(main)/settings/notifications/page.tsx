"use client";

import { Mail } from "lucide-react";
import { toast } from "sonner";
import { useUserSettings } from "@/contexts/UserSettingsContext";
import {
  AdminPageHeader,
  AdminSection,
  AdminSectionSkeleton,
  AdminSubheading,
  AdminToggle,
  StatusPill,
} from "@/components/admin/kit";

type NotificationKey =
  | "emailNotifications"
  | "notifyOnMentions"
  | "notifyOnFollows"
  | "notifyOnLikes"
  | "notifyOnComments";

const EVENT_TOGGLES: { key: Exclude<NotificationKey, "emailNotifications">; label: string; description: string }[] = [
  { key: "notifyOnMentions", label: "Mentions", description: "Someone mentions you." },
  { key: "notifyOnFollows", label: "Follows", description: "Someone follows your profile." },
  { key: "notifyOnLikes", label: "Likes", description: "Someone likes one of your models." },
  { key: "notifyOnComments", label: "Comments", description: "Someone comments on your content." },
];

export default function NotificationsSettingsPage() {
  const { settings, updateSettings } = useUserSettings();

  const handleToggle = async (key: NotificationKey, value: boolean) => {
    try {
      const success = await updateSettings({ [key]: value });
      if (success) {
        toast.success("Notification settings saved");
      } else {
        toast.error("Could not save notification settings. Try again.");
      }
    } catch (err) {
      console.error("Failed to update notification:", err);
      toast.error("Could not save notification settings. Try again.");
    }
  };

  const header = (
    <AdminPageHeader
      eyebrow="Settings / Account"
      title="Notifications"
      description="Choose which emails PolyBucket sends you. Each change saves immediately."
    />
  );

  if (!settings) {
    return (
      <div className="min-w-0">
        {header}
        <AdminSectionSkeleton rows={5} />
      </div>
    );
  }

  const emailEnabled = settings.emailNotifications ?? true;

  return (
    <div className="min-w-0">
      {header}
      <AdminSection
        icon={Mail}
        title="Email notifications"
        description="Emails go to the address on your account."
        status={
          <StatusPill tone={emailEnabled ? "success" : "neutral"}>
            {emailEnabled ? "Emails on" : "Emails off"}
          </StatusPill>
        }
      >
        <AdminToggle
          label="Send me email notifications"
          description="Turn this off to stop all notification emails. Your choices below are kept."
          checked={emailEnabled}
          onCheckedChange={(checked) => void handleToggle("emailNotifications", checked)}
        />
        <AdminSubheading>Email me when</AdminSubheading>
        {EVENT_TOGGLES.map(({ key, label, description }) => (
          <AdminToggle
            key={key}
            label={label}
            description={description}
            checked={settings[key] ?? true}
            disabled={!emailEnabled}
            onCheckedChange={(checked) => void handleToggle(key, checked)}
          />
        ))}
      </AdminSection>
    </div>
  );
}
