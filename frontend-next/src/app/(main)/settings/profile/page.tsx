"use client";

import { useEffect, useState } from "react";
import { useForm, useWatch } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import { z } from "zod";
import { UserRound } from "lucide-react";
import { toast } from "sonner";
import { useAuth } from "@/contexts/AuthContext";
import { fetchUserProfile } from "@/lib/services/userProfileService";
import type { UserProfileData } from "@/lib/services/userProfileService";
import { ApiClientFactory } from "@/lib/api/clientFactory";
import { UpdateUserProfileRequest } from "@/lib/api/client";
import { UserAvatar } from "@/components/layout/user-avatar";
import { AvatarRegenerateSection } from "@/components/settings/avatar-regenerate-section";
import { PrivacySettingsSection } from "@/components/settings/privacy-settings-section";
import { ProfilePreviewCard } from "@/components/settings/profile-preview-card";
import {
  AdminErrorState,
  AdminField,
  AdminPageHeader,
  AdminSection,
  AdminSectionFooter,
  AdminSubheading,
  AdminTabs,
  AdminTabsContent,
  AdminTabsList,
  AdminTabsTrigger,
} from "@/components/admin/kit";
import { ProfileSettingsFormSkeleton } from "@/components/ui/skeletons";
import { Input } from "@/components/primitives/input";
import { Textarea } from "@/components/ui/glass/textarea";
import { useUnsavedChanges } from "@/hooks/use-unsaved-changes";
import { useTabParam } from "@/lib/hooks/use-tab-param";

const TABS = ["details", "avatar", "privacy"] as const;
const BIO_MAX = 500;
const URL_MESSAGE = "Enter a full address that starts with https://";

const profileSchema = z.object({
  bio: z.string().max(BIO_MAX).optional().or(z.literal("")),
  country: z.string().max(100).optional().or(z.literal("")),
  websiteUrl: z.string().url(URL_MESSAGE).optional().or(z.literal("")),
  twitterUrl: z.string().url(URL_MESSAGE).optional().or(z.literal("")),
  instagramUrl: z.string().url(URL_MESSAGE).optional().or(z.literal("")),
  youtubeUrl: z.string().url(URL_MESSAGE).optional().or(z.literal("")),
});

type ProfileFormData = z.infer<typeof profileSchema>;

