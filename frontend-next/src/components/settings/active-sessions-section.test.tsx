import { describe, it, expect, vi, beforeEach } from "vitest";
import userEvent from "@testing-library/user-event";
import { render, screen, waitFor } from "@/test/test-utils";
import { ActiveSessionsSection } from "./active-sessions-section";
import {
  getActiveSessions,
  revokeAllSessions,
  revokeSession,
} from "@/lib/services/dangerZoneService";

const mockPush = vi.fn();
const mockLogout = vi.fn();

vi.mock("next/navigation", () => ({
  useRouter: () => ({ push: mockPush }),
}));

vi.mock("@/lib/services/dangerZoneService", () => ({
  getActiveSessions: vi.fn(),
  revokeAllSessions: vi.fn(),
  revokeSession: vi.fn(),
}));

vi.mock("sonner", () => ({
  toast: {
    success: vi.fn(),
    error: vi.fn(),
  },
}));

describe("ActiveSessionsSection", () => {
  const mockUser = {
    id: "u1",
    email: "a@b.com",
    username: "myuser",
    accessToken: "t",
  };

  const session = {
    sessionId: "s1",
    createdAt: new Date("2026-11-01T10:00:00Z").toISOString(),
    expiresAt: new Date("2026-12-01T10:00:00Z").toISOString(),
    createdByIp: "203.0.113.7",
  };

  beforeEach(() => {
    vi.mocked(getActiveSessions).mockResolvedValue([session]);
    vi.mocked(revokeSession).mockResolvedValue(undefined);
    vi.mocked(revokeAllSessions).mockResolvedValue(undefined);
    mockPush.mockClear();
    mockLogout.mockClear();
  });

  it("lists active sessions by IP address", async () => {
    // Arrange
    render(<ActiveSessionsSection />, {
      mockAuth: { user: mockUser, logout: mockLogout },
    });

    // Act
    const ip = await screen.findByText("203.0.113.7");

    // Assert
    expect(ip).toBeInTheDocument();
    expect(getActiveSessions).toHaveBeenCalledTimes(1);
  });

  it("revokes one session and removes it from the list", async () => {
    // Arrange
    const user = userEvent.setup();
    render(<ActiveSessionsSection />, {
      mockAuth: { user: mockUser, logout: mockLogout },
    });
    await screen.findByText("203.0.113.7");

    // Act
    await user.click(screen.getByRole("button", { name: /^revoke$/i }));

    // Assert
    await waitFor(() => {
      expect(revokeSession).toHaveBeenCalledWith("s1");
      expect(screen.queryByText("203.0.113.7")).not.toBeInTheDocument();
    });
  });

  it("signs out everywhere and redirects to login", async () => {
    // Arrange
    const user = userEvent.setup();
    render(<ActiveSessionsSection />, {
      mockAuth: { user: mockUser, logout: mockLogout },
    });

    // Act
    await user.click(screen.getByRole("button", { name: /sign out of all sessions/i }));
    await user.click(screen.getByRole("button", { name: /^confirm$/i }));

    // Assert
    await waitFor(() => {
      expect(revokeAllSessions).toHaveBeenCalled();
      expect(mockLogout).toHaveBeenCalled();
      expect(mockPush).toHaveBeenCalledWith("/login");
    });
  });
});
