import { describe, expect, it, vi, beforeEach } from "vitest";
import { render, screen, waitFor } from "@/test/test-utils";
import userEvent from "@testing-library/user-event";
import { AxiosError } from "axios";
import { EditUserSheet } from "./edit-user-sheet";

const getAdminUser = vi.fn();
const updateUserAsAdmin = vi.fn();

vi.mock("@/lib/services/adminService", () => ({
  getAdminUser: (...args: unknown[]) => getAdminUser(...args),
  updateUserAsAdmin: (...args: unknown[]) => updateUserAsAdmin(...args),
}));

const userRoleId = "11111111-1111-1111-1111-111111111111";
const moderatorRoleId = "22222222-2222-2222-2222-222222222222";

const loadedUser = {
  id: "user-1",
  email: "maker@example.com",
  username: "maker",
  firstName: "",
  lastName: "",
  bio: "",
  country: "",
  websiteUrl: "",
  twitterUrl: "",
  instagramUrl: "",
  youTubeUrl: "",
  isProfilePublic: true,
  showEmail: false,
  showLastLogin: false,
  showStatistics: true,
  primaryRoleId: userRoleId,
  roleIds: [userRoleId],
  isBanned: false,
  isFederated: false,
};

function renderSheet() {
  return render(
    <EditUserSheet
      userId="user-1"
      open
      roles={[
        { id: userRoleId, name: "User" },
        { id: moderatorRoleId, name: "Moderator" },
      ]}
      onOpenChange={() => {}}
      onSaved={() => {}}
    />
  );
}

describe("EditUserSheet", () => {
  beforeEach(() => {
    getAdminUser.mockReset();
    updateUserAsAdmin.mockReset();
    getAdminUser.mockResolvedValue(loadedUser);
    updateUserAsAdmin.mockResolvedValue(loadedUser);
  });

  it("saves a bio and a second role", async () => {
    const user = userEvent.setup();
    renderSheet();

    await user.click(await screen.findByRole("tab", { name: "Profile" }));
    const bio = await screen.findByLabelText("Bio");
    await user.type(bio, "Makes useful things");
    await user.click(screen.getByRole("tab", { name: "Roles" }));
    await user.click(screen.getByRole("checkbox", { name: "Moderator" }));
    await user.click(screen.getByRole("button", { name: "Save" }));

    await waitFor(() => {
      expect(updateUserAsAdmin).toHaveBeenCalledWith(
        "user-1",
        expect.objectContaining({
          bio: "Makes useful things",
          roleIds: [userRoleId, moderatorRoleId],
          primaryRoleId: userRoleId,
        })
      );
    });
  });

  it("shows a duplicate email error", async () => {
    const user = userEvent.setup();
    const error = new AxiosError("conflict");
    error.response = {
      status: 409,
      data: { message: "Email is already registered" },
      statusText: "Conflict",
      headers: {},
      config: { headers: {} },
    } as AxiosError["response"];
    updateUserAsAdmin.mockRejectedValue(error);
    renderSheet();

    await screen.findByLabelText("Email");
    await user.click(screen.getByRole("button", { name: "Save" }));

    expect(await screen.findByText("Email is already registered")).toBeInTheDocument();
  });
});
