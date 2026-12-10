/**
 * Integrated login credentials.
 *
 * Required (`hasE2ECredentials` / `loginAsTestUser`):
 * - E2E_LOGIN_EMAIL
 * - E2E_LOGIN_PASSWORD
 * The account must exist in the API behind the dev server. Use a normal User
 * role so later slices can assert that this account is denied moderator and admin routes.
 *
 * Optional role accounts (`e2e/helpers/integratedCredentials.ts`):
 * - E2E_MODERATOR_EMAIL / E2E_MODERATOR_PASSWORD
 * - E2E_ADMIN_EMAIL / E2E_ADMIN_PASSWORD
 *
 * This slice does not seed users. Set the variables locally or in CI.
 */
import type { Page } from "@playwright/test";
import { loginViaUi } from "./helpers/loginViaUi";

export function hasE2ECredentials(): boolean {
  return Boolean(process.env.E2E_LOGIN_EMAIL && process.env.E2E_LOGIN_PASSWORD);
}

export async function loginAsTestUser(page: Page): Promise<boolean> {
  const email = process.env.E2E_LOGIN_EMAIL;
  const password = process.env.E2E_LOGIN_PASSWORD;
  if (!email || !password) {
    return false;
  }

  await loginViaUi(page, email, password);
  return true;
}
