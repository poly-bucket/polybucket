import { describe, it, expect, vi, beforeAll, beforeEach } from "vitest";
import userEvent from "@testing-library/user-event";
import { render, screen, waitFor, within } from "@/test/test-utils";
import { UsersTab } from "./users-tab";
import { formatDate } from "@/lib/utils/format";

const mockGetUsers = vi.fn();
const mockGetAllRolesUnpaginated = vi.fn();
const mockBanUser = vi.fn();
const mockUnbanUser = vi.fn();

vi.mock("sonner", () => ({
  toast: { success: vi.fn(), error: vi.fn() },
}));

vi.mock("@/lib/services/adminService", () => ({
  getUsers: (...args: unknown[]) => mockGetUsers(...args),
  getAllRolesUnpaginated: (...args: unknown[]) => mockGetAllRolesUnpaginated(...args),
  banUser: (...args: unknown[]) => mockBanUser(...args),
  unbanUser: (...args: unknown[]) => mockUnbanUser(...args),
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

beforeAll(() => {
  Element.prototype.hasPointerCapture = () => false;
  Element.prototype.setPointerCapture = () => {};
  Element.prototype.releasePointerCapture = () => {};
  Element.prototype.scrollIntoView = () => {};
});

function listedUser(overrides: Record<string, unknown> = {}) {
  return {
    id: "user-1",
    username: "maker",
    email: "maker@test.com",
    roleName: "User",
    isBanned: false,
    emailVerifiedAt: new Date("2026-11-01T00:00:00.000Z"),
    createdAt: new Date("2026-11-04T15:41:31.000Z"),
    ...overrides,
  };
}

describe("UsersTab", () => {
  beforeEach(() => {
    mockGetUsers.mockReset();
    mockGetAllRolesUnpaginated.mockReset();
    mockBanUser.mockReset();
    mockUnbanUser.mockReset();
    mockBanUser.mockResolvedValue(undefined);
    mockUnbanUser.mockResolvedValue(undefined);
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

  it("bans a user with a reason", async () => {
    // Arrange
    const user = userEvent.setup();
    mockGetUsers.mockResolvedValue({
      users: [listedUser()],
      totalCount: 1,
      totalPages: 1,
    });
    render(<UsersTab />);
    await screen.findByRole("button", { name: "Actions for maker" });

    // Act
    await user.click(screen.getByRole("button", { name: "Actions for maker" }));
    await user.click(await screen.findByRole("menuitem", { name: "Ban" }));
    await user.type(screen.getByLabelText("Reason"), "Spam");
    await user.click(screen.getByRole("button", { name: "Ban User" }));

    // Assert
    expect(mockBanUser).toHaveBeenCalledWith(
      "user-1",
      expect.objectContaining({ reason: "Spam" })
    );
  });

  it("does not ban a user when the reason is empty", async () => {
    // Arrange
    const user = userEvent.setup();
    mockGetUsers.mockResolvedValue({
      users: [listedUser()],
      totalCount: 1,
      totalPages: 1,
    });
    render(<UsersTab />);
    await screen.findByRole("button", { name: "Actions for maker" });

    // Act
    await user.click(screen.getByRole("button", { name: "Actions for maker" }));
    await user.click(await screen.findByRole("menuitem", { name: "Ban" }));
    const dialog = await screen.findByRole("dialog", { name: "Ban User" });

    // Assert
    expect(within(dialog).getByRole("button", { name: "Ban User" })).toBeDisabled();
    expect(mockBanUser).not.toHaveBeenCalled();
  });

  it("unbans a banned user", async () => {
    // Arrange
    const user = userEvent.setup();
    mockGetUsers.mockResolvedValue({
      users: [listedUser({ isBanned: true, username: "blocked" })],
      totalCount: 1,
      totalPages: 1,
    });
    render(<UsersTab />);
    await screen.findByRole("button", { name: "Actions for blocked" });

    // Act
    await user.click(screen.getByRole("button", { name: "Actions for blocked" }));
    await user.click(await screen.findByRole("menuitem", { name: "Unban" }));
    const dialog = await screen.findByRole("dialog", { name: "Unban User" });
    await user.click(within(dialog).getByRole("button", { name: "Unban User" }));

    // Assert
    expect(mockUnbanUser).toHaveBeenCalledWith("user-1");
  });
});