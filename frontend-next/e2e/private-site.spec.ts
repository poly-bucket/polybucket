import { test, expect, type Page } from "@playwright/test";
import { setPublicBrowsingOverride } from "./publicBrowsingCookie";

async function stubEmptySearch(page: Page, query: string): Promise<void> {
  await page.route("**/api/polybucket/api/search**", async (route) => {
    const url = new URL(route.request().url());
    const requested = url.searchParams.get("query") ?? query;
    await route.fulfill({
      status: 200,
      contentType: "application/json",
      body: JSON.stringify({
        results: [],
        totalCount: 0,
        page: 1,
        pageSize: 20,
        totalPages: 0,
        query: requested,
        type: "All",
      }),
    });
  });
}

test.describe("Private site browsing", () => {
  test("redirects anonymous /dashboard to login when public browsing is disabled", async ({
    page,
  }) => {
    // Arrange
    await setPublicBrowsingOverride(page, false);

    // Act
    await page.goto("/dashboard");

    // Assert
    await expect(page).toHaveURL(/\/login\?redirect=%2Fdashboard/);
  });

  test("allows anonymous /dashboard when public browsing is enabled", async ({ page }) => {
    // Arrange
    await setPublicBrowsingOverride(page, true);

    // Act
    await page.goto("/dashboard");

    // Assert
    await expect(page).toHaveURL(/\/dashboard/);
    await expect(page.getByRole("heading", { name: "Dashboard" })).toBeVisible();
  });

  test("redirects anonymous /search to login when public browsing is disabled", async ({
    page,
  }) => {
    // Arrange
    await setPublicBrowsingOverride(page, false);

    // Act
    await page.goto("/search");

    // Assert
    await expect(page).toHaveURL(/\/login\?redirect=%2Fsearch/);
  });

  test("redirects anonymous /models/upload to login when public browsing is disabled", async ({
    page,
  }) => {
    // Arrange
    await setPublicBrowsingOverride(page, false);

    // Act
    await page.goto("/models/upload");

    // Assert
    await expect(page).toHaveURL(/\/login\?redirect=%2Fmodels%2Fupload/);
  });

  test("allows anonymous /search when public browsing is enabled", async ({ page }) => {
    // Arrange
    await setPublicBrowsingOverride(page, true);
    await stubEmptySearch(page, "test");

    // Act
    await page.goto("/search?q=test");

    // Assert
    await expect(page).toHaveURL(/\/search\?q=test/);
    await expect(page.getByRole("heading", { name: /Results for .*test/ })).toBeVisible();
  });
});
