import { test, expect } from "@playwright/test";
import { skipWithoutIntegratedCreds } from "./helpers/skipWithoutIntegratedCreds";

const hasDedicatedTwoFactorUser =
  Boolean(process.env.E2E_2FA_LOGIN_EMAIL) && Boolean(process.env.E2E_2FA_LOGIN_PASSWORD);

test.describe("Login two-factor @integrated", () => {
  test.beforeEach(() => {
    skipWithoutIntegratedCreds();
    test.skip(!hasDedicatedTwoFactorUser, "Set E2E_2FA_LOGIN_EMAIL and E2E_2FA_LOGIN_PASSWORD for 2FA integrated login.");
  });

  test("password-only dedicated user can reach dashboard without 2FA challenge", async ({ page }) => {
    await page.goto("/login");
    await page.getByLabel(/email or username/i).fill(process.env.E2E_2FA_LOGIN_EMAIL!);
    await page.getByLabel(/^password$/i).fill(process.env.E2E_2FA_LOGIN_PASSWORD!);
    await page.getByRole("button", { name: /sign in/i }).click();
    await expect(page).not.toHaveURL(/\/login/, { timeout: 20000 });
  });
});