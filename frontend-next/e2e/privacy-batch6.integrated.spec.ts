/**
 * Batch 6: privacy and PII hardening on user lookup and collection reads.
 */
import { expect, test } from "@playwright/test";
import { skipWithoutIntegratedCreds } from "./helpers/skipWithoutIntegratedCreds";
import { loginAsTestUser } from "./loginTestUser";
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

async function bearerFromLogin(
  request: import("@playwright/test").APIRequestContext,
  baseURL: string,
  email: string,
  password: string
): Promise<string | null> {
  const login = await request.post(`${baseURL}/api/polybucket/api/auth/login`, {
    data: { email, password },
  });
  if (!login.ok()) {
    return null;
  }
  const body = (await login.json()) as { accessToken?: string; token?: string };
  return body.accessToken ?? body.token ?? null;
}

async function registerStranger(
  request: import("@playwright/test").APIRequestContext,
  baseURL: string
): Promise<{ token: string; userId: string } | null> {
  const email = `${e2eName("e2e-b6-stranger")}@polybucket.test`;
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

  const token = await bearerFromLogin(request, baseURL, email, STRANGER_PASSWORD);
  if (!token) {
    return null;
  }
  const profile = await request.get(`${baseURL}/api/polybucket/api/users/profile/${username}`, {
    headers: { Authorization: `Bearer ${token}` },
  });
  if (!profile.ok()) {
    return null;
  }
  const profileJson = (await profile.json()) as { id?: string };
  if (!profileJson.id) {
    return null;
  }
  return { token, userId: profileJson.id };
}

test.describe("Integrated · Privacy batch 6", { tag: "@integrated" }, () => {
  test.beforeEach(() => {
    skipWithoutIntegratedCreds();
  });

  test("GET /api/users/{id} does not expose email to another user when ShowEmail is false", async ({
    page,
    request,
    baseURL,
  }) => {
    const loggedIn = await loginAsTestUser(page);
    test.skip(!loggedIn, "E2E login credentials required");

    const ownerEmail = process.env.E2E_LOGIN_EMAIL!;
    const ownerPassword = process.env.E2E_LOGIN_PASSWORD!;
    const ownerToken = await bearerFromLogin(request, baseURL!, ownerEmail, ownerPassword);
    expect(ownerToken).toBeTruthy();

    const ownerProfile = await request.get(
      `${baseURL}/api/polybucket/api/users/profile/by-username/${ownerEmail.split("@")[0]}`,
      { headers: { Authorization: `Bearer ${ownerToken}` } }
    );
    const ownerId =
      (await ownerProfile.json() as { id?: string }).id ??
      (await request
        .get(`${baseURL}/api/polybucket/api/users/settings`, {
          headers: { Authorization: `Bearer ${ownerToken}` },
        })
        .then(async (r) => ((await r.json()) as { userId?: string }).userId));

    expect(ownerId).toBeTruthy();

    const stranger = await registerStranger(request, baseURL!);
    test.skip(!stranger, "public registration is disabled; cannot create a stranger account");

    const lookup = await request.get(`${baseURL}/api/polybucket/api/users/${ownerId}`, {
      headers: { Authorization: `Bearer ${stranger!.token}` },
    });
    expect(lookup.ok()).toBeTruthy();
    const body = (await lookup.json()) as { email?: string | null };
    expect(body.email == null || body.email === "").toBeTruthy();
  });

  test("public collection omits another user's private model from API payload", async ({
    page,
    request,
    baseURL,
  }) => {
    test.setTimeout(180_000);

    const loggedIn = await loginAsTestUser(page);
    test.skip(!loggedIn, "E2E login credentials required");

    const ownerEmail = process.env.E2E_LOGIN_EMAIL!;
    const ownerPassword = process.env.E2E_LOGIN_PASSWORD!;
    const ownerToken = await bearerFromLogin(request, baseURL!, ownerEmail, ownerPassword);
    expect(ownerToken).toBeTruthy();

    const privateTitle = e2eName("e2e-b6-private");
    await loginAndOpenUpload(page);
    await attachStlFile(page);
    await fillComposeMetadata(page, {
      title: privateTitle,
      license: "MIT",
      visibility: "Private",
    });
    await goToReviewStep(page);
    await publishFromReview(page);
    await expectUploadSuccess(page, privateTitle);

    const modelId = page.url().match(/\/models\/([0-9a-f-]{36})/i)?.[1];
    expect(modelId).toBeTruthy();

    const createCollection = await request.post(`${baseURL}/api/polybucket/api/collections`, {
      headers: { Authorization: `Bearer ${ownerToken}` },
      data: { name: e2eName("e2e-b6-col"), visibility: "Public" },
    });
    expect(createCollection.ok()).toBeTruthy();
    const collectionId = (await createCollection.json() as { id: string }).id;

    const link = await request.post(
      `${baseURL}/api/polybucket/api/collections/${collectionId}/models/${modelId}`,
      { headers: { Authorization: `Bearer ${ownerToken}` } }
    );
    expect(link.status()).toBe(204);

    const stranger = await registerStranger(request, baseURL!);
    test.skip(!stranger, "public registration is disabled; cannot create a stranger account");

    const view = await request.get(`${baseURL}/api/polybucket/api/collections/${collectionId}`, {
      headers: { Authorization: `Bearer ${stranger!.token}` },
    });
    expect(view.ok()).toBeTruthy();
    const payload = await view.text();
    expect(payload).not.toContain(privateTitle);
  });
});