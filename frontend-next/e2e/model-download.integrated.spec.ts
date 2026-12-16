/**
 * Integrated model file download.
 *
 * Publishes one disposable model, then downloads cube.stl from the detail page.
 *
 * Requires a dev server that can reach the API, and:
 * - E2E_LOGIN_EMAIL
 * - E2E_LOGIN_PASSWORD
 * The account must already exist. This spec does not seed users.
 */
import { expect, test } from "@playwright/test";
import { skipWithoutIntegratedCreds } from "./helpers/skipWithoutIntegratedCreds";
import { publishDisposableModel, type PublishedModel } from "./helpers/uploadWizard";
import { hasE2ECredentials, loginAsTestUser } from "./loginTestUser";

test.describe("Integrated · Model download", { tag: "@integrated" }, () => {
  let published: PublishedModel | undefined;

  test.beforeAll(async ({ browser }) => {
    if (!hasE2ECredentials()) {
      return;
    }

    const context = await browser.newContext();
    const page = await context.newPage();
    try {
      published = await publishDisposableModel(page);
    } finally {
      await context.close();
    }
  }, { timeout: 180_000 });

  test.beforeEach(() => {
    skipWithoutIntegratedCreds();
  });

  test("downloads one file from a published model", async ({ page }) => {
    test.setTimeout(60_000);

    // Arrange
    if (!published) {
      throw new Error("Published model fixture was not created");
    }
    const model = published;
    await loginAsTestUser(page);
    await page.goto(`/models/${model.modelId}`);
    await expect(page.getByText(model.title, { exact: true }).first()).toBeVisible();

    // Act
    await page.getByRole("tab", { name: /Files/ }).click();
    const responsePromise = page.waitForResponse((response) => {
      const url = new URL(response.url());
      return (
        response.request().method() === "GET" &&
        url.pathname.includes(`/api/files/stream/model/${model.modelId}/`) &&
        url.pathname.toLowerCase().includes("cube.stl")
      );
    });
    await page.getByRole("button", { name: "Download cube.stl" }).click();
    const response = await responsePromise;

    // Assert
    expect(response.status()).toBe(200);
  });
});
