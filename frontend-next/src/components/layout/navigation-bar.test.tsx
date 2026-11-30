import { describe, it, expect, vi, beforeEach, afterEach } from "vitest";
import userEvent from "@testing-library/user-event";
import { render, screen, within } from "@/test/test-utils";
import "@/lib/plugins/config";
import { NavigationBar, DASHBOARD_HREF } from "./navigation-bar";

const { mockPathname, mockSiteName, mockGetUnreadCount, mockLoadEffectivePermissions } = vi.hoisted(() => ({
  mockPathname: vi.fn(),
  mockSiteName: vi.fn(),
  mockGetUnreadCount: vi.fn(),
  mockLoadEffectivePermissions: vi.fn(),
}));

vi.mock("next/navigation", () => ({
  usePathname: () => mockPathname(),
  useRouter: () => ({ push: vi.fn(), replace: vi.fn() }),
  useSearchParams: () => new URLSearchParams(),
}));

vi.mock("@/contexts/SiteBrandingContext", () => ({
  useSiteBranding: () => ({ siteName: mockSiteName(), isLoading: false }),
}));

vi.mock("@/lib/services/notificationsService", async (importOriginal) => {
  const actual = await importOriginal<typeof import("@/lib/services/notificationsService")>();
  return {
    ...actual,
    notificationsService: {
      ...actual.notificationsService,
      getUnreadCount: (...args: unknown[]) => mockGetUnreadCount(...args),
    },
  };
});

vi.mock("@/lib/auth/loadEffectivePermissions", () => ({
  loadEffectivePermissions: (...args: unknown[]) => mockLoadEffectivePermissions(...args),
}));

const signedInUser = { id: "user-1", email: "admin@example.com", username: "admin", accessToken: "token" };
const SEARCH_FIELD_NAME = "Search models, users, collections";
const originalPlatform = navigator.platform;

function setPlatform(platform: string) {
  Object.defineProperty(navigator, "platform", { value: platform, configurable: true });
}

