import { describe, it, expect, vi, beforeEach } from "vitest";
import { render, screen, waitFor } from "@/test/test-utils";
import ModerationLayout from "./layout";
import { MODEL_QUEUE_PERMISSION } from "@/lib/auth/modelQueueAccess";

const mockReplace = vi.fn();
const { mockLoadEffectivePermissions, mockGetUnreadCount } = vi.hoisted(() => ({
  mockLoadEffectivePermissions: vi.fn(),
  mockGetUnreadCount: vi.fn(),
}));

vi.mock("next/navigation", () => ({
  useRouter: () => ({ replace: mockReplace }),
  usePathname: () => "/moderation/reports",
}));

vi.mock("@/lib/auth/loadEffectivePermissions", () => ({
  loadEffectivePermissions: (...args: unknown[]) => mockLoadEffectivePermissions(...args),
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

vi.mock("@/lib/plugins", () => ({
  useModerationNavItems: () => [
    {
      id: "models",
      label: "Model queue",
      group: "Content",
      icon: () => null,
      path: "/moderation/models",
    },
    {
      id: "reports",
      label: "Reports",
      group: "Content",
      icon: () => null,
      path: "/moderation/reports",
    },
  ],
}));

describe("ModerationLayout", () => {
  beforeEach(() => {
    mockReplace.mockClear();
    mockLoadEffectivePermissions.mockReset();
    mockLoadEffectivePermissions.mockRejectedValue(new Error("permissions unavailable"));
    mockGetUnreadCount.mockReset();
    mockGetUnreadCount.mockResolvedValue(0);
  });

  it("renders loading skeleton when isLoading", () => {
    render(
      <ModerationLayout>
        <div>Child</div>
      </ModerationLayout>,
      { mockAuth: { user: null, isLoading: true } }
    );

    const skeletons = document.querySelectorAll('[class*="animate"]');
    expect(skeletons.length).toBeGreaterThan(0);
  });

  it("redirects unauthenticated user to login", async () => {
    render(
      <ModerationLayout>
        <div>Child</div>
      </ModerationLayout>,
      { mockAuth: { user: null, isLoading: false } }
    );

    await waitFor(() => {
      expect(mockReplace).toHaveBeenCalledWith("/login?redirect=/moderation");
    });
  });

  it("redirects non-moderator user to dashboard", async () => {
    const userWithUserRole = {
      id: "u1",
      email: "u@ex.com",
      username: "user",
      accessToken: "t",
      roles: ["User"],
    };

    render(
      <ModerationLayout>
        <div>Child</div>
      </ModerationLayout>,
      { mockAuth: { user: userWithUserRole, isLoading: false } }
    );

    await waitFor(() => {
      expect(mockReplace).toHaveBeenCalledWith("/dashboard");
    });
  });

  it("renders PanelLayout for admin user", async () => {
    const adminUser = {
      id: "a1",
      email: "admin@ex.com",
      username: "admin",
      accessToken: "t",
      roles: ["Admin"],
    };

    render(
      <ModerationLayout>
        <div>Child content</div>
      </ModerationLayout>,
      { mockAuth: { user: adminUser, isLoading: false } }
    );

    await waitFor(() => {
      expect(screen.getByRole("heading", { name: "Moderation Control Panel" })).toBeInTheDocument();
    });
    expect(screen.getByText("Child content")).toBeInTheDocument();
  });

  it("renders PanelLayout for moderator user", async () => {
    const moderatorUser = {
      id: "m1",
      email: "mod@ex.com",
      username: "moderator",
      accessToken: "t",
      roles: ["Moderator"],
    };

    render(
      <ModerationLayout>
        <div>Child content</div>
      </ModerationLayout>,
      { mockAuth: { user: moderatorUser, isLoading: false } }
    );

    await waitFor(() => {
      expect(screen.getByRole("heading", { name: "Moderation Control Panel" })).toBeInTheDocument();
    });
    expect(screen.getByText("Child content")).toBeInTheDocument();
  });

  it("lets a custom role with the queue permission open moderation and shows the queue dot", async () => {
    // Arrange
    mockLoadEffectivePermissions.mockResolvedValue([MODEL_QUEUE_PERMISSION]);
    mockGetUnreadCount.mockResolvedValue(1);
    const reviewer = {
      id: "r1",
      email: "reviewer@ex.com",
      username: "reviewer",
      accessToken: "t",
      roles: ["Reviewer"],
    };

    // Act
    render(
      <ModerationLayout>
        <div>Child content</div>
      </ModerationLayout>,
      { mockAuth: { user: reviewer, isLoading: false } }
    );

    // Assert
    expect(await screen.findByRole("heading", { name: "Moderation Control Panel" })).toBeInTheDocument();
    expect(screen.getByText("Child content")).toBeInTheDocument();
    expect(await screen.findByText("New activity")).toBeInTheDocument();
    expect(mockReplace).not.toHaveBeenCalled();
  });
});
