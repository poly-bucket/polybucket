/**
 * Integrated collections CRUD and password access.
 *
 * Requires a dev server that can reach the API, and:
 * - E2E_LOGIN_EMAIL
 * - E2E_LOGIN_PASSWORD
 * The password test also needs a different user:
 * - E2E_MODERATOR_EMAIL
 * - E2E_MODERATOR_PASSWORD
 * The accounts must already exist. This spec does not seed users.
 * The password flow publishes a model first. That step can take a few minutes.
 */
import { expect, test, type Page } from "@playwright/test";
import {
  createDisposableCollection,
  type DisposableCollection,
} from "./helpers/collections";
import {
  hasModeratorCredentials,
  loginAsModerator,
} from "./helpers/integratedCredentials";
import { fetchSiteAccessPolicy } from "./helpers/siteAccess";
import { skipWithoutIntegratedCreds } from "./helpers/skipWithoutIntegratedCreds";
import { e2eName } from "./helpers/uniqueName";
import { publishDisposableModel } from "./helpers/uploadWizard";
import { hasE2ECredentials, loginAsTestUser } from "./loginTestUser";

interface PasswordCollectionFixture {
  collectionId: string;
  collectionName: string;
  password: string;
  modelTitle: string;
}

async function skipUnlessCollectionsWritable(page: Page): Promise<void> {
  const policy = await fetchSiteAccessPolicy(page);
  test.skip(policy.modelCollectionsAccess === "Hidden", "modelCollectionsAccess is Hidden");
  test.skip(
    policy.modelCollectionsAccess !== "Full",
    "modelCollectionsAccess is ReadOnly; the test user cannot change collections"
  );
}

