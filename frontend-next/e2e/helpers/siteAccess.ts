import type { Page } from "@playwright/test";

export type E2EFeatureAccess = "Full" | "ReadOnly" | "Hidden";

export interface E2ESiteAccessPolicy {
  modelCommentsAccess: E2EFeatureAccess;
  modelCollectionsAccess: E2EFeatureAccess;
}

function parseAccess(value: unknown): E2EFeatureAccess {
  if (value === "Hidden" || value === "ReadOnly" || value === "Full") {
    return value;
  }
  return "Full";
}

export async function fetchSiteAccessPolicy(page: Page): Promise<E2ESiteAccessPolicy> {
  const response = await page.request.get("/api/polybucket/auth/site-access");
  if (!response.ok()) {
    throw new Error(`Site access request failed: ${response.status()}`);
  }

  const data = (await response.json()) as {
    modelCommentsAccess?: unknown;
    modelCollectionsAccess?: unknown;
  };

  return {
    modelCommentsAccess: parseAccess(data.modelCommentsAccess),
    modelCollectionsAccess: parseAccess(data.modelCollectionsAccess),
  };
}
