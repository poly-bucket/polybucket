/**
 * Integrated federation admin route smoke.
 *
 * Requires a dev server that can reach the API, and:
 * - E2E_LOGIN_EMAIL
 * - E2E_LOGIN_PASSWORD
 * The login account must be a normal User without the Admin role.
 * Admin page coverage also needs:
 * - E2E_ADMIN_EMAIL
 * - E2E_ADMIN_PASSWORD
 * The admin account must already exist. This spec does not seed users.
 * This spec does not add a peer, start a handshake, sync, or import a model.
 * Peer-to-peer calls need two running sites and are not covered here.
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

test.describe("Integrated · Federation smoke", { tag: "@integrated" }, () => {
  test.beforeEach(() => {
    skipWithoutIntegratedCreds();
  });

  test("denies a regular user the federation page", async ({ page }) => {
    // Arrange
    await loginAsTestUser(page);

    // Act
    await page.goto("/admin/federation");

    // Assert
    await expectAdminDenied(page);
  });

  test("loads the federation page with its three sections for an admin", async ({
    page,
  }) => {
    test.skip(
      !hasAdminCredentials(),
      "Set E2E_ADMIN_EMAIL and E2E_ADMIN_PASSWORD"
    );

    // Arrange
    await loginAsAdmin(page);

    // Act
    await page.goto("/admin/federation");

    // Assert
    await expect(
      page.getByRole("heading", { name: "Admin Control Panel" })
    ).toBeVisible({ timeout: VISIBLE_TIMEOUT });
    await expect(
      page.getByRole("heading", { name: "Federation", exact: true })
    ).toBeVisible({ timeout: VISIBLE_TIMEOUT });
    await expect(page.getByRole("tab", { name: "Instances" })).toBeVisible();
    await expect(page.getByRole("tab", { name: "Catalog" })).toBeVisible();
    await expect(page.getByRole("tab", { name: "Handshakes" })).toBeVisible();
  });

  test("shows the staged catalog guidance on the Catalog tab for an admin", async ({
    page,
  }) => {
    test.skip(
      !hasAdminCredentials(),
      "Set E2E_ADMIN_EMAIL and E2E_ADMIN_PASSWORD"
    );

    // Arrange
    await loginAsAdmin(page);
    await page.goto("/admin/federation");

    // Act
    await page.getByRole("tab", { name: "Catalog" }).click();

    // Assert
    await expect(
      page.getByRole("heading", { name: "Staged Remote Catalog" })
    ).toBeVisible({ timeout: VISIBLE_TIMEOUT });
    await expect(page.getByRole("button", { name: "Import all" })).toBeVisible();
  });
});
