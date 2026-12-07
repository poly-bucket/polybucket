import { describe, it, expect, vi, beforeEach } from "vitest";
import { render, screen, waitFor } from "@/test/test-utils";
import { UsersTab } from "./users-tab";
import { formatDate } from "@/lib/utils/format";

const mockGetUsers = vi.fn();
const mockGetAllRolesUnpaginated = vi.fn();

vi.mock("@/lib/services/adminService", () => ({
  getUsers: (...args: unknown[]) => mockGetUsers(...args),
  getAllRolesUnpaginated: (...args: unknown[]) => mockGetAllRolesUnpaginated(...args),
  banUser: vi.fn(),
  unbanUser: vi.fn(),
  createUser: vi.fn(),
}));

vi.mock("@/lib/auth/impersonation", () => ({
  fetchImpersonationEnabled: vi.fn().mockResolvedValue(false),
  canImpersonateListedUser: vi.fn().mockReturnValue(false),
  startImpersonation: vi.fn(),
}));

vi.mock("./edit-user-sheet", () => ({
  EditUserSheet: () => null,
}));

describe("UsersTab", () => {
  beforeEach(() => {
    mockGetUsers.mockReset();
    mockGetAllRolesUnpaginated.mockReset();
    mockGetAllRolesUnpaginated.mockResolvedValue([]);
    mockGetUsers.mockResolvedValue({
      users: [],
      totalCount: 0,
      totalPages: 1,
    });
  });

  it("shows formatted last login when the API returns lastLoginAt", async () => {
    const lastLoginAt = new Date("2026-12-07T12:00:00.000Z");
    const createdAt = new Date("2026-11-04T15:41:31.000Z");

    mockGetUsers.mockResolvedValue({
      users: [
        {
          id: "user-1",
          username: "admin",
          email: "admin@test.com",
          roleName: "Admin",
          isBanned: false,
          lastLoginAt,
          createdAt,
        },
      ],
      totalCount: 1,
      totalPages: 1,
    });

    render(<UsersTab />);

    await waitFor(() => {
      expect(screen.getByText("admin")).toBeInTheDocument();
    });

    expect(screen.getByText(formatDate(lastLoginAt))).toBeInTheDocument();
    expect(screen.queryByText("Never")).not.toBeInTheDocument();
  });

  it("shows Never for last login when lastLoginAt is missing", async () => {
    const createdAt = new Date("2026-11-04T15:41:31.000Z");

    mockGetUsers.mockResolvedValue({
      users: [
        {
          id: "user-1",
          username: "newuser",
          email: "new@test.com",
          roleName: "User",
          isBanned: false,
          createdAt,
        },
      ],
      totalCount: 1,
      totalPages: 1,
    });

    render(<UsersTab />);

    await waitFor(() => {
      expect(screen.getByText("newuser")).toBeInTheDocument();
    });

    expect(screen.getByText("Never")).toBeInTheDocument();
    expect(screen.getByText(formatDate(createdAt))).toBeInTheDocument();
  });
});