export default function ProfileSettingsPage() {
  const { user } = useAuth();
  const [activeTab, setActiveTab] = useTabParam("details", TABS);
  const [profile, setProfile] = useState<UserProfileData | null>(null);
  const [loading, setLoading] = useState(true);
  const [reloadKey, setReloadKey] = useState(0);

  const {
    register,
    handleSubmit,
    reset,
    control,
    formState: { errors, isDirty, isSubmitting },
  } = useForm<ProfileFormData>({
    resolver: zodResolver(profileSchema),
    defaultValues: {
      bio: "",
      country: "",
      websiteUrl: "",
      twitterUrl: "",
      instagramUrl: "",
      youtubeUrl: "",
    },
  });

  const formValues = useWatch({ control });

  useUnsavedChanges(isDirty);

  useEffect(() => {
    if (!user?.id) return;
    fetchUserProfile(user.id)
      .then((data) => {
        setProfile(data);
        reset({
          bio: data.bio ?? "",
          country: data.country ?? "",
          websiteUrl: data.websiteUrl ?? "",
          twitterUrl: data.twitterUrl ?? "",
          instagramUrl: data.instagramUrl ?? "",
          youtubeUrl: data.youtubeUrl ?? "",
        });
      })
      .catch((err) => {
        console.error("Failed to load profile:", err);
        toast.error("Failed to load profile");
      })
      .finally(() => setLoading(false));
  }, [user?.id, reset, reloadKey]);

  const onSubmit = async (data: ProfileFormData) => {
    if (!user?.id) return;
    try {
      const request = new UpdateUserProfileRequest({
        bio: data.bio || undefined,
        country: data.country || undefined,
        websiteUrl: data.websiteUrl || undefined,
        twitterUrl: data.twitterUrl || undefined,
        instagramUrl: data.instagramUrl || undefined,
        youTubeUrl: data.youtubeUrl || undefined,
      });
      await ApiClientFactory.getApiClient().updateUserProfile_UpdateUserProfile(request);
      setProfile((prev) =>
        prev ? { ...prev, ...data, websiteUrl: data.websiteUrl, twitterUrl: data.twitterUrl, instagramUrl: data.instagramUrl, youtubeUrl: data.youtubeUrl } : prev
      );
      reset(data);
      toast.success("Profile saved");
    } catch (err) {
      console.error("Failed to update profile:", err);
      toast.error("Could not save your profile. Try again.");
    }
  };

  const header = (
    <AdminPageHeader
      eyebrow="Settings / Account"
      title="Profile"
      description="Edit what other people see on your profile, change your avatar, and choose what stays private."
    />
  );

  if (loading) {
    return (
      <div className="min-w-0">
        {header}
        <ProfileSettingsFormSkeleton />
      </div>
    );
  }

  if (!profile) {
    return (
      <div className="min-w-0">
        {header}
        <AdminErrorState
          message="Could not load your profile."
          onRetry={() => {
            setLoading(true);
            setReloadKey((key) => key + 1);
          }}
        />
      </div>
    );
  }

  const username = profile.username ?? user?.username ?? "";
  const avatar = (size: "md" | "lg", className: string) => (
    <UserAvatar
      userId={profile.id ?? user?.id ?? ""}
      username={username}
      profilePictureUrl={profile.profilePictureUrl}
      avatar={profile.avatar}
      size={size}
      className={className}
    />
  );
  const bio = formValues.bio ?? "";

  return (
    <div className="min-w-0">
      {header}

      <AdminTabs value={activeTab} onValueChange={setActiveTab}>
        <AdminTabsList aria-label="Profile sections">
          <AdminTabsTrigger value="details">Details</AdminTabsTrigger>
          <AdminTabsTrigger value="avatar">Avatar</AdminTabsTrigger>
          <AdminTabsTrigger value="privacy">Privacy</AdminTabsTrigger>
        </AdminTabsList>

        <AdminTabsContent value="details">
          <div className="grid items-start gap-6 xl:grid-cols-[minmax(0,1fr)_20rem]">
            <form onSubmit={handleSubmit(onSubmit)} className="min-w-0" noValidate>
              <AdminSection
                icon={UserRound}
                title="Public details"
                description="Shown on your profile page next to your models."
              >
                <AdminSubheading>Account</AdminSubheading>
                <AdminField
                  label="Username"
                  description="Your handle across PolyBucket. You cannot change it here."
                >
                  <Input
                    variant="glass"
                    value={`@${username}`}
                    readOnly
                    disabled
                    className="font-mono text-white"
                  />
                </AdminField>
                <AdminField
                  label="Email"
                  description="Used for sign-in and notifications. Hidden unless you show it in Privacy."
                >
                  <Input
                    variant="glass"
                    value={user?.email ?? ""}
                    placeholder="—"
                    readOnly
                    disabled
                    className="text-white"
                  />
                </AdminField>

                <AdminSubheading>About you</AdminSubheading>
                <AdminField
                  label="Bio"
                  optional
                  description={
                    <>
                      A few sentences about you and what you make.{" "}
                      <span className="font-mono text-[11px] tabular-nums text-white/40">
                        {bio.length}/{BIO_MAX}
                      </span>
                    </>
                  }
                  error={errors.bio?.message}
                >
                  <Textarea
                    {...register("bio")}
                    placeholder="Tell us about yourself"
                    maxLength={BIO_MAX}
                    rows={4}
                    className="text-white placeholder:text-white/40"
                  />
                </AdminField>
                <AdminField label="Country" optional error={errors.country?.message}>
                  <Input
                    {...register("country")}
                    variant="glass"
                    placeholder="Your country"
                    maxLength={100}
                    className="text-white"
                  />
                </AdminField>

                <AdminSubheading>Links</AdminSubheading>
                <AdminField label="Website" optional error={errors.websiteUrl?.message}>
                  <Input
                    {...register("websiteUrl")}
                    variant="glass"
                    type="url"
                    placeholder="https://example.com"
                    error={!!errors.websiteUrl}
                    className="text-white"
                  />
                </AdminField>
                <AdminField label="Twitter" optional error={errors.twitterUrl?.message}>
                  <Input
                    {...register("twitterUrl")}
                    variant="glass"
                    type="url"
                    placeholder="https://twitter.com/username"
                    error={!!errors.twitterUrl}
                    className="text-white"
                  />
                </AdminField>
                <AdminField label="Instagram" optional error={errors.instagramUrl?.message}>
                  <Input
                    {...register("instagramUrl")}
                    variant="glass"
                    type="url"
                    placeholder="https://instagram.com/username"
                    error={!!errors.instagramUrl}
                    className="text-white"
                  />
                </AdminField>
                <AdminField label="YouTube" optional error={errors.youtubeUrl?.message}>
                  <Input
                    {...register("youtubeUrl")}
                    variant="glass"
                    type="url"
                    placeholder="https://youtube.com/@username"
                    error={!!errors.youtubeUrl}
                    className="text-white"
                  />
                </AdminField>

                <AdminSectionFooter
                  submit
                  onSave={() => {}}
                  onCancel={() => reset()}
                  isSaving={isSubmitting}
                  isDirty={isDirty}
                />
              </AdminSection>
            </form>

            <aside className="min-w-0 xl:sticky xl:top-6">
              <ProfilePreviewCard
                avatar={avatar("lg", "h-20 w-20")}
                username={username}
                bio={bio}
                country={formValues.country}
                email={user?.email}
                showEmail={profile.showEmail ?? false}
                isPublic={profile.isProfilePublic ?? true}
                links={{
                  websiteUrl: formValues.websiteUrl,
                  twitterUrl: formValues.twitterUrl,
                  instagramUrl: formValues.instagramUrl,
                  youtubeUrl: formValues.youtubeUrl,
                }}
              />
            </aside>
          </div>
        </AdminTabsContent>

        <AdminTabsContent value="avatar">
          <AvatarRegenerateSection
            currentAvatar={avatar("lg", "h-16 w-16")}
            onSaved={async () => {
              if (!user?.id) return;
              const data = await fetchUserProfile(user.id);
              setProfile(data);
            }}
          />
        </AdminTabsContent>

        <AdminTabsContent value="privacy">
          <PrivacySettingsSection
            profile={profile}
            onProfileChange={(updater) =>
              setProfile((prev) => (prev ? updater(prev) : prev))
            }
          />
        </AdminTabsContent>
      </AdminTabs>
    </div>
  );
}
