import { describe, it, expect, vi, beforeEach } from "vitest";
import userEvent from "@testing-library/user-event";
import { act, fireEvent, render, screen, waitFor } from "@/test/test-utils";
import { FederationTab } from "./federation-tab";

const mockGetFederatedInstances = vi.fn();
const mockCreateFederatedInstance = vi.fn();
const mockDeleteFederatedInstance = vi.fn();
const mockGetFederationHealth = vi.fn();
const mockGetStagedFederatedModels = vi.fn();
const mockImportFederatedModel = vi.fn();

vi.mock("sonner", () => ({
  toast: { success: vi.fn(), error: vi.fn() },
}));

vi.mock("./federation-instance-section", async () => {
  const React = await import("react");
  return {
    FederationInstanceSection: ({
      onFederationEnabledChange,
    }: {
      onFederationEnabledChange?: (enabled: boolean) => void;
    }) => {
      React.useEffect(() => {
        onFederationEnabledChange?.(true);
      }, [onFederationEnabledChange]);
      return null;
    },
  };
});

vi.mock("@/lib/services/adminService", () => ({
  getFederatedInstances: (...args: unknown[]) => mockGetFederatedInstances(...args),
  createFederatedInstance: (...args: unknown[]) => mockCreateFederatedInstance(...args),
  updateFederatedInstance: vi.fn(),
  deleteFederatedInstance: (...args: unknown[]) => mockDeleteFederatedInstance(...args),
  getFederationHealth: (...args: unknown[]) => mockGetFederationHealth(...args),
  startFederationHandshake: vi.fn(),
  syncFederatedInstance: vi.fn(),
  getStagedFederatedModels: (...args: unknown[]) => mockGetStagedFederatedModels(...args),
  importFederatedModel: (...args: unknown[]) => mockImportFederatedModel(...args),
}));

const peer = {
  id: "inst-1",
  name: "Peer",
  baseUrl: "https://peer.example.com",
  status: "active",
  isEnabled: true,
  syncMode: "Manual",
};

describe("FederationTab", () => {
  beforeEach(() => {
    window.history.replaceState(null, "", "/admin/federation");
    mockGetFederatedInstances.mockReset();
    mockCreateFederatedInstance.mockReset();
    mockDeleteFederatedInstance.mockReset();
    mockGetFederationHealth.mockReset();
    mockGetStagedFederatedModels.mockReset();
    mockImportFederatedModel.mockReset();
    mockGetFederatedInstances.mockResolvedValue([]);
    mockCreateFederatedInstance.mockResolvedValue(undefined);
    mockDeleteFederatedInstance.mockResolvedValue(undefined);
    mockGetFederationHealth.mockResolvedValue({ isReachable: true, responseTimeMs: 12 });
    mockGetStagedFederatedModels.mockResolvedValue([]);
  });

  it("shows an empty state when there are no instances", async () => {
    // Arrange
    mockGetFederatedInstances.mockResolvedValue([]);

    // Act
    render(<FederationTab />);

    // Assert
    expect(await screen.findByText("No federated instances")).toBeInTheDocument();
  });

  it("creates an instance from a remote URL and ignores a blank URL", async () => {
    // Arrange
    const user = userEvent.setup();
    render(<FederationTab />);
    const add = await screen.findByRole("button", { name: "Add Instance" });
    await waitFor(() => expect(add).toBeEnabled());

    // Act
    await user.click(add);
    await user.type(screen.getByLabelText("Name"), "Remote");
    await user.type(screen.getByLabelText("Base URL"), "https://remote.example.com");
    await user.click(screen.getByRole("button", { name: "Add", exact: true }));

    // Assert
    expect(mockCreateFederatedInstance).toHaveBeenCalledWith(
      expect.objectContaining({ baseUrl: "https://remote.example.com" })
    );

    // Act
    await user.click(await screen.findByRole("button", { name: "Add Instance" }));
    await user.type(screen.getByLabelText("Name"), "Remote");

    // Assert
    expect(screen.getByRole("button", { name: "Add", exact: true })).toBeDisabled();
    expect(mockCreateFederatedInstance).toHaveBeenCalledTimes(1);
  });

  it("deletes an instance after confirm", async () => {
    // Arrange
    const user = userEvent.setup();
    mockGetFederatedInstances.mockResolvedValue([peer]);
    render(<FederationTab />);
    const remove = await screen.findByRole("button", { name: "Delete Peer" });
    await waitFor(() => expect(remove).toBeEnabled());

    // Act
    await user.click(remove);
    await user.click(await screen.findByRole("button", { name: "Delete", exact: true }));

    // Assert
    expect(mockDeleteFederatedInstance).toHaveBeenCalledTimes(1);
    expect(mockDeleteFederatedInstance).toHaveBeenCalledWith("inst-1");
  });

  it("imports a staged model once while the request is in flight", async () => {
    // Arrange
    const user = userEvent.setup();
    let resolveImport: (value: unknown) => void = () => {};
    mockGetFederatedInstances.mockResolvedValue([peer]);
    mockGetStagedFederatedModels.mockResolvedValue([
      {
        id: "staged-1",
        federatedInstanceId: "inst-1",
        remoteModelId: "remote-9",
        localModelId: null,
        remoteModelName: "Benchy",
        remoteModelDescription: "A boat",
        remoteAuthorName: "Ada",
        remoteFileSize: 1024,
        syncStatus: "Staged",
        isVisible: true,
        hasLocalCache: false,
        remoteUpdatedAt: "2026-01-01T00:00:00.000Z",
      },
    ]);
    mockImportFederatedModel.mockImplementation(
      () =>
        new Promise((resolve) => {
          resolveImport = resolve;
        })
    );
    render(<FederationTab />);

    // Act
    await user.click(await screen.findByRole("tab", { name: "Catalog" }));
    const importButton = await screen.findByRole("button", { name: "Import", exact: true });
    await waitFor(() => expect(importButton).toBeEnabled());
    await user.click(importButton);
    const importing = await screen.findByRole("button", { name: "Importing..." });
    fireEvent.click(importing);

    // Assert
    expect(mockImportFederatedModel).toHaveBeenCalledTimes(1);
    expect(mockImportFederatedModel).toHaveBeenCalledWith({
      instanceId: "inst-1",
      remoteModelId: "remote-9",
    });
    await act(async () => {
      resolveImport({});
    });
  });

  it("runs a health check once during the cooldown", async () => {
    // Arrange
    const user = userEvent.setup();
    mockGetFederatedInstances.mockResolvedValue([peer]);
    render(<FederationTab />);
    const health = await screen.findByRole("button", { name: "Check health of Peer" });

    // Act
    await user.click(health);
    fireEvent.click(health);

    // Assert
    expect(mockGetFederationHealth).toHaveBeenCalledTimes(1);
    expect(mockGetFederationHealth).toHaveBeenCalledWith("inst-1");
    expect(health).toBeDisabled();
  });
});
