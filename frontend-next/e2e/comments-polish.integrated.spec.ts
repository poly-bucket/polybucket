/**
 * Integrated comment polish flows (report categories, unsupported targets).
 *
 * Requires a dev server that can reach the API, and:
 * - E2E_LOGIN_EMAIL
 * - E2E_LOGIN_PASSWORD
 */
import { expect, test } from "@playwright/test";
import { fetchSiteAccessPolicy } from "./helpers/siteAccess";
import { skipWithoutIntegratedCreds } from "./helpers/skipWithoutIntegratedCreds";
import { e2eName } from "./helpers/uniqueName";
import { publishDisposableModel, type PublishedModel } from "./helpers/uploadWizard";
import { loginAsTestUser } from "./loginTestUser";

const BFF_API_PREFIX = "/api/polybucket/api";

test.describe("Integrated · Comments polish", { tag: "@integrated" }, () => {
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

  test("publishes a model and creates a comment to report", async ({ page }) => {
    test.setTimeout(120_000);

    // Arrange
    published = await publishDisposableModel(page);
    const policy = await fetchSiteAccessPolicy(page);
    test.skip(policy.modelCommentsAccess !== "Full", "modelCommentsAccess is not Full");
    await loginAsTestUser(page);
    const model = requirePublished();
    const commentText = e2eName("e2e-report-comment");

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

  test("stores a categorized comment report through the BFF", async ({ page }) => {
    test.skip(!commentId, "Comment fixture was not created");
    await loginAsTestUser(page);

    // Act
    const response = await page.request.post(`${BFF_API_PREFIX}/comments/${commentId}/report`, {
      data: { reason: "Spam", description: e2eName("e2e-report-details") },
    });

    // Assert
    expect(response.ok()).toBeTruthy();
  });

  test("rejects report as a comment target through the BFF", async ({ page }) => {
    await loginAsTestUser(page);

    // Act
    const response = await page.request.post(`${BFF_API_PREFIX}/comments`, {
      data: {
        target: { targetId: crypto.randomUUID(), targetType: "Report" },
        content: "should fail",
      },
    });

    // Assert
    expect(response.status()).toBe(400);
  });
});