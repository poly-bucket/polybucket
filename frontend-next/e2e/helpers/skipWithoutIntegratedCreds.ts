import { test } from "@playwright/test";
import { hasE2ECredentials } from "../loginTestUser";

export function skipWithoutIntegratedCreds(): void {
  test.skip(!hasE2ECredentials(), "Set E2E_LOGIN_EMAIL and E2E_LOGIN_PASSWORD");
}
