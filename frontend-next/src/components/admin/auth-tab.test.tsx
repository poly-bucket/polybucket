import { describe, it, expect, vi, beforeEach } from "vitest";
import userEvent from "@testing-library/user-event";
import { render, screen, within } from "@/test/test-utils";
import { toast } from "sonner";
import { LoginMethod } from "@/lib/api/client";
import { AuthTab } from "./auth-tab";

const mockGetAuthenticationSettings = vi.fn();
const mockUpdateAuthenticationSettings = vi.fn();
const mockGetOAuthProviders = vi.fn();

vi.mock("sonner", () => ({
  toast: { success: vi.fn(), error: vi.fn() },
}));

vi.mock("@/lib/services/adminService", () => ({
  getAuthenticationSettings: (...args: unknown[]) => mockGetAuthenticationSettings(...args),
  updateAuthenticationSettings: (...args: unknown[]) => mockUpdateAuthenticationSettings(...args),
  getOAuthProviders: (...args: unknown[]) => mockGetOAuthProviders(...args),
}));

const loadedSettings = {
  loginMethod: LoginMethod.Email,
  allowEmailLogin: true,
  allowUsernameLogin: false,
  requireEmailVerification: true,
  maxFailedLoginAttempts: 5,
  lockoutDurationMinutes: 15,
  requireStrongPasswords: true,
  passwordMinLength: 12,
};

describe("AuthTab", () => {
  beforeEach(() => {
    mockGetAuthenticationSettings.mockReset();
    mockUpdateAuthenticationSettings.mockReset();
    mockGetOAuthProviders.mockReset();
    vi.mocked(toast.success).mockReset();
    vi.mocked(toast.error).mockReset();
    mockGetAuthenticationSettings.mockResolvedValue(loadedSettings);
    mockGetOAuthProviders.mockResolvedValue([]);
    mockUpdateAuthenticationSettings.mockResolvedValue(undefined);
  });

  it("saves a password policy change and keeps the other settings", async () => {
    // Arrange
    const user = userEvent.setup();
    render(<AuthTab />);
    const policy = await screen.findByRole("region", { name: "Password Policy" });

    // Act
    await user.click(within(policy).getByRole("switch", { name: "Require strong passwords" }));
    await user.click(within(policy).getByRole("button", { name: "Save changes" }));

    // Assert
    expect(mockUpdateAuthenticationSettings).toHaveBeenCalledWith(
      expect.objectContaining({
        requireStrongPasswords: false,
        passwordMinLength: 12,
        maxFailedLoginAttempts: 5,
        lockoutDurationMinutes: 15,
        loginMethod: LoginMethod.Email,
        allowEmailLogin: true,
        allowUsernameLogin: false,
      })
    );
  });

  it("shows the empty OAuth state when no providers are installed", async () => {
    // Arrange
    mockGetOAuthProviders.mockResolvedValue([]);

    // Act
    render(<AuthTab />);

    // Assert
    expect(await screen.findByText("No OAuth providers installed")).toBeInTheDocument();
  });

  it("shows an OAuth provider name when the plugin name is missing", async () => {
    // Arrange
    mockGetOAuthProviders.mockResolvedValue([
      {
        providerName: "GitHub",
        isEnabled: true,
        clientId: "",
      },
    ]);

    // Act
    render(<AuthTab />);

    // Assert
    expect(await screen.findByText("GitHub")).toBeInTheDocument();
    expect(screen.getByText("OAuth provider")).toBeInTheDocument();
  });

  it("keeps the password form dirty when the save fails", async () => {
    // Arrange
    const user = userEvent.setup();
    mockUpdateAuthenticationSettings.mockRejectedValue(new Error("Could not save authentication"));
    render(<AuthTab />);
    const policy = await screen.findByRole("region", { name: "Password Policy" });

    // Act
    await user.click(within(policy).getByRole("switch", { name: "Require strong passwords" }));
    await user.click(within(policy).getByRole("button", { name: "Save changes" }));

    // Assert
    expect(toast.error).toHaveBeenCalledWith("Could not save authentication");
    expect(within(policy).getByText("Unsaved changes")).toBeInTheDocument();
    expect(within(policy).getByRole("switch", { name: "Require strong passwords" })).not.toBeChecked();
  });
});
