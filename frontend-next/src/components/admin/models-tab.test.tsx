import { describe, it, expect, vi, beforeAll, beforeEach } from "vitest";
import userEvent from "@testing-library/user-event";
import { render, screen, within } from "@/test/test-utils";
import { ModelsTab } from "./models-tab";

const mockGetModelConfigurationSettings = vi.fn();
const mockUpdateModelConfigurationSettings = vi.fn();
const mockGetSiteModelSettings = vi.fn();
const mockGetSiteSettings = vi.fn();
const mockGetFileSettings = vi.fn();

vi.mock("sonner", () => ({
  toast: { success: vi.fn(), error: vi.fn() },
}));

vi.mock("@/lib/services/adminService", () => ({
  getModelConfigurationSettings: (...args: unknown[]) => mockGetModelConfigurationSettings(...args),
  updateModelConfigurationSettings: (...args: unknown[]) =>
    mockUpdateModelConfigurationSettings(...args),
  getSiteModelSettings: (...args: unknown[]) => mockGetSiteModelSettings(...args),
  updateSiteModelSettings: vi.fn(),
  getSiteSettings: (...args: unknown[]) => mockGetSiteSettings(...args),
  getFileSettings: (...args: unknown[]) => mockGetFileSettings(...args),
  updateFileSettings: vi.fn(),
  bulkUpdateFileSettings: vi.fn(),
  setFileTypeUploadLimits: vi.fn(),
  syncAllowedFileTypes: vi.fn(),
  getCategories: vi.fn(),
  createCategory: vi.fn(),
  updateCategory: vi.fn(),
  deleteCategory: vi.fn(),
  deleteCategories: vi.fn(),
  deleteAllCategories: vi.fn(),
  deleteAllCollections: vi.fn(),
  deleteAllFileSettings: vi.fn(),
  deleteAllModels: vi.fn(),
}));

beforeAll(() => {
  Element.prototype.hasPointerCapture = () => false;
  Element.prototype.setPointerCapture = () => {};
  Element.prototype.releasePointerCapture = () => {};
  Element.prototype.scrollIntoView = () => {};
});

const modelConfig = {
  allowAnonUploads: false,
  allowAnonDownloads: true,
  enableModelVersioning: true,
  enableModelComments: true,
  commentsDisabledMode: "ReadOnly",
  enableModelDownloads: true,
  enableModelLikes: true,
  enableModelCollections: true,
};

describe("ModelsTab", () => {
  beforeEach(() => {
    mockGetModelConfigurationSettings.mockReset();
    mockUpdateModelConfigurationSettings.mockReset();
    mockGetSiteModelSettings.mockReset();
    mockGetSiteSettings.mockReset();
    mockGetFileSettings.mockReset();
    mockGetModelConfigurationSettings.mockResolvedValue({
      success: true,
      settings: modelConfig,
    });
    mockGetSiteModelSettings.mockResolvedValue({
      success: true,
      settings: {
        maxFileSizeBytes: 100 * 1024 * 1024,
        maxFilesPerUpload: 5,
        allowedFileTypes: ".stl",
        enableFileCompression: true,
        autoGeneratePreviews: true,
        defaultModelPrivacy: "Public",
        allowPublicBrowsing: true,
        requireLoginForUpload: true,
      },
    });
    mockGetSiteSettings.mockResolvedValue({ showAdvancedOptions: false });
    mockGetFileSettings.mockResolvedValue({
      success: true,
      fileTypes: [],
      totalCount: 0,
      totalPages: 1,
      derivedAllowedFileTypes: ".stl",
    });
    mockUpdateModelConfigurationSettings.mockResolvedValue(undefined);
  });

  it("saves hidden comments and keeps download access", async () => {
    // Arrange
    const user = userEvent.setup();
    render(<ModelsTab />);
    const config = await screen.findByRole("region", { name: "Model Configuration" });

    // Act
    await user.click(within(config).getByRole("switch", { name: "Enable comments" }));
    await user.click(
      within(config).getByRole("combobox", { name: /When comments are disabled/ })
    );
    await user.click(await screen.findByRole("option", { name: "Hidden" }));
    await user.click(within(config).getByRole("button", { name: "Save changes" }));

    // Assert
    expect(mockUpdateModelConfigurationSettings).toHaveBeenCalledWith(
      expect.objectContaining({
        enableModelComments: false,
        commentsDisabledMode: "Hidden",
        enableModelDownloads: true,
        allowAnonDownloads: true,
      })
    );
  });

  it("shows an error and keeps model configuration dirty when the save fails", async () => {
    // Arrange
    const user = userEvent.setup();
    mockUpdateModelConfigurationSettings.mockRejectedValue(new Error("nope"));
    render(<ModelsTab />);
    const config = await screen.findByRole("region", { name: "Model Configuration" });

    // Act
    await user.click(within(config).getByRole("switch", { name: "Enable comments" }));
    await user.click(within(config).getByRole("button", { name: "Save changes" }));

    // Assert
    expect(await screen.findByText("Failed to save model configuration")).toBeInTheDocument();
    expect(within(config).getByText("Unsaved changes")).toBeInTheDocument();
  });
});
