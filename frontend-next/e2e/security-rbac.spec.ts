import { test, expect } from "@playwright/test";
import { expectAdminDenied } from "./helpers/adminAccess";
import {
  hasModeratorCredentials,
  loginAsModerator,
} from "./helpers/integratedCredentials";
import { skipWithoutIntegratedCreds } from "./helpers/skipWithoutIntegratedCreds";

test.describe("Security RBAC", () => {
  test("redirects unauthenticated users from admin to login", async ({ page }) => {
    await page.goto("/admin");
    await expect(page).toHaveURL(/\/login/);
  });

  test("does not allow forgeable session marker for admin", async ({ page, context }) => {
    await context.addCookies([
      {
        name: "polybucket-session",
        value: "1",
        domain: "localhost",
        path: "/",
      },
    ]);
    await page.goto("/admin");
    await expect(page).toHaveURL(/\/login/);
  });
});

test.describe("Security RBAC · integrated", { tag: "@integrated" }, () => {
  test.beforeEach(() => {
    skipWithoutIntegratedCreds();
  });

  test("denies a moderator the admin area", async ({ page }) => {
    test.skip(
      !hasModeratorCredentials(),
      "Set E2E_MODERATOR_EMAIL and E2E_MODERATOR_PASSWORD"
    );

    // Arrange
    await loginAsModerator(page);

    // Act
    await page.goto("/admin");

    // Assert
    await expectAdminDenied(page);
  });
});
