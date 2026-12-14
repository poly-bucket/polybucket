/**
 * Integrated moderation route smoke.
 *
 * Requires a dev server that can reach the API, and:
 * - E2E_LOGIN_EMAIL
 * - E2E_LOGIN_PASSWORD
 * The login account must be a normal User without moderation access.
 * Queue, reports, and audit-log coverage also needs:
 * - E2E_MODERATOR_EMAIL
 * - E2E_MODERATOR_PASSWORD
 * The moderator account must already exist and be allowed into the model queue.
 * This spec does not seed users and does not approve or reject models.
 */
import { expect, test, type Page } from "@playwright/test";
import {
  hasModeratorCredentials,
  loginAsModerator,
} from "./helpers/integratedCredentials";
import { skipWithoutIntegratedCreds } from "./helpers/skipWithoutIntegratedCreds";
import { loginAsTestUser } from "./loginTestUser";

const VISIBLE_TIMEOUT = 30_000;

async function expectModerationDenied(page: Page): Promise<void> {
  await expect(page).toHaveURL((url) => url.pathname === "/dashboard", {
    timeout: VISIBLE_TIMEOUT,
  });
  await expect(
    page.getByRole("heading", { name: "Moderation Control Panel" })
  ).toHaveCount(0);
  await expect(page.getByRole("tab", { name: /^Queue/ })).toHaveCount(0);
  await expect(page.getByRole("tab", { name: /^Approved$/ })).toHaveCount(0);
}

test.describe("Integrated · Moderation smoke", { tag: "@integrated" }, () => {
  test.beforeEach(() => {
    skipWithoutIntegratedCreds();
  });

  test("denies a regular user the moderation queue", async ({ page }) => {
    // Arrange
    await loginAsTestUser(page);

    // Act
    await page.goto("/moderation");

    // Assert
    await expectModerationDenied(page);
  });

  test("loads the model queue for a moderator", async ({ page }) => {
    test.skip(
      !hasModeratorCredentials(),
      "Set E2E_MODERATOR_EMAIL and E2E_MODERATOR_PASSWORD"
    );

    // Arrange
    await loginAsModerator(page);

    // Act
    await page.goto("/moderation/models");

    // Assert
    await expect(
      page.getByRole("heading", { name: "Moderation Control Panel" })
    ).toBeVisible({ timeout: VISIBLE_TIMEOUT });
    await expect(page.getByRole("tab", { name: /^Queue/ })).toBeVisible();
    await expect(page.getByRole("tab", { name: /^Approved$/ })).toBeVisible();
    await expect(page.getByRole("tab", { name: /^Rejected$/ })).toBeVisible();
    await expect(page.locator("[aria-busy='true']")).toHaveCount(0, {
      timeout: VISIBLE_TIMEOUT,
    });
    await expect(
      page
        .getByText("The queue is empty")
        .or(page.getByText("The queue did not load."))
        .or(page.getByText("Open a model to inspect it"))
    ).toBeVisible();
  });

  test("loads the reports page for a moderator", async ({ page }) => {
    test.skip(
      !hasModeratorCredentials(),
      "Set E2E_MODERATOR_EMAIL and E2E_MODERATOR_PASSWORD"
    );

    // Arrange
    await loginAsModerator(page);

    // Act
    await page.goto("/moderation/reports");

    // Assert
    await expect(
      page.getByRole("heading", { name: "Moderation Control Panel" })
    ).toBeVisible({ timeout: VISIBLE_TIMEOUT });
    await expect(
      page.getByRole("heading", { name: "Reports Dashboard" })
    ).toBeVisible({ timeout: VISIBLE_TIMEOUT });
  });

  test("loads audit logs for a moderator", async ({ page }) => {
    test.skip(
      !hasModeratorCredentials(),
      "Set E2E_MODERATOR_EMAIL and E2E_MODERATOR_PASSWORD"
    );

    // Arrange
    await loginAsModerator(page);

    // Act
    await page.goto("/moderation/audit-logs");

    // Assert
    await expect(
      page.getByRole("heading", { name: "Moderation Control Panel" })
    ).toBeVisible({ timeout: VISIBLE_TIMEOUT });
    await expect(
      page.getByRole("heading", { name: "Moderation Audit Logs" })
    ).toBeVisible({ timeout: VISIBLE_TIMEOUT });
  });
});
