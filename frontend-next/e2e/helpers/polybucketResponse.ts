import type { Page, Response } from "@playwright/test";

export async function waitForPolybucketMutation(
  page: Page,
  options: { method: string; pathSuffix: string; status?: number }
): Promise<Response> {
  return page.waitForResponse((response) => {
    const url = new URL(response.url());
    const methodMatches = response.request().method() === options.method;
    const pathMatches =
      url.pathname.includes("/api/polybucket") && url.pathname.endsWith(options.pathSuffix);
    const statusMatches = options.status === undefined || response.status() === options.status;
    return methodMatches && pathMatches && statusMatches;
  });
}
