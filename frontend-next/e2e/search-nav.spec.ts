import { test, expect, type Page } from "@playwright/test";
import {
  applyAuthenticatedProfileSession,
  stubProfileSettingsApi,
} from "./helpers/authenticatedProfile";
import { setPublicBrowsingOverride } from "./publicBrowsingCookie";

const SEARCH_BUTTON_NAME = "Search models, users, collections";
const SEARCH_PLACEHOLDER = "Search models, users, collections";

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

type SearchApiBody = {
  results: Array<Record<string, unknown>>;
  totalCount: number;
  page: number;
  pageSize: number;
  totalPages: number;
  query: string;
  type: string;
};

function emptySearchResponse(query: string): SearchApiBody {
  return {
    results: [],
    totalCount: 0,
    page: 1,
    pageSize: 20,
    totalPages: 0,
    query,
    type: "All",
  };
}

function modelHitResponse(query: string): SearchApiBody {
  return {
    results: [
      {
        id: "44444444-4444-4444-4444-444444444444",
        title: "e2e-cube",
        type: "Model",
        relevanceScore: 1,
      },
    ],
    totalCount: 1,
    page: 1,
    pageSize: 8,
    totalPages: 1,
    query,
    type: "All",
  };
}

async function stubSearchApi(page: Page, body: SearchApiBody): Promise<void> {
  await page.route("**/api/polybucket/api/search**", async (route) => {
    const url = new URL(route.request().url());
    const query = url.searchParams.get("query") ?? body.query;
    await route.fulfill({
      status: 200,
      contentType: "application/json",
      body: JSON.stringify({ ...body, query }),
    });
  });
}

async function stubUploadPageApi(page: Page): Promise<void> {
  // Playwright uses the last matching route. Register the fallback first.
  await page.route("**/api/polybucket/**", async (route) => {
    await route.fulfill({
      status: 200,
      contentType: "application/json",
      body: JSON.stringify({}),
    });
  });

  await stubProfileSettingsApi(page);

  await page.route("**/api/polybucket/api/files/config**", async (route) => {
    await route.fulfill({
      status: 200,
      contentType: "application/json",
      body: JSON.stringify(uploadFileConfig),
    });
  });
}

