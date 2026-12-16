import { describe, it, expect, vi, beforeEach } from "vitest";
import userEvent from "@testing-library/user-event";
import { fireEvent, render, screen } from "@/test/test-utils";
import { FileTypesSection } from "./file-types-section";

const mockGetFileSettings = vi.fn();
const mockUpdateFileSettings = vi.fn();
const mockBulkUpdateFileSettings = vi.fn();
const mockGetFileConfig = vi.fn();

vi.mock("sonner", () => ({
  toast: { success: vi.fn(), error: vi.fn() },
}));

vi.mock("@/lib/api/clientFactory", () => ({
  ApiClientFactory: {
    getApiClient: () => ({
      getFileConfig_GetFileConfig: (...args: unknown[]) => mockGetFileConfig(...args),
    }),
  },
}));

vi.mock("@/lib/services/adminService", () => ({
  getFileSettings: (...args: unknown[]) => mockGetFileSettings(...args),
  updateFileSettings: (...args: unknown[]) => mockUpdateFileSettings(...args),
  bulkUpdateFileSettings: (...args: unknown[]) => mockBulkUpdateFileSettings(...args),
  setFileTypeUploadLimits: vi.fn(),
  syncAllowedFileTypes: vi.fn(),
}));

const stlRow = {
  id: "type-stl",
  fileExtension: ".stl",
  displayName: "Stereolithography",
  enabled: true,
  maxFileSizeBytes: undefined,
  category: "3D",
  isDefault: false,
  priority: 0,
  requiresPreview: false,
  isCompressible: true,
  mimeType: "model/stl",
  description: "Mesh",
};

describe("FileTypesSection", () => {
  beforeEach(() => {
    mockGetFileSettings.mockReset();
    mockUpdateFileSettings.mockReset();
    mockBulkUpdateFileSettings.mockReset();
    mockGetFileConfig.mockReset();
    mockGetFileConfig.mockResolvedValue({});
    mockUpdateFileSettings.mockResolvedValue({});
    mockGetFileSettings.mockResolvedValue({
      success: true,
      fileTypes: [stlRow],
      totalCount: 1,
      totalPages: 1,
      categories: ["3D"],
    });
  });

  it("saves a max size in bytes for the edited extension", async () => {
    // Arrange
    const user = userEvent.setup();
    render(<FileTypesSection />);
    await user.click(await screen.findByRole("button", { name: "Edit .stl" }));
    const size = screen.getByLabelText("Max file size (MB)");

    // Act
    await user.type(size, "2");
    await user.click(screen.getByRole("button", { name: "Save", exact: true }));

    // Assert
    expect(mockUpdateFileSettings).toHaveBeenCalledWith(
      expect.objectContaining({
        id: "type-stl",
        fileExtension: ".stl",
        maxFileSizeBytes: 2 * 1024 * 1024,
      })
    );
  });

  it("does not save a non-numeric max size", async () => {
    // Arrange
    const user = userEvent.setup();
    render(<FileTypesSection />);
    await user.click(await screen.findByRole("button", { name: "Edit .stl" }));
    const size = screen.getByLabelText("Max file size (MB)");

    // Act
    fireEvent.change(size, { target: { value: "abc" } });

    // Assert
    expect(screen.getByText("Enter a max size greater than 0 MB.")).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Save", exact: true })).toBeDisabled();
    expect(mockUpdateFileSettings).not.toHaveBeenCalled();
  });

  it("disables the last enabled type in its category", async () => {
    // Arrange
    const user = userEvent.setup();
    render(<FileTypesSection />);
    await screen.findByRole("switch", { name: "Enable .stl" });

    // Act
    await user.click(screen.getByRole("switch", { name: "Enable .stl" }));
    await user.click(await screen.findByRole("button", { name: "Disable anyway" }));

    // Assert
    expect(mockUpdateFileSettings).toHaveBeenCalledTimes(1);
    expect(mockUpdateFileSettings).toHaveBeenCalledWith(
      expect.objectContaining({
        id: "type-stl",
        fileExtension: ".stl",
        enabled: false,
      })
    );
    expect(mockBulkUpdateFileSettings).not.toHaveBeenCalled();
  });
});
