import { describe, it, expect, vi, beforeEach } from "vitest";
import userEvent from "@testing-library/user-event";
import { render, screen, waitFor, within } from "@/test/test-utils";
import type { AuthUser } from "@/lib/auth/authSession";
import { PrivacySettings } from "@/lib/api/client";
import type { FileResponse } from "@/lib/api/client";
import type { SiteAccessPolicy } from "@/lib/bff/fetchSiteAccessPolicy";
import { defaultModelMetadataRules } from "@/lib/models/model-metadata";
import { DEFAULT_SITE_NAME } from "@/lib/site/defaultSiteName";
import { ModelDetailsPage } from "./model-details-page";

const mockPush = vi.fn();
const mockFetchModel = vi.fn();
const mockFetchPolicy = vi.fn();
const mockDownload = vi.fn();
const mockDelete = vi.fn();
const mockStream = vi.fn();
const mockRecordView = vi.fn();
const mockToastError = vi.fn();
const mockToastSuccess = vi.fn();

vi.mock("next/navigation", () => ({
  useParams: () => ({ id: "model-1" }),
  useRouter: () => ({ push: mockPush }),
}));

vi.mock("sonner", () => ({
  toast: {
    error: (message: string) => mockToastError(message),
    success: (message: string) => mockToastSuccess(message),
  },
}));

vi.mock("@/lib/api/clientFactory", () => ({
  ApiClientFactory: {
    getApiClient: () => ({
      downloadModel_DownloadModel: (...args: unknown[]) => mockDownload(...args),
      deleteModel_DeleteModel: (...args: unknown[]) => mockDelete(...args),
      streamModelFile_StreamModelFile: (...args: unknown[]) => mockStream(...args),
    }),
  },
}));

vi.mock("@/lib/services/modelsService", () => ({
  fetchModelById: (...args: unknown[]) => mockFetchModel(...args),
}));

vi.mock("@/lib/bff/fetchSiteAccessPolicy", () => ({
  fetchSiteAccessPolicy: (...args: unknown[]) => mockFetchPolicy(...args),
}));

vi.mock("@/lib/services/modelViewsService", async (importOriginal) => {
  const actual = await importOriginal<typeof import("@/lib/services/modelViewsService")>();
  return {
    ...actual,
    recordModelView: (...args: unknown[]) => mockRecordView(...args),
  };
});

vi.mock("@/lib/services/modelModerationService", () => ({
  getModelModerationStatus: () => Promise.resolve(null),
}));

vi.mock("@/lib/services/userSettingsService", async (importOriginal) => {
  const actual = await importOriginal<typeof import("@/lib/services/userSettingsService")>();
  return {
    ...actual,
    getUserSettings: () => Promise.resolve(actual.getDefaultSettings()),
  };
});

vi.mock("@/lib/plugins", async (importOriginal) => {
  const actual = await importOriginal<typeof import("@/lib/plugins")>();
  return {
    ...actual,
    useModelDetailTabs: () => [],
    useModelSidebarCards: () => [],
  };
});

vi.mock("./model-details-carousel", () => ({
  ModelDetailsCarousel: () => <div data-testid="carousel" />,
}));

vi.mock("./model-comments", () => ({
  ModelComments: () => null,
}));

vi.mock("../edit-model/edit-model-sheet", () => ({
  EditModelSheet: () => null,
}));

const signedInUser: AuthUser = {
  id: "user-1",
  email: "maker@example.com",
  username: "visitor",
  accessToken: "access-token",
  isEmailVerified: true,
};

const ownerUser: AuthUser = {
  ...signedInUser,
  id: "author-1",
  username: "maker",
};

function policy(overrides: Partial<SiteAccessPolicy> = {}): SiteAccessPolicy {
  return {
    siteName: DEFAULT_SITE_NAME,
    allowPublicBrowsing: true,
    requireLoginForUpload: true,
    allowAnonymousModelUpload: false,
    allowAnonymousModelDownload: true,
    modelDownloadsEnabled: true,
    modelVersioningEnabled: true,
    modelSharingEnabled: true,
    modelReportingEnabled: true,
    modelCommentsAccess: "Hidden",
    modelCollectionsAccess: "Full",
    defaultModelPrivacy: "Public",
    modelMetadataRules: defaultModelMetadataRules,
    ...overrides,
  };
}

function modelPayload(privacy: PrivacySettings = PrivacySettings.Public) {
  return {
    model: {
      id: "model-1",
      name: "Bench Hook",
      privacy,
      downloads: 0,
      authorId: "author-1",
      author: { id: "author-1", username: "maker" },
      files: [
        { id: "file-1", name: "hook.stl", size: 100 },
        { id: "file-2", name: "plate.stl", size: 200 },
      ],
      isFederated: false,
    },
  };
}

