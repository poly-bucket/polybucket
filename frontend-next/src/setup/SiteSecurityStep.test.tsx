import { describe, it, expect, vi } from "vitest";
import userEvent from "@testing-library/user-event";
import { render, screen } from "@/test/test-utils";
import SiteSecurityStep from "./SiteSecurityStep";

const mockGetClient = vi.fn();

vi.mock("@/lib/api/clientFactory", () => ({
  ApiClientFactory: {
    getApiClient: () => mockGetClient(),
  },
}));

describe("SiteSecurityStep", () => {
  it("continues with the security fields and does not call the API", async () => {
    // Arrange
    const onComplete = vi.fn();
    const user = userEvent.setup();
    render(<SiteSecurityStep onComplete={onComplete} onBack={vi.fn()} data={{}} />);

    // Act
    await user.click(screen.getByRole("button", { name: "Continue" }));

    // Assert
    expect(onComplete).toHaveBeenCalledWith({
      maxFailedLoginAttempts: 5,
      lockoutDurationMinutes: 15,
      requireStrongPasswords: true,
      passwordMinLength: 8,
      requireLoginForUpload: false,
      requireEmailVerification: false,
      requireModeration: true,
      autoApproveModels: false,
    });
    expect(mockGetClient).not.toHaveBeenCalled();
  });
});
