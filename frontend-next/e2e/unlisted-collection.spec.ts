import { test, expect, type Page } from "@playwright/test";
import { AUTH_PROFILE_STORAGE_KEY } from "../src/lib/auth/authConstants";
import {
  applyAuthenticatedProfileSession,
  E2E_PROFILE_USER,
  stubProfileSettingsApi,
} from "./helpers/authenticatedProfile";

const COLLECTION_ID = "33333333-3333-3333-3333-333333333333";
const MODEL_NAME = "Shelf Bracket";
const COLLECTION_PASSWORD = "shelf-key";

const FRIEND_USER = {
  id: "22222222-2222-2222-2222-222222222222",
  email: "friend@test.com",
  username: "friend",
  roles: ["User"],
} as const;

function collectionPayload(ownerId: string) {
  return {
    id: COLLECTION_ID,
    name: "Shared Shelf",
    description: "Link target",
    visibility: "Unlisted",
    ownerId,
    owner: { id: ownerId, username: "e2eavatar" },
    isPasswordProtected: true,
    collectionModels: [
      {
        collectionId: COLLECTION_ID,
        modelId: "44444444-4444-4444-4444-444444444444",
        addedAt: "2026-01-01T00:00:00.000Z",
        model: {
          id: "44444444-4444-4444-4444-444444444444",
          name: MODEL_NAME,
          description: "A bracket",
        },
      },
    ],
  };
}

async function stubCollectionApi(
  page: Page,
  getStatus: number,
  ownerId: string
): Promise<void> {
  const payload = collectionPayload(ownerId);
  await page.route("**/api/polybucket/api/collections/**", async (route) => {
    const url = route.request().url();
    const method = route.request().method();

    if (method === "POST" && url.includes("/access")) {
      const body = route.request().postDataJSON() as { password?: string };
      if (body.password === COLLECTION_PASSWORD) {
        await route.fulfill({
          status: 200,
          contentType: "application/json",
          body: JSON.stringify(payload),
        });
        return;
      }
      await route.fulfill({
        status: 401,
        contentType: "application/json",
        body: JSON.stringify({ message: "Incorrect password", requiresPassword: true }),
      });
      return;
    }

    if (method === "GET" && url.includes(COLLECTION_ID)) {
      await route.fulfill({
        status: getStatus,
        contentType: "application/json",
        body:
          getStatus === 200
            ? JSON.stringify(payload)
            : JSON.stringify({ message: "Password required", requiresPassword: true }),
      });
      return;
    }

    await route.fulfill({
      status: 200,
      contentType: "application/json",
      body: JSON.stringify({ collections: [], totalCount: 0, page: 1, pageSize: 12, totalPages: 0 }),
    });
  });
}

test.describe("Unlisted collection link", () => {
  test("owner sees the model and is not asked for the password", async ({ context, page }) => {
    // Arrange
    await applyAuthenticatedProfileSession(context);
    await stubProfileSettingsApi(page);
    await stubCollectionApi(page, 200, E2E_PROFILE_USER.id);

    // Act
    await page.goto(`/collections/${COLLECTION_ID}`);

    // Assert
    await expect(page.getByText(MODEL_NAME)).toBeVisible();
    await expect(page.getByPlaceholder("Enter password")).toHaveCount(0);
  });

  test("friend is asked for the password and then sees the model", async ({ context, page }) => {
    // Arrange
    await applyAuthenticatedProfileSession(context, FRIEND_USER);
    await stubProfileSettingsApi(page);
    await page.addInitScript(
      ([key, user]) => {
        sessionStorage.setItem(key, JSON.stringify(user));
      },
      [AUTH_PROFILE_STORAGE_KEY, FRIEND_USER] as const
    );
    await page.route("**/api/auth/session", async (route) => {
      await route.fulfill({
        status: 200,
        contentType: "application/json",
        body: JSON.stringify({ user: FRIEND_USER }),
      });
    });
    await page.route("**/api/auth/refresh", async (route) => {
      await route.fulfill({
        status: 200,
        contentType: "application/json",
        body: JSON.stringify({ user: FRIEND_USER }),
      });
    });
    await page.route("**/api/polybucket/api/auth/me**", async (route) => {
      await route.fulfill({
        status: 200,
        contentType: "application/json",
        body: JSON.stringify({
          ...FRIEND_USER,
          role: "User",
          avatar: "",
        }),
      });
    });
    await stubCollectionApi(page, 401, E2E_PROFILE_USER.id);

    // Act
    await page.goto(`/collections/${COLLECTION_ID}`);

    // Assert
    await expect(page.getByPlaceholder("Enter password")).toBeVisible();
    await expect(page.getByText(MODEL_NAME)).toHaveCount(0);

    await page.getByPlaceholder("Enter password").fill("wrong-key");
    await page.getByRole("button", { name: /access collection/i }).click();
    await expect(page.getByText("Incorrect password")).toBeVisible();
    await expect(page.getByText(MODEL_NAME)).toHaveCount(0);

    await page.getByPlaceholder("Enter password").fill(COLLECTION_PASSWORD);
    await page.getByRole("button", { name: /access collection/i }).click();
    await expect(page.getByText(MODEL_NAME)).toBeVisible();
    await expect(page.getByRole("link", { name: /edit/i })).toHaveCount(0);
    await expect(page.getByRole("button", { name: /delete/i })).toHaveCount(0);
  });
});
