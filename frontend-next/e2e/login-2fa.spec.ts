import { test, expect } from "@playwright/test";
import {
  applyAuthenticatedProfileSession,
  E2E_PROFILE_USER,
} from "./helpers/authenticatedProfile";

const LOGIN_PATH = "/login";

test.describe("Login two-factor @fast", () => {
  test("shows authenticator step after password challenge", async ({ context, page }) => {
    let loginCalls = 0;
    await page.route("**/api/auth/login", async (route) => {
      loginCalls += 1;
      if (loginCalls === 1) {
        await route.fulfill({
          status: 200,
          contentType: "application/json",
          body: JSON.stringify({ requiresTwoFactor: true }),
        });
        return;
      }
      await applyAuthenticatedProfileSession(context, E2E_PROFILE_USER);
      await route.fulfill({
        status: 200,
        contentType: "application/json",
        body: JSON.stringify({
          user: E2E_PROFILE_USER,
          requiresTwoFactor: false,
        }),
      });
    });

    await page.goto(LOGIN_PATH);
    await page.getByLabel(/email or username/i).fill("user@example.com");
    await page.getByLabel(/^password$/i).fill("Password123!");
    await page.getByRole("button", { name: /sign in/i }).click();

    await expect(page.getByText(/enter your authenticator code/i)).toBeVisible();

    const otpInput = page.locator('input[inputmode="numeric"]').first();
    await expect(otpInput).toBeVisible();
    await otpInput.fill("123456");

    await expect(page).not.toHaveURL(/\/login$/);
  });

  test("accepts backup code flow when toggled", async ({ context, page }) => {
    let loginCalls = 0;
    await page.route("**/api/auth/login", async (route) => {
      loginCalls += 1;
      if (loginCalls === 1) {
        await route.fulfill({
          status: 200,
          contentType: "application/json",
          body: JSON.stringify({ requiresTwoFactor: true }),
        });
        return;
      }
      const body = route.request().postDataJSON() as { backupCode?: string };
      if (body.backupCode === "12345678") {
        await applyAuthenticatedProfileSession(context, E2E_PROFILE_USER);
        await route.fulfill({
          status: 200,
          contentType: "application/json",
          body: JSON.stringify({
            user: E2E_PROFILE_USER,
            requiresTwoFactor: false,
          }),
        });
        return;
      }
      await route.fulfill({ status: 401, body: "Invalid" });
    });

    await page.goto(LOGIN_PATH);
    await page.getByLabel(/email or username/i).fill("user@example.com");
    await page.getByLabel(/^password$/i).fill("Password123!");
    await page.getByRole("button", { name: /sign in/i }).click();

    await page.getByRole("button", { name: /use a backup code instead/i }).click();
    await page.getByLabel(/backup code/i).fill("12345678");
    await page.getByRole("button", { name: /^verify$/i }).click();

    await expect(page).not.toHaveURL(/\/login$/);
  });
});