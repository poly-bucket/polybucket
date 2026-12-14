import { test, expect, type Page } from "@playwright/test";
import { AUTH_PROFILE_STORAGE_KEY } from "../src/lib/auth/authConstants";
import {
  applyAuthenticatedProfileSession,
  E2E_PROFILE_USER,
  stubProfileSettingsApi,
} from "./helpers/authenticatedProfile";
import { setPublicBrowsingOverride } from "./publicBrowsingCookie";

const unverifiedUser = {
  ...E2E_PROFILE_USER,
  isEmailVerified: false,
};

async function stubUnverifiedEmailStatus(page: Page): Promise<void> {
  await page.addInitScript(
    ([key, user]) => {
      sessionStorage.setItem(key, JSON.stringify(user));
    },
    [AUTH_PROFILE_STORAGE_KEY, unverifiedUser] as const
  );

  const sessionBody = JSON.stringify({ user: unverifiedUser });
  await page.route("**/api/auth/session", async (route) => {
    await route.fulfill({
      status: 200,
      contentType: "application/json",
      body: sessionBody,
    });
  });
  await page.route("**/api/auth/refresh", async (route) => {
    await route.fulfill({
      status: 200,
      contentType: "application/json",
      body: sessionBody,
    });
  });
  await page.route("**/api/polybucket/api/auth/me**", async (route) => {
    await route.fulfill({
      status: 200,
      contentType: "application/json",
      body: JSON.stringify({
        ...unverifiedUser,
        role: "User",
        avatar: "",
        emailVerifiedAt: null,
        pendingEmail: null,
        emailVerificationRequired: true,
        emailDeliveryAvailable: true,
      }),
    });
  });
}

test.describe("Extensions smoke", { tag: "@fast" }, () => {
  test("renders an unknown extension path without a server error", async ({
    context,
    page,
  }) => {
    // Arrange
    await applyAuthenticatedProfileSession(context);
    await stubProfileSettingsApi(page);
    await setPublicBrowsingOverride(page, true);

    // Act
    const response = await page.goto("/ext/e2e-smoke");

    // Assert
    expect(response?.status() ?? 500).toBeLessThan(500);
    await expect(page).toHaveURL(/\/ext\/e2e-smoke/);
    await expect(page.getByRole("heading", { name: "Not Found" })).toBeVisible();
  });

  test("shows the email verification banner for an unverified user on upload", async ({
    context,
    page,
  }) => {
    // Arrange
    await page.route("**/api/polybucket/**", async (route) => {
      await route.fulfill({
        status: 200,
        contentType: "application/json",
        body: JSON.stringify({}),
      });
    });
    await applyAuthenticatedProfileSession(context);
    await stubProfileSettingsApi(page);
    await stubUnverifiedEmailStatus(page);
    await setPublicBrowsingOverride(page, true);

    // Act
    await page.goto("/models/upload");

    // Assert
    const banner = page.getByRole("region", { name: /email verification/i });
    await expect(banner).toBeVisible();
    await expect(banner).toContainText(/verify .+ to upload models/i);
    await expect(banner.getByRole("button", { name: /dismiss/i })).toHaveCount(0);
  });
});
