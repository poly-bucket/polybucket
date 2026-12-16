import { describe, it, expect, vi, beforeEach } from "vitest";
import { render, screen, waitFor } from "@/test/test-utils";
import type { Model } from "@/lib/api/client";
import type { AuthUser } from "@/lib/auth/authSession";
import type { SiteAccessPolicy } from "@/lib/bff/fetchSiteAccessPolicy";
import { defaultModelMetadataRules } from "@/lib/models/model-metadata";
import { DEFAULT_SITE_NAME } from "@/lib/site/defaultSiteName";
import { modelViewSessionKey } from "@/lib/services/modelViewsService";
import { buildCarouselItems, ModelDetailsPage } from "./model-details-page";

describe("buildCarouselItems", () => {
  it("does not add a non-image (STL) thumbnail as an image item", () => {
    const model = {
      id: "m1",
      thumbnailUrl:
        "http://localhost:9000/bucket/models/m1/part.stl?X-Amz-Signature=abc",
      files: [],
    } as unknown as Model;

    const items = buildCarouselItems(model);

    expect(items.find((i) => i.id === "thumbnail")).toBeUndefined();
  });

  it("adds an image thumbnail as the first image item", () => {
    const model = {
      id: "m1",
      thumbnailUrl:
        "http://localhost:9000/bucket/models/m1/preview.png?X-Amz-Signature=abc",
      files: [],
    } as unknown as Model;

    const items = buildCarouselItems(model);

    const thumb = items.find((i) => i.id === "thumbnail");
    expect(thumb).toBeDefined();
    expect(thumb?.type).toBe("image");
  });

  it("uses leaf file names in image stream URLs", () => {
    const model = {
      id: "m1",
      thumbnailUrl: undefined,
      files: [
        {
          id: "f1",
          name: "images/switch_shelf.png",
          mimeType: "image/png",
        },
      ],
    } as unknown as Model;

    const items = buildCarouselItems(model);
    const image = items.find((i) => i.id === "f1");

    expect(image?.type).toBe("image");
    expect(image?.url).toContain("/switch_shelf.png");
    expect(image?.url).not.toContain("images%2F");
  });

  it("adds 3D files as 3d items", () => {
    const model = {
      id: "m1",
      thumbnailUrl: undefined,
      files: [
        { id: "f1", name: "part.stl", mimeType: "application/octet-stream" },
      ],
    } as unknown as Model;

    const items = buildCarouselItems(model);

    const threeD = items.find((i) => i.id === "f1");
    expect(threeD).toBeDefined();
    expect(threeD?.type).toBe("3d");
    expect(threeD?.fileName).toBe("part.stl");
  });
});

const mockFetchModel = vi.fn();
const mockFetchPolicy = vi.fn();
const mockRecordView = vi.fn();

vi.mock("next/navigation", () => ({
  useParams: () => ({ id: "model-1" }),
  useRouter: () => ({ push: vi.fn() }),
}));

vi.mock("sonner", () => ({
  toast: { error: vi.fn(), success: vi.fn() },
}));

