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

test.describe("Edit model sheet", () => {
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

      if (path.includes(`/api/models/${MODEL_ID}`) && !path.includes("/view") && !path.includes("moderation")) {
        const method = route.request().method();
        if (method === "PUT") {
          const body = route.request().postDataJSON() as { name?: string };
          await route.fulfill({
            status: 200,
            contentType: "application/json",
            body: JSON.stringify({
              model: { ...modelRecord, name: body.name ?? modelRecord.name },
            }),
          });
          return;
        }
        if (method === "GET") {
          await route.fulfill({
            status: 200,
            contentType: "application/json",
            body: JSON.stringify({ model: modelRecord }),
          });
          return;
        }
      }

      if (path.includes("/api/admin/categories")) {
        await route.fulfill({
          status: 200,
          contentType: "application/json",
          body: JSON.stringify({ categories: modelRecord.categories }),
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

  test("owner saves a new model title from the details sheet", async ({ page }) => {
    // Arrange
    let savedName: string | undefined;
    await page.route(`**/api/polybucket/api/models/${MODEL_ID}`, async (route) => {
      if (route.request().method() === "PUT") {
        savedName = (route.request().postDataJSON() as { name?: string }).name;
        await route.fulfill({
          status: 200,
          contentType: "application/json",
          body: JSON.stringify({
            model: { ...modelRecord, name: savedName },
          }),
        });
        return;
      }
      await route.fallback();
    });

    await page.goto(`/models/${MODEL_ID}`);
    await expect(page.getByRole("button", { name: "Edit Model" })).toBeVisible();

    // Act
    await page.getByRole("button", { name: "Edit Model" }).click();
    const sheet = page.getByRole("dialog", { name: /TwistLock Clamp/ });
    await expect(sheet.getByText("Model details")).toBeVisible();
    await expect(sheet.getByRole("button", { name: "Save changes" })).toBeDisabled();
    await sheet.getByPlaceholder("Enter model title").fill("TwistLock Clamp revised");
    await sheet.getByRole("button", { name: "Save changes" }).click();

    // Assert
    await expect(page.getByText("Model updated")).toBeVisible();
    await expect(page.getByText("Model details")).toHaveCount(0);
    expect(savedName).toBe("TwistLock Clamp revised");
  });

  test("unsaved details ask before the sheet closes", async ({ page }) => {
    // Arrange
    await page.goto(`/models/${MODEL_ID}`);
    await page.getByRole("button", { name: "Edit Model" }).click();
    const sheet = page.getByRole("dialog", { name: /TwistLock Clamp/ });
    await sheet.getByPlaceholder("Enter model title").fill("TwistLock Clamp draft");

    // Act
    await sheet.getByRole("button", { name: "Close" }).click();

    // Assert
    await expect(page.getByRole("heading", { name: "Discard unsaved changes?" })).toBeVisible();
    await page.getByRole("button", { name: "Keep editing" }).click();
    await expect(sheet.getByPlaceholder("Enter model title")).toHaveValue("TwistLock Clamp draft");
    await expect(page.getByText("Model details")).toBeVisible();
  });

  test("New version opens the publisher instead of the details form", async ({ page }) => {
    // Arrange
    await page.goto(`/models/${MODEL_ID}`);
    const newVersion = page.getByRole("button", { name: "New Version" });
    await expect(newVersion).toBeEnabled();

    // Act
    await newVersion.click();

    // Assert
    const sheet = page.getByRole("dialog", { name: /TwistLock Clamp/ });
    await expect(sheet.getByText("New version", { exact: true })).toBeVisible();
    await expect(sheet.getByLabel("Version name")).toBeVisible();
    await expect(sheet.getByPlaceholder("Enter model title")).toHaveCount(0);
    await sheet.getByRole("button", { name: "Model details" }).click();
    await expect(sheet.getByPlaceholder("Enter model title")).toBeVisible();
  });
});
