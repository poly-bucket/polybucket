import { describe, it, expect, vi, beforeEach } from "vitest";
import userEvent, { type UserEvent } from "@testing-library/user-event";
import { render, screen, waitFor } from "@/test/test-utils";
import { toast } from "sonner";
import type { AuthUser } from "@/lib/auth/authSession";
import { defaultModelMetadataRules } from "@/lib/models/model-metadata";
import ModelUploadView from "./model-upload-view";

const mockPush = vi.fn();
const mockReplace = vi.fn();
const mockUploadModel = vi.fn();
const mockLinkModelCategories = vi.fn();
const mockGetModelUploadConfig = vi.fn();
const mockFetchSiteAccessPolicy = vi.fn();

vi.mock("next/navigation", () => ({
  useRouter: () => ({ push: mockPush, replace: mockReplace }),
  usePathname: () => "/models/upload",
}));

vi.mock("sonner", () => ({
  toast: { error: vi.fn(), success: vi.fn(), warning: vi.fn() },
}));

vi.mock("@/components/model-viewer/model-viewer", () => ({
  default: () => null,
}));

vi.mock("@/components/viewers/markdown-viewer", () => ({
  default: () => null,
}));

vi.mock("@/components/viewers/pdf-viewer", () => ({
  default: () => null,
}));

vi.mock("./thumbnail-generator", () => ({
  default: () => null,
}));

vi.mock("@/lib/services/modelsService", async (importOriginal) => {
  const actual = await importOriginal<typeof import("@/lib/services/modelsService")>();
  return {
    ...actual,
    uploadModel: (...args: unknown[]) => mockUploadModel(...args),
    linkModelCategories: (...args: unknown[]) => mockLinkModelCategories(...args),
  };
});

vi.mock("@/lib/services/fileTypeSettingsService", async (importOriginal) => {
  const actual = await importOriginal<typeof import("@/lib/services/fileTypeSettingsService")>();
  return {
    ...actual,
    getModelUploadConfig: () => mockGetModelUploadConfig(),
  };
});

vi.mock("@/lib/bff/fetchSiteAccessPolicy", async (importOriginal) => {
  const actual = await importOriginal<typeof import("@/lib/bff/fetchSiteAccessPolicy")>();
  return {
    ...actual,
    fetchSiteAccessPolicy: () => mockFetchSiteAccessPolicy(),
  };
});

vi.mock("@/lib/services/userSettingsService", async (importOriginal) => {
  const actual = await importOriginal<typeof import("@/lib/services/userSettingsService")>();
  return {
    ...actual,
    getUserSettings: () => Promise.resolve(actual.getDefaultSettings()),
  };
});

const signedInUser: AuthUser = {
  id: "user-1",
  email: "maker@example.com",
  username: "maker",
  accessToken: "access-token",
  isEmailVerified: true,
};

function deferred<T>() {
  let resolve: (value: T) => void = () => {};
  let reject: (reason?: unknown) => void = () => {};
  const promise = new Promise<T>((res, rej) => {
    resolve = res;
    reject = rej;
  });
  return { promise, resolve, reject };
}

async function reachReviewStep(user: UserEvent) {
  render(<ModelUploadView />, { mockAuth: { user: signedInUser } });

  await screen.findByRole("button", { name: "Choose files" });
  const fileInput = document.querySelector('input[type="file"]');
  if (!(fileInput instanceof HTMLInputElement)) {
    throw new Error("File input missing");
  }

  await user.upload(fileInput, new File(["solid"], "cool-part.stl", { type: "model/stl" }));

  const title = screen.getByLabelText("Title");
  if (title instanceof HTMLInputElement && title.value.trim().length === 0) {
    await user.type(title, "Cool part");
  }
  await user.type(screen.getByLabelText("Description"), "A printed cube");

  const review = screen.getByRole("button", { name: "Review upload" });
  await waitFor(() => expect(review).toBeEnabled());
  await user.click(review);

  await waitFor(() => expect(screen.getByRole("button", { name: "Upload model" })).toBeEnabled());
}

