import { useState } from "react";
import { describe, it, expect, vi, beforeEach } from "vitest";
import userEvent from "@testing-library/user-event";
import { render, screen, waitFor } from "@/test/test-utils";
import { toast } from "sonner";
import type { UserProfileData } from "@/lib/services/userProfileService";
import { PrivacySettingsSection } from "./privacy-settings-section";

const updateUserProfile = vi.fn();

vi.mock("sonner", () => ({
  toast: {
    success: vi.fn(),
    error: vi.fn(),
  },
}));

vi.mock("@/lib/api/clientFactory", () => ({
  ApiClientFactory: {
    getApiClient: () => ({
      updateUserProfile_UpdateUserProfile: (...args: unknown[]) => updateUserProfile(...args),
    }),
  },
}));

const publicProfile: UserProfileData = {
  bio: "Prints cubes",
  country: "Canada",
  websiteUrl: "https://example.com",
  twitterUrl: "https://twitter.com/cube",
  instagramUrl: "https://instagram.com/cube",
  youtubeUrl: "https://youtube.com/@cube",
  isProfilePublic: true,
  showEmail: true,
  showLastLogin: false,
  showStatistics: true,
};

function PrivacyHarness({
  initial,
}: {
  initial: UserProfileData;
}) {
  const [profile, setProfile] = useState(initial);
  return (
    <PrivacySettingsSection
      profile={profile}
      onProfileChange={(updater) => setProfile((prev) => updater(prev))}
    />
  );
}

describe("PrivacySettingsSection", () => {
  beforeEach(() => {
    updateUserProfile.mockReset().mockResolvedValue(undefined);
  });

  it("saves a private profile and leaves the other privacy fields unchanged", async () => {
    // Arrange
    const user = userEvent.setup();
    render(<PrivacyHarness initial={publicProfile} />);

    // Act
    await user.click(screen.getByRole("switch", { name: "Public profile" }));

    // Assert
    await waitFor(() => {
      expect(updateUserProfile).toHaveBeenCalledTimes(1);
    });
    expect(updateUserProfile).toHaveBeenCalledWith(
      expect.objectContaining({
        bio: "Prints cubes",
        country: "Canada",
        websiteUrl: "https://example.com",
        twitterUrl: "https://twitter.com/cube",
        instagramUrl: "https://instagram.com/cube",
        youTubeUrl: "https://youtube.com/@cube",
        isProfilePublic: false,
        showEmail: true,
        showLastLogin: false,
        showStatistics: true,
      })
    );
    expect(
      screen.getByText("Your profile is private. Other people cannot open your profile page.")
    ).toBeInTheDocument();
  });

  it("restores show email when the save fails", async () => {
    // Arrange
    updateUserProfile.mockRejectedValue(new Error("offline"));
    const user = userEvent.setup();
    render(<PrivacyHarness initial={publicProfile} />);
    const email = screen.getByRole("switch", { name: "Email address" });
    expect(email).toBeChecked();

    // Act
    await user.click(email);

    // Assert
    await waitFor(() => {
      expect(toast.error).toHaveBeenCalledWith("Could not save privacy settings. Try again.");
      expect(screen.getByRole("switch", { name: "Email address" })).toBeChecked();
    });
  });
});
