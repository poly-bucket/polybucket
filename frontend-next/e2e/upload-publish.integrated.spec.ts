/**
 * Integrated upload wizard.
 *
 * Requires a dev server that can reach the API, and:
 * - E2E_LOGIN_EMAIL
 * - E2E_LOGIN_PASSWORD
 * The account must already exist. This spec does not seed users.
 */
import { test, expect } from "@playwright/test";
import { skipWithoutIntegratedCreds } from "./helpers/skipWithoutIntegratedCreds";
import { e2eName } from "./helpers/uniqueName";
import {
  attachStlFile,
  expectUploadSuccess,
  fillComposeMetadata,
  goToReviewStep,
  loginAndOpenUpload,
  publishFromReview,
} from "./helpers/uploadWizard";

const COMPOSE_FIELDS = {
  license: "MIT",
  visibility: "Public",
} as const;

test.describe("Integrated · Upload and publish", { tag: "@integrated" }, () => {
  test.beforeEach(() => {
    skipWithoutIntegratedCreds();
  });

  test("stays on the upload page after login", async ({ page }) => {
    // Arrange / Act
    await loginAndOpenUpload(page);

    // Assert
    await expect(page).toHaveURL(/\/models\/upload/);
    await expect(page.getByRole("heading", { name: "Upload model" })).toBeVisible();
  });

  test("shows the STL and accepts the required compose fields", async ({ page }) => {
    // Arrange
    const modelTitle = e2eName("e2e-upload");
    await loginAndOpenUpload(page);

    // Act
    await attachStlFile(page);
    await fillComposeMetadata(page, { title: modelTitle, ...COMPOSE_FIELDS });

    // Assert
    await expect(page.getByText(/cube\.stl/i)).toBeVisible();
    await expect(page.getByLabel("Title")).toHaveValue(modelTitle);
    await expect(page.getByRole("button", { name: "Review upload" })).toBeEnabled({
      timeout: 30_000,
    });
  });

  test("advances to review when the compose step is valid", async ({ page }) => {
    // Arrange
    await loginAndOpenUpload(page);
    await attachStlFile(page);
    await fillComposeMetadata(page, { title: e2eName("e2e-upload"), ...COMPOSE_FIELDS });

    // Act
    await goToReviewStep(page);

    // Assert
    await expect(page.getByRole("button", { name: "Upload model" })).toBeEnabled();
    await expect(page.getByRole("button", { name: "Back to edit" })).toBeVisible();
  });

  test("publishes the model and returns HTTP 201", async ({ page }) => {
    test.setTimeout(120_000);

    // Arrange
    const modelTitle = e2eName("e2e-upload");
    await loginAndOpenUpload(page);
    await attachStlFile(page);
    await fillComposeMetadata(page, { title: modelTitle, ...COMPOSE_FIELDS });
    await goToReviewStep(page);

    // Act
    const response = await publishFromReview(page, { waitForCreate: true });

    // Assert
    expect(response.status()).toBe(201);
    await expectUploadSuccess(page, modelTitle);
  });

  test("lists the new model on My Models", async ({ page }) => {
    test.setTimeout(120_000);

    // Arrange
    const modelTitle = e2eName("e2e-upload");
    await loginAndOpenUpload(page);
    await attachStlFile(page);
    await fillComposeMetadata(page, { title: modelTitle, ...COMPOSE_FIELDS });
    await goToReviewStep(page);
    await publishFromReview(page, { waitForCreate: true });
    await expectUploadSuccess(page, modelTitle);

    // Act
    await page.goto("/my-models");

    // Assert
    await expect(page.getByRole("heading", { name: "My Models" })).toBeVisible();
    await expect(page.getByRole("link", { name: modelTitle })).toBeVisible();
  });
});
