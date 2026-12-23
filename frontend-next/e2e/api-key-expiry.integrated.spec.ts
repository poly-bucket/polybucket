/**
 * API key creation rejects a past expiration timestamp.
 */
import { expect, test } from "@playwright/test";
import {
  hasAdminCredentials,
  loginAsAdmin,
} from "./helpers/integratedCredentials";

const BFF_API_PREFIX = "/api/polybucket/api";

test.describe("Integrated · API key expiry", { tag: "@integrated" }, () => {
  test("rejects create with a past expiresAt", async ({ page }) => {
    test.skip(!hasAdminCredentials(), "Set E2E_ADMIN_EMAIL and E2E_ADMIN_PASSWORD");

    const loggedIn = await loginAsAdmin(page);
    test.skip(!loggedIn, "Admin login failed");

    const past = new Date(Date.now() - 60 * 60 * 1000).toISOString();

    // Act
    const response = await page.request.post(`${BFF_API_PREFIX}/api-keys`, {
      data: {
        name: "e2e-past-expiry",
        scopes: ["catalog.read"],
        expiresAt: past,
      },
    });

    // Assert
    expect(response.status()).toBe(400);
  });
});