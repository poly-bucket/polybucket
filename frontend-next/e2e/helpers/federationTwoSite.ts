import { expect, type Browser, type Page } from "@playwright/test";
import path from "node:path";
import { buildFederationInviteLink } from "../../src/lib/federation/inviteLink";
import { E2E_CUBE_STL } from "../fixtures/paths";
import { loginViaUi } from "./loginViaUi";
import { hasAdminCredentials } from "./integratedCredentials";
import { e2eName } from "./uniqueName";
import {
  attachStlFile,
  fillComposeMetadata,
  goToReviewStep,
  publishFromReview,
  expectUploadSuccess,
  gotoUploadWizard,
} from "./uploadWizard";

export const DEFAULT_SITE_A_HTTP = "http://localhost:12001";
export const DEFAULT_SITE_B_HTTP = "http://localhost:12003";
export const DEFAULT_SITE_A_HTTPS_PUBLIC = "https://host.docker.internal:12443";
export const DEFAULT_SITE_B_HTTPS_PUBLIC = "https://host.docker.internal:12002";

const VISIBLE_TIMEOUT = 60_000;

export function getSiteAHttpUrl(): string {
  return (process.env.FED_E2E_SITE_A_BASE_URL ?? DEFAULT_SITE_A_HTTP).replace(/\/$/, "");
}

export function getSiteBHttpUrl(): string {
  return (process.env.FED_E2E_SITE_B_HTTP_URL ?? DEFAULT_SITE_B_HTTP).replace(/\/$/, "");
}

export function getSiteAPublicHttpsUrl(): string {
  return (process.env.FED_E2E_SITE_A_PUBLIC_URL ?? DEFAULT_SITE_A_HTTPS_PUBLIC).replace(
    /\/$/,
    ""
  );
}

export function getSiteBPublicHttpsUrl(): string {
  return (process.env.FED_E2E_SITE_B_PUBLIC_URL ?? DEFAULT_SITE_B_HTTPS_PUBLIC).replace(
    /\/$/,
    ""
  );
}

export function getSiteBInviteCode(): string | undefined {
  return process.env.FED_E2E_SITE_B_INVITE_CODE?.trim() || undefined;
}

export function buildSiteBInviteLink(inviteCode: string): string {
  const link = buildFederationInviteLink(getSiteBPublicHttpsUrl(), inviteCode);
  if (!link) {
    throw new Error("Could not build site B invite link; check public URL and invite code");
  }
  return link;
}

export function shouldAutoPreparePeerSite(): boolean {
  return process.env.FED_E2E_SKIP_PEER_PREP !== "1";
}

export function hasFederationTwoSiteEnv(): boolean {
  if (!hasAdminCredentials()) {
    return false;
  }
  if (shouldAutoPreparePeerSite()) {
    return true;
  }
  return Boolean(getSiteBInviteCode() && getSiteBPublicHttpsUrl());
}

export function getSiteBInviteLink(): string | undefined {
  const code = getSiteBInviteCode();
  if (!code) {
    return undefined;
  }
  try {
    return buildSiteBInviteLink(code);
  } catch {
    return undefined;
  }
}

export async function saveEmailPublicSiteUrl(page: Page, publicUrl: string): Promise<void> {
  await page.goto("/admin/system?tab=email");
  await expect(page.getByRole("heading", { name: "System Settings" })).toBeVisible({
    timeout: VISIBLE_TIMEOUT,
  });
  const field = page.getByLabel("Public site URL");
  await field.fill(publicUrl);
  await page.getByRole("button", { name: "Save changes" }).click();
  await expect(page.getByText("Email settings saved")).toBeVisible({ timeout: VISIBLE_TIMEOUT });
}

export async function saveFederationInstance(page: Page, instanceName: string): Promise<void> {
  await page.goto("/admin/federation");
  await expect(page.getByRole("heading", { name: "Federation", exact: true })).toBeVisible({
    timeout: VISIBLE_TIMEOUT,
  });
  const federationToggle = page.getByLabel("Enable federation");
  if (!(await federationToggle.isChecked())) {
    await federationToggle.check();
  }
  await page.getByLabel("Instance name").fill(instanceName);
  await page.getByRole("button", { name: "Save changes" }).click();
  await expect(page.getByText("Federation settings saved")).toBeVisible({
    timeout: VISIBLE_TIMEOUT,
  });
}

