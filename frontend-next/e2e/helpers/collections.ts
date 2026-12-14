import { expect, type Page } from "@playwright/test";
import { e2eName } from "./uniqueName";

export type CollectionVisibility = "Public" | "Private" | "Unlisted";

export interface CreateDisposableCollectionOptions {
  name?: string;
  visibility?: CollectionVisibility;
  password?: string;
}

export interface DisposableCollection {
  collectionId: string;
  collectionName: string;
}

export async function createDisposableCollection(
  page: Page,
  options: CreateDisposableCollectionOptions = {}
): Promise<DisposableCollection> {
  if (options.password && options.visibility && options.visibility !== "Unlisted") {
    throw new Error("A collection password requires Unlisted visibility");
  }

  const collectionName = options.name ?? e2eName("e2e-coll");
  const visibility = options.password ? "Unlisted" : options.visibility;

  await page.goto("/collections/create");
  await expect(page.getByRole("heading", { name: "New collection" })).toBeVisible();

  const nameInput = page.getByLabel(/collection name/i);
  await expect(async () => {
    await nameInput.fill(collectionName);
    if (visibility) {
      const visibilityRadio = page.getByRole("radio", { name: new RegExp(visibility, "i") });
      await visibilityRadio.click();
      await expect(visibilityRadio).toBeChecked();
    }
    if (options.password) {
      const passwordInput = page.getByLabel(/^password$/i);
      await passwordInput.fill(options.password);
      await expect(passwordInput).toHaveValue(options.password);
    }
    await expect(nameInput).toHaveValue(collectionName);
  }).toPass();

  await page.getByRole("button", { name: "Create collection" }).click();
  await page.waitForURL(/\/collections\/[0-9a-f-]{36}/i, { timeout: 30_000 });

  const collectionId = page.url().match(/\/collections\/([0-9a-f-]{36})/i)?.[1];
  if (!collectionId) {
    throw new Error(`Collection URL did not include an id: ${page.url()}`);
  }

  return { collectionId, collectionName };
}
