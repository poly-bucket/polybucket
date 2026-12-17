import type { BrowserContext, Page, Route } from "@playwright/test";
import { AUTH_PROFILE_STORAGE_KEY, AUTH_SESSION_COOKIE } from "../../src/lib/auth/authConstants";
import { sealSession } from "../../src/lib/bff/session";
import { clearEncryptionKeyCacheForTests } from "../../src/lib/bff/sessionKey";

const E2E_SESSION_SECRET = "development-session-secret-min-32-chars!!";

export type E2EProfileUser = {
  id: string;
  email: string;
  username: string;
  roles: readonly string[];
};

export const E2E_PROFILE_USER = {
  id: "11111111-1111-1111-1111-111111111111",
  email: "e2e-avatar@test.com",
  username: "e2eavatar",
  roles: ["User"],
} as const satisfies E2EProfileUser;

const USER_SETTINGS_ROUTE = "**/api/polybucket/api/users/settings**";

export const E2E_DEFAULT_USER_SETTINGS = {
  language: "en",
  theme: "dark",
  emailNotifications: true,
  measurementSystem: "metric",
  timeZone: "UTC",
  autoRotateModels: false,
  notifyOnMentions: true,
  notifyOnFollows: true,
  notifyOnLikes: true,
  notifyOnComments: true,
  dashboardViewType: "grid",
  cardSize: "medium",
  cardSpacing: "normal",
  gridColumns: 4,
  hideCollectionsSidebarOnMobile: true,
} as const;

async function fulfillUserSettings(
  route: Route,
  onPut?: (body: Record<string, unknown>) => void
): Promise<void> {
  if (route.request().method() === "PUT") {
    const raw = route.request().postData();
    const body = raw ? (JSON.parse(raw) as Record<string, unknown>) : {};
    onPut?.(body);
    await route.fulfill({ status: 204 });
    return;
  }

  await route.fulfill({
    status: 200,
    contentType: "application/json",
    body: JSON.stringify({ settings: E2E_DEFAULT_USER_SETTINGS }),
  });
}

export async function installUserSettingsMutationCapture(
  page: Page,
  onPut: (body: Record<string, unknown>) => void
): Promise<void> {
  await page.unroute(USER_SETTINGS_ROUTE);
  await page.route(USER_SETTINGS_ROUTE, async (route) => {
    await fulfillUserSettings(route, onPut);
  });
}

export async function applyAuthenticatedProfileSession(
  context: BrowserContext,
  user: E2EProfileUser = E2E_PROFILE_USER
): Promise<void> {
  process.env.SESSION_SECRET = E2E_SESSION_SECRET;
  clearEncryptionKeyCacheForTests();

  const sealed = await sealSession(
    {
      refreshToken: "e2e-refresh",
      accessToken: "e2e-access",
      accessExp: Date.now() + 60 * 60 * 1000,
      roles: [...user.roles],
    },
    3600
  );

  await context.addCookies([
    {
      name: AUTH_SESSION_COOKIE,
      value: sealed,
      domain: "localhost",
      path: "/",
    },
  ]);
}

export async function stubProfileSettingsApi(page: Page): Promise<void> {
  await page.route("**/api/polybucket/**", async (route) => {
    await route.fulfill({
      status: 200,
      contentType: "application/json",
      body: JSON.stringify({}),
    });
  });

  await page.addInitScript(
    ([key, user]) => {
      sessionStorage.setItem(key, JSON.stringify(user));
    },
    [AUTH_PROFILE_STORAGE_KEY, E2E_PROFILE_USER] as const
  );

  await page.route("**/api/auth/session", async (route) => {
    await route.fulfill({
      status: 200,
      contentType: "application/json",
      body: JSON.stringify({ user: E2E_PROFILE_USER }),
    });
  });

  await page.route("**/api/auth/refresh", async (route) => {
    await route.fulfill({
      status: 200,
      contentType: "application/json",
      body: JSON.stringify({ user: E2E_PROFILE_USER }),
    });
  });

  const profileBody = {
    id: E2E_PROFILE_USER.id,
    username: E2E_PROFILE_USER.username,
    avatar: "",
    bio: "",
    country: "",
    websiteUrl: "",
    twitterUrl: "",
    instagramUrl: "",
    youtubeUrl: "",
  };

  await page.route(
    `**/api/polybucket/api/users/profile/${E2E_PROFILE_USER.id}**`,
    async (route) => {
      await route.fulfill({
        status: 200,
        contentType: "application/json",
        body: JSON.stringify(profileBody),
      });
    }
  );

  await page.route("**/api/polybucket/api/auth/me**", async (route) => {
    await route.fulfill({
      status: 200,
      contentType: "application/json",
      body: JSON.stringify({
        ...E2E_PROFILE_USER,
        role: "User",
        avatar: "",
      }),
    });
  });

  await page.route(USER_SETTINGS_ROUTE, async (route) => {
    await fulfillUserSettings(route);
  });

  await page.route("**/api/polybucket/api/printers**", async (route) => {
    await route.fulfill({
      status: 200,
      contentType: "application/json",
      body: JSON.stringify({ printers: [] }),
    });
  });

  await page.route("**/api/polybucket/api/notifications/**", async (route) => {
    await route.fulfill({
      status: 200,
      contentType: "application/json",
      body: JSON.stringify({ unreadCount: 0 }),
    });
  });

  await page.route("**/api/polybucket/api/plugins/**", async (route) => {
    await route.fulfill({
      status: 200,
      contentType: "application/json",
      body: JSON.stringify([]),
    });
  });

  await page.route("**/api/polybucket/auth/site-access**", async (route) => {
    await route.fulfill({
      status: 200,
      contentType: "application/json",
      body: JSON.stringify({ allowPublicBrowsing: true }),
    });
  });
}