export async function enableModelImportFederation(page: Page): Promise<void> {
  await page.goto("/admin/system");
  await expect(page.getByRole("heading", { name: "System Settings" })).toBeVisible({
    timeout: VISIBLE_TIMEOUT,
  });
  const advancedToggle = page.getByLabel("Show advanced options in admin");
  if (!(await advancedToggle.isChecked())) {
    await advancedToggle.check();
    await page.getByRole("button", { name: "Save changes" }).click();
    await expect(page.getByText("Site settings saved")).toBeVisible({
      timeout: VISIBLE_TIMEOUT,
    });
  }

  await page.goto("/admin/models");
  await expect(page.getByRole("heading", { name: "Model Settings" })).toBeVisible({
    timeout: VISIBLE_TIMEOUT,
  });
  await page.getByRole("button", { name: "Expand" }).click();
  const importToggle = page.getByLabel("Enable model import (federation)");
  if (!(await importToggle.isChecked())) {
    await importToggle.check();
    await page.getByRole("button", { name: "Save changes" }).first().click();
    await expect(page.getByText("Model configuration saved")).toBeVisible({
      timeout: VISIBLE_TIMEOUT,
    });
  }
}

export async function publishPublicModelAsAdmin(page: Page, title?: string): Promise<string> {
  const modelTitle = title ?? e2eName("fed-peer-model");
  await gotoUploadWizard(page);
  await attachStlFile(page, path.resolve(E2E_CUBE_STL));
  await fillComposeMetadata(page, {
    title: modelTitle,
    license: "MIT",
    visibility: "Public",
  });
  await goToReviewStep(page);
  await publishFromReview(page, { waitForCreate: true });
  await expectUploadSuccess(page, modelTitle);
  const modelId = page.url().match(/\/models\/([0-9a-f-]{36})/i)?.[1];
  if (!modelId) {
    throw new Error(`Published model URL did not include an id: ${page.url()}`);
  }
  return modelId;
}

export async function publishPrivateModelAsAdmin(page: Page, title?: string): Promise<string> {
  const modelTitle = title ?? e2eName("fed-peer-private");
  await gotoUploadWizard(page);
  await attachStlFile(page, path.resolve(E2E_CUBE_STL));
  await fillComposeMetadata(page, {
    title: modelTitle,
    license: "MIT",
    visibility: "Private",
  });
  await goToReviewStep(page);
  await publishFromReview(page, { waitForCreate: true });
  await expectUploadSuccess(page, modelTitle);
  const modelId = page.url().match(/\/models\/([0-9a-f-]{36})/i)?.[1];
  if (!modelId) {
    throw new Error(`Published model URL did not include an id: ${page.url()}`);
  }
  return modelTitle;
}

export async function preparePeerSite(browser: Browser): Promise<string> {
  const email = process.env.E2E_ADMIN_EMAIL;
  const password = process.env.E2E_ADMIN_PASSWORD;
  if (!email || !password) {
    throw new Error("Set E2E_ADMIN_EMAIL and E2E_ADMIN_PASSWORD");
  }

  const context = await browser.newContext({ baseURL: getSiteBHttpUrl() });
  await context.grantPermissions(["clipboard-read", "clipboard-write"]);
  const page = await context.newPage();
  try {
    await loginViaUi(page, email, password);
    await saveEmailPublicSiteUrl(page, getSiteBPublicHttpsUrl());
    await saveFederationInstance(page, "Federation E2E Site B");
    await page.getByLabel("Copy invite link").click();
    const inviteLink = (await page.evaluate(() => navigator.clipboard.readText())).trim();
    if (!inviteLink) {
      throw new Error("Site B federation invite link was empty after copy");
    }
    await publishPublicModelAsAdmin(page);
    await publishPrivateModelAsAdmin(page);
    return inviteLink;
  } finally {
    await context.close();
  }
}

export async function prepareImporterSite(page: Page): Promise<void> {
  await saveEmailPublicSiteUrl(page, getSiteAPublicHttpsUrl());
  await saveFederationInstance(page, "Federation E2E Site A");
  await enableModelImportFederation(page);
}