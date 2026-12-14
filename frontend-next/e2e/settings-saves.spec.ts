import { test, expect, type Page } from "@playwright/test";
import {
  applyAuthenticatedProfileSession,
  installUserSettingsMutationCapture,
  stubProfileSettingsApi,
} from "./helpers/authenticatedProfile";

const UPLOAD_DEFAULTS_KEY = "polybucket.uploadDefaults.v1";

test.describe("Settings saves", { tag: "@fast" }, () => {
  test.beforeEach(async ({ context }) => {
    await applyAuthenticatedProfileSession(context);
  });

  test("saves a notification toggle", async ({ page }) => {
    // Arrange
    let settingsPut: Record<string, unknown> | null = null;
    await arrangeStubbedSettings(page, (body) => {
      settingsPut = body;
    });
    await page.goto("/settings/notifications");
    await expect(page.getByRole("link", { name: "Upload Model" })).toBeVisible({
      timeout: 15_000,
    });
    await expect(
      page.getByRole("heading", { name: "Notifications", exact: true })
    ).toBeVisible();
    await expect(
      page.getByRole("switch", { name: "Send me email notifications" })
    ).toBeVisible({ timeout: 15_000 });
    const mentions = page.getByRole("switch", { name: "Mentions" });
    await expect(mentions).toBeVisible();
    await expect(mentions).toBeChecked();

    // Act
    await expect(async () => {
      await mentions.click();
    }).toPass({ timeout: 15_000 });

    // Assert
    await expect(page.getByText(/notification settings saved/i)).toBeVisible({
      timeout: 15_000,
    });
    expect(settingsPut).not.toBeNull();
    expect(settingsPut!.notifyOnMentions).toBe(false);
  });

  test("saves upload content defaults on this device", async ({ page }) => {
    // Arrange
    await arrangeStubbedSettings(page);
    await page.goto("/settings/content");
    await expect(
      page.getByRole("heading", { name: "Model upload defaults" })
    ).toBeVisible();

    // Act
    await page.getByRole("radio", { name: "Unlisted" }).click();
    await page.getByRole("button", { name: "Save upload defaults" }).click();

    // Assert
    await expect(page.getByText(/upload defaults saved/i)).toBeVisible({
      timeout: 15_000,
    });
    const stored = await page.evaluate(
      (key) => window.localStorage.getItem(key),
      UPLOAD_DEFAULTS_KEY
    );
    expect(stored).toBeTruthy();
    expect(JSON.parse(stored!).privacy).toBe("Unlisted");
  });

  test("saves a display preference", async ({ page }) => {
    // Arrange
    let settingsPut: Record<string, unknown> | null = null;
    await arrangeStubbedSettings(page, (body) => {
      settingsPut = body;
    });
    const printersLoaded = page.waitForResponse(
      (response) => response.url().includes("/api/printers") && response.ok()
    );
    await page.goto("/settings/preferences");
    await printersLoaded;
    await expect(page.getByRole("radio", { name: "Dark" })).toHaveAttribute(
      "aria-checked",
      "true",
      { timeout: 15_000 }
    );

    // Act
    await expect(async () => {
      await page
        .getByRole("radiogroup", { name: "Theme" })
        .getByRole("radio", { name: "Light" })
        .click();
    }).toPass({ timeout: 15_000 });
    await page
      .locator("section")
      .filter({ has: page.getByRole("heading", { name: "Display", exact: true }) })
      .getByRole("button", { name: "Save changes" })
      .click();

    // Assert
    await expect(page.getByText(/display settings saved/i)).toBeVisible({
      timeout: 15_000,
    });
    expect(settingsPut).not.toBeNull();
    expect(settingsPut!.theme).toBe("light");
  });
});

async function arrangeStubbedSettings(
  page: Page,
  onPut?: (body: Record<string, unknown>) => void
): Promise<void> {
  await stubProfileSettingsApi(page);
  if (onPut) {
    await installUserSettingsMutationCapture(page, onPut);
  }
}
