/**
 * Two-site federation flow (handshake → sync → import).
 *
 * Requires docker compose with docker-compose.federation-e2e.yml and:
 * - E2E_ADMIN_EMAIL / E2E_ADMIN_PASSWORD (bootstrap admin on both sites; default Dev: admin@polybucket.app / Polybucket123)
 *
 * By default prepares site B in beforeAll (publish a public model). Set FED_E2E_SKIP_PEER_PREP=1 and
 * FED_E2E_SITE_B_INVITE_CODE when site B is already configured (used to build an invite link).
 *
 * Run against site A with POLYBUCKET_API_URL / dev server pointed at site A (http://localhost:12001):
 *   npx playwright test --grep "@federation"
 */
import { expect, test } from "@playwright/test";
import { loginAsAdmin } from "./helpers/integratedCredentials";
import {
  getSiteBInviteLink,
  getSiteBPublicHttpsUrl,
  hasFederationTwoSiteEnv,
  prepareImporterSite,
  preparePeerSite,
  shouldAutoPreparePeerSite,
  getSiteAHttpUrl,
} from "./helpers/federationTwoSite";
import { setPublicBrowsingOverride } from "./publicBrowsingCookie";

const VISIBLE_TIMEOUT = 90_000;

let peerInviteLink = "";

test.describe(
  "Integrated · Federation two-site",
  { tag: ["@integrated", "@federation"] },
  () => {
    test.beforeAll(async ({ browser }) => {
      if (!hasFederationTwoSiteEnv()) {
        return;
      }
      if (shouldAutoPreparePeerSite()) {
        peerInviteLink = await preparePeerSite(browser);
      } else {
        peerInviteLink = getSiteBInviteLink() ?? "";
      }
    });

    test("handshakes, syncs staged catalog, and imports a model from the peer", async ({
      page,
    }) => {
      test.skip(!hasFederationTwoSiteEnv(), "Set E2E_ADMIN_EMAIL and E2E_ADMIN_PASSWORD");
      test.skip(
        !peerInviteLink && !getSiteBInviteLink(),
        "Peer invite link missing; run peer prep or set FED_E2E_SITE_B_INVITE_CODE"
      );

      const inviteLink = peerInviteLink || getSiteBInviteLink()!;

      // Arrange
      const loggedIn = await loginAsAdmin(page);
      expect(loggedIn).toBe(true);
      await prepareImporterSite(page);

      // Act — handshake
      await page.goto("/admin/federation");
      await page.getByRole("tab", { name: "Handshakes" }).click();
      await page.getByRole("button", { name: "Initiate Handshake" }).click();
      const inviteLinkField = page.getByPlaceholder("Paste invite link");
      await inviteLinkField.fill(inviteLink);
      await inviteLinkField.blur();
      await expect(page.getByLabel("Remote instance URL")).toHaveValue(getSiteBPublicHttpsUrl(), {
        timeout: VISIBLE_TIMEOUT,
      });
      await expect(page.getByText("Federation E2E Site B").or(page.getByText(/PolyBucket/))).toBeVisible({
        timeout: VISIBLE_TIMEOUT,
      });
      await page.getByRole("button", { name: "Initiate", exact: true }).click();

      // Assert
      await expect(page.getByText("Handshake initiated")).toBeVisible({
        timeout: VISIBLE_TIMEOUT,
      });
      await expect(page.getByText(getSiteBPublicHttpsUrl())).toBeVisible({
        timeout: VISIBLE_TIMEOUT,
      });
      await expect(page.getByText("TokenExchanged")).toBeVisible({
        timeout: VISIBLE_TIMEOUT,
      });
      await page.getByRole("tab", { name: "Instances" }).click();
      await expect(page.getByText("Active").first()).toBeVisible({ timeout: VISIBLE_TIMEOUT });

      // Act — sync
      await page.getByRole("button", { name: /^Sync / }).first().click();

      // Assert
      await expect(page.getByText(/Synced \d+ models/)).toBeVisible({ timeout: VISIBLE_TIMEOUT });

      // Assert — staged catalog shows public peer models only
      await page.getByRole("tab", { name: "Catalog" }).click();
      await expect(page.getByText(/fed-peer-model-/)).toBeVisible({ timeout: VISIBLE_TIMEOUT });
      await expect(page.getByText(/fed-peer-private-/)).toHaveCount(0);

      // Act — import
      const importButton = page.getByRole("button", { name: "Import", exact: true }).first();
      await expect(importButton).toBeEnabled({ timeout: VISIBLE_TIMEOUT });
      await importButton.click();

      // Assert
      await expect(page.getByText(/Imported "/)).toBeVisible({ timeout: VISIBLE_TIMEOUT });
      await expect(page.getByRole("link").filter({ hasText: /fed-peer-model-/ }).first()).toBeVisible({
        timeout: VISIBLE_TIMEOUT,
      });

      const importedLink = page.getByRole("link").filter({ hasText: /fed-peer-model-/ }).first();
      const importedName = (await importedLink.textContent())?.trim() ?? "";
      expect(importedName.length).toBeGreaterThan(0);
      const importedHref = await importedLink.getAttribute("href");
      expect(importedHref).toBeTruthy();

      const browser = page.context().browser();
      if (!browser) {
        throw new Error("Browser is not available for visitor checks");
      }
      const visitor = await browser.newContext({ baseURL: getSiteAHttpUrl() });
      try {
        const visitorPage = await visitor.newPage();
        await setPublicBrowsingOverride(visitorPage, true);
        await visitorPage.goto("/dashboard");
        await expect(visitorPage.getByText("via Federation E2E Site B")).toBeVisible({
          timeout: VISIBLE_TIMEOUT,
        });
        await visitorPage.goto(`/search?q=${encodeURIComponent(importedName)}`);
        await expect(visitorPage.getByText("via Federation E2E Site B")).toBeVisible({
          timeout: VISIBLE_TIMEOUT,
        });
        await visitorPage.goto(importedHref!);
        await expect(
          visitorPage.getByRole("link", { name: "View on source instance" })
        ).toBeVisible({ timeout: VISIBLE_TIMEOUT });
      } finally {
        await visitor.close();
      }

      // Teardown — delete peer
      await page.getByRole("tab", { name: "Instances" }).click();
      await page.getByRole("button", { name: /^Delete / }).first().click();
      await page.getByRole("button", { name: "Delete", exact: true }).click();
      await expect(page.getByText("No federated instances")).toBeVisible({
        timeout: VISIBLE_TIMEOUT,
      });
    });
  }
);