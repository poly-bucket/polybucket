import { describe, it, expect, vi, beforeEach } from "vitest";
import userEvent from "@testing-library/user-event";
import { render, screen, waitFor } from "@/test/test-utils";
import type { AuthUser } from "@/lib/auth/authSession";
import AdminAccountSetupStep from "./AdminAccountSetupStep";

const mockSkip = vi.fn();

vi.mock("sonner", () => ({
  toast: { success: vi.fn(), error: vi.fn() },
}));

vi.mock("@/lib/services/userSettingsService", async (importOriginal) => {
  const actual = await importOriginal<typeof import("@/lib/services/userSettingsService")>();
  return {
    ...actual,
    getUserSettings: () => Promise.resolve(actual.getDefaultSettings()),
  };
});

vi.mock("@/lib/api/clientFactory", () => ({
  ApiClientFactory: {
    getApiClient: () => ({
      skipPasswordChange_SkipPasswordChange: () => mockSkip(),
    }),
  },
}));

const admin: AuthUser = {
  id: "admin-1",
  email: "admin@example.com",
  username: "admin",
  roles: ["Admin"],
};

describe("AdminAccountSetupStep", () => {
  beforeEach(() => {
    mockSkip.mockReset().mockResolvedValue({ success: true });
  });

  it("skips the password change once", async () => {
    // Arrange
    const onComplete = vi.fn();
    const user = userEvent.setup();
    render(
      <AdminAccountSetupStep onComplete={onComplete} onBack={vi.fn()} isFirstStep />,
      { mockAuth: { user: admin } }
    );

    // Act
    await user.click(screen.getByRole("button", { name: "Skip" }));

    // Assert
    await waitFor(() => expect(mockSkip).toHaveBeenCalledTimes(1));
    expect(onComplete).toHaveBeenCalledWith({ passwordSkipped: true });
  });
});
