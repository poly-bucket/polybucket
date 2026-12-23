/**
 * Integrated comment target privacy.
 *
 * Requires E2E_LOGIN_EMAIL and E2E_LOGIN_PASSWORD, plus an API reachable from the dev server.
 * Registers a one-off stranger when public registration is enabled.
 */
import { test, expect } from "@playwright/test";
import { skipWithoutIntegratedCreds } from "./helpers/skipWithoutIntegratedCreds";
import { fetchSiteAccessPolicy } from "./helpers/siteAccess";
import { e2eName } from "./helpers/uniqueName";
import {
  attachStlFile,
  expectUploadSuccess,
  fillComposeMetadata,
  goToReviewStep,
  loginAndOpenUpload,
  publishFromReview,
} from "./helpers/uploadWizard";

const STRANGER_PASSWORD = "Password123!";

async function registerStranger(
  request: import("@playwright/test").APIRequestContext,
  baseURL: string
): Promise<string | null> {
  const email = `${e2eName("e2e-stranger")}@polybucket.test`;
  const username = email.split("@")[0]!.slice(0, 24);
  const register = await request.post(`${baseURL}/api/polybucket/api/auth/register`, {
    data: {
      email,
      username,
      password: STRANGER_PASSWORD,
      confirmPassword: STRANGER_PASSWORD,
    },
  });
  if (register.status() === 403) {
    return null;
  }
  expect(register.ok()).toBeTruthy();

  const login = await request.post(`${baseURL}/api/polybucket/api/auth/login`, {
    data: { email, password: STRANGER_PASSWORD },
  });
  expect(login.ok()).toBeTruthy();
  const body = (await login.json()) as { accessToken?: string; token?: string };
  return body.accessToken ?? body.token ?? null;
}

test.describe("Integrated · Comment target privacy", { tag: "@integrated" }, () => {
  test.beforeEach(() => {
    skipWithoutIntegratedCreds();
  });

  test("blocks a stranger from listing or creating comments on a private model", async ({
    page,
    request,
    baseURL,
  }) => {
    test.setTimeout(180_000);

    // Arrange — owner publishes a private model and posts a comment
    const modelTitle = e2eName("e2e-private-comments");
    await loginAndOpenUpload(page);
    await attachStlFile(page);
    await fillComposeMetadata(page, {
      title: modelTitle,
      license: "MIT",
      visibility: "Private",
    });
    await goToReviewStep(page);
    await publishFromReview(page);
    await expectUploadSuccess(page, modelTitle);

    const modelUrl = page.url();
    const modelId = modelUrl.match(/\/models\/([0-9a-f-]{36})/i)?.[1];
    expect(modelId).toBeTruthy();

    const policy = await fetchSiteAccessPolicy(page);
    test.skip(policy.modelCommentsAccess === "Hidden", "modelCommentsAccess is Hidden");
    test.skip(
      policy.modelCommentsAccess !== "Full",
      "modelCommentsAccess is ReadOnly; owner cannot post comments"
    );

    const commentText = e2eName("owner-comment");
    await page.getByRole("textbox", { name: /write a comment/i }).fill(commentText);
    await page.getByRole("button", { name: "Post comment" }).click();
    await expect(page.getByRole("article", { name: /comment by/i })).toContainText(commentText);

    const token = await registerStranger(request, baseURL);
    test.skip(!token, "public registration is disabled; cannot create a stranger account");

    // Act — stranger hits comment APIs directly
    const headers = { Authorization: `Bearer ${token}` };
    const list = await request.get(
      `${baseURL}/api/polybucket/api/comments/target/model/${modelId}`,
      { headers }
    );
    const create = await request.post(`${baseURL}/api/polybucket/api/comments`, {
      headers,
      data: {
        target: { targetId: modelId, targetType: "Model" },
        content: "should not stick",
      },
    });

    // Assert
    expect(list.status()).toBe(404);
    expect(create.status()).toBe(404);
  });
});