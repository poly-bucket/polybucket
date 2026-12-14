/**
 * Integrated profile tabs and authenticated dashboard.
 *
 * Requires a dev server that can reach the API, and:
 * - E2E_LOGIN_EMAIL
 * - E2E_LOGIN_PASSWORD
 * The other-user profile test also needs a different account:
 * - E2E_MODERATOR_EMAIL
 * - E2E_MODERATOR_PASSWORD
 * The accounts must already exist. This spec does not seed users.
 */
import { expect, test, type Page } from "@playwright/test";
import {
  hasModeratorCredentials,
  loginAsModerator,
} from "./helpers/integratedCredentials";
import { skipWithoutIntegratedCreds } from "./helpers/skipWithoutIntegratedCreds";
import { loginAsTestUser } from "./loginTestUser";

const PROFILE_TABS = [
  {
    label: /^Models\b/,
    tabId: "models",
    searchName: "Search models",
    settled: 'a[href^="/models/"]',
  },
  {
    label: /^Collections\b/,
    tabId: "collections",
    searchName: "Search collections",
    settled: 'a[href^="/collections/"]',
  },
  {
    label: /^Likes\b/,
    tabId: "likes",
    searchName: "Search liked models",
    emptyTitle: "No liked models yet",
    settled: 'a[href^="/models/"]',
  },
] as const;

async function readMyProfileHref(page: Page): Promise<string> {
  await page.getByRole("button", { name: "Account menu" }).click();
  const profileLink = page.getByRole("link", { name: "My Profile" });
  await expect(profileLink).toBeVisible();
  const href = await profileLink.getAttribute("href");
  await page
    .locator("div.fixed.inset-0")
    .filter({ has: profileLink })
    .locator("> div.absolute.inset-0")
    .click({ position: { x: 4, y: 4 } });
  await expect(profileLink).toBeHidden();
  if (!href || !/^\/profile\/[^/?#]+$/.test(href)) {
    throw new Error(`Expected a profile path from My Profile, got ${href}`);
  }
  return href;
}

async function openOwnProfile(page: Page): Promise<string> {
  await page.getByRole("button", { name: "Account menu" }).click();
  const profileLink = page.getByRole("link", { name: "My Profile" });
  const href = await profileLink.getAttribute("href");
  if (!href || !/^\/profile\/[^/?#]+$/.test(href)) {
    throw new Error(`Expected a profile path from My Profile, got ${href}`);
  }
  await profileLink.click();
  await page.waitForURL((url) => url.pathname === href);
  return href;
}

test.describe("Integrated · Profile & dashboard", { tag: "@integrated" }, () => {
  test.beforeEach(() => {
    skipWithoutIntegratedCreds();
  });

  test("loads the signed-in user's profile from the account menu", async ({ page }) => {
    // Arrange
    await loginAsTestUser(page);

    // Act
    const href = await openOwnProfile(page);

    // Assert
    expect(new URL(page.url()).pathname).toBe(href);
    await expect(page.getByRole("heading", { level: 1 })).toBeVisible({ timeout: 30_000 });
    await expect(page.getByRole("tablist", { name: "Profile sections" })).toBeVisible();
    await expect(page.getByRole("tab", { name: /^Models\b/ })).toBeVisible();
    await expect(page.getByRole("link", { name: "Edit Profile" })).toBeVisible();
  });

  test("loads Models, Collections, and Likes without an error state", async ({ page }) => {
    // Arrange
    await loginAsTestUser(page);
    await openOwnProfile(page);
    await expect(page.getByRole("tablist", { name: "Profile sections" })).toBeVisible({
      timeout: 30_000,
    });

    for (const tab of PROFILE_TABS) {
      // Act
      const tabButton = page.getByRole("tab", { name: tab.label });
      await tabButton.click();

      // Assert
      await expect(page).toHaveURL(new RegExp(`[?&]tab=${tab.tabId}(?:&|$)`));
      await expect(tabButton).toHaveAttribute("aria-selected", "true");
      const panel = page.locator("#profile-tabpanel");
      await expect(panel).toBeVisible();
      await expect(panel.getByRole("searchbox", { name: tab.searchName })).toBeVisible();
      const content =
        "emptyTitle" in tab
          ? panel.getByText(tab.emptyTitle, { exact: true }).or(panel.locator(tab.settled))
          : panel.locator(tab.settled);
      await expect(content.first()).toBeVisible({ timeout: 30_000 });
    }
  });

  test("hides owner edit controls on another user's profile", async ({ page }) => {
    test.skip(
      !hasModeratorCredentials(),
      "Set E2E_MODERATOR_EMAIL and E2E_MODERATOR_PASSWORD"
    );

    // Arrange
    await loginAsModerator(page);
    const otherProfilePath = await readMyProfileHref(page);
    await loginAsTestUser(page);
    const ownProfilePath = await readMyProfileHref(page);
    test.skip(
      ownProfilePath === otherProfilePath,
      "E2E login user and moderator user resolve to the same profile"
    );

    // Act
    await page.goto(otherProfilePath);

    // Assert
    const privateProfile = page.getByRole("heading", { name: "Profile is Private" });
    const profileHeading = page.getByRole("heading", { level: 1 });
    await expect(profileHeading.or(privateProfile)).toBeVisible({ timeout: 30_000 });
    test.skip(await privateProfile.isVisible(), "Moderator profile is private");
    await expect(page.getByRole("tablist", { name: "Profile sections" })).toBeVisible();
    await expect(page.getByRole("link", { name: "Edit Profile" })).toHaveCount(0);
    await expect(page.getByRole("button", { name: /^Follow(ing)?$/ })).toBeVisible();
  });

  test("shows recent models or an empty state on the dashboard", async ({ page }) => {
    // Arrange
    await loginAsTestUser(page);

    // Act
    await page.goto("/dashboard");

    // Assert
    await expect(page).toHaveURL(/\/dashboard/);
    await expect(page.getByRole("heading", { name: "Dashboard" })).toBeVisible();
    const recent = page.locator("section").filter({
      has: page.getByRole("heading", { name: "Recent Models", level: 2 }),
    });
    await expect(recent.getByRole("heading", { name: "Recent Models" })).toBeVisible({
      timeout: 30_000,
    });
    const settled = recent
      .getByText("No models yet.", { exact: true })
      .or(recent.locator('a[href^="/models/"]'));
    await expect(settled.first()).toBeVisible({ timeout: 30_000 });
    await expect(recent.getByRole("button", { name: "Retry" })).toHaveCount(0);
  });
});
