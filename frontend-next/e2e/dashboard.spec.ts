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
  test("follows the first recent model to the detail route", async ({ context, page }) => {
    // Arrange
    await applyAuthenticatedProfileSession(context);
    await stubProfileSettingsApi(page);
    await setPublicBrowsingOverride(page, true);
    await page.route("**/api/polybucket/api/models**", async (route) => {
      const path = new URL(route.request().url()).pathname.replace(/\/$/, "");
      const method = route.request().method();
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
      if (method === "GET" && path.endsWith(`/api/models/${firstModel.id}`)) {
        await route.fulfill({
          status: 200,
          contentType: "application/json",
          body: JSON.stringify({ model: firstModel }),
        });
        return;
      }
      await route.fulfill({
        status: 200,
        contentType: "application/json",
        body: "{}",
      });
    });

    // Act
    await page.goto("/dashboard");
    await page.getByRole("link", { name: "Alpha Hook" }).click();

    // Assert
    await expect(page).toHaveURL(/\/models\/model-a$/);
    await expect(page.getByText("Alpha Hook")).toBeVisible();
  });
});
