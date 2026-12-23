import { test, expect } from "@playwright/test";
import {
  applyAuthenticatedProfileSession,
  E2E_PROFILE_USER,
} from "./helpers/authenticatedProfile";

const SECURITY_TWO_FACTOR_PATH = "/settings/security?tab=two-factor";

test.describe("Settings two-factor @fast", () => {
  test.beforeEach(async ({ page }) => {
    await applyAuthenticatedProfileSession(page, E2E_PROFILE_USER);
    await page.route("**/api/polybucket/api/auth/2fa/status**", async (route) => {
      await route.fulfill({
        status: 200,
        contentType: "application/json",
        body: JSON.stringify({
          isInitialized: true,
          isEnabled: false,
          remainingBackupCodes: 0,
        }),
      });
    });
  });

  test("shows backup codes dialog after enable succeeds", async ({ page }) => {
    await page.route("**/api/polybucket/api/auth/2fa/enable**", async (route) => {
      await route.fulfill({
        status: 200,
        contentType: "application/json",
        body: JSON.stringify({
          success: true,
          message: "Two-factor authentication enabled successfully",
          backupCodes: ["11111111", "22222222"],
        }),
      });
    });

    await page.goto(SECURITY_TWO_FACTOR_PATH);
    await page.getByRole("button", { name: /^enable 2fa$/i }).click();
    await page.getByPlaceholder("000000").fill("123456");
    await page.getByRole("button", { name: /^enable 2fa$/i }).click();

    await expect(page.getByText(/backup codes/i)).toBeVisible({ timeout: 15000 });
    await expect(page.getByText("11111111")).toBeVisible();
  });
});