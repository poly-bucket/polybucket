/**
 * Integrated comment moderation and edit-any over the BFF.
 *
 * Requires a dev server that can reach the API, and:
 * - E2E_LOGIN_EMAIL
 * - E2E_LOGIN_PASSWORD
 * Moderator paths also need:
 * - E2E_MODERATOR_EMAIL
 * - E2E_MODERATOR_PASSWORD
 */
import { expect, test } from "@playwright/test";
import {
  hasModeratorCredentials,
  loginAsModerator,
} from "./helpers/integratedCredentials";
import { fetchSiteAccessPolicy } from "./helpers/siteAccess";
import { skipWithoutIntegratedCreds } from "./helpers/skipWithoutIntegratedCreds";
import { e2eName } from "./helpers/uniqueName";
import { publishDisposableModel, type PublishedModel } from "./helpers/uploadWizard";
import { loginAsTestUser } from "./loginTestUser";

const BFF_API_PREFIX = "/api/polybucket/api";

test.describe("Integrated · Comment ACL over BFF", { tag: "@integrated" }, () => {
  test.describe.configure({ mode: "serial" });

  let published: PublishedModel | undefined;
  let commentId: string | undefined;

  function requirePublished(): PublishedModel {
    if (!published) {
      throw new Error("Published model fixture was not created");
    }
    return published;
  }

  test.beforeEach(() => {
    skipWithoutIntegratedCreds();
  });

  test("publishes a disposable model and posts a comment", async ({ page }) => {
    test.setTimeout(120_000);

    // Arrange
    published = await publishDisposableModel(page);
    const policy = await fetchSiteAccessPolicy(page);
    test.skip(policy.modelCommentsAccess !== "Full", "modelCommentsAccess is not Full");
    await loginAsTestUser(page);
    const model = requirePublished();
    const commentText = e2eName("e2e-moderation-comment");

    // Act
    const create = await page.request.post(`${BFF_API_PREFIX}/comments`, {
      data: {
        target: { targetId: model.modelId, targetType: "Model" },
        content: commentText,
      },
    });

    // Assert
    expect(create.ok()).toBeTruthy();
    const body = (await create.json()) as { id?: string };
    expect(body.id).toBeTruthy();
    commentId = body.id;
  });

  test("denies a plain user comment moderation through the BFF", async ({ page }) => {
    test.skip(!commentId, "Comment fixture was not created");
    await loginAsTestUser(page);

    // Act
    const response = await page.request.post(`${BFF_API_PREFIX}/comments/${commentId}/moderate`, {
      data: { reason: "spam" },
    });

    // Assert
    expect(response.status()).toBe(403);
  });

  test("allows a moderator to hide the comment and block a later user read", async ({ page }) => {
    test.skip(!commentId || !hasModeratorCredentials(), "Comment or moderator credentials missing");
    const model = requirePublished();
    const loggedIn = await loginAsModerator(page);
    test.skip(!loggedIn, "Moderator login failed");

    // Act
    const moderate = await page.request.post(`${BFF_API_PREFIX}/comments/${commentId}/moderate`, {
      data: { reason: "spam" },
    });
    await loginAsTestUser(page);
    const read = await page.request.get(`${BFF_API_PREFIX}/comments/${commentId}`);

    // Assert
    expect(moderate.ok()).toBeTruthy();
    expect(read.status()).toBe(404);
    expect(model.modelId).toBeTruthy();
  });

  test("allows a moderator to edit another user's comment when edit-any applies", async ({ page }) => {
    test.skip(!published || !hasModeratorCredentials(), "Model or moderator credentials missing");
    const model = requirePublished();
    await loginAsTestUser(page);
    const policy = await fetchSiteAccessPolicy(page);
    test.skip(policy.modelCommentsAccess !== "Full", "modelCommentsAccess is not Full");

    const create = await page.request.post(`${BFF_API_PREFIX}/comments`, {
      data: {
        target: { targetId: model.modelId, targetType: "Model" },
        content: e2eName("e2e-edit-target"),
      },
    });
    expect(create.ok()).toBeTruthy();
    const created = (await create.json()) as { id: string };

    const loggedIn = await loginAsModerator(page);
    test.skip(!loggedIn, "Moderator login failed");

    // Act
    const update = await page.request.put(`${BFF_API_PREFIX}/comments/${created.id}`, {
      data: { content: e2eName("e2e-edit-any") },
    });

    // Assert
    expect(update.ok()).toBeTruthy();
    const body = (await update.json()) as { content?: string };
    expect(body.content).toContain("e2e-edit-any");
  });
});