function deferred<T>() {
  let resolve: (value: T) => void = () => {};
  const promise = new Promise<T>((res) => {
    resolve = res;
  });
  return { promise, resolve };
}

describe("ModelDetailsPage download", () => {
  beforeEach(() => {
    mockPush.mockReset();
    mockFetchModel.mockReset().mockResolvedValue(modelPayload());
    mockFetchPolicy.mockReset().mockResolvedValue(policy());
    mockDownload.mockReset();
    mockDelete.mockReset();
    mockStream.mockReset();
    mockRecordView.mockReset().mockResolvedValue({ views: 1, counted: false });
    mockToastError.mockReset();
    mockToastSuccess.mockReset();
    vi.spyOn(URL, "createObjectURL").mockReturnValue("blob:mock");
    vi.spyOn(URL, "revokeObjectURL").mockImplementation(() => {});
    sessionStorage.clear();
  });

  it("downloads the archive once and ignores a second click while the request is in flight", async () => {
    // Arrange
    const pending = deferred<FileResponse>();
    mockDownload.mockReturnValue(pending.promise);
    const user = userEvent.setup();
    render(<ModelDetailsPage />, { mockAuth: { user: signedInUser } });
    const download = await screen.findByRole("button", { name: "Download (0)" });
    await waitFor(() => expect(download).toBeEnabled());

    // Act
    await user.click(download);
    await user.click(download);

    // Assert
    expect(mockDownload).toHaveBeenCalledTimes(1);
    expect(mockDownload).toHaveBeenCalledWith("model-1");
    expect(URL.createObjectURL).not.toHaveBeenCalled();

    pending.resolve({
      data: new Blob(["zip"]),
      status: 200,
      fileName: "bench-hook.zip",
    });
    await waitFor(() => expect(URL.createObjectURL).toHaveBeenCalledTimes(1));
    expect(URL.createObjectURL).toHaveBeenCalledWith(expect.any(Blob));
  });

  it("disables download for an anonymous visitor on a private model", async () => {
    // Arrange
    mockFetchModel.mockResolvedValue(modelPayload(PrivacySettings.Private));

    // Act
    render(<ModelDetailsPage />, { mockAuth: { user: null } });
    const download = await screen.findByRole("button", { name: "Download (0)" });
    await waitFor(() => expect(mockFetchPolicy).toHaveBeenCalled());

    // Assert
    expect(download).toBeDisabled();
    expect(mockDownload).not.toHaveBeenCalled();
    expect(mockStream).not.toHaveBeenCalled();
  });
});

describe("ModelDetailsPage delete", () => {
  beforeEach(() => {
    mockPush.mockReset();
    mockFetchModel.mockReset().mockResolvedValue(modelPayload());
    mockFetchPolicy.mockReset().mockResolvedValue(policy());
    mockDownload.mockReset();
    mockDelete.mockReset();
    mockStream.mockReset();
    mockRecordView.mockReset().mockResolvedValue({ views: 1, counted: false });
    mockToastError.mockReset();
    mockToastSuccess.mockReset();
    sessionStorage.clear();
  });

  async function confirmDelete() {
    const user = userEvent.setup();
    render(<ModelDetailsPage />, { mockAuth: { user: ownerUser } });
    await user.click(await screen.findByRole("button", { name: "Delete Model" }));
    const dialog = await screen.findByRole("dialog", { name: "Delete Model" });
    await user.click(within(dialog).getByRole("button", { name: "Delete Model" }));
    return { user, dialog };
  }

  it("deletes the model once and leaves the detail route", async () => {
    // Arrange
    mockDelete.mockResolvedValue(undefined);

    // Act
    await confirmDelete();

    // Assert
    await waitFor(() => expect(mockDelete).toHaveBeenCalledTimes(1));
    expect(mockDelete).toHaveBeenCalledWith("model-1");
    await waitFor(() => expect(mockPush).toHaveBeenCalledWith("/dashboard"));
    expect(mockToastSuccess).toHaveBeenCalledWith("Model deleted");
  });

  it("keeps the dialog open after a failed delete until the owner confirms again", async () => {
    // Arrange
    mockDelete
      .mockRejectedValueOnce(new Error("storage offline"))
      .mockResolvedValueOnce(undefined);

    // Act
    const { user } = await confirmDelete();

    // Assert
    await waitFor(() =>
      expect(mockToastError).toHaveBeenCalledWith("Delete failed: storage offline")
    );
    expect(mockDelete).toHaveBeenCalledTimes(1);
    expect(mockPush).not.toHaveBeenCalled();
    const dialog = screen.getByRole("dialog", { name: "Delete Model" });
    expect(dialog).toBeInTheDocument();

    // Act
    await user.click(within(dialog).getByRole("button", { name: "Delete Model" }));

    // Assert
    await waitFor(() => expect(mockDelete).toHaveBeenCalledTimes(2));
  });
});
