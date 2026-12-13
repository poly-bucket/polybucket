import { test, expect } from "@playwright/test";
import { AUTH_SESSION_COOKIE } from "../src/lib/auth/authConstants";
import { skipWithoutIntegratedCreds } from "./helpers/skipWithoutIntegratedCreds";
import { loginAsTestUser } from "./loginTestUser";

test.describe("Auth session", { tag: "@integrated" }, () => {
  test.beforeEach(() => {
    skipWithoutIntegratedCreds();
  });

  test("signs in and shows an authenticated session", async ({ page }) => {
    // Arrange / Act
    await loginAsTestUser(page);

    // Assert
    await expect(page).not.toHaveURL(/\/login(?:\/|\?|$)/);
    await expect(page.getByRole("button", { name: "Account menu" })).toBeVisible();

    const cookies = await page.context().cookies();
    const session = cookies.find((cookie) => cookie.name === AUTH_SESSION_COOKIE);
    const sessionValue = session?.value ?? "";
    expect(sessionValue).toBeTruthy();
    expect(sessionValue).not.toBe("1");
    expect(sessionValue.length).toBeGreaterThan(20);
  });

  test("returns to the protected page after login", async ({ page }) => {
    // Arrange
    await page.goto("/my-models");
    await expect(page).toHaveURL(/\/login/);
    expect(page.url()).toContain("redirect=");

    // Act
    const email = process.env.E2E_LOGIN_EMAIL ?? "";
    const password = process.env.E2E_LOGIN_PASSWORD ?? "";
    await page.getByPlaceholder(/email or username/i).fill(email);
    await page.getByPlaceholder(/password/i).fill(password);
    await page.getByRole("button", { name: /sign in/i }).click();

    // Assert
    await page.waitForURL(/\/my-models/, { timeout: 30_000 });
    await expect(page.getByRole("heading", { name: "My Models" })).toBeVisible();
  });

  test("logs out and sends later visits to protected routes back to login", async ({ page }) => {
    // Arrange
    await loginAsTestUser(page);
    await expect(page.getByRole("button", { name: "Account menu" })).toBeVisible();

    // Act
    await page.getByRole("button", { name: "Account menu" }).click();
    await Promise.all([
      page.waitForResponse(
        (response) =>
          response.url().includes("/api/auth/logout") && response.request().method() === "POST"
      ),
      page.getByRole("button", { name: "Logout" }).click(),
    ]);

    // Assert
    await expect(page).toHaveURL(/\/login/);
    await page.goto("/settings");
    await expect(page).toHaveURL(/\/login/);
    expect(page.url()).toContain("redirect=");
  });

  test("keeps the session across dashboard and profile settings", async ({ page }) => {
    // Arrange
    await loginAsTestUser(page);

    // Act
    await page.goto("/dashboard");

    // Assert
    await expect(page).toHaveURL(/\/dashboard/);
    await expect(page.getByRole("heading", { name: "Dashboard" })).toBeVisible();

    // Act
    await page.goto("/settings/profile");

    // Assert
    await expect(page).toHaveURL(/\/settings\/profile/);
    await expect(page.getByRole("heading", { name: "Profile" })).toBeVisible();
  });
});
