/**
 * Batch 1 authorization boundaries through the Next.js BFF.
 *
 * Requires E2E_LOGIN_EMAIL / E2E_LOGIN_PASSWORD (normal user).
 * Optional: E2E_ADMIN_* and E2E_MODERATOR_* for elevated checks.
 */
import { expect, test } from "@playwright/test";
import {
  hasAdminCredentials,
  hasModeratorCredentials,
  loginAsAdmin,
  loginAsModerator,
} from "./helpers/integratedCredentials";
import { skipWithoutIntegratedCreds } from "./helpers/skipWithoutIntegratedCreds";
import { loginAsTestUser } from "./loginTestUser";

const BFF_API_PREFIX = "/api/polybucket/api";

const siteSettingsBody = {
  siteName: "E2E Site",
  contactEmail: "admin@polybucket.test",
  allowedFileTypes: ".stl,.obj",
  maxFileSizeBytes: 104857600,
  maxFilesPerUpload: 5,
  maxFailedLoginAttempts: 5,
  lockoutDurationMinutes: 15,
  passwordMinLength: 8,
  allowPublicBrowsing: true,
  enableFederation: false,
  instanceName: "",
  defaultUserRole: "User",
  disableEmailSettings: true,
};

test.describe("Integrated · Authorization batch 1", { tag: "@integrated" }, () => {
  test.beforeEach(() => {
    skipWithoutIntegratedCreds();
  });

  test("anonymous filament routes return 401", async ({ request }) => {
    // Arrange
    const id = "00000000-0000-0000-0000-000000000099";

    // Act
    const list = await request.get(`${BFF_API_PREFIX}/filaments`);
    const create = await request.post(`${BFF_API_PREFIX}/filaments`, {
      data: { manufacturer: "X", type: "Pla", color: "Red", diameter: "1.75" },
    });
    const byId = await request.get(`${BFF_API_PREFIX}/filaments/${id}`);

    // Assert
    expect(list.status()).toBe(401);
    expect(create.status()).toBe(401);
    expect(byId.status()).toBe(401);
  });

  test("normal user is allowed reads and denied privileged writes", async ({ page }) => {
    // Arrange
    await loginAsTestUser(page);
    const api = page.request;

    // Act
    const filamentsGet = await api.get(`${BFF_API_PREFIX}/filaments`);
    const filamentsPost = await api.post(`${BFF_API_PREFIX}/filaments`, {
      data: { manufacturer: "X", type: "Pla", color: "Red", diameter: "1.75" },
    });
    const pluginInstall = await api.post(`${BFF_API_PREFIX}/plugins/install`, {
      data: { source: "url", url: "https://example.com" },
    });
    const pluginDelete = await api.delete(`${BFF_API_PREFIX}/plugins/nonexistent`);
    const themeApply = await api.post(`${BFF_API_PREFIX}/plugins/themes/nonexistent/apply`, { data: {} });
    const modelStats = await api.get(`${BFF_API_PREFIX}/admin/models/statistics`);
    const auditLogs = await api.get(`${BFF_API_PREFIX}/admin/moderation/audit-logs`);
    const siteSettings = await api.post(`${BFF_API_PREFIX}/SystemSetup/site-settings`, {
      data: siteSettingsBody,
    });
    const applyStorage = await api.post(`${BFF_API_PREFIX}/SystemSetup/apply-storage`);

    // Assert
    expect(filamentsGet.status()).toBe(200);
    expect(filamentsPost.status()).toBe(403);
    expect(pluginInstall.status()).toBe(403);
    expect(pluginDelete.status()).toBe(403);
    expect(themeApply.status()).toBe(403);
    expect(modelStats.status()).toBe(403);
    expect(auditLogs.status()).toBe(403);
    expect(siteSettings.status()).toBe(403);
    expect(applyStorage.status()).toBe(403);
  });

  test("admin can read analytics and audit logs; validation still applies", async ({ page }) => {
    test.skip(!hasAdminCredentials(), "Set E2E_ADMIN_EMAIL and E2E_ADMIN_PASSWORD");

    // Arrange
    const loggedIn = await loginAsAdmin(page);
    test.skip(!loggedIn, "Admin login failed");
    const api = page.request;

    // Act
    const modelStats = await api.get(`${BFF_API_PREFIX}/admin/models/statistics`);
    const auditLogs = await api.get(`${BFF_API_PREFIX}/admin/moderation/audit-logs`);
    const untrustedInstall = await api.post(`${BFF_API_PREFIX}/plugins/install`, {
      data: { source: "github", url: "https://evil.com/github.com/o/r" },
    });
    const badRole = await api.post(`${BFF_API_PREFIX}/SystemSetup/site-settings`, {
      data: { ...siteSettingsBody, defaultUserRole: "NonexistentRoleE2E" },
    });

    // Assert
    expect(modelStats.status()).toBe(200);
    expect(auditLogs.status()).toBe(200);
    expect(untrustedInstall.status()).toBe(400);
    expect(badRole.status()).toBe(400);
  });

  test("moderator can read audit logs but not model statistics", async ({ page }) => {
    test.skip(!hasModeratorCredentials(), "Set E2E_MODERATOR_EMAIL and E2E_MODERATOR_PASSWORD");

    // Arrange
    const loggedIn = await loginAsModerator(page);
    test.skip(!loggedIn, "Moderator login failed");
    const api = page.request;

    // Act
    const auditLogs = await api.get(`${BFF_API_PREFIX}/admin/moderation/audit-logs`);
    const modelStats = await api.get(`${BFF_API_PREFIX}/admin/models/statistics`);

    // Assert
    expect(auditLogs.status()).toBe(200);
    expect(modelStats.status()).toBe(403);
  });
});