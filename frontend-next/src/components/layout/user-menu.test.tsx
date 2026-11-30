import { useRef } from "react";
import { describe, it, expect, vi, beforeEach } from "vitest";
import { render, screen } from "@/test/test-utils";
import "@/lib/plugins/config";
import { UserMenu } from "./user-menu";
import { MODEL_QUEUE_PERMISSION } from "@/lib/auth/modelQueueAccess";

vi.mock("next/navigation", () => ({
  useRouter: () => ({ push: vi.fn(), replace: vi.fn() }),
}));

const { mockLoadEffectivePermissions, mockGetUnreadCount } = vi.hoisted(() => ({
  mockLoadEffectivePermissions: vi.fn(),
  mockGetUnreadCount: vi.fn(),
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

function OpenMenu() {
  const anchorRef = useRef<HTMLButtonElement>(null);
  return (
    <>
      <button ref={anchorRef} type="button">
        Account
      </button>
      <UserMenu isOpen onClose={() => {}} anchorRef={anchorRef} />
    </>
  );
}

describe("UserMenu moderation activity", () => {
  beforeEach(() => {
    mockLoadEffectivePermissions.mockReset();
    mockGetUnreadCount.mockReset();
    mockGetUnreadCount.mockResolvedValue(0);
  });

  it("shows a dot on Moderation when a queue notification is unread", async () => {
    // Arrange
    mockLoadEffectivePermissions.mockResolvedValue([MODEL_QUEUE_PERMISSION]);
    mockGetUnreadCount.mockResolvedValue(1);
    const reviewer = {
      id: "r1",
      email: "reviewer@ex.com",
      username: "reviewer",
      roles: ["Reviewer"],
    };

    // Act
    render(<OpenMenu />, { mockAuth: { user: reviewer, isLoading: false } });

    // Assert
    expect(await screen.findByText("New activity")).toBeInTheDocument();
    expect(screen.getByRole("link", { name: /moderation/i })).toBeInTheDocument();
    expect(screen.queryByRole("link", { name: /admin panel/i })).not.toBeInTheDocument();
    expect(mockGetUnreadCount).toHaveBeenCalledWith("ModelPendingReview");
  });

  it("leaves the Moderation item clear when the queue notifications are read", async () => {
    // Arrange
    mockLoadEffectivePermissions.mockResolvedValue([MODEL_QUEUE_PERMISSION]);
    mockGetUnreadCount.mockResolvedValue(0);
    const reviewer = {
      id: "r1",
      email: "reviewer@ex.com",
      username: "reviewer",
      roles: ["Reviewer"],
    };

    // Act
    render(<OpenMenu />, { mockAuth: { user: reviewer, isLoading: false } });

    // Assert
    expect(await screen.findByRole("link", { name: /moderation/i })).toBeInTheDocument();
    expect(screen.queryByText("New activity")).not.toBeInTheDocument();
  });
});
