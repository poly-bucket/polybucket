import { test, expect, type Page } from "@playwright/test";
import { AUTH_SESSION_COOKIE } from "../src/lib/auth/authConstants";
import { loginViaUi } from "./helpers/loginViaUi";
import { hasE2ECredentials } from "./loginTestUser";

function readLoginCredentials(): { email: string; password: string } {
  const email = process.env.E2E_LOGIN_EMAIL;
  const password = process.env.E2E_LOGIN_PASSWORD;
  if (!email || !password) {
    throw new Error("Set E2E_LOGIN_EMAIL and E2E_LOGIN_PASSWORD");
  }
  return { email, password };
}

async function signInAsTestUser(page: Page): Promise<void> {
  const { email, password } = readLoginCredentials();
  await loginViaUi(page, email, password);
}

test.describe("Auth session", { tag: "@integrated" }, () => {
  test.beforeEach(() => {
    test.skip(!hasE2ECredentials(), "Set E2E_LOGIN_EMAIL and E2E_LOGIN_PASSWORD");
  });

  test("signs in and shows an authenticated session", async ({ page }) => {
    // Arrange / Act
    await signInAsTestUser(page);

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
    const { email, password } = readLoginCredentials();
    await page.getByPlaceholder(/email or username/i).fill(email);
    await page.getByPlaceholder(/password/i).fill(password);
    await page.getByRole("button", { name: /sign in/i }).click();

    // Assert
    await page.waitForURL(/\/my-models/, { timeout: 30_000 });
    await expect(page.getByRole("heading", { name: "My Models" })).toBeVisible();
  });

  test("logs out and sends later visits to protected routes back to login", async ({ page }) => {
    // Arrange
    await signInAsTestUser(page);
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
    await signInAsTestUser(page);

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
