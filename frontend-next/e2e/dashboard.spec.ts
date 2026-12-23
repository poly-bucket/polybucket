import { test, expect } from "@playwright/test";
import {
  applyAuthenticatedProfileSession,
  stubProfileSettingsApi,
} from "./helpers/authenticatedProfile";
import { setPublicBrowsingOverride } from "./publicBrowsingCookie";

const firstModel = {
  id: "model-a",
  name: "Alpha Hook",
  authorId: "11111111-1111-1111-1111-111111111111",
  files: [],
  isFederated: false,
};

const secondModel = {
  id: "model-b",
  name: "Beta Hook",
  authorId: "11111111-1111-1111-1111-111111111111",
  files: [],
  isFederated: false,
};

test.describe("Dashboard recent models", { tag: "@fast" }, () => {
  test("shows federated provenance on a recent model card", async ({ context, page }) => {
    test.setTimeout(45_000);
    const federatedModel = {
      ...firstModel,
      name: "Alpha Hook",
      isFederated: true,
      remoteInstanceName: "Peer Alpha",
    };

    // Arrange
    await applyAuthenticatedProfileSession(context);
    await stubProfileSettingsApi(page);
    await setPublicBrowsingOverride(page, true);
    await page.route("**/api/polybucket/api/models**", async (route) => {
      const path = new URL(route.request().url()).pathname.replace(/\/$/, "");
      if (route.request().method() === "GET" && path.endsWith("/api/models")) {
        await route.fulfill({
          status: 200,
          contentType: "application/json",
          body: JSON.stringify({
            models: [federatedModel],
            totalCount: 1,
            page: 1,
            totalPages: 1,
          }),
        });
        return;
      }
      await route.fallback();
    });

    // Act
    await page.goto("/dashboard");

    // Assert
    await expect(page.getByText("via Peer Alpha")).toBeVisible({ timeout: 15_000 });
  });

  test("follows the first recent model to the detail route", async ({ context, page }) => {
    test.setTimeout(45_000);
    // Arrange
    await applyAuthenticatedProfileSession(context);
    await stubProfileSettingsApi(page);
    await setPublicBrowsingOverride(page, true);
    await page.route("**/api/polybucket/api/comments/**", async (route) => {
      await route.fulfill({
        status: 200,
        contentType: "application/json",
        body: JSON.stringify({
          comments: [],
          totalCount: 0,
          page: 1,
          pageSize: 20,
          totalPages: 0,
        }),
      });
    });
    await page.route("**/api/polybucket/api/models**", async (route) => {
      const path = new URL(route.request().url()).pathname.replace(/\/$/, "");
      const method = route.request().method();
      const isModelRecord =
        path.includes(`/api/models/${firstModel.id}`) &&
        !path.includes("/view") &&
        !path.includes("moderation");
      if (method === "GET" && isModelRecord) {
        await route.fulfill({
          status: 200,
          contentType: "application/json",
          body: JSON.stringify({ model: firstModel }),
        });
        return;
      }
      if (method === "GET" && path.endsWith("/api/models")) {
        await route.fulfill({
          status: 200,
          contentType: "application/json",
          body: JSON.stringify({
            models: [firstModel, secondModel],
            totalCount: 2,
            page: 1,
            totalPages: 1,
          }),
        });
        return;
      }
      await route.fallback();
    });

    // Act
    await page.goto("/dashboard");
    const modelLink = page.getByRole("link", { name: "Alpha Hook" });
    await expect(modelLink).toBeVisible();
    await modelLink.click();

    // Assert
    await expect(page).toHaveURL(/\/models\/model-a$/, { timeout: 20_000 });
    await expect(
      page.locator('[data-slot="card-title"]').getByText("Alpha Hook", { exact: true })
    ).toBeVisible({ timeout: 20_000 });
  });
});
