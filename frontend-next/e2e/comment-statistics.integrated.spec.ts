/**
 * Integrated comment statistics, moderate-all, and bulk delete over the BFF.
 *
 * Requires a dev server that can reach the API, and:
 * - E2E_LOGIN_EMAIL
 * - E2E_LOGIN_PASSWORD
 * Moderator paths also need:
 * - E2E_MODERATOR_EMAIL
 * - E2E_MODERATOR_PASSWORD
 * Admin delete-all needs:
 * - E2E_ADMIN_EMAIL
 * - E2E_ADMIN_PASSWORD
 */
import { expect, test } from "@playwright/test";
import {
  hasAdminCredentials,
  hasModeratorCredentials,
  loginAsAdmin,
  loginAsModerator,
} from "./helpers/integratedCredentials";
import { fetchSiteAccessPolicy } from "./helpers/siteAccess";
import { skipWithoutIntegratedCreds } from "./helpers/skipWithoutIntegratedCreds";
import { e2eName } from "./helpers/uniqueName";
import { publishDisposableModel, type PublishedModel } from "./helpers/uploadWizard";
import { loginAsTestUser } from "./loginTestUser";

const BFF_API_PREFIX = "/api/polybucket/api";

type CommentStatisticsBody = {
  totalComments?: number;
  totalReplies?: number;
};

type CommentsPageBody = {
  comments?: unknown[];
  statistics?: CommentStatisticsBody;
};

test.describe("Integrated · Comment statistics and bulk operations", { tag: "@integrated" }, () => {
  test.describe.configure({ mode: "serial" });

  let published: PublishedModel | undefined;
  let authorUserId: string | undefined;

  function requirePublished(): PublishedModel {
    if (!published) {
      throw new Error("Published model fixture was not created");
    }
    return published;
  }

  test.beforeEach(() => {
    skipWithoutIntegratedCreds();
  });

  test("publishes a model and seeds comments with a reply", async ({ page }) => {
    test.setTimeout(120_000);

    // Arrange
    published = await publishDisposableModel(page);
    const policy = await fetchSiteAccessPolicy(page);
    test.skip(policy.modelCommentsAccess !== "Full", "modelCommentsAccess is not Full");
    await loginAsTestUser(page);
    const model = requirePublished();
    const rootText = e2eName("e2e-stats-root");

    // Act
    const createRoot = await page.request.post(`${BFF_API_PREFIX}/comments`, {
      data: {
        target: { targetId: model.modelId, targetType: "Model" },
        content: rootText,
      },
    });
    const rootBody = (await createRoot.json()) as { id?: string; authorId?: string };
    const createSecond = await page.request.post(`${BFF_API_PREFIX}/comments`, {
      data: {
        target: { targetId: model.modelId, targetType: "Model" },
        content: e2eName("e2e-stats-second"),
      },
    });
    const createReply = await page.request.post(`${BFF_API_PREFIX}/comments`, {
      data: {
        target: { targetId: model.modelId, targetType: "Model" },
        content: e2eName("e2e-stats-reply"),
        parentCommentId: rootBody.id,
      },
    });

    // Assert
    expect(createRoot.ok()).toBeTruthy();
    expect(createSecond.ok()).toBeTruthy();
    expect(createReply.ok()).toBeTruthy();
    expect(rootBody.authorId).toBeTruthy();
    authorUserId = rootBody.authorId;
  });

  test("returns matching statistics from the list and statistics endpoints", async ({ page }) => {
    test.skip(!published, "Model fixture was not created");
    await loginAsTestUser(page);
    const model = requirePublished();

    // Act
    const list = await page.request.get(
      `${BFF_API_PREFIX}/comments/target/model/${model.modelId}?page=1&pageSize=1`
    );
    const stats = await page.request.get(
      `${BFF_API_PREFIX}/comments/statistics/model/${model.modelId}`
    );

    // Assert
    expect(list.ok()).toBeTruthy();
    expect(stats.ok()).toBeTruthy();
    const listBody = (await list.json()) as CommentsPageBody;
    const statsBody = (await stats.json()) as CommentStatisticsBody;
    expect(listBody.statistics?.totalComments).toBe(2);
    expect(listBody.statistics?.totalReplies).toBe(1);
    expect(statsBody.totalComments).toBe(listBody.statistics?.totalComments);
    expect(statsBody.totalReplies).toBe(listBody.statistics?.totalReplies);
  });

  test("moderate-all hides the author's comments for later readers", async ({ page }) => {
    test.skip(
      !published || !authorUserId || !hasModeratorCredentials(),
      "Fixture or moderator credentials missing"
    );
    const model = requirePublished();
    const loggedIn = await loginAsModerator(page);
    test.skip(!loggedIn, "Moderator login failed");

    // Act
    const moderateAll = await page.request.post(
      `${BFF_API_PREFIX}/comments/user/${authorUserId}/moderate-all`,
      { data: { reason: "spam" } }
    );
    await loginAsTestUser(page);
    const list = await page.request.get(
      `${BFF_API_PREFIX}/comments/target/model/${model.modelId}`
    );

    // Assert
    expect(moderateAll.ok()).toBeTruthy();
    expect(list.ok()).toBeTruthy();
    const listBody = (await list.json()) as CommentsPageBody;
    expect(listBody.comments?.length ?? 0).toBe(0);
  });

  test("admin delete-all clears comments on the target", async ({ page }) => {
    test.skip(!published || !hasAdminCredentials(), "Fixture or admin credentials missing");
    const model = requirePublished();
    const loggedIn = await loginAsAdmin(page);
    test.skip(!loggedIn, "Admin login failed");

    // Act
    const deleted = await page.request.delete(
      `${BFF_API_PREFIX}/comments/target/model/${model.modelId}`
    );
    await loginAsTestUser(page);
    const list = await page.request.get(
      `${BFF_API_PREFIX}/comments/target/model/${model.modelId}`
    );

    // Assert
    expect(deleted.ok()).toBeTruthy();
    expect(list.ok()).toBeTruthy();
    const listBody = (await list.json()) as CommentsPageBody;
    expect(listBody.comments?.length ?? 0).toBe(0);
    expect(listBody.statistics?.totalComments ?? 0).toBe(0);
    expect(listBody.statistics?.totalReplies ?? 0).toBe(0);
  });
});