describe("NavigationBar", () => {
  beforeEach(() => {
    mockPathname.mockReset().mockReturnValue("/models");
    mockSiteName.mockReset().mockReturnValue("DUKEOFSUSSEX");
    mockGetUnreadCount.mockReset().mockResolvedValue(0);
    mockLoadEffectivePermissions.mockReset().mockResolvedValue([]);
    setPlatform("Linux x86_64");
  });

  afterEach(() => {
    setPlatform(originalPlatform);
  });

  describe("site name", () => {
    it("links the site name to the dashboard", () => {
      // Arrange
      render(<NavigationBar />, { mockAuth: { user: signedInUser } });

      // Act
      const link = screen.getByRole("link", { name: "DUKEOFSUSSEX dashboard" });

      // Assert
      expect(link).toHaveAttribute("href", DASHBOARD_HREF);
      expect(link).toHaveTextContent("DUKEOFSUSSEX");
    });

    it("marks the site name as the current page on the dashboard", () => {
      // Arrange
      mockPathname.mockReturnValue(DASHBOARD_HREF);

      // Act
      render(<NavigationBar />, { mockAuth: { user: signedInUser } });

      // Assert
      expect(screen.getByRole("link", { name: "DUKEOFSUSSEX dashboard" })).toHaveAttribute("aria-current", "page");
    });

    it("does not mark the site name as the current page on other pages", () => {
      // Arrange
      mockPathname.mockReturnValue("/models/upload");

      // Act
      render(<NavigationBar />, { mockAuth: { user: signedInUser } });

      // Assert
      expect(screen.getByRole("link", { name: "DUKEOFSUSSEX dashboard" })).not.toHaveAttribute("aria-current");
    });

    it("keeps the full site name available when it is too long to show", () => {
      // Arrange
      const longName = "The Very Long Community Model Library Of The North";
      mockSiteName.mockReturnValue(longName);

      // Act
      render(<NavigationBar />, { mockAuth: { user: signedInUser } });

      // Assert
      expect(screen.getByRole("link", { name: `${longName} dashboard` })).toHaveAttribute("title", longName);
    });

    it("does not show a separate Dashboard link", () => {
      // Arrange
      render(<NavigationBar />, { mockAuth: { user: signedInUser } });

      // Act
      const dashboardLinks = screen.queryAllByRole("link", { name: "Dashboard" });

      // Assert
      expect(dashboardLinks).toHaveLength(0);
    });
  });

  describe("search", () => {
    it("opens the search dialog when the search field is clicked", async () => {
      // Arrange
      const user = userEvent.setup();
      render(<NavigationBar />, { mockAuth: { user: signedInUser } });

      // Act
      await user.click(screen.getByRole("button", { name: SEARCH_FIELD_NAME }));

      // Assert
      expect(await screen.findByRole("dialog", { name: "Search" })).toBeInTheDocument();
    });

    it("opens the search dialog from the compact search button", async () => {
      // Arrange
      const user = userEvent.setup();
      render(<NavigationBar />, { mockAuth: { user: signedInUser } });

      // Act
      await user.click(screen.getByRole("button", { name: "Search" }));

      // Assert
      expect(await screen.findByRole("dialog", { name: "Search" })).toBeInTheDocument();
    });

    it("opens the search dialog with the Ctrl+K shortcut", async () => {
      // Arrange
      const user = userEvent.setup();
      render(<NavigationBar />, { mockAuth: { user: signedInUser } });

      // Act
      await user.keyboard("{Control>}k{/Control}");

      // Assert
      expect(await screen.findByRole("dialog", { name: "Search" })).toBeInTheDocument();
    });

    it("shows the Ctrl K shortcut hint on Windows and Linux", () => {
      // Arrange
      render(<NavigationBar />, { mockAuth: { user: signedInUser } });

      // Act
      const searchField = screen.getByRole("button", { name: SEARCH_FIELD_NAME });

      // Assert
      expect(within(searchField).getByText("Ctrl K")).toBeInTheDocument();
      expect(searchField).toHaveAttribute("aria-keyshortcuts", "Control+K");
    });

    it("shows the Command K shortcut hint on macOS", async () => {
      // Arrange
      setPlatform("MacIntel");

      // Act
      render(<NavigationBar />, { mockAuth: { user: signedInUser } });

      // Assert
      const searchField = screen.getByRole("button", { name: SEARCH_FIELD_NAME });
      expect(await within(searchField).findByText("⌘K")).toBeInTheDocument();
      expect(searchField).toHaveAttribute("aria-keyshortcuts", "Meta+K");
    });
  });

  describe("signed out", () => {
    it("shows a Sign In link to the login page", () => {
      // Arrange
      render(<NavigationBar />, { mockAuth: { user: null } });

      // Act
      const signIn = screen.getByRole("link", { name: "Sign In" });

      // Assert
      expect(signIn).toHaveAttribute("href", "/login");
    });

    it("hides the actions that need an account", () => {
      // Arrange
      render(<NavigationBar />, { mockAuth: { user: null } });

      // Act
      const upload = screen.queryByRole("link", { name: "Upload Model" });

      // Assert
      expect(upload).not.toBeInTheDocument();
      expect(screen.queryByRole("button", { name: /notifications/i })).not.toBeInTheDocument();
      expect(screen.queryByRole("button", { name: "Account menu" })).not.toBeInTheDocument();
    });
  });

  describe("signed in", () => {
    it("shows an Upload Model link to the upload page", () => {
      // Arrange
      render(<NavigationBar />, { mockAuth: { user: signedInUser } });

      // Act
      const upload = screen.getByRole("link", { name: "Upload Model" });

      // Assert
      expect(upload).toHaveAttribute("href", "/models/upload");
    });

    it("shows the notification bell", async () => {
      // Arrange
      mockGetUnreadCount.mockResolvedValue(3);

      // Act
      render(<NavigationBar />, { mockAuth: { user: signedInUser } });

      // Assert
      expect(await screen.findByRole("button", { name: "Notifications (3 unread)" })).toBeInTheDocument();
    });

    it("does not show the Sign In link", () => {
      // Arrange
      render(<NavigationBar />, { mockAuth: { user: signedInUser } });

      // Act
      const signIn = screen.queryByRole("link", { name: "Sign In" });

      // Assert
      expect(signIn).not.toBeInTheDocument();
    });

    it("opens the account menu from the avatar button", async () => {
      // Arrange
      const user = userEvent.setup();
      render(<NavigationBar />, { mockAuth: { user: signedInUser } });
      const accountButton = screen.getByRole("button", { name: "Account menu" });

      // Act
      await user.click(accountButton);

      // Assert
      expect(accountButton).toHaveAttribute("aria-expanded", "true");
      expect(await screen.findByRole("link", { name: /my profile/i })).toBeInTheDocument();
    });

    it("closes the account menu when the avatar button is clicked again", async () => {
      // Arrange
      const user = userEvent.setup();
      render(<NavigationBar />, { mockAuth: { user: signedInUser } });
      const accountButton = screen.getByRole("button", { name: "Account menu" });
      await user.click(accountButton);
      await screen.findByRole("link", { name: /my profile/i });

      // Act
      await user.click(accountButton);

      // Assert
      expect(accountButton).toHaveAttribute("aria-expanded", "false");
    });
  });

  describe("loading", () => {
    it("shows a placeholder instead of account actions while the session loads", () => {
      // Arrange
      render(<NavigationBar />, { mockAuth: { user: null, isLoading: true } });

      // Act
      const placeholder = screen.getByTestId("navigation-bar-loading");

      // Assert
      expect(placeholder).toBeInTheDocument();
      expect(screen.queryByRole("link", { name: "Sign In" })).not.toBeInTheDocument();
      expect(screen.queryByRole("link", { name: "Upload Model" })).not.toBeInTheDocument();
    });

    it("keeps the site name and search available while the session loads", () => {
      // Arrange
      render(<NavigationBar />, { mockAuth: { user: null, isLoading: true } });

      // Act
      const siteLink = screen.getByRole("link", { name: "DUKEOFSUSSEX dashboard" });

      // Assert
      expect(siteLink).toBeInTheDocument();
      expect(screen.getByRole("button", { name: SEARCH_FIELD_NAME })).toBeInTheDocument();
    });
  });
});
