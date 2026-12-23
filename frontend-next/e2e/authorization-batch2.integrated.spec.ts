/**
 * Batch 2: permission-based admin UI and moderation entry (no JWT role-name gates).
 */
import { expect, test } from "@playwright/test";
import {
  hasAdminCredentials,
  loginAsAdmin,
} from "./helpers/integratedCredentials";
import { skipWithoutIntegratedCreds } from "./helpers/skipWithoutIntegratedCreds";
import { loginAsTestUser } from "./loginTestUser";

test.describe("Integrated · Authorization batch 2", { tag: "@integrated" }, () => {
  test.beforeEach(() => {
    skipWithoutIntegratedCreds();
  });

  test("normal user cannot reach admin shell", async ({ page }) => {
    await loginAsTestUser(page);
    await page.goto("/admin");
    await expect(page).toHaveURL(/\/dashboard/);
  });

  test("admin credentials reach admin shell when permitted", async ({ page }) => {
    test.skip(!hasAdminCredentials(), "E2E admin credentials required");
    await loginAsAdmin(page);
    await page.goto("/admin");
    await expect(page).toHaveURL(/\/admin/);
    await expect(page.getByRole("heading", { name: /Admin Control Panel/i })).toBeVisible();
  });

  test("moderation entry still uses permission queue, not role names alone", async ({ page }) => {
    await loginAsTestUser(page);
    await page.goto("/moderation");
    await expect(page).toHaveURL(/\/dashboard/);
  });
});