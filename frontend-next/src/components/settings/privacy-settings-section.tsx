"use client";

import { Eye } from "lucide-react";
import { toast } from "sonner";
import { ApiClientFactory } from "@/lib/api/clientFactory";
import { UpdateUserProfileRequest } from "@/lib/api/client";
import type { UserProfileData } from "@/lib/services/userProfileService";
import {
  AdminNotice,
  AdminSection,
  AdminSubheading,
  AdminToggle,
  StatusPill,
} from "@/components/admin/kit";

type PrivacyField = keyof Pick<
  UserProfileData,
  "isProfilePublic" | "showEmail" | "showLastLogin" | "showStatistics"
>;

interface PrivacySettingsSectionProps {
  profile: UserProfileData;
  onProfileChange: (updater: (prev: UserProfileData) => UserProfileData) => void;
}

export function PrivacySettingsSection({
  profile,
  onProfileChange,
}: PrivacySettingsSectionProps) {
  const isPublic = profile.isProfilePublic ?? true;

  const updatePrivacy = async (field: PrivacyField, value: boolean) => {
    const previous = profile[field];
    onProfileChange((prev) => ({ ...prev, [field]: value }));
    try {
      const request = new UpdateUserProfileRequest({
        bio: profile.bio,
        country: profile.country,
        websiteUrl: profile.websiteUrl,
        twitterUrl: profile.twitterUrl,
        instagramUrl: profile.instagramUrl,
        youTubeUrl: profile.youtubeUrl,
        isProfilePublic: field === "isProfilePublic" ? value : profile.isProfilePublic,
        showEmail: field === "showEmail" ? value : profile.showEmail,
        showLastLogin: field === "showLastLogin" ? value : profile.showLastLogin,
        showStatistics: field === "showStatistics" ? value : profile.showStatistics,
      });
      await ApiClientFactory.getApiClient().updateUserProfile_UpdateUserProfile(request);
      toast.success("Privacy settings saved");
    } catch (err) {
      console.error("Failed to update privacy:", err);
      onProfileChange((prev) => ({ ...prev, [field]: previous }));
      toast.error("Could not save privacy settings. Try again.");
    }
  };

  return (
    <AdminSection
      icon={Eye}
      title="Profile visibility"
      description="Choose what other people can see. Each change saves immediately."
      status={
        <StatusPill tone={isPublic ? "success" : "neutral"}>
          {isPublic ? "Public profile" : "Private profile"}
        </StatusPill>
      }
    >
      <AdminToggle
        label="Public profile"
        description="Let other people open your profile page and see your public models."
        checked={isPublic}
        onCheckedChange={(checked) => void updatePrivacy("isProfilePublic", checked)}
      />
      {!isPublic && (
        <AdminNotice tone="info" className="my-2">
          Your profile is private. Other people cannot open your profile page.
        </AdminNotice>
      )}
      <AdminSubheading>Show on my profile</AdminSubheading>
      <AdminToggle
        label="Email address"
        description="Show your email address on your profile."
        checked={profile.showEmail ?? false}
        onCheckedChange={(checked) => void updatePrivacy("showEmail", checked)}
      />
      <AdminToggle
        label="Last sign-in"
        description="Show when you last signed in."
        checked={profile.showLastLogin ?? false}
        onCheckedChange={(checked) => void updatePrivacy("showLastLogin", checked)}
      />
      <AdminToggle
        label="Statistics"
        description="Show how many models, collections, likes, and downloads you have."
        checked={profile.showStatistics ?? true}
        onCheckedChange={(checked) => void updatePrivacy("showStatistics", checked)}
      />
    </AdminSection>
  );
}
