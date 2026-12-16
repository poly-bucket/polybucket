import { describe, it, expect, vi, beforeAll, beforeEach } from "vitest";
import userEvent from "@testing-library/user-event";
import { render, screen, within } from "@/test/test-utils";
import { toast } from "sonner";
import { RolesTab } from "./roles-tab";

const mockGetRoles = vi.fn();
const mockGetAllPermissions = vi.fn();
const mockCreateRole = vi.fn();
const mockUpdateRole = vi.fn();
const mockDeleteRole = vi.fn();
const mockAssignPermissionsToRole = vi.fn();
const mockRemovePermissionsFromRole = vi.fn();
const mockGetSiteSettings = vi.fn();
const mockGetAllRolesUnpaginated = vi.fn();

vi.mock("sonner", () => ({
  toast: { success: vi.fn(), error: vi.fn() },
}));

vi.mock("@/lib/services/adminService", () => ({
  getRoles: (...args: unknown[]) => mockGetRoles(...args),
  getAllPermissions: (...args: unknown[]) => mockGetAllPermissions(...args),
  createRole: (...args: unknown[]) => mockCreateRole(...args),
  updateRole: (...args: unknown[]) => mockUpdateRole(...args),
  deleteRole: (...args: unknown[]) => mockDeleteRole(...args),
  assignPermissionsToRole: (...args: unknown[]) => mockAssignPermissionsToRole(...args),
  removePermissionsFromRole: (...args: unknown[]) => mockRemovePermissionsFromRole(...args),
  getSiteSettings: (...args: unknown[]) => mockGetSiteSettings(...args),
  getAllRolesUnpaginated: (...args: unknown[]) => mockGetAllRolesUnpaginated(...args),
  updateSiteSettingsMerged: vi.fn(),
  mergeSiteSettingsPatch: (base: object, patch: object) => ({ ...base, ...patch }),
}));

beforeAll(() => {
  Element.prototype.hasPointerCapture = () => false;
  Element.prototype.setPointerCapture = () => {};
  Element.prototype.releasePointerCapture = () => {};
  Element.prototype.scrollIntoView = () => {};
});

const curator = {
  id: "role-1",
  name: "Curator",
  description: "Curates the catalog",
  priority: 10,
  isSystemRole: false,
  canBeDeleted: true,
  isActive: true,
  permissions: [] as string[],
  userCount: 2,
  color: "#3B82F6",
};

const catalog = [
  { name: "models.read", category: "Models", description: "Read models" },
  { name: "models.write", category: "Models", description: "Write models" },
];

