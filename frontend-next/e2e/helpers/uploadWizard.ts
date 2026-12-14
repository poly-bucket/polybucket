import { expect, type Page, type Response } from "@playwright/test";
import path from "node:path";
import { E2E_CUBE_STL } from "../fixtures/paths";
import { loginAsTestUser } from "../loginTestUser";
import { e2eName } from "./uniqueName";
import { waitForPolybucketMutation } from "./polybucketResponse";

const DEFAULT_DESCRIPTION = "A printed cube for end to end coverage.";

export interface ComposeMetadataInput {
  title?: string;
  description?: string;
  license?: string;
  visibility?: string;
}

async function chooseSelectOption(page: Page, comboboxName: string, optionName: string): Promise<void> {
  await page.getByRole("combobox", { name: comboboxName }).click();
  await page.getByRole("option", { name: optionName, exact: true }).click();
}

export async function gotoUploadWizard(page: Page): Promise<void> {
  await page.goto("/models/upload");
  await expect(page).toHaveURL(/\/models\/upload/);
  await expect(page.getByRole("heading", { name: "Upload model" })).toBeVisible();
}

export async function attachStlFile(page: Page, filePath: string = E2E_CUBE_STL): Promise<void> {
  const fileName = path.basename(filePath);
  const escaped = fileName.replace(/[.*+?^${}()|[\]\\]/g, "\\$&");
  await page.locator('input[type="file"]').first().setInputFiles(filePath);
  await expect(page.getByText(new RegExp(escaped, "i")).first()).toBeVisible({
    timeout: 30_000,
  });
}

export async function fillComposeMetadata(page: Page, options: ComposeMetadataInput = {}): Promise<void> {
  if (options.title) {
    await page.getByLabel("Title").fill(options.title);
  }
  await page.getByLabel("Description").fill(options.description ?? DEFAULT_DESCRIPTION);
  if (options.license) {
    await chooseSelectOption(page, "License", options.license);
  }
  if (options.visibility) {
    await chooseSelectOption(page, "Visibility", options.visibility);
  }
}

export async function goToReviewStep(page: Page): Promise<void> {
  const review = page.getByRole("button", { name: "Review upload" });
  await expect(review).toBeEnabled({ timeout: 30_000 });
  await review.click();
  await expect(page.getByRole("button", { name: "Upload model" })).toBeEnabled();
  await expect(page.getByText("Check how the model will appear, then upload it.")).toBeVisible();
}

export async function publishFromReview(page: Page, options: { waitForCreate: true }): Promise<Response>;
export async function publishFromReview(page: Page, options?: { waitForCreate?: false }): Promise<void>;
export async function publishFromReview(
  page: Page,
  options?: { waitForCreate?: boolean }
): Promise<Response | void> {
  const upload = page.getByRole("button", { name: "Upload model" });
  if (options?.waitForCreate) {
    const [response] = await Promise.all([
      waitForPolybucketMutation(page, {
        method: "POST",
        pathSuffix: "/api/models",
        status: 201,
      }),
      upload.click(),
    ]);
    return response;
  }
  await upload.click();
}

export async function expectUploadSuccess(page: Page, modelName?: string): Promise<void> {
  await expect(page.getByText("Model uploaded successfully")).toBeVisible({ timeout: 60_000 });
  await expect(page).toHaveURL(/\/models\/[0-9a-f-]{36}/i, { timeout: 60_000 });
  if (modelName) {
    await expect(page.getByText(modelName, { exact: true }).first()).toBeVisible({
      timeout: 15_000,
    });
  }
}

export async function loginAndOpenUpload(page: Page): Promise<void> {
  const loggedIn = await loginAsTestUser(page);
  if (!loggedIn) {
    throw new Error("Set E2E_LOGIN_EMAIL and E2E_LOGIN_PASSWORD");
  }
  await gotoUploadWizard(page);
}

export interface PublishedModel {
  modelId: string;
  title: string;
  modelUrl: string;
  authorUsername: string;
}

export async function publishDisposableModel(page: Page, title?: string): Promise<PublishedModel> {
  const modelTitle = title ?? e2eName("e2e-model");
  await loginAndOpenUpload(page);
  await attachStlFile(page);
  await fillComposeMetadata(page, {
    title: modelTitle,
    license: "MIT",
    visibility: "Public",
  });
  await goToReviewStep(page);
  await publishFromReview(page, { waitForCreate: true });
  await expectUploadSuccess(page, modelTitle);

  const modelUrl = page.url();
  const modelId = modelUrl.match(/\/models\/([0-9a-f-]{36})/i)?.[1];
  if (!modelId) {
    throw new Error(`Published model URL did not include an id: ${modelUrl}`);
  }

  const authorLink = page.getByText("Creator", { exact: true }).locator("xpath=preceding-sibling::a");
  await expect(authorLink).toBeVisible();
  const authorUsername = (await authorLink.innerText()).trim();
  if (!authorUsername) {
    throw new Error("Published model page did not show an author name");
  }

  return { modelId, title: modelTitle, modelUrl, authorUsername };
}
