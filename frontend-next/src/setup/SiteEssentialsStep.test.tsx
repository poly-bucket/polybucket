import { describe, it, expect, vi, beforeEach } from "vitest";
import userEvent from "@testing-library/user-event";
import { render, screen, waitFor } from "@/test/test-utils";
import SiteEssentialsStep from "./SiteEssentialsStep";

const mockUpdate = vi.fn();

vi.mock("@/lib/api/clientFactory", () => ({
  ApiClientFactory: {
    getApiClient: () => ({
      updateSiteSettings_UpdateSiteSettings: (...args: unknown[]) => mockUpdate(...args),
    }),
  },
}));

describe("SiteEssentialsStep", () => {
  beforeEach(() => {
    mockUpdate.mockReset().mockResolvedValue({ success: true });
  });

  it("does not save a blank site name", async () => {
    // Arrange
    const onComplete = vi.fn();
    const user = userEvent.setup();
    render(<SiteEssentialsStep onComplete={onComplete} onBack={vi.fn()} data={{}} />);

    // Act
    await user.clear(screen.getByLabelText(/Site Name/));
    await user.click(screen.getByRole("button", { name: "Save & Continue" }));

    // Assert
    expect(screen.getByText("Site name is required")).toBeInTheDocument();
    expect(mockUpdate).not.toHaveBeenCalled();
    expect(onComplete).not.toHaveBeenCalled();
  });

  it("saves a site name and contact email once", async () => {
    // Arrange
    const onComplete = vi.fn();
    const user = userEvent.setup();
    render(<SiteEssentialsStep onComplete={onComplete} onBack={vi.fn()} data={{}} />);
    await user.clear(screen.getByLabelText(/Site Name/));
    await user.type(screen.getByLabelText(/Site Name/), "Bench");
    await user.type(screen.getByLabelText(/Contact Email/), "admin@example.com");

    // Act
    await user.click(screen.getByRole("button", { name: "Save & Continue" }));

    // Assert
    await waitFor(() => expect(mockUpdate).toHaveBeenCalledTimes(1));
    const command = mockUpdate.mock.calls[0][0] as {
      siteName?: string;
      contactEmail?: string;
    };
    expect(command.siteName).toBe("Bench");
    expect(command.contactEmail).toBe("admin@example.com");
    expect(onComplete).toHaveBeenCalledWith(
      expect.objectContaining({
        siteName: "Bench",
        contactEmail: "admin@example.com",
      })
    );
  });
});
