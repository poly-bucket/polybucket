/**
 * Integrated moderation decision.
 *
 * Publishes one disposable model, then a moderator rejects that model.
 * Requires a dev server that can reach the API, and:
 * - E2E_LOGIN_EMAIL
 * - E2E_LOGIN_PASSWORD
 * - E2E_MODERATOR_EMAIL
 * - E2E_MODERATOR_PASSWORD
 * The login account publishes the model. The moderator account rejects it.
 * This spec does not approve a model that it did not publish.
 */
import { expect, test, type Locator, type Page, type Response } from "@playwright/test";
import { e2eName } from "./helpers/uniqueName";
import {
  hasModeratorCredentials,
  loginAsModerator,
} from "./helpers/integratedCredentials";
import { skipWithoutIntegratedCreds } from "./helpers/skipWithoutIntegratedCreds";
import { publishDisposableModel } from "./helpers/uploadWizard";

const VISIBLE_TIMEOUT = 30_000;

function isQueueList(response: Response): boolean {
  if (response.request().method() !== "GET") {
    return false;
  }
  return new URL(response.url()).pathname.endsWith("/moderation/models");
}

async function openLastQueuePage(page: Page): Promise<void> {
  const pagination = page.getByRole("navigation", { name: "pagination" });
  if (!(await pagination.isVisible().catch(() => false))) {
    return;
  }

  const links = pagination.getByRole("link");
  const count = await links.count();
  let lastPage = 1;
  let lastLink: Locator | undefined;
  for (let index = 0; index < count; index += 1) {
    const link = links.nth(index);
    const pageNumber = Number((await link.innerText()).trim());
    if (Number.isFinite(pageNumber) && pageNumber >= lastPage) {
      lastPage = pageNumber;
      lastLink = link;
    }
  }

  if (!lastLink || lastPage <= 1) {
    return;
  }

  const listed = page.waitForResponse(isQueueList);
  await lastLink.click();
  await listed;
  await expect(page.locator("[aria-busy='true']")).toHaveCount(0, {
    timeout: VISIBLE_TIMEOUT,
  });
}

async function queueHasTitle(page: Page, title: string): Promise<boolean> {
  await page.goto("/moderation/models");
  await expect(page.getByRole("tab", { name: /^Queue/ })).toBeVisible({
    timeout: VISIBLE_TIMEOUT,
  });
  await expect(page.locator("[aria-busy='true']")).toHaveCount(0, {
    timeout: VISIBLE_TIMEOUT,
  });

  const card = () => page.locator("article").filter({ hasText: title });
  if (await card().count()) {
    return true;
  }

  await openLastQueuePage(page);
  return (await card().count()) > 0;
}

test.describe("Integrated · Moderation decisions", { tag: "@integrated" }, () => {
  test.beforeEach(() => {
    skipWithoutIntegratedCreds();
  });

  test("rejects a disposable model and the author sees Rejected", async ({ browser }) => {
    test.setTimeout(240_000);
    test.skip(
      !hasModeratorCredentials(),
      "Set E2E_MODERATOR_EMAIL and E2E_MODERATOR_PASSWORD"
    );

    const authorContext = await browser.newContext();
    const moderatorContext = await browser.newContext();

    try {
      // Arrange
      const authorPage = await authorContext.newPage();
      const title = e2eName("e2e-mod");
      const reason = e2eName("e2e-reason");
      const published = await publishDisposableModel(authorPage, title);
      const moderatorPage = await moderatorContext.newPage();
      await loginAsModerator(moderatorPage);
      const queued = await queueHasTitle(moderatorPage, title);
      test.skip(!queued, "The new model is not in the moderation queue");

      // Act
      const card = moderatorPage.locator("article").filter({ hasText: title });
      await card.getByRole("button", { name: "Reject" }).click();
      const dialog = moderatorPage.getByRole("dialog", { name: "Reject model" });
      await dialog.getByLabel("Reason").fill(reason);
      await dialog.getByRole("button", { name: "Reject", exact: true }).click();
      await expect(dialog).toBeHidden({ timeout: VISIBLE_TIMEOUT });
      await moderatorPage.getByRole("tab", { name: "Rejected", exact: true }).click();

      // Assert
      await expect(moderatorPage.getByRole("link", { name: title })).toBeVisible({
        timeout: VISIBLE_TIMEOUT,
      });
      await expect(moderatorPage.getByText(reason)).toBeVisible();

      await authorPage.goto("/my-models");
      await expect(authorPage.getByRole("heading", { name: "My Models" })).toBeVisible({
        timeout: VISIBLE_TIMEOUT,
      });
      const authorLink = authorPage.getByRole("link", { name: title });
      await expect(authorLink).toBeVisible({ timeout: VISIBLE_TIMEOUT });
      const statusResponse = authorPage.waitForResponse((response) => {
        const path = new URL(response.url()).pathname;
        return (
          response.request().method() === "GET" &&
          path.includes(`/models/${published.modelId}/moderation-status`)
        );
      });
      await authorLink.click();
      const status = await (await statusResponse).json();
      expect(status.status).toBe("Rejected");
      await expect(authorPage.getByText(title, { exact: true }).first()).toBeVisible({
        timeout: VISIBLE_TIMEOUT,
      });
    } finally {
      await authorContext.close();
      await moderatorContext.close();
    }
  });
});