test.describe("Integrated · Collections CRUD & access", { tag: "@integrated" }, () => {
  test.describe("manage collections", () => {
    test.describe.configure({ mode: "serial" });

    let created: DisposableCollection | undefined;

    function requireCreated(): DisposableCollection {
      if (!created) {
        throw new Error("Create collection did not store an id");
      }
      return created;
    }

    test.beforeEach(() => {
      skipWithoutIntegratedCreds();
    });

    test("shows my collections after login", async ({ page }) => {
      // Arrange
      await loginAsTestUser(page);
      await skipUnlessCollectionsWritable(page);

      // Act
      await page.goto("/collections/mine");

      // Assert
      await expect(page.getByRole("heading", { name: "My Collections" })).toBeVisible();
      await expect(
        page.getByText(/no collections yet/i).or(page.getByRole("heading", { level: 3 }).first())
      ).toBeVisible();
    });

    test("creates a collection and shows it on the detail page", async ({ page }) => {
      test.setTimeout(60_000);

      // Arrange
      await loginAsTestUser(page);
      await skipUnlessCollectionsWritable(page);
      const collectionName = e2eName("e2e-coll");

      // Act
      created = await createDisposableCollection(page, { name: collectionName });

      // Assert
      await expect(page).toHaveURL(new RegExp(`/collections/${created.collectionId}`));
      await expect(page.getByRole("heading", { name: collectionName, level: 1 })).toBeVisible();
    });

    test("renames a collection from the edit page", async ({ page }) => {
      test.setTimeout(60_000);

      // Arrange
      await loginAsTestUser(page);
      await skipUnlessCollectionsWritable(page);
      const source = requireCreated();
      const renamedName = e2eName("e2e-coll-renamed");
      await page.goto(`/collections/${source.collectionId}/edit`);
      await expect(page.getByRole("heading", { name: "Edit collection" })).toBeVisible();
      const nameInput = page.getByLabel(/collection name/i);

      // Act
      await expect(async () => {
        await nameInput.fill(renamedName);
        await expect(nameInput).toHaveValue(renamedName);
      }).toPass();
      await page.getByRole("button", { name: "Save Changes" }).click();

      // Assert
      await page.waitForURL(new RegExp(`/collections/${source.collectionId}$`), { timeout: 30_000 });
      await expect(page.getByRole("heading", { name: renamedName, level: 1 })).toBeVisible();
    });

    test("deletes a disposable collection", async ({ page }) => {
      test.setTimeout(60_000);

      // Arrange
      await loginAsTestUser(page);
      await skipUnlessCollectionsWritable(page);
      const disposable = await createDisposableCollection(page);
      await expect(
        page.getByRole("heading", { name: disposable.collectionName, level: 1 })
      ).toBeVisible();

      // Act
      await page.getByRole("button", { name: "Delete" }).click();
      await page
        .getByRole("dialog", { name: "Delete Collection" })
        .getByRole("button", { name: "Delete" })
        .click();

      // Assert
      await expect(page).toHaveURL(/\/collections\/mine/, { timeout: 30_000 });
      await page.getByPlaceholder(/search collections/i).fill(disposable.collectionName);
      await expect(
        page.getByText(`No collections found matching "${disposable.collectionName}"`)
      ).toBeVisible();
      await expect(
        page.getByRole("heading", { name: disposable.collectionName, level: 3 })
      ).toHaveCount(0);
    });
  });

  test.describe("password protected unlisted collection", () => {
    test.describe.configure({ mode: "serial" });

    let passwordFixture: PasswordCollectionFixture | undefined;
    let passwordSkipReason: string | undefined;

    function requirePasswordFixture(): PasswordCollectionFixture {
      if (!passwordFixture) {
        throw new Error("Password collection fixture was not created");
      }
      return passwordFixture;
    }

    test.beforeAll(async ({ browser }) => {
      if (!hasE2ECredentials()) {
        return;
      }

      const context = await browser.newContext();
      const page = await context.newPage();
      try {
        const loggedIn = await loginAsTestUser(page);
        if (!loggedIn) {
          return;
        }

        const policy = await fetchSiteAccessPolicy(page);
        if (policy.modelCollectionsAccess === "Hidden") {
          passwordSkipReason = "modelCollectionsAccess is Hidden";
          return;
        }
        if (policy.modelCollectionsAccess !== "Full") {
          passwordSkipReason =
            "modelCollectionsAccess is ReadOnly; the test user cannot change collections";
          return;
        }

        const published = await publishDisposableModel(page);
        const password = `e2e-pass-${Date.now()}`;
        const collection = await createDisposableCollection(page, {
          name: e2eName("0-e2e-unlisted"),
          visibility: "Unlisted",
          password,
        });

        await page.goto(`/models/${published.modelId}`);
        await page.getByRole("button", { name: /add to collection/i }).click();
        const membership = page
          .getByRole("dialog", { name: /add to collection/i })
          .getByRole("button", { name: collection.collectionName, exact: true });
        await membership.click();
        await expect(membership).toHaveAttribute("aria-pressed", "true");
        await expect(page.getByText(`Added to ${collection.collectionName}`)).toBeVisible();

        passwordFixture = {
          collectionId: collection.collectionId,
          collectionName: collection.collectionName,
          password,
          modelTitle: published.title,
        };
      } finally {
        await context.close();
      }
    }, { timeout: 240_000 });

    test.beforeEach(() => {
      skipWithoutIntegratedCreds();
      test.skip(Boolean(passwordSkipReason), passwordSkipReason ?? "");
    });

    test("lets the owner open the collection without a password", async ({ page }) => {
      // Arrange
      const fixture = requirePasswordFixture();
      await loginAsTestUser(page);

      // Act
      await page.goto(`/collections/${fixture.collectionId}`);

      // Assert
      await expect(page.getByText(fixture.modelTitle, { exact: true }).first()).toBeVisible();
      await expect(page.getByPlaceholder("Enter password")).toHaveCount(0);
      await expect(page.getByRole("link", { name: /^edit$/i })).toBeVisible();
      await expect(page.getByRole("button", { name: /^delete$/i })).toBeVisible();
    });

    test("asks another user for the password and then shows the model", async ({ page }) => {
      test.skip(
        !hasModeratorCredentials(),
        "Set E2E_MODERATOR_EMAIL and E2E_MODERATOR_PASSWORD"
      );
      test.setTimeout(60_000);

      // Arrange
      const fixture = requirePasswordFixture();
      const loggedIn = await loginAsModerator(page);
      expect(loggedIn).toBe(true);

      // Act
      await page.goto(`/collections/${fixture.collectionId}`);

      // Assert
      await expect(page.getByPlaceholder("Enter password")).toBeVisible();
      await expect(page.getByText(fixture.modelTitle, { exact: true })).toHaveCount(0);
      await page.getByPlaceholder("Enter password").fill("wrong-key");
      await page.getByRole("button", { name: /access collection/i }).click();
      await expect(page.getByText("Incorrect password")).toBeVisible();
      await expect(page.getByText(fixture.modelTitle, { exact: true })).toHaveCount(0);

      // Act
      await page.getByPlaceholder("Enter password").fill(fixture.password);
      await page.getByRole("button", { name: /access collection/i }).click();

      // Assert
      await expect(page.getByText(fixture.modelTitle, { exact: true }).first()).toBeVisible();
      await expect(page.getByRole("link", { name: /^edit$/i })).toHaveCount(0);
      await expect(page.getByRole("button", { name: /^delete$/i })).toHaveCount(0);
    });
  });
});
