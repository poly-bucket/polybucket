import { describe, it, expect, vi, beforeEach } from "vitest";
import { render, screen, waitFor, fireEvent } from "@/test/test-utils";
import { FederationInstanceSection } from "./federation-instance-section";

const mockGetSiteSettings = vi.fn();
const mockUpdateSiteSettings = vi.fn();
const mockGetEmailSettings = vi.fn();
const mockRegenerateFederationInviteCode = vi.fn();

vi.mock("@/lib/services/adminService", () => ({
  getSiteSettings: () => mockGetSiteSettings(),
  updateSiteSettingsMerged: (...args: unknown[]) => mockUpdateSiteSettings(...args),
  mergeSiteSettingsPatch: (base: object, patch: object) => ({ ...base, ...patch }),
  regenerateFederationInviteCode: () => mockRegenerateFederationInviteCode(),
}));

vi.mock("@/lib/services/emailService", () => ({
  getEmailSettings: () => mockGetEmailSettings(),
}));

vi.mock("sonner", () => ({
  toast: { success: vi.fn(), error: vi.fn() },
}));

describe("FederationInstanceSection", () => {
  beforeEach(() => {
    mockGetSiteSettings.mockReset();
    mockUpdateSiteSettings.mockReset();
    mockGetEmailSettings.mockReset();
    mockRegenerateFederationInviteCode.mockReset();
    mockGetEmailSettings.mockResolvedValue({ publicBaseUrl: "https://models.example.com" });
    Object.assign(navigator, {
      clipboard: { writeText: vi.fn().mockResolvedValue(undefined) },
    });
  });

  it("shows a masked invite code and copies the full value", async () => {
    // Arrange
    mockGetSiteSettings.mockResolvedValue({
      enableFederation: true,
      instanceName: "Node",
      federationInviteCode: "abcd1234wxyz9876",
    });

    // Act
    render(<FederationInstanceSection />);
    await waitFor(() => {
      expect(screen.getByLabelText("Federation invite code")).toBeInTheDocument();
    });
    fireEvent.click(screen.getByLabelText("Copy invite code"));

    // Assert
    const inviteInput = screen.getByLabelText("Federation invite code");
    expect(inviteInput).toHaveValue("abcd••••••••9876");
    expect(navigator.clipboard.writeText).toHaveBeenCalledWith("abcd1234wxyz9876");
  });
});