test.describe("Search and navigation", { tag: "@fast" }, () => {
  test("opens the search command from the header", async ({ page }) => {
    // Arrange
    await setPublicBrowsingOverride(page, true);

    // Act
    await page.goto("/dashboard");
    await page.getByRole("button", { name: SEARCH_BUTTON_NAME }).click();

    // Assert
    const dialog = page.getByRole("dialog", { name: "Search" });
    await expect(dialog).toBeVisible();
    await expect(dialog.getByPlaceholder(SEARCH_PLACEHOLDER)).toBeVisible();
    await expect(dialog.getByText("Start typing to search")).toBeVisible();
  });

  test("shows an empty state after a query with no hits", async ({ page }) => {
    // Arrange
    await setPublicBrowsingOverride(page, true);
    await stubSearchApi(page, emptySearchResponse("e2e-no-hit"));
    await page.goto("/dashboard");

    // Act
    await page.getByRole("button", { name: SEARCH_BUTTON_NAME }).click();
    const dialog = page.getByRole("dialog", { name: "Search" });
    await dialog.getByPlaceholder(SEARCH_PLACEHOLDER).fill("e2e-no-hit");

    // Assert
    await expect(dialog.getByText("No results found", { exact: true })).toBeVisible();
  });

  test("shows federated provenance on the search page", async ({ page }) => {
    // Arrange
    await setPublicBrowsingOverride(page, true);
    await stubSearchApi(page, {
      ...modelHitResponse("e2e-fed"),
      results: [
        {
          id: "44444444-4444-4444-4444-444444444444",
          title: "e2e-fed-hull",
          type: "Model",
          relevanceScore: 1,
          isFederated: true,
          remoteInstanceName: "Peer Alpha",
        },
      ],
    });

    // Act
    await page.goto("/search?q=e2e-fed");

    // Assert
    await expect(page.getByText("via Peer Alpha")).toBeVisible({ timeout: 15_000 });
  });

  test("shows a model hit in the search command", async ({ page }) => {
    // Arrange
    await setPublicBrowsingOverride(page, true);
    await stubSearchApi(page, modelHitResponse("e2e-cube"));
    await page.goto("/dashboard");

    // Act
    await page.getByRole("button", { name: SEARCH_BUTTON_NAME }).click();
    const dialog = page.getByRole("dialog", { name: "Search" });
    await dialog.getByPlaceholder(SEARCH_PLACEHOLDER).fill("e2e-cube");

    // Assert
    await expect(dialog.getByText("Models", { exact: true })).toBeVisible();
    await expect(dialog.getByText("e2e-cube", { exact: true })).toBeVisible();
  });

  test("renders the search page results shell", async ({ page }) => {
    // Arrange
    await setPublicBrowsingOverride(page, true);
    await stubSearchApi(page, emptySearchResponse("test"));

    // Act
    await page.goto("/search?q=test");

    // Assert
    await expect(page.getByRole("heading", { name: /Results for .*test/ })).toBeVisible({
      timeout: 15_000,
    });
    await expect(page.getByRole("button", { name: "All", exact: true })).toBeVisible();
    await expect(page.getByRole("button", { name: "Models", exact: true })).toBeVisible();
    await expect(page.getByRole("button", { name: "Users", exact: true })).toBeVisible();
    await expect(page.getByRole("button", { name: "Collections", exact: true })).toBeVisible();
    await expect(page.getByText("No results found.", { exact: true })).toBeVisible();
  });

  test("opens the dashboard from the site name", async ({ page }) => {
    // Arrange
    await setPublicBrowsingOverride(page, true);
    await stubSearchApi(page, emptySearchResponse("test"));
    await page.goto("/search?q=test");

    // Act
    await page.getByRole("link", { name: / dashboard$/ }).click();

    // Assert
    await expect(page).toHaveURL(/\/dashboard/);
    await expect(page.getByRole("heading", { name: "Dashboard", exact: true })).toBeVisible();
  });

  test("sends the model type and downloads sort on the search request", async ({ page }) => {
    // Arrange
    await setPublicBrowsingOverride(page, true);
    const seen: Array<{ type: string | null; sortBy: string | null }> = [];
    await page.route("**/api/polybucket/api/search**", async (route) => {
      const url = new URL(route.request().url());
      seen.push({
        type: url.searchParams.get("type"),
        sortBy: url.searchParams.get("sortBy"),
      });
      const query = url.searchParams.get("query") ?? "hook";
      await route.fulfill({
        status: 200,
        contentType: "application/json",
        body: JSON.stringify(emptySearchResponse(query)),
      });
    });

    // Act
    await page.goto("/search?q=hook");
    await expect(page.getByRole("heading", { name: /Results for/ })).toBeVisible();
    await page.getByRole("button", { name: "Models", exact: true }).click();
    await expect(page).toHaveURL(/type=Models/, { timeout: 15_000 });
    await page.locator("select").selectOption("downloads");

    // Assert
    await expect
      .poll(
        () => seen.some((entry) => entry.type === "Models" && entry.sortBy === "downloads"),
        { timeout: 15_000 }
      )
      .toBe(true);
  });

  test("opens upload from the authenticated navigation", async ({ context, page }) => {
    // Arrange
    await applyAuthenticatedProfileSession(context);
    await stubUploadPageApi(page);
    await setPublicBrowsingOverride(page, true);
    await page.goto("/dashboard");
    const uploadLink = page.getByRole("link", { name: "Upload Model" });
    await expect(uploadLink).toBeVisible();

    // Act
    await uploadLink.click();

    // Assert
    await expect(page).toHaveURL(/\/models\/upload/);
    await expect(page.getByRole("heading", { name: "Upload model" })).toBeVisible();
  });
});
