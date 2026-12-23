import { describe, it, expect, vi, beforeEach } from "vitest";
import userEvent from "@testing-library/user-event";
import { act, fireEvent, render, screen, waitFor } from "@/test/test-utils";
import { toast } from "sonner";
import { FederationTab } from "./federation-tab";

const mockGetFederatedInstances = vi.fn();
const mockCreateFederatedInstance = vi.fn();
const mockDeleteFederatedInstance = vi.fn();
const mockGetFederationHealth = vi.fn();
const mockGetStagedFederatedModels = vi.fn();
const mockImportFederatedModel = vi.fn();
const mockSyncFederatedInstance = vi.fn();
const mockStartFederationHandshake = vi.fn();
const mockPreviewFederationPeer = vi.fn();
const mockGetFederationHandshakeHistory = vi.fn();
const mockUpdateFederatedInstance = vi.fn();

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

vi.mock("@/lib/services/emailService", () => ({
  getEmailSettings: vi.fn().mockResolvedValue({ publicBaseUrl: "https://local.example.com" }),
}));

vi.mock("@/lib/services/adminService", () => ({
  getFederatedInstances: (...args: unknown[]) => mockGetFederatedInstances(...args),
  createFederatedInstance: (...args: unknown[]) => mockCreateFederatedInstance(...args),
  updateFederatedInstance: (...args: unknown[]) => mockUpdateFederatedInstance(...args),
  deleteFederatedInstance: (...args: unknown[]) => mockDeleteFederatedInstance(...args),
  getFederationHealth: (...args: unknown[]) => mockGetFederationHealth(...args),
  startFederationHandshake: (...args: unknown[]) => mockStartFederationHandshake(...args),
  previewFederationPeer: (...args: unknown[]) => mockPreviewFederationPeer(...args),
  getFederationHandshakeHistory: (...args: unknown[]) => mockGetFederationHandshakeHistory(...args),
  syncFederatedInstance: (...args: unknown[]) => mockSyncFederatedInstance(...args),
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
    mockSyncFederatedInstance.mockReset();
    mockStartFederationHandshake.mockReset();
    mockPreviewFederationPeer.mockReset();
    mockGetFederationHandshakeHistory.mockReset();
    mockUpdateFederatedInstance.mockReset();
    vi.mocked(toast.success).mockClear();
    vi.mocked(toast.error).mockClear();
    mockGetFederatedInstances.mockResolvedValue([]);
    mockCreateFederatedInstance.mockResolvedValue(undefined);
    mockUpdateFederatedInstance.mockResolvedValue(undefined);
    mockDeleteFederatedInstance.mockResolvedValue(undefined);
    mockGetFederationHealth.mockResolvedValue({ isReachable: true, responseTimeMs: 12 });
    mockGetStagedFederatedModels.mockResolvedValue([]);
    mockGetFederationHandshakeHistory.mockResolvedValue([]);
    mockPreviewFederationPeer.mockResolvedValue({
      instanceName: "Remote Node",
      software: "PolyBucket",
      federationEnabled: true,
      remoteUrl: "https://remote.example.com",
    });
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

  it("prefills the edit dialog from the selected instance", async () => {
    // Arrange
    const user = userEvent.setup();
    const editablePeer = {
      ...peer,
      description: "Remote hub",
      syncMode: "Automatic",
      syncInterval: "Weekly",
      autoImportNewModels: true,
    };
    mockGetFederatedInstances.mockResolvedValue([editablePeer]);
    render(<FederationTab />);
    const edit = await screen.findByRole("button", { name: "Edit Peer" });
    await waitFor(() => expect(edit).toBeEnabled());

    // Act
    await user.click(edit);

    // Assert
    expect(await screen.findByRole("heading", { name: "Edit Instance" })).toBeInTheDocument();
    expect(screen.getByLabelText("Name")).toHaveValue("Peer");
    expect(screen.getByLabelText("Base URL")).toHaveValue("https://peer.example.com");
    expect(screen.getByLabelText("Description")).toHaveValue("Remote hub");
    expect(screen.getByLabelText("Auto-import new models")).toBeChecked();
    expect(screen.getByLabelText("Enabled")).toBeChecked();
  });

  it("saves instance edits with sync schedule and auto-import", async () => {
    // Arrange
    const user = userEvent.setup();
    mockGetFederatedInstances.mockResolvedValue([
      {
        ...peer,
        syncMode: "Automatic",
        syncInterval: "Daily",
        autoImportNewModels: false,
      },
    ]);
    render(<FederationTab />);
    await user.click(await screen.findByRole("button", { name: "Edit Peer" }));
    await screen.findByRole("heading", { name: "Edit Instance" });

    // Act
    await user.clear(screen.getByLabelText("Name"));
    await user.type(screen.getByLabelText("Name"), "Peer Updated");
    await user.click(screen.getByLabelText("Auto-import new models"));
    await user.click(screen.getByRole("button", { name: "Save", exact: true }));

    // Assert
    await waitFor(() => expect(mockUpdateFederatedInstance).toHaveBeenCalledTimes(1));
    expect(mockUpdateFederatedInstance).toHaveBeenCalledWith(
      "inst-1",
      expect.objectContaining({
        name: "Peer Updated",
        baseUrl: "https://peer.example.com",
        syncMode: "Automatic",
        syncInterval: "Daily",
        autoImportNewModels: true,
      })
    );
  });

  it("maps the default sync interval to an empty string on save", async () => {
    // Arrange
    const user = userEvent.setup();
    mockGetFederatedInstances.mockResolvedValue([
      { ...peer, syncMode: "Automatic", syncInterval: "Default" },
    ]);
    render(<FederationTab />);
    await user.click(await screen.findByRole("button", { name: "Edit Peer" }));
    await screen.findByRole("heading", { name: "Edit Instance" });

    // Act
    await user.click(screen.getByRole("button", { name: "Save", exact: true }));

    // Assert
    await waitFor(() => expect(mockUpdateFederatedInstance).toHaveBeenCalledTimes(1));
    expect(mockUpdateFederatedInstance).toHaveBeenCalledWith(
      "inst-1",
      expect.objectContaining({ syncMode: "Automatic", syncInterval: "" })
    );
  });

  it("hides the sync interval field when sync mode is manual", async () => {
    // Arrange
    const user = userEvent.setup();
    mockGetFederatedInstances.mockResolvedValue([peer]);
    render(<FederationTab />);
    await user.click(await screen.findByRole("button", { name: "Edit Peer" }));

    // Assert
    await screen.findByRole("heading", { name: "Edit Instance" });
    expect(screen.queryByRole("combobox", { name: "Sync Interval" })).not.toBeInTheDocument();
  });

  it("shows the sync interval field when sync mode is automatic", async () => {
    // Arrange
    const user = userEvent.setup();
    mockGetFederatedInstances.mockResolvedValue([
      { ...peer, syncMode: "Automatic", syncInterval: "Weekly" },
    ]);
    render(<FederationTab />);
    await user.click(await screen.findByRole("button", { name: "Edit Peer" }));

    // Assert
    await screen.findByRole("heading", { name: "Edit Instance" });
    expect(screen.getByRole("combobox", { name: "Sync Interval" })).toBeInTheDocument();
  });

  it("closes the edit dialog without saving when cancel is clicked", async () => {
    // Arrange
    const user = userEvent.setup();
    mockGetFederatedInstances.mockResolvedValue([peer]);
    render(<FederationTab />);
    await user.click(await screen.findByRole("button", { name: "Edit Peer" }));
    await screen.findByRole("heading", { name: "Edit Instance" });
    await user.clear(screen.getByLabelText("Name"));
    await user.type(screen.getByLabelText("Name"), "Ignored");

    // Act
    await user.click(screen.getByRole("button", { name: "Cancel", exact: true }));

    // Assert
    expect(screen.queryByRole("heading", { name: "Edit Instance" })).not.toBeInTheDocument();
    expect(mockUpdateFederatedInstance).not.toHaveBeenCalled();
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

  it("shows Sync then Import guidance in the staged catalog empty state", async () => {
    // Arrange
    const user = userEvent.setup();
    mockGetFederatedInstances.mockResolvedValue([peer]);
    mockGetStagedFederatedModels.mockResolvedValue([]);
    render(<FederationTab />);

    // Act
    await user.click(await screen.findByRole("tab", { name: "Catalog" }));
    await waitFor(() =>
      expect(mockGetStagedFederatedModels).toHaveBeenCalledWith("inst-1")
    );

    // Assert
    expect(
      await screen.findByText(
        "Run Sync on the peer instance, then use Import to create library copies for Recent Models."
      )
    ).toBeInTheDocument();
  });

  it("links imported staged rows to the local model page", async () => {
    // Arrange
    const user = userEvent.setup();
    mockGetFederatedInstances.mockResolvedValue([peer]);
    mockGetStagedFederatedModels.mockResolvedValue([
      {
        id: "staged-2",
        federatedInstanceId: "inst-1",
        remoteModelId: "remote-2",
        localModelId: "model-local-42",
        remoteModelName: "Imported Widget",
        remoteAuthorName: "Ada",
        remoteFileSize: 512,
        syncStatus: "Synced",
        isVisible: true,
        hasLocalCache: true,
      },
    ]);
    render(<FederationTab />);

    // Act
    await user.click(await screen.findByRole("tab", { name: "Catalog" }));
    await waitFor(() =>
      expect(mockGetStagedFederatedModels).toHaveBeenCalledWith("inst-1")
    );

    // Assert
    const link = await screen.findByRole("link", { name: "Imported Widget" });
    expect(link).toHaveAttribute("href", "/models/model-local-42");
  });

  it("ignores a second Import all click while the first batch is running", async () => {
    // Arrange
    const user = userEvent.setup();
    let resolveImport: (value: unknown) => void = () => {};
    mockGetFederatedInstances.mockResolvedValue([peer]);
    mockGetStagedFederatedModels.mockResolvedValue([
      {
        id: "staged-a",
        federatedInstanceId: "inst-1",
        remoteModelId: "remote-a",
        localModelId: null,
        remoteModelName: "A",
        remoteAuthorName: "Ada",
        remoteFileSize: 100,
        syncStatus: "Staged",
        isVisible: true,
        hasLocalCache: false,
      },
      {
        id: "staged-b",
        federatedInstanceId: "inst-1",
        remoteModelId: "remote-b",
        localModelId: null,
        remoteModelName: "B",
        remoteAuthorName: "Ada",
        remoteFileSize: 200,
        syncStatus: "Staged",
        isVisible: true,
        hasLocalCache: false,
      },
    ]);
    mockImportFederatedModel.mockImplementation(
      () =>
        new Promise((resolve) => {
          resolveImport = resolve;
        })
    );
    render(<FederationTab />);
    await user.click(await screen.findByRole("tab", { name: "Catalog" }));
    const importAll = await screen.findByRole("button", { name: "Import all" });
    await waitFor(() => expect(importAll).toBeEnabled());

    // Act
    await user.click(importAll);
    const importingAll = await screen.findByRole("button", { name: "Importing..." });
    fireEvent.click(importingAll);

    // Assert
    expect(mockImportFederatedModel).toHaveBeenCalledTimes(1);
    await act(async () => {
      resolveImport({});
    });
  });

  it("syncs an active peer and reports discovered and imported counts", async () => {
    // Arrange
    const user = userEvent.setup();
    mockGetFederatedInstances.mockResolvedValue([peer]);
    mockSyncFederatedInstance.mockResolvedValue({
      instanceId: "inst-1",
      discoveredCount: 3,
      importedCount: 1,
      updatedCount: 0,
      deletedCount: 0,
      failedCount: 0,
      lastSyncAt: "2026-12-17T00:00:00Z",
    });
    render(<FederationTab />);
    const sync = await screen.findByRole("button", { name: "Sync Peer" });
    await waitFor(() => expect(sync).toBeEnabled());

    // Act
    await user.click(sync);

    // Assert
    await waitFor(() => expect(mockSyncFederatedInstance).toHaveBeenCalledWith("inst-1"));
    await waitFor(() =>
      expect(toast.success).toHaveBeenCalledWith(
        "Synced 3 models (1 imported, 0 updated, 0 deleted)"
      )
    );
  });

  it("includes the failed count in the sync message when a model fails", async () => {
    // Arrange
    const user = userEvent.setup();
    mockGetFederatedInstances.mockResolvedValue([peer]);
    mockSyncFederatedInstance.mockResolvedValue({
      instanceId: "inst-1",
      discoveredCount: 2,
      importedCount: 0,
      updatedCount: 0,
      deletedCount: 0,
      failedCount: 2,
      lastSyncAt: "2026-12-17T00:00:00Z",
    });
    render(<FederationTab />);
    const sync = await screen.findByRole("button", { name: "Sync Peer" });
    await waitFor(() => expect(sync).toBeEnabled());

    // Act
    await user.click(sync);

    // Assert
    await waitFor(() =>
      expect(toast.success).toHaveBeenCalledWith(
        "Synced 2 models (0 imported, 0 updated, 0 deleted, 2 failed)"
      )
    );
  });

  it("shows an error toast when the catalog sync request fails", async () => {
    // Arrange
    const user = userEvent.setup();
    mockGetFederatedInstances.mockResolvedValue([peer]);
    mockSyncFederatedInstance.mockRejectedValue(new Error("boom"));
    render(<FederationTab />);
    const sync = await screen.findByRole("button", { name: "Sync Peer" });
    await waitFor(() => expect(sync).toBeEnabled());

    // Act
    await user.click(sync);

    // Assert
    await waitFor(() => expect(toast.error).toHaveBeenCalledWith("Catalog sync failed"));
    expect(toast.success).not.toHaveBeenCalled();
  });

  it("disables sync for a peer that is not active", async () => {
    // Arrange
    mockGetFederatedInstances.mockResolvedValue([{ ...peer, status: "pending" }]);
    render(<FederationTab />);

    // Act
    const sync = await screen.findByRole("button", { name: "Sync Peer" });

    // Assert
    expect(sync).toBeDisabled();
    expect(mockSyncFederatedInstance).not.toHaveBeenCalled();
  });

  it("shows handshake history empty state when there are no handshakes", async () => {
    // Arrange
    const user = userEvent.setup();
    render(<FederationTab />);

    // Act
    await user.click(await screen.findByRole("tab", { name: "Handshakes" }));

    // Assert
    expect(await screen.findByText("No handshakes yet")).toBeInTheDocument();
  });

  it("renders handshake history with in-progress rows first", async () => {
    // Arrange
    const user = userEvent.setup();
    mockGetFederationHandshakeHistory.mockResolvedValue([
      {
        id: "hs-done",
        peerName: "Done Peer",
        peerUrl: "https://done.example.com",
        direction: "Outbound",
        status: "TokenExchanged",
        createdAt: "2026-01-02T00:00:00Z",
        updatedAt: "2026-01-02T00:10:00Z",
      },
      {
        id: "hs-pending",
        peerName: "Pending Peer",
        peerUrl: "https://pending.example.com",
        direction: "Outbound",
        status: "Accepted",
        createdAt: "2026-01-01T00:00:00Z",
        updatedAt: "2026-01-01T00:05:00Z",
      },
    ]);
    render(<FederationTab />);

    // Act
    await user.click(await screen.findByRole("tab", { name: "Handshakes" }));

    // Assert
    const rows = await screen.findAllByRole("row");
    const bodyRows = rows.slice(1);
    expect(bodyRows[0]).toHaveTextContent("Pending Peer");
    expect(bodyRows[0]).toHaveTextContent("Accepted");
    expect(bodyRows[1]).toHaveTextContent("Done Peer");
  });

  it("starts a handshake with the remote URL and invite code", async () => {
    // Arrange
    const user = userEvent.setup();
    mockStartFederationHandshake.mockResolvedValue({ instanceId: "inst-2", status: "Active" });
    mockGetFederationHandshakeHistory.mockResolvedValue([]);
    render(<FederationTab />);
    await user.click(await screen.findByRole("tab", { name: "Handshakes" }));
    const open = await screen.findByRole("button", { name: "Initiate Handshake" });
    await waitFor(() => expect(open).toBeEnabled());

    // Act
    await user.click(open);
    await user.type(screen.getByLabelText("Remote instance URL"), "  https://remote.example.com  ");
    await user.type(screen.getByLabelText("Remote invite code"), " invite-1 ");
    await waitFor(() => expect(mockPreviewFederationPeer).toHaveBeenCalled());
    await user.click(screen.getByRole("button", { name: "Initiate", exact: true }));

    // Assert
    await waitFor(() => expect(mockStartFederationHandshake).toHaveBeenCalledTimes(1));
    expect(mockStartFederationHandshake).toHaveBeenCalledWith({
      remoteUrl: "https://remote.example.com",
      remoteName: undefined,
      remoteInviteCode: "invite-1",
    });
    await waitFor(() => expect(mockGetFederationHandshakeHistory).toHaveBeenCalledTimes(2));
  });

  it("keeps Initiate disabled until preview succeeds and the invite code is filled", async () => {
    // Arrange
    const user = userEvent.setup();
    mockPreviewFederationPeer.mockRejectedValue(new Error("unreachable"));
    render(<FederationTab />);
    await user.click(await screen.findByRole("tab", { name: "Handshakes" }));
    const open = await screen.findByRole("button", { name: "Initiate Handshake" });
    await waitFor(() => expect(open).toBeEnabled());

    // Act
    await user.click(open);
    await user.type(screen.getByLabelText("Remote instance URL"), "https://remote.example.com");
    await user.type(screen.getByLabelText("Remote invite code"), "invite-1");

    // Assert
    await waitFor(() =>
      expect(screen.getByRole("button", { name: "Initiate", exact: true })).toBeDisabled()
    );
    expect(mockStartFederationHandshake).not.toHaveBeenCalled();
  });

  it("fills URL and invite code when an invite link is pasted", async () => {
    // Arrange
    const user = userEvent.setup();
    const { buildFederationInviteLink } = await import("@/lib/federation/inviteLink");
    const link = buildFederationInviteLink("https://peer.example", "invite-abc")!;
    render(<FederationTab />);
    await user.click(await screen.findByRole("tab", { name: "Handshakes" }));
    await user.click(await screen.findByRole("button", { name: "Initiate Handshake" }));

    // Act
    const inviteField = screen.getByPlaceholderText("Paste invite link");
    await user.click(inviteField);
    await user.paste(link);

    // Assert
    await waitFor(() => {
      expect(screen.getByLabelText("Remote instance URL")).toHaveValue("https://peer.example");
    });
    expect(screen.getByLabelText("Remote invite code")).toHaveValue("invite-abc");
    await waitFor(() => expect(screen.getByText(/Remote Node/)).toBeInTheDocument());
  });

  it("continues Import all after one model fails and reports the failure count", async () => {
    // Arrange
    const user = userEvent.setup();
    mockGetFederatedInstances.mockResolvedValue([peer]);
    mockGetStagedFederatedModels.mockResolvedValue([
      {
        id: "staged-a",
        federatedInstanceId: "inst-1",
        remoteModelId: "remote-a",
        localModelId: null,
        remoteModelName: "A",
        remoteAuthorName: "Ada",
        remoteFileSize: 100,
        syncStatus: "Staged",
        isVisible: true,
        hasLocalCache: false,
      },
      {
        id: "staged-b",
        federatedInstanceId: "inst-1",
        remoteModelId: "remote-b",
        localModelId: null,
        remoteModelName: "B",
        remoteAuthorName: "Ada",
        remoteFileSize: 200,
        syncStatus: "Staged",
        isVisible: true,
        hasLocalCache: false,
      },
    ]);
    mockImportFederatedModel
      .mockRejectedValueOnce(new Error("download failed"))
      .mockResolvedValueOnce({});
    render(<FederationTab />);
    await user.click(await screen.findByRole("tab", { name: "Catalog" }));
    const importAll = await screen.findByRole("button", { name: "Import all" });
    await waitFor(() => expect(importAll).toBeEnabled());

    // Act
    await user.click(importAll);

    // Assert
    await waitFor(() => expect(mockImportFederatedModel).toHaveBeenCalledTimes(2));
    expect(mockImportFederatedModel).toHaveBeenNthCalledWith(1, {
      instanceId: "inst-1",
      remoteModelId: "remote-a",
    });
    expect(mockImportFederatedModel).toHaveBeenNthCalledWith(2, {
      instanceId: "inst-1",
      remoteModelId: "remote-b",
    });
    await waitFor(() =>
      expect(toast.error).toHaveBeenCalledWith("Imported 1 of 2 staged models, 1 failed")
    );
  });

  it("skips deleted and already imported rows during Import all", async () => {
    // Arrange
    const user = userEvent.setup();
    mockGetFederatedInstances.mockResolvedValue([peer]);
    mockGetStagedFederatedModels.mockResolvedValue([
      {
        id: "staged-pending",
        federatedInstanceId: "inst-1",
        remoteModelId: "remote-pending",
        localModelId: null,
        remoteModelName: "Pending",
        remoteFileSize: 100,
        syncStatus: "Staged",
        isVisible: true,
        hasLocalCache: false,
      },
      {
        id: "staged-imported",
        federatedInstanceId: "inst-1",
        remoteModelId: "remote-imported",
        localModelId: "local-1",
        remoteModelName: "Imported",
        remoteFileSize: 100,
        syncStatus: "Synced",
        isVisible: true,
        hasLocalCache: true,
      },
      {
        id: "staged-deleted",
        federatedInstanceId: "inst-1",
        remoteModelId: "remote-deleted",
        localModelId: null,
        remoteModelName: "Deleted",
        remoteFileSize: 100,
        syncStatus: "Deleted",
        isVisible: true,
        hasLocalCache: false,
      },
    ]);
    mockImportFederatedModel.mockResolvedValue({});
    render(<FederationTab />);
    await user.click(await screen.findByRole("tab", { name: "Catalog" }));
    const importAll = await screen.findByRole("button", { name: "Import all" });
    await waitFor(() => expect(importAll).toBeEnabled());

    // Act
    await user.click(importAll);

    // Assert
    await waitFor(() => expect(mockImportFederatedModel).toHaveBeenCalledTimes(1));
    expect(mockImportFederatedModel).toHaveBeenCalledWith({
      instanceId: "inst-1",
      remoteModelId: "remote-pending",
    });
    await waitFor(() => expect(toast.success).toHaveBeenCalledWith("Imported 1 staged model"));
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
