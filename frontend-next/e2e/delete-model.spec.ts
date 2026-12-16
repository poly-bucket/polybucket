import { test, expect } from "@playwright/test";
import { AUTH_PROFILE_STORAGE_KEY } from "../src/lib/auth/authConstants";
import {
  applyAuthenticatedProfileSession,
  E2E_PROFILE_USER,
} from "./helpers/authenticatedProfile";

const MODEL_ID = "22222222-2222-2222-2222-222222222222";

const modelRecord = {
  id: MODEL_ID,
  name: "TwistLock Clamp",
  description: "The TwistLock clamp is fully 3D printable with no supports.",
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
  categories: [{ id: "cat-tools", name: "Tools" }],
  tags: [],
  files: [],
  versions: [],
};

test.describe("Delete model", { tag: "@fast" }, () => {
  test.beforeEach(async ({ context, page }) => {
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

    await page.route("**/api/polybucket/**", async (route) => {
      const url = new URL(route.request().url());
      const path = url.pathname;

      if (path.endsWith("/auth/site-access")) {
        await route.fulfill({
          status: 200,
          contentType: "application/json",
          body: JSON.stringify({
            allowPublicBrowsing: true,
            modelVersioningEnabled: true,
            modelSharingEnabled: true,
            modelDownloadsEnabled: true,
            modelCommentsAccess: "Hidden",
          }),
        });
        return;
      }

      if (
        route.request().method() === "DELETE" &&
        path.endsWith(`/api/models/${MODEL_ID}`)
      ) {
        await route.fulfill({ status: 204, body: "" });
        return;
      }

      if (
        path.includes(`/api/models/${MODEL_ID}`) &&
        route.request().method() === "GET" &&
        !path.includes("/view") &&
        !path.includes("moderation")
      ) {
        await route.fulfill({
          status: 200,
          contentType: "application/json",
          body: JSON.stringify({ model: modelRecord }),
        });
        return;
      }

      await route.fulfill({
        status: 200,
        contentType: "application/json",
        body: JSON.stringify({}),
      });
    });
  });

  test("owner confirms delete and leaves the detail route", async ({ page }) => {
    // Arrange
    let deleteCount = 0;
    await page.route(`**/api/polybucket/api/models/${MODEL_ID}`, async (route) => {
      if (route.request().method() === "DELETE") {
        deleteCount += 1;
        await route.fulfill({ status: 204, body: "" });
        return;
      }
      await route.fallback();
    });
    await page.goto(`/models/${MODEL_ID}`);
    await expect(page.getByRole("button", { name: "Delete Model" })).toBeVisible();

    // Act
    await page.getByRole("button", { name: "Delete Model" }).click();
    const dialog = page.getByRole("dialog", { name: "Delete Model" });
    await dialog.getByRole("button", { name: "Delete Model" }).click();

    // Assert
    await expect(page.getByText("Model deleted")).toBeVisible();
    await expect(page).toHaveURL(/\/dashboard/);
    expect(deleteCount).toBe(1);
  });
});
