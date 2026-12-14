/**
 * Integrated admin route smoke.
 *
 * Requires a dev server that can reach the API, and:
 * - E2E_LOGIN_EMAIL
 * - E2E_LOGIN_PASSWORD
 * The login account must be a normal User without the Admin role.
 * Dashboard, users, and config-page coverage also needs:
 * - E2E_ADMIN_EMAIL
 * - E2E_ADMIN_PASSWORD
 * The admin account must already exist. This spec does not seed users.
 * Unauthenticated /admin coverage stays in security-rbac.spec.ts.
 */
import { expect, test } from "@playwright/test";
import { expectAdminDenied } from "./helpers/adminAccess";
import {
  hasAdminCredentials,
  loginAsAdmin,
} from "./helpers/integratedCredentials";
import { skipWithoutIntegratedCreds } from "./helpers/skipWithoutIntegratedCreds";
import { loginAsTestUser } from "./loginTestUser";

const VISIBLE_TIMEOUT = 30_000;

const CONFIG_PAGES = [
  { path: "/admin/system", heading: "System Settings" },
  { path: "/admin/auth", heading: "Authentication" },
  { path: "/admin/plugins", heading: "Plugins" },
] as const;

test.describe("Integrated · Admin smoke", { tag: "@integrated" }, () => {
  test.beforeEach(() => {
    skipWithoutIntegratedCreds();
  });

  test("denies a regular user the admin dashboard", async ({ page }) => {
    // Arrange
    await loginAsTestUser(page);

    // Act
    await page.goto("/admin/dashboard");

    // Assert
    await expectAdminDenied(page);
  });

  test("loads the admin dashboard", async ({ page }) => {
    test.skip(
      !hasAdminCredentials(),
      "Set E2E_ADMIN_EMAIL and E2E_ADMIN_PASSWORD"
    );

    // Arrange
    await loginAsAdmin(page);

    // Act
    await page.goto("/admin/dashboard");

    // Assert
    await expect(
      page.getByRole("heading", { name: "Admin Control Panel" })
    ).toBeVisible({ timeout: VISIBLE_TIMEOUT });
    await expect(
      page.getByRole("heading", { name: "Analytics Dashboard" })
    ).toBeVisible({ timeout: VISIBLE_TIMEOUT });
  });

  test("loads the users page", async ({ page }) => {
    test.skip(
      !hasAdminCredentials(),
      "Set E2E_ADMIN_EMAIL and E2E_ADMIN_PASSWORD"
    );

    // Arrange
    await loginAsAdmin(page);

    // Act
    await page.goto("/admin/users");

    // Assert
    await expect(
      page.getByRole("heading", { name: "Admin Control Panel" })
    ).toBeVisible({ timeout: VISIBLE_TIMEOUT });
    await expect(
      page.getByRole("heading", { name: "User Management" })
    ).toBeVisible({ timeout: VISIBLE_TIMEOUT });
    await expect(
      page.getByRole("button", { name: "Refresh", exact: true })
    ).toBeVisible();
  });

  test("loads system, auth, and plugins pages", async ({ page }) => {
    test.skip(
      !hasAdminCredentials(),
      "Set E2E_ADMIN_EMAIL and E2E_ADMIN_PASSWORD"
    );

    // Arrange
    await loginAsAdmin(page);

    for (const route of CONFIG_PAGES) {
      // Act
      await page.goto(route.path);

      // Assert
      await expect(
        page.getByRole("heading", { name: "Admin Control Panel" })
      ).toBeVisible({ timeout: VISIBLE_TIMEOUT });
      await expect(
        page.getByRole("heading", { name: route.heading, exact: true })
      ).toBeVisible({ timeout: VISIBLE_TIMEOUT });
    }
  });
});
