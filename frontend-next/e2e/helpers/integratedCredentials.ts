import type { Page } from "@playwright/test";
import { loginViaUi } from "./loginViaUi";

export function hasModeratorCredentials(): boolean {
  return Boolean(process.env.E2E_MODERATOR_EMAIL && process.env.E2E_MODERATOR_PASSWORD);
}

export function hasAdminCredentials(): boolean {
  return Boolean(process.env.E2E_ADMIN_EMAIL && process.env.E2E_ADMIN_PASSWORD);
}

export async function loginAsModerator(page: Page): Promise<boolean> {
  const email = process.env.E2E_MODERATOR_EMAIL;
  const password = process.env.E2E_MODERATOR_PASSWORD;
  if (!email || !password) {
    return false;
  }

  await loginViaUi(page, email, password);
  return true;
}

export async function loginAsAdmin(page: Page): Promise<boolean> {
  const email = process.env.E2E_ADMIN_EMAIL;
  const password = process.env.E2E_ADMIN_PASSWORD;
  if (!email || !password) {
    return false;
  }

  await loginViaUi(page, email, password);
  return true;
}