describe("RolesTab", () => {
  beforeEach(() => {
    mockGetRoles.mockReset();
    mockGetAllPermissions.mockReset();
    mockCreateRole.mockReset();
    mockUpdateRole.mockReset();
    mockDeleteRole.mockReset();
    mockAssignPermissionsToRole.mockReset();
    mockRemovePermissionsFromRole.mockReset();
    mockGetSiteSettings.mockReset();
    mockGetAllRolesUnpaginated.mockReset();
    vi.mocked(toast.success).mockReset();
    vi.mocked(toast.error).mockReset();
    mockGetRoles.mockResolvedValue({
      roles: [],
      pagination: { totalCount: 0, totalPages: 1 },
    });
    mockGetAllPermissions.mockResolvedValue([]);
    mockGetSiteSettings.mockResolvedValue({});
    mockGetAllRolesUnpaginated.mockResolvedValue([]);
    mockCreateRole.mockResolvedValue(undefined);
    mockUpdateRole.mockResolvedValue(undefined);
    mockDeleteRole.mockResolvedValue(undefined);
    mockAssignPermissionsToRole.mockResolvedValue(undefined);
    mockRemovePermissionsFromRole.mockResolvedValue(undefined);
  });

  it("does not create a role when the name is blank", async () => {
    // Arrange
    const user = userEvent.setup();
    render(<RolesTab />);
    await screen.findByRole("button", { name: "Create Role" });

    // Act
    await user.click(screen.getByRole("button", { name: "Create Role" }));
    const sheet = await screen.findByRole("dialog", { name: "Create Role" });

    // Assert
    expect(within(sheet).getByRole("button", { name: "Create Role" })).toBeDisabled();
    expect(mockCreateRole).not.toHaveBeenCalled();
  });

  it("assigns the selected permission names", async () => {
    // Arrange
    const user = userEvent.setup();
    mockGetRoles.mockResolvedValue({
      roles: [curator],
      pagination: { totalCount: 1, totalPages: 1 },
    });
    mockGetAllPermissions.mockResolvedValue(catalog);
    render(<RolesTab />);
    await user.click(await screen.findByRole("button", { name: /^Curator/ }));

    // Act
    await user.click(screen.getByRole("switch", { name: /models\.read/ }));
    await user.click(screen.getByRole("switch", { name: /models\.write/ }));
    await user.click(screen.getByRole("button", { name: "Save Permissions" }));

    // Assert
    expect(mockAssignPermissionsToRole).toHaveBeenCalledWith(
      "role-1",
      expect.objectContaining({
        permissionNames: expect.arrayContaining(["models.read", "models.write"]),
      })
    );
    const request = mockAssignPermissionsToRole.mock.calls[0][1] as {
      permissionNames: string[];
    };
    expect(request.permissionNames).toHaveLength(2);
  });

  it("duplicates a role with the copied permissions", async () => {
    // Arrange
    const user = userEvent.setup();
    const source = {
      ...curator,
      permissions: ["models.read", "models.write"],
    };
    mockGetRoles.mockResolvedValue({
      roles: [source],
      pagination: { totalCount: 1, totalPages: 1 },
    });
    render(<RolesTab />);
    await screen.findByRole("button", { name: "Actions for Curator" });

    // Act
    await user.click(screen.getByRole("button", { name: "Actions for Curator" }));
    await user.click(await screen.findByRole("menuitem", { name: "Duplicate" }));
    const sheet = await screen.findByRole("dialog", { name: "Create Role" });

    // Assert
    expect(within(sheet).getByLabelText("Name")).toHaveValue("Curator (copy)");
    expect(screen.getByText(/2 permissions copied/)).toBeInTheDocument();
    expect(mockDeleteRole).not.toHaveBeenCalled();

    // Act
    await user.click(within(sheet).getByRole("button", { name: "Create Role" }));

    // Assert
    expect(mockCreateRole).toHaveBeenCalledWith(
      expect.objectContaining({
        name: "Curator (copy)",
        initialPermissions: ["models.read", "models.write"],
      })
    );
  });

  it("deletes a role only after confirm", async () => {
    // Arrange
    const user = userEvent.setup();
    mockGetRoles.mockResolvedValue({
      roles: [curator],
      pagination: { totalCount: 1, totalPages: 1 },
    });
    render(<RolesTab />);
    await screen.findByRole("button", { name: "Actions for Curator" });

    // Act
    await user.click(screen.getByRole("button", { name: "Actions for Curator" }));
    await user.click(await screen.findByRole("menuitem", { name: "Delete" }));
    const dialog = await screen.findByRole("dialog", { name: "Delete Role" });
    await user.click(within(dialog).getByRole("button", { name: "Cancel" }));

    // Assert
    expect(mockDeleteRole).not.toHaveBeenCalled();

    // Act
    await user.click(screen.getByRole("button", { name: "Actions for Curator" }));
    await user.click(await screen.findByRole("menuitem", { name: "Delete" }));
    const confirm = await screen.findByRole("dialog", { name: "Delete Role" });
    await user.click(within(confirm).getByRole("button", { name: "Delete" }));

    // Assert
    expect(mockDeleteRole).toHaveBeenCalledTimes(1);
    expect(mockDeleteRole).toHaveBeenCalledWith("role-1");
  });

  it("hides delete when the role cannot be deleted", async () => {
    // Arrange
    const user = userEvent.setup();
    mockGetRoles.mockResolvedValue({
      roles: [{ ...curator, id: "role-system", name: "Owner", canBeDeleted: false, isSystemRole: true }],
      pagination: { totalCount: 1, totalPages: 1 },
    });
    render(<RolesTab />);
    await screen.findByRole("button", { name: "Actions for Owner" });

    // Act
    await user.click(screen.getByRole("button", { name: "Actions for Owner" }));
    await screen.findByRole("menuitem", { name: "Duplicate" });

    // Assert
    expect(screen.queryByRole("menuitem", { name: "Delete" })).not.toBeInTheDocument();
  });

  it("keeps the edit sheet open when the update fails", async () => {
    // Arrange
    const user = userEvent.setup();
    mockGetRoles.mockResolvedValue({
      roles: [curator],
      pagination: { totalCount: 1, totalPages: 1 },
    });
    mockUpdateRole.mockRejectedValue(new Error("nope"));
    render(<RolesTab />);
    await screen.findByRole("button", { name: "Actions for Curator" });

    // Act
    await user.click(screen.getByRole("button", { name: "Actions for Curator" }));
    await user.click(await screen.findByRole("menuitem", { name: "Edit details" }));
    const sheet = await screen.findByRole("dialog", { name: "Edit Curator" });
    await user.clear(within(sheet).getByLabelText("Name"));
    await user.type(within(sheet).getByLabelText("Name"), "Curator plus");
    await user.click(within(sheet).getByRole("button", { name: "Save changes" }));

    // Assert
    expect(await screen.findByRole("dialog", { name: "Edit Curator" })).toBeInTheDocument();
    expect(toast.error).toHaveBeenCalledWith("Failed to update role");
  });
});
