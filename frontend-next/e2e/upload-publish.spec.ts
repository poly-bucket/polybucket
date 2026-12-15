import { test, expect, type Page } from "@playwright/test";
import { AUTH_PROFILE_STORAGE_KEY } from "../src/lib/auth/authConstants";
import { E2E_CUBE_STL } from "./fixtures/paths";
import {
  applyAuthenticatedProfileSession,
  E2E_PROFILE_USER,
} from "./helpers/authenticatedProfile";
import { e2eName } from "./helpers/uniqueName";
import {
  attachStlFile,
  expectUploadSuccess,
  fillComposeMetadata,
  goToReviewStep,
  gotoUploadWizard,
  publishFromReview,
} from "./helpers/uploadWizard";

const FAST_MODEL_ID = "33333333-3333-3333-3333-333333333333";

const published = {
  id: FAST_MODEL_ID,
  name: "E2E Upload",
};

const uploadMetadataRules = {
  requireModelDescription: true,
  minDescriptionLength: 10,
  maxDescriptionLength: 2000,
  requireLicenseSelection: true,
  allowCustomLicenses: false,
  allowNsfwContent: false,
  allowAiGeneratedContent: true,
  requireThumbnail: false,
  maxTagsPerModel: 10,
  requireModelTags: false,
  maxCategoriesPerModel: 3,
  requireCategorySelection: false,
  allowModelRemixing: true,
  requireRemixAttribution: true,
};

const uploadFileConfig = {
  maxTotalFileSize: 100 * 1024 * 1024,
  maxFilesPerUpload: 5,
  supportedExtensions: [".stl"],
  fileTypes: {
    "3D": [
      {
        extension: ".stl",
        displayName: "STL",
        mimeType: "model/stl",
        maxFileSizeBytes: 100 * 1024 * 1024,
        maxPerUpload: null,
        category: "3D",
        priority: 1,
      },
    ],
  },
};

function modelRecord() {
  return {
    id: published.id,
    name: published.name,
    description: "A printed cube for end to end coverage.",
    privacy: "Public",
    license: "MIT",
    aiGenerated: false,
    wip: false,
    nsfw: false,
    isRemix: false,
    remixUrl: "",
    authorId: E2E_PROFILE_USER.id,
    author: {
      id: E2E_PROFILE_USER.id,
      username: E2E_PROFILE_USER.username,
    },
    files: [],
    categories: [],
    tags: [],
    versions: [],
    likes: 0,
    dislikes: 0,
    views: 0,
    downloads: 0,
  };
}

async function stubUploadApi(page: Page): Promise<void> {
  await page.route("**/api/polybucket/**", async (route) => {
    const url = new URL(route.request().url());
    const path = url.pathname;
    const method = route.request().method();

    if (path.endsWith("/auth/site-access")) {
      await route.fulfill({
        status: 200,
        contentType: "application/json",
        body: JSON.stringify({
          allowPublicBrowsing: true,
          requireLoginForUpload: true,
          allowAnonymousModelUpload: false,
          modelDownloadsEnabled: true,
          modelVersioningEnabled: true,
          modelSharingEnabled: true,
          modelReportingEnabled: true,
          modelCommentsAccess: "Full",
          modelCollectionsAccess: "Full",
          defaultModelPrivacy: "Public",
          modelMetadataRules: uploadMetadataRules,
        }),
      });
      return;
    }

    if (path.endsWith("/api/files/config") && method === "GET") {
      await route.fulfill({
        status: 200,
        contentType: "application/json",
        body: JSON.stringify(uploadFileConfig),
      });
      return;
    }

    if (path.endsWith("/api/models") && method === "POST") {
      await route.fulfill({
        status: 201,
        contentType: "application/json",
        body: JSON.stringify({ model: modelRecord() }),
      });
      return;
    }

    if (
      path.includes(`/api/models/${FAST_MODEL_ID}`) &&
      method === "GET" &&
      !path.includes("/moderation")
    ) {
      await route.fulfill({
        status: 200,
        contentType: "application/json",
        body: JSON.stringify({ model: modelRecord() }),
      });
      return;
    }

    if (path.includes(`/api/models/${FAST_MODEL_ID}/moderation-status`)) {
      await route.fulfill({
        status: 200,
        contentType: "application/json",
        body: JSON.stringify({ status: "Approved" }),
      });
      return;
    }

    if (path.includes(`/api/models/${FAST_MODEL_ID}/view`) && method === "POST") {
      await route.fulfill({
        status: 200,
        contentType: "application/json",
        body: JSON.stringify({ views: 1, counted: true }),
      });
      return;
    }

    if (path.includes("/api/comments/target/model/")) {
      await route.fulfill({
        status: 200,
        contentType: "application/json",
        body: JSON.stringify({ comments: [], totalCount: 0, totalPages: 0 }),
      });
      return;
    }

    await route.fulfill({
      status: 200,
      contentType: "application/json",
      body: JSON.stringify({}),
    });
  });
}

test.describe("Upload and publish", { tag: "@fast" }, () => {
  test.beforeEach(async ({ context, page }) => {
    published.name = "E2E Upload";
    await applyAuthenticatedProfileSession(context);
    await page.addInitScript(
      ([key, user]) => {
        sessionStorage.setItem(key, JSON.stringify(user));
      },
      [AUTH_PROFILE_STORAGE_KEY, E2E_PROFILE_USER] as const
    );

    await page.route("**/api/auth/session", async (route) => {
      await route.fulfill({
        status: 200,
        contentType: "application/json",
        body: JSON.stringify({ user: E2E_PROFILE_USER }),
      });
    });

    await page.route("**/api/auth/refresh", async (route) => {
      await route.fulfill({
        status: 200,
        contentType: "application/json",
        body: JSON.stringify({ user: E2E_PROFILE_USER }),
      });
    });

    await stubUploadApi(page);
  });

  test("stays on the upload page when the session is authenticated", async ({ page }) => {
    // Arrange / Act
    await gotoUploadWizard(page);

    // Assert
    await expect(page).toHaveURL(/\/models\/upload/);
    await expect(page.getByRole("button", { name: "Review upload" })).toBeVisible();
  });

  test("keeps Review upload disabled until the compose form is valid", async ({ page }) => {
    test.setTimeout(60_000);

    // Arrange
    await gotoUploadWizard(page);
    await attachStlFile(page, E2E_CUBE_STL);
    const review = page.getByRole("button", { name: "Review upload" });

    // Assert
    await expect(review).toBeDisabled();

    // Act
    await fillComposeMetadata(page, {
      title: e2eName("e2e-upload"),
      license: "MIT",
      visibility: "Public",
    });

    // Assert
    await expect(review).toBeEnabled({ timeout: 30_000 });
  });

  test("publishes a composed STL through the review step", async ({ page }) => {
    test.setTimeout(60_000);

    // Arrange
    const modelTitle = e2eName("e2e-upload");
    published.name = modelTitle;
    await gotoUploadWizard(page);
    await attachStlFile(page, E2E_CUBE_STL);
    await fillComposeMetadata(page, {
      title: modelTitle,
      license: "MIT",
      visibility: "Public",
    });
    await goToReviewStep(page);

    // Act
    const response = await publishFromReview(page, { waitForCreate: true });

    // Assert
    expect(response.status()).toBe(201);
    expect(response.request().postData() ?? "").toContain(modelTitle);
    await expectUploadSuccess(page, modelTitle);
    await expect(page).toHaveURL(new RegExp(`/models/${FAST_MODEL_ID}`));
  });
});
