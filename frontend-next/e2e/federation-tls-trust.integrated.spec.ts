/**
 * Verifies mkcert-backed identity URLs for the two-site federation stack.
 * Requires setup-tls.mjs and docker-compose.federation-e2e.yml (see dev/federation-e2e/README.md).
 */
import { expect, test } from "@playwright/test";
import {
  getSiteAPublicHttpsUrl,
  getSiteBPublicHttpsUrl,
  hasFederationTwoSiteEnv,
} from "./helpers/federationTwoSite";

test.describe(
  "Integrated · Federation TLS trust",
  { tag: ["@integrated", "@federation"] },
  () => {
    test("identity URLs serve well-known JSON over validated HTTPS", async ({ request }) => {
      test.skip(!hasFederationTwoSiteEnv(), "Set E2E_ADMIN_EMAIL and E2E_ADMIN_PASSWORD");

      for (const base of [getSiteAPublicHttpsUrl(), getSiteBPublicHttpsUrl()]) {
        const response = await request.get(`${base}/.well-known/polybucket`);
        expect(response.ok(), `GET ${base}/.well-known/polybucket`).toBeTruthy();
        const body = (await response.json()) as { software?: string };
        expect(body.software).toBe("PolyBucket");
      }
    });
  }
);