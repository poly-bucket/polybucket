import { describe, it, expect, vi, beforeEach } from "vitest";
import userEvent from "@testing-library/user-event";
import { render, screen } from "@testing-library/react";
import ContentDefaultsPage from "./page";
import {
  getCollectionDefaults,
  getUploadDefaults,
  setCollectionDefaults,
  setUploadDefaults,
} from "@/lib/services/contentDefaultsService";

vi.mock("@/lib/services/contentDefaultsService", () => ({
  getUploadDefaults: vi.fn(),
  setUploadDefaults: vi.fn(),
  getCollectionDefaults: vi.fn(),
  setCollectionDefaults: vi.fn(),
}));

vi.mock("sonner", () => ({
  toast: {
    success: vi.fn(),
    error: vi.fn(),
  },
}));

describe("ContentDefaultsPage", () => {
  beforeEach(() => {
    window.history.replaceState(null, "", "/settings/content");
    vi.mocked(getUploadDefaults).mockReturnValue({
      privacy: "Public",
      license: "MIT",
      aiGenerated: false,
      workInProgress: false,
      nsfw: false,
      remix: false,
    });
    vi.mocked(getCollectionDefaults).mockReturnValue({ visibility: "Private" });
    vi.mocked(setUploadDefaults).mockClear();
    vi.mocked(setCollectionDefaults).mockClear();
  });

  it("shows the upload defaults tab first with saving disabled", () => {
    // Arrange
    render(<ContentDefaultsPage />);

    // Act
    const saveButton = screen.getByRole("button", { name: /save upload defaults/i });

    // Assert
    expect(screen.getByRole("heading", { name: /model upload defaults/i })).toBeInTheDocument();
    expect(saveButton).toBeDisabled();
  });

  it("saves upload defaults after a change", async () => {
    // Arrange
    const user = userEvent.setup();
    render(<ContentDefaultsPage />);

    // Act
    await user.click(screen.getByRole("radio", { name: /unlisted/i }));
    await user.click(screen.getByRole("button", { name: /save upload defaults/i }));

    // Assert
    expect(setUploadDefaults).toHaveBeenCalledWith(
      expect.objectContaining({ privacy: "Unlisted", license: "MIT" })
    );
  });

  it("opens the collections tab from the tab parameter", () => {
    // Arrange
    window.history.replaceState(null, "", "/settings/content?tab=collections");

    // Act
    render(<ContentDefaultsPage />);

    // Assert
    expect(screen.getByRole("heading", { name: /collection defaults/i })).toBeInTheDocument();
    expect(screen.getByRole("radio", { name: /private/i })).toBeChecked();
  });
});
