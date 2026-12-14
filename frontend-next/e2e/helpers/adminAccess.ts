import { expect, type Page } from "@playwright/test";

const VISIBLE_TIMEOUT = 30_000;

export async function expectAdminDenied(page: Page): Promise<void> {
  await expect(page).toHaveURL((url) => url.pathname === "/dashboard", {
    timeout: VISIBLE_TIMEOUT,
  });
  await expect(
    page.getByRole("heading", { name: "Admin Control Panel" })
  ).toHaveCount(0);
  await expect(
    page.getByRole("heading", { name: "Analytics Dashboard" })
  ).toHaveCount(0);
}