vi.mock("@/lib/api/clientFactory", () => ({
  ApiClientFactory: {
    getApiClient: () => ({
      downloadModel_DownloadModel: vi.fn(),
      deleteModel_DeleteModel: vi.fn(),
      streamModelFile_StreamModelFile: vi.fn(),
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
  ModelComments: ({ canWrite }: { canWrite?: boolean }) => (
    <div data-testid="comments" data-can-write={String(canWrite ?? true)} />
  ),
}));

vi.mock("../edit-model/edit-model-sheet", () => ({
  EditModelSheet: () => null,
}));

const visitor: AuthUser = {
  id: "user-1",
  email: "maker@example.com",
  username: "visitor",
  isEmailVerified: true,
};

const owner: AuthUser = {
  ...visitor,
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
    modelCommentsAccess: "Full",
    modelCollectionsAccess: "Full",
    defaultModelPrivacy: "Public",
    modelMetadataRules: defaultModelMetadataRules,
    ...overrides,
  };
}

function loadedModel(overrides: Record<string, unknown> = {}) {
  return {
    model: {
      id: "model-1",
      name: "Bench Hook",
      downloads: 0,
      likes: 0,
      dislikes: 0,
      authorId: "author-1",
      author: { id: "author-1", username: "maker" },
      files: [],
      isFederated: false,
      ...overrides,
    },
  };
}

function pending<T>() {
  return new Promise<T>(() => {});
}

describe("ModelDetailsPage", () => {
  beforeEach(() => {
    mockFetchModel.mockReset();
    mockFetchPolicy.mockReset().mockResolvedValue(policy());
    mockRecordView.mockReset().mockResolvedValue({ views: 1, counted: false });
    sessionStorage.clear();
  });

  it("shows the page skeleton while the model is loading", () => {
    // Arrange
    mockFetchModel.mockReturnValue(pending());
    mockFetchPolicy.mockReturnValue(pending());

    // Act
    render(<ModelDetailsPage />, { mockAuth: { user: null } });

    // Assert
    expect(screen.getByTestId("model-details-page-skeleton")).toBeInTheDocument();
    expect(screen.queryByText("Bench Hook")).not.toBeInTheDocument();
    expect(screen.queryByRole("heading", { name: "Model Not Found" })).not.toBeInTheDocument();
  });

  it("shows the not-found copy and does not mount comments when the model has no name", async () => {
    // Arrange
    mockFetchModel.mockResolvedValue({ model: { id: "model-1" } });

    // Act
    render(<ModelDetailsPage />, { mockAuth: { user: visitor } });

    // Assert
    expect(await screen.findByRole("heading", { name: "Model Not Found" })).toBeInTheDocument();
    expect(
      screen.getByText("Model not found or invalid response structure")
    ).toBeInTheDocument();
    expect(screen.queryByTestId("comments")).not.toBeInTheDocument();
  });

  it("shows the error state and hides download actions when the model request fails", async () => {
    // Arrange
    mockFetchModel.mockRejectedValue(new Error("Network down"));

    // Act
    render(<ModelDetailsPage />, { mockAuth: { user: visitor } });

    // Assert
    expect(await screen.findByRole("heading", { name: "Model Not Found" })).toBeInTheDocument();
    expect(screen.getByText("Network down")).toBeInTheDocument();
    expect(screen.queryByRole("button", { name: /^Download/ })).not.toBeInTheDocument();
  });

  it("records one view for the model id", async () => {
    // Arrange
    mockFetchModel.mockResolvedValue(loadedModel());

    // Act
    render(<ModelDetailsPage />, { mockAuth: { user: visitor } });

    // Assert
    await waitFor(() => expect(mockRecordView).toHaveBeenCalledTimes(1));
    expect(mockRecordView).toHaveBeenCalledWith("model-1");
  });

  it("does not record a view when the session key is already set", async () => {
    // Arrange
    sessionStorage.setItem(modelViewSessionKey("model-1"), "1");
    mockFetchModel.mockResolvedValue(loadedModel());

    // Act
    render(<ModelDetailsPage />, { mockAuth: { user: visitor } });
    await screen.findAllByText("Bench Hook");

    // Assert
    expect(mockRecordView).not.toHaveBeenCalled();
  });

  it("does not mount comments for a federated model", async () => {
    // Arrange
    mockFetchModel.mockResolvedValue(loadedModel({ isFederated: true }));
    mockFetchPolicy.mockResolvedValue(policy({ modelCommentsAccess: "Full" }));

    // Act
    render(<ModelDetailsPage />, { mockAuth: { user: visitor } });
    await screen.findAllByText("Bench Hook");
    await waitFor(() => expect(mockFetchPolicy).toHaveBeenCalled());

    // Assert
    expect(screen.queryByTestId("comments")).not.toBeInTheDocument();
  });

  it("does not mount comments when the site hides the comments section", async () => {
    // Arrange
    mockFetchModel.mockResolvedValue(loadedModel());
    mockFetchPolicy.mockResolvedValue(policy({ modelCommentsAccess: "Hidden" }));

    // Act
    render(<ModelDetailsPage />, { mockAuth: { user: visitor } });
    await screen.findAllByText("Bench Hook");

    // Assert
    await waitFor(() => expect(screen.queryByTestId("comments")).not.toBeInTheDocument());
  });

  it("mounts comments as read-only when the visitor cannot write", async () => {
    // Arrange
    mockFetchModel.mockResolvedValue(loadedModel());
    mockFetchPolicy.mockResolvedValue(policy({ modelCommentsAccess: "ReadOnly" }));

    // Act
    render(<ModelDetailsPage />, { mockAuth: { user: visitor } });
    await screen.findAllByText("Bench Hook");

    // Assert
    await waitFor(() => expect(mockFetchPolicy).toHaveBeenCalled());
    expect(screen.getByTestId("comments")).toHaveAttribute("data-can-write", "false");
  });

  it("disables reactions for the owner", async () => {
    // Arrange
    mockFetchModel.mockResolvedValue(loadedModel());

    // Act
    render(<ModelDetailsPage />, { mockAuth: { user: owner } });

    // Assert
    expect(await screen.findByRole("button", { name: "Like (0)" })).toBeDisabled();
    expect(screen.getByRole("button", { name: "Dislike (0)" })).toBeDisabled();
  });
});
