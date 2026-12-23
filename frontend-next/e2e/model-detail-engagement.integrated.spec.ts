/**
 * Integrated model detail engagement.
 *
 * Publishes one disposable model, then exercises the detail page against the real API.
 * Creating a collection here is setup for membership, not S4 coverage.
 *
 * Requires a dev server that can reach the API, and:
 * - E2E_LOGIN_EMAIL
 * - E2E_LOGIN_PASSWORD
 * Like coverage also needs a non-owner account:
 * - E2E_MODERATOR_EMAIL
 * - E2E_MODERATOR_PASSWORD
 * The accounts must already exist. This spec does not seed users.
 */
import { expect, test } from "@playwright/test";
import { createDisposableCollection } from "./helpers/collections";
import {
  hasModeratorCredentials,
  loginAsModerator,
} from "./helpers/integratedCredentials";
import { fetchSiteAccessPolicy } from "./helpers/siteAccess";
import { skipWithoutIntegratedCreds } from "./helpers/skipWithoutIntegratedCreds";
import { e2eName } from "./helpers/uniqueName";
import { waitForPolybucketMutation } from "./helpers/polybucketResponse";
import {
  publishDisposableModel,
  type PublishedModel,
} from "./helpers/uploadWizard";
import { hasE2ECredentials, loginAsTestUser } from "./loginTestUser";

test.describe("Integrated · Model detail engagement", { tag: "@integrated" }, () => {
  test.describe.configure({ mode: "serial" });

  let published: PublishedModel | undefined;

  function requirePublished(): PublishedModel {
    if (!published) {
      throw new Error("Published model fixture was not created");
    }
    return published;
  }

  test.beforeAll(async ({ browser }) => {
    if (!hasE2ECredentials()) {
      return;
    }

    const context = await browser.newContext();
    const page = await context.newPage();
    try {
      published = await publishDisposableModel(page);
    } finally {
      await context.close();
    }
  }, { timeout: 180_000 });

  test.beforeEach(() => {
    skipWithoutIntegratedCreds();
  });

  test("shows the published model title and author", async ({ page }) => {
    // Arrange
    const model = requirePublished();
    await loginAsTestUser(page);

    // Act
    await page.goto(`/models/${model.modelId}`);

    // Assert
    await expect(page).toHaveURL(new RegExp(`/models/${model.modelId}`));
    await expect(page.getByText(model.title, { exact: true }).first()).toBeVisible();
    await expect(page.getByRole("link", { name: model.authorUsername, exact: true }).first()).toBeVisible();
    await expect(page.getByText("Creator", { exact: true })).toBeVisible();
  });

  test("toggles like and keeps the state after reload", async ({ page }) => {
    test.skip(
      !hasModeratorCredentials(),
      "Set E2E_MODERATOR_EMAIL and E2E_MODERATOR_PASSWORD"
    );
    test.setTimeout(60_000);

    // Arrange
    const model = requirePublished();
    const loggedIn = await loginAsModerator(page);
    expect(loggedIn).toBe(true);
    await page.goto(`/models/${model.modelId}`);
    // Comment likes render before the sidebar, so the model reaction is the last Like button.
    const likeButton = () => page.getByRole("button", { name: /^Like \(\d+\)$/i }).last();
    await expect(likeButton()).toBeEnabled();

    // Act
    await Promise.all([
      waitForPolybucketMutation(page, { method: "POST", pathSuffix: "/like" }),
      likeButton().click(),
    ]);

    // Assert
    await expect(likeButton()).toHaveAttribute("aria-pressed", "true");

    // Act
    await page.reload();

    // Assert
    await expect(likeButton()).toHaveAttribute("aria-pressed", "true");

    // Act
    await Promise.all([
      waitForPolybucketMutation(page, { method: "DELETE", pathSuffix: "/like" }),
      likeButton().click(),
    ]);

    // Assert
    await expect(likeButton()).toHaveAttribute("aria-pressed", "false");

    // Act
    await page.reload();

    // Assert
    await expect(likeButton()).toHaveAttribute("aria-pressed", "false");
  });

  test("adds the model to a collection and keeps membership after reload", async ({ page }) => {
    test.setTimeout(90_000);

    // Arrange
    const model = requirePublished();
    await loginAsTestUser(page);
    const policy = await fetchSiteAccessPolicy(page);
    test.skip(policy.modelCollectionsAccess === "Hidden", "modelCollectionsAccess is Hidden");
    test.skip(
      policy.modelCollectionsAccess !== "Full",
      "modelCollectionsAccess is ReadOnly; the test user cannot change collections"
    );
    const collection = await createDisposableCollection(page);
    await page.goto(`/models/${model.modelId}`);

    // Act
    await page.getByRole("button", { name: /add to collection/i }).click();
    const membership = page
      .getByRole("dialog", { name: /add to collection/i })
      .getByRole("button", { name: collection.collectionName, exact: true });
    await membership.click();

    // Assert
    await expect(membership).toHaveAttribute("aria-pressed", "true");
    await expect(page.getByText(`Added to ${collection.collectionName}`)).toBeVisible();

    // Act
    await page.reload();
    await page.getByRole("button", { name: /add to collection/i }).click();

    // Assert
    await expect(
      page
        .getByRole("dialog", { name: /add to collection/i })
        .getByRole("button", { name: collection.collectionName, exact: true })
    ).toHaveAttribute("aria-pressed", "true");
  });

  test("posts a comment when comments are enabled", async ({ page }) => {
    test.setTimeout(60_000);

    // Arrange
    const model = requirePublished();
    const commentText = e2eName("e2e-comment");
    await loginAsTestUser(page);
    const policy = await fetchSiteAccessPolicy(page);
    test.skip(policy.modelCommentsAccess === "Hidden", "modelCommentsAccess is Hidden in CI");
    test.skip(
      policy.modelCommentsAccess !== "Full",
      "modelCommentsAccess is ReadOnly; the test user cannot post comments"
    );
    await page.goto(`/models/${model.modelId}`);

    // Act
    await page.getByRole("textbox", { name: /write a comment/i }).fill(commentText);
    await page.getByRole("button", { name: "Post comment" }).click();

    // Assert
    await expect(
      page.getByRole("article", { name: `Comment by ${model.authorUsername}`, exact: true })
    ).toContainText(commentText);
  });

  test("posts a comment that mentions the model author", async ({ page }) => {
    test.setTimeout(60_000);

    // Arrange
    const model = requirePublished();
    const mentionComment = `Thanks @${model.authorUsername} — ${e2eName("e2e-mention-comment")}`;
    await loginAsTestUser(page);
    const policy = await fetchSiteAccessPolicy(page);
    test.skip(policy.modelCommentsAccess === "Hidden", "modelCommentsAccess is Hidden in CI");
    test.skip(
      policy.modelCommentsAccess !== "Full",
      "modelCommentsAccess is ReadOnly; the test user cannot post comments"
    );
    await page.goto(`/models/${model.modelId}`);

    // Act
    await page.getByRole("textbox", { name: /write a comment/i }).fill(mentionComment);
    await page.getByRole("button", { name: "Post comment" }).click();

    // Assert
    await expect(
      page.getByRole("article", { name: `Comment by ${model.authorUsername}`, exact: true })
    ).toContainText(mentionComment);
  });
});
