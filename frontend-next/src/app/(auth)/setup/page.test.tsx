import { describe, it, expect, vi, beforeEach } from "vitest";
import userEvent from "@testing-library/user-event";
import { render, screen, waitFor } from "@/test/test-utils";
import type { AuthUser } from "@/lib/auth/authSession";
import { ADMIN_SYSTEM_SETTINGS_PERMISSION } from "@/lib/auth/adminAccess";
import SetupPage from "./page";

const navigation = vi.hoisted(() => ({
  replace: vi.fn(),
  push: vi.fn(),
}));
const mockStatus = vi.fn();
const mockComplete = vi.fn();
const mockLoadEffectivePermissions = vi.hoisted(() => vi.fn());

vi.mock("@/lib/auth/loadEffectivePermissions", () => ({
  loadEffectivePermissions: (...args: unknown[]) => mockLoadEffectivePermissions(...args),
}));

vi.mock("next/navigation", () => ({
  useRouter: () => navigation,
}));

vi.mock("@/lib/services/userSettingsService", async (importOriginal) => {
  const actual = await importOriginal<typeof import("@/lib/services/userSettingsService")>();
  return {
    ...actual,
    getUserSettings: () => Promise.resolve(actual.getDefaultSettings()),
  };
});

vi.mock("@/lib/api/clientFactory", () => ({
  ApiClientFactory: {
    getApiClient: () => ({
      checkFirstTimeSetup_GetSetupStatus: () => mockStatus(),
      completeFirstTimeSetup_CompleteSetup: () => mockComplete(),
    }),
  },
}));

vi.mock("@/setup/AdminAccountSetupStep", () => ({
  default: () => <div>Admin step</div>,
}));

vi.mock("@/setup/StorageSetupStep", () => ({
  default: ({ onComplete }: { onComplete: (data: Record<string, unknown>) => void }) => (
    <button type="button" onClick={() => onComplete({ storageConfigured: true })}>
      Finish storage
    </button>
  ),
}));

vi.mock("@/setup/EmailSetupStep", () => ({
  default: () => <div>Email step</div>,
}));

vi.mock("@/setup/SiteSetupLedgerStep", () => ({
  default: ({ onComplete }: { onComplete: (data: Record<string, unknown>) => void }) => (
    <button type="button" onClick={() => onComplete({ siteName: "Bench" })}>
      Finish site
    </button>
  ),
}));

const admin: AuthUser = {
  id: "admin-1",
  email: "admin@example.com",
  username: "admin",
  roles: ["Admin"],
};

const visitor: AuthUser = {
  id: "user-1",
  email: "visitor@example.com",
  username: "visitor",
  roles: ["User"],
};

describe("SetupPage", () => {
  beforeEach(() => {
    navigation.replace.mockReset();
    navigation.push.mockReset();
    mockStatus.mockReset();
    mockComplete.mockReset().mockResolvedValue({ success: true });
    mockLoadEffectivePermissions.mockReset().mockImplementation((userId: string) =>
      Promise.resolve(userId === admin.id ? [ADMIN_SYSTEM_SETTINGS_PERMISSION] : [])
    );
  });

  it("sends a signed-out visitor to login", async () => {
    const user = null;

    render(<SetupPage />, { mockAuth: { user, isLoading: false } });

    await waitFor(() => expect(navigation.replace).toHaveBeenCalledWith("/login"));
  });

  it("sends a non-admin to the home page", async () => {
    const user = visitor;

    render(<SetupPage />, { mockAuth: { user, isLoading: false } });

    await waitFor(() => expect(navigation.replace).toHaveBeenCalledWith("/"));
  });

  it("resumes on the email step when admin and storage are already configured", async () => {
    mockStatus.mockResolvedValue({
      isAdminConfigured: true,
      isStorageConfigured: true,
      isEmailConfigured: false,
      isSiteConfigured: false,
    });

    render(<SetupPage />, { mockAuth: { user: admin, isLoading: false } });

    expect(await screen.findByText("Step 3 of 4: Email")).toBeInTheDocument();
    expect(screen.getByText("Email step")).toBeInTheDocument();
    expect(screen.queryByText("Admin step")).not.toBeInTheDocument();
  });

  it("moves from storage to email after storage is saved", async () => {
    mockStatus.mockResolvedValue({
      isAdminConfigured: true,
      isStorageConfigured: false,
      isEmailConfigured: false,
      isSiteConfigured: false,
    });
    const user = userEvent.setup();
    render(<SetupPage />, { mockAuth: { user: admin, isLoading: false } });
    expect(await screen.findByText("Step 2 of 4: Object storage")).toBeInTheDocument();

    await user.click(screen.getByRole("button", { name: "Finish storage" }));

    expect(await screen.findByText("Step 3 of 4: Email")).toBeInTheDocument();
    expect(screen.getByText("Email step")).toBeInTheDocument();
  });

  it("completes setup once and leaves the setup route", async () => {
    mockStatus.mockResolvedValue({
      isAdminConfigured: true,
      isStorageConfigured: true,
      isEmailConfigured: true,
      isSiteConfigured: false,
    });
    const user = userEvent.setup();
    render(<SetupPage />, { mockAuth: { user: admin, isLoading: false } });
    await screen.findByRole("button", { name: "Finish site" });

    await user.click(screen.getByRole("button", { name: "Finish site" }));
    await screen.findByRole("heading", { name: "Setup complete" });
    await user.click(screen.getByRole("button", { name: "Go to Dashboard" }));

    expect(mockComplete).toHaveBeenCalledTimes(1);
    expect(navigation.push).toHaveBeenCalledWith("/");
  });
});