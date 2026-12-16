import { expect, test } from "@playwright/test";
import {
  applyAuthenticatedProfileSession,
  stubProfileSettingsApi,
} from "./helpers/authenticatedProfile";
import { setPublicBrowsingOverride } from "./publicBrowsingCookie";

test.describe("Mobile header", { tag: "@fast" }, () => {
  test("opens search and the account menu at a narrow width", async ({ context, page }) => {
    // Arrange
    await applyAuthenticatedProfileSession(context);
    await stubProfileSettingsApi(page);
    await setPublicBrowsingOverride(page, true);

    // Act
    await page.goto("/dashboard");
    await page.getByRole("button", { name: "Search", exact: true }).click();

    // Assert
    const dialog = page.getByRole("dialog", { name: "Search" });
    await expect(dialog).toBeVisible();

    // Act
    await page.keyboard.press("Escape");

    // Assert
    await expect(dialog).toBeHidden();

    // Act
    await page.getByRole("button", { name: "Account menu" }).click();

    // Assert
    await expect(page.getByRole("link", { name: "My Profile" })).toBeVisible();
  });
});
