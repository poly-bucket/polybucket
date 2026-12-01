import { describe, expect, it, vi, beforeEach } from "vitest";
import { LicenseTypes, PrivacySettings } from "@/lib/api/client";
import { linkModelCategories, uploadModel } from "./modelsService";
import { ApiClientFactory } from "@/lib/api/clientFactory";

vi.mock("@/lib/api/clientFactory", () => ({
  ApiClientFactory: {
    getApiClient: vi.fn(),
  },
}));

describe("linkModelCategories", () => {
  beforeEach(() => {
    vi.clearAllMocks();
  });

  it("maps category names to ids and links them", async () => {
    const addCategory = vi.fn().mockResolvedValue(undefined);
    const getCategories = vi.fn().mockResolvedValue({
      categories: [
        { id: "cat-1", name: "Tools" },
        { id: "cat-2", name: "Art" },
      ],
    });

    vi.mocked(ApiClientFactory.getApiClient).mockReturnValue({
      getCategories_GetCategories: getCategories,
      addCategoryToModel_AddCategoryToModel: addCategory,
    } as unknown as ReturnType<typeof ApiClientFactory.getApiClient>);

    const result = await linkModelCategories("model-1", ["Tools", "Unknown"]);

    expect(getCategories).toHaveBeenCalledWith(1, 100, null);
    expect(addCategory).toHaveBeenCalledTimes(1);
    expect(addCategory).toHaveBeenCalledWith("model-1", "cat-1");
    expect(result.skipped).toBe(1);
    expect(result.failed).toBe(0);
  });
});

describe("uploadModel", () => {
  beforeEach(() => {
    vi.clearAllMocks();
  });

  it("sends the remix URL on the create model request", async () => {
    const createModel = vi.fn().mockResolvedValue({
      model: { id: "model-1", name: "Remix", description: "A remix" },
    });

    vi.mocked(ApiClientFactory.getApiClient).mockReturnValue({
      createModel_CreateModel: createModel,
    } as unknown as ReturnType<typeof ApiClientFactory.getApiClient>);

    const file = { name: "model.stl" } as File;

    const result = await uploadModel({
      modelData: {
        name: "Remix",
        description: "A remix",
        privacy: PrivacySettings.Public,
        license: LicenseTypes.MIT,
        aiGenerated: false,
        workInProgress: false,
        nsfw: false,
        remix: true,
        remixUrl: " https://example.com/model/1 ",
      },
      files: [file],
    });

    expect(createModel).toHaveBeenCalledWith(
      "Remix",
      "A remix",
      [{ data: file, fileName: "model.stl" }],
      null,
      "public",
      LicenseTypes.MIT,
      false,
      false,
      false,
      true,
      "https://example.com/model/1"
    );
    expect(result.id).toBe("model-1");
  });

  it("omits the remix URL when the model is not a remix", async () => {
    const createModel = vi.fn().mockResolvedValue({
      model: { id: "model-2", name: "Original" },
    });

    vi.mocked(ApiClientFactory.getApiClient).mockReturnValue({
      createModel_CreateModel: createModel,
    } as unknown as ReturnType<typeof ApiClientFactory.getApiClient>);

    const file = { name: "model.stl" } as File;

    await uploadModel({
      modelData: {
        name: "Original",
        privacy: PrivacySettings.Private,
        license: LicenseTypes.MIT,
        aiGenerated: false,
        workInProgress: false,
        nsfw: false,
        remix: false,
        remixUrl: "https://example.com/model/1",
      },
      files: [file],
    });

    expect(createModel).toHaveBeenCalledWith(
      "Original",
      null,
      [{ data: file, fileName: "model.stl" }],
      null,
      "private",
      LicenseTypes.MIT,
      false,
      false,
      false,
      false,
      null
    );
  });
});
