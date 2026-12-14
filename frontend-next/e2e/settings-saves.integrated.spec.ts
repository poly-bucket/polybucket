/**
 * Integrated settings saves against the real API.
 *
 * Requires a dev server that can reach the API, and:
 * - E2E_LOGIN_EMAIL
 * - E2E_LOGIN_PASSWORD
 * The account must already exist. Saving the bio overwrites that field
 * with a unique test string. This spec does not delete the account.
 */
import { test, expect } from "@playwright/test";
import { skipWithoutIntegratedCreds } from "./helpers/skipWithoutIntegratedCreds";
import { e2eName } from "./helpers/uniqueName";
import { loginAsTestUser } from "./loginTestUser";

test.describe("Integrated · Settings saves", { tag: "@integrated" }, () => {
  test.beforeEach(() => {
    skipWithoutIntegratedCreds();
  });

  test("keeps a saved profile bio after reload", async ({ page }) => {
    // Arrange
    const bio = e2eName("bio");
    await loginAsTestUser(page);
    await page.goto("/settings/profile");
    const bioField = page.getByPlaceholder(/tell us about yourself/i);
    await expect(bioField).toBeVisible();

    // Act
    await bioField.fill(bio);
    await page.getByRole("button", { name: "Save changes" }).click();

    // Assert
    await expect(page.getByText(/profile saved/i)).toBeVisible({ timeout: 15_000 });
    await page.reload();
    await expect(page.getByPlaceholder(/tell us about yourself/i)).toHaveValue(bio);
  });

  test("shows the active sessions section", async ({ page }) => {
    // Arrange
    await loginAsTestUser(page);
    await page.goto("/settings/security");
    await expect(page.getByRole("heading", { name: "Security" })).toBeVisible();

    // Act
    await page.getByRole("tab", { name: "Sessions" }).click();

    // Assert
    const sessions = page.getByRole("region", { name: "Active sessions" });
    await expect(sessions.getByRole("heading", { name: "Active sessions" })).toBeVisible();
    await expect(
      sessions
        .getByText("No active sessions found")
        .or(sessions.getByRole("button", { name: "Revoke" }).first())
    ).toBeVisible();
  });
});