describe("ModelUploadView submit", () => {
  beforeEach(() => {
    mockPush.mockReset();
    mockReplace.mockReset();
    mockUploadModel.mockReset();
    mockLinkModelCategories.mockReset();
    mockGetModelUploadConfig.mockReset();
    mockFetchSiteAccessPolicy.mockReset();
    window.localStorage.clear();
    window.scrollTo = vi.fn();
    vi.stubGlobal("fetch", vi.fn().mockRejectedValue(new Error("offline")));

    mockGetModelUploadConfig.mockResolvedValue({
      fileTypes: [
        {
          fileExtension: ".stl",
          displayName: "STL",
          mimeType: "model/stl",
          maxFileSizeBytes: 100 * 1024 * 1024,
          maxPerUpload: null,
          category: "3D",
          priority: 1,
          enabled: true,
        },
      ],
      maxFilesPerUpload: 5,
      siteMaxFileSizeBytes: 100 * 1024 * 1024,
    });
    mockFetchSiteAccessPolicy.mockResolvedValue({
      siteName: "PolyBucket",
      allowPublicBrowsing: true,
      requireLoginForUpload: true,
      allowAnonymousModelUpload: false,
      allowAnonymousModelDownload: false,
      modelDownloadsEnabled: true,
      modelVersioningEnabled: true,
      modelSharingEnabled: true,
      modelReportingEnabled: true,
      modelCommentsAccess: "Full",
      modelCollectionsAccess: "Full",
      defaultModelPrivacy: "Public",
      modelMetadataRules: defaultModelMetadataRules,
    });
    mockLinkModelCategories.mockResolvedValue({ failed: 0, skipped: 0 });
  });

  it("starts one create and disables the upload controls while the request is in flight", async () => {
    // Arrange
    const pending = deferred<{ id: string; name: string }>();
    mockUploadModel.mockReturnValue(pending.promise);
    const user = userEvent.setup({ delay: null });
    await reachReviewStep(user);

    // Act
    await user.click(screen.getByRole("button", { name: "Upload model" }));

    // Assert
    expect(mockUploadModel).toHaveBeenCalledTimes(1);
    expect(screen.getByRole("button", { name: "Uploading…" })).toBeDisabled();
    expect(screen.getByRole("button", { name: "Cancel" })).toBeDisabled();
    expect(screen.getByRole("button", { name: "Back to edit" })).toBeDisabled();
  });

  it("ignores a second click while the create request is in flight", async () => {
    // Arrange
    const pending = deferred<{ id: string; name: string }>();
    mockUploadModel.mockReturnValue(pending.promise);
    const user = userEvent.setup({ delay: null });
    await reachReviewStep(user);

    // Act
    await user.click(screen.getByRole("button", { name: "Upload model" }));
    await user.click(screen.getByRole("button", { name: "Uploading…" }));

    // Assert
    expect(mockUploadModel).toHaveBeenCalledTimes(1);
  });

  it("re-enables Upload model after a failure so the user can submit once more", async () => {
    // Arrange
    mockUploadModel
      .mockRejectedValueOnce(new Error("Upload failed"))
      .mockResolvedValueOnce({ id: "model-2", name: "Cool part" });
    const user = userEvent.setup({ delay: null });
    await reachReviewStep(user);

    // Act
    await user.click(screen.getByRole("button", { name: "Upload model" }));
    await waitFor(() =>
      expect(screen.getByRole("button", { name: "Upload model" })).toBeEnabled()
    );

    // Assert
    expect(mockUploadModel).toHaveBeenCalledTimes(1);
    expect(mockPush).not.toHaveBeenCalled();

    // Act
    await user.click(screen.getByRole("button", { name: "Upload model" }));

    // Assert
    await waitFor(() => expect(mockUploadModel).toHaveBeenCalledTimes(2));
    await waitFor(() => expect(mockPush).toHaveBeenCalledTimes(1));
    expect(mockPush).toHaveBeenCalledWith("/models/model-2");
  });

  it("navigates to the new model once after a successful upload", async () => {
    // Arrange
    mockUploadModel.mockResolvedValue({ id: "model-42", name: "Cool part" });
    const user = userEvent.setup({ delay: null });
    await reachReviewStep(user);

    // Act
    await user.click(screen.getByRole("button", { name: "Upload model" }));

    // Assert
    await waitFor(() => expect(mockPush).toHaveBeenCalledTimes(1));
    expect(mockPush).toHaveBeenCalledWith("/models/model-42");
    expect(mockUploadModel).toHaveBeenCalledTimes(1);
  });

  it("shows the site cap message and queues only the admitted files", async () => {
    // Arrange
    mockGetModelUploadConfig.mockResolvedValue({
      fileTypes: [
        {
          fileExtension: ".stl",
          displayName: "STL",
          mimeType: "model/stl",
          maxFileSizeBytes: 100 * 1024 * 1024,
          maxPerUpload: null,
          category: "3D",
          priority: 1,
          enabled: true,
        },
      ],
      maxFilesPerUpload: 2,
      siteMaxFileSizeBytes: 100 * 1024 * 1024,
    });
    vi.mocked(toast.warning).mockClear();
    const user = userEvent.setup({ delay: null });
    render(<ModelUploadView />, { mockAuth: { user: signedInUser } });
    await screen.findByRole("button", { name: "Choose files" });
    const fileInput = document.querySelector('input[type="file"]');
    if (!(fileInput instanceof HTMLInputElement)) {
      throw new Error("File input missing");
    }

    // Act
    await user.upload(fileInput, [
      new File(["a"], "alpha.stl", { type: "model/stl" }),
      new File(["b"], "beta.stl", { type: "model/stl" }),
      new File(["c"], "gamma.stl", { type: "model/stl" }),
    ]);

    // Assert
    await waitFor(() => expect(toast.warning).toHaveBeenCalled());
    expect(toast.warning).toHaveBeenCalledWith(
      expect.stringContaining("Maximum of 2 files allowed.")
    );
    expect(toast.warning).toHaveBeenCalledWith(
      expect.stringContaining("1 file(s) were not added.")
    );
    expect(screen.getByRole("button", { name: "Remove alpha.stl" })).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Remove beta.stl" })).toBeInTheDocument();
    expect(screen.queryByRole("button", { name: "Remove gamma.stl" })).not.toBeInTheDocument();
  });
});
