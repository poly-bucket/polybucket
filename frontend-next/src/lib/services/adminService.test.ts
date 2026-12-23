import { describe, it, expect, vi, beforeEach } from "vitest";
import * as adminService from "./adminService";

const mockAxiosGet = vi.fn();
const mockAxiosPost = vi.fn();
const mockAxiosPut = vi.fn();

const mockClient = {
  getAdminModelStatistics_GetAdminModelStatistics: vi.fn(),
  getUsers_GetUsers: vi.fn(),
  getAllRoles_GetAllRoles: vi.fn(),
  getRolePermissionsCatalog_GetAllPermissions: vi.fn(),
  deleteFederatedInstance_DeleteFederatedInstance: vi.fn(),
  getFederationHealth_GetFederationHealth: vi.fn(),
};

vi.mock("@/lib/api/axiosConfig", () => ({
  default: {
    get: (...args: unknown[]) => mockAxiosGet(...args),
    post: (...args: unknown[]) => mockAxiosPost(...args),
    put: (...args: unknown[]) => mockAxiosPut(...args),
  },
}));

vi.mock("@/lib/api/clientFactory", () => ({
  ApiClientFactory: {
    getApiClient: () => mockClient,
  },
}));

describe("adminService", () => {
  beforeEach(() => {
    vi.clearAllMocks();
  });

  it("getAdminModelStatistics calls API client", async () => {
    const mockStats = { totalModels: 10, totalFiles: 100 };
    mockClient.getAdminModelStatistics_GetAdminModelStatistics.mockResolvedValue(
      mockStats
    );

    const result = await adminService.getAdminModelStatistics();

    expect(
      mockClient.getAdminModelStatistics_GetAdminModelStatistics
    ).toHaveBeenCalledTimes(1);
    expect(result).toEqual(mockStats);
  });

  it("getUsers passes filters to API client", async () => {
    const mockResponse = { users: [], totalCount: 0, totalPages: 1 };
    mockClient.getUsers_GetUsers.mockResolvedValue(mockResponse);

    await adminService.getUsers(1, 20, "test", "Admin", "Active", "Username", true);

    expect(mockClient.getUsers_GetUsers).toHaveBeenCalledWith(
      1,
      20,
      "test",
      "Admin",
      "Active",
      "Username",
      true
    );
  });

  it("getRoles calls roleManagement API", async () => {
    const mockResponse = { roles: [], pagination: { totalCount: 0 } };
    mockClient.getAllRoles_GetAllRoles.mockResolvedValue(mockResponse);

    await adminService.getRoles(1, 10, undefined, "priority", true);

    expect(mockClient.getAllRoles_GetAllRoles).toHaveBeenCalledWith(
      1,
      10,
      undefined,
      "priority",
      true
    );
  });

  describe("federation", () => {
    it("getFederatedInstances requests the instances list and returns the body", async () => {
      // Arrange
      const instances = [{ id: "inst-1", name: "Peer" }];
      mockAxiosGet.mockResolvedValue({ data: instances });

      // Act
      const result = await adminService.getFederatedInstances();

      // Assert
      expect(mockAxiosGet).toHaveBeenCalledWith("/api/federation/instances");
      expect(result).toEqual(instances);
    });

    it("updateFederatedInstance puts the payload to the instance path", async () => {
      // Arrange
      const payload = { name: "Peer", syncMode: "Automatic", autoImportNewModels: true };
      mockAxiosPut.mockResolvedValue({ data: { id: "inst-1", ...payload } });

      // Act
      const result = await adminService.updateFederatedInstance("inst-1", payload);

      // Assert
      expect(mockAxiosPut).toHaveBeenCalledWith("/api/federation/instances/inst-1", payload);
      expect(result).toEqual({ id: "inst-1", ...payload });
    });

    it("syncFederatedInstance posts to the sync path and returns the counts", async () => {
      // Arrange
      const syncResult = {
        instanceId: "inst-1",
        discoveredCount: 3,
        importedCount: 1,
        updatedCount: 0,
        deletedCount: 0,
        failedCount: 0,
        lastSyncAt: "2026-12-17T00:00:00Z",
      };
      mockAxiosPost.mockResolvedValue({ data: syncResult });

      // Act
      const result = await adminService.syncFederatedInstance("inst-1");

      // Assert
      expect(mockAxiosPost).toHaveBeenCalledWith("/api/federation/instances/inst-1/sync");
      expect(result).toEqual(syncResult);
    });

    it("getStagedFederatedModels requests the staged catalog of the instance", async () => {
      // Arrange
      const staged = [{ id: "staged-1", remoteModelName: "Benchy" }];
      mockAxiosGet.mockResolvedValue({ data: staged });

      // Act
      const result = await adminService.getStagedFederatedModels("inst-1");

      // Assert
      expect(mockAxiosGet).toHaveBeenCalledWith("/api/federation/instances/inst-1/catalog");
      expect(result).toEqual(staged);
    });

    it("importFederatedModel posts the instance id and remote model id", async () => {
      // Arrange
      const request = { instanceId: "inst-1", remoteModelId: "remote-9" };
      mockAxiosPost.mockResolvedValue({ data: { id: "local-1", isFederated: true } });

      // Act
      const result = await adminService.importFederatedModel(request);

      // Assert
      expect(mockAxiosPost).toHaveBeenCalledWith("/api/federation/models/import", request);
      expect(result).toEqual({ id: "local-1", isFederated: true });
    });

    it("getFederationHandshakeHistory loads handshake rows from the admin API", async () => {
      // Arrange
      const rows = [
        {
          id: "hs-1",
          peerUrl: "https://remote.example.com",
          peerName: "Remote",
          direction: "Outbound",
          status: "TokenExchanged",
          createdAt: "2026-01-01T00:00:00Z",
        },
      ];
      mockAxiosGet.mockResolvedValue({ data: rows });

      // Act
      const result = await adminService.getFederationHandshakeHistory();

      // Assert
      expect(mockAxiosGet).toHaveBeenCalledWith("/api/federation/handshakes");
      expect(result).toEqual(rows);
    });

    it("previewFederationPeer posts the remote URL", async () => {
      // Arrange
      const preview = {
        remoteUrl: "https://remote.example.com",
        instanceName: "Remote",
        software: "PolyBucket",
        federationEnabled: true,
      };
      mockAxiosPost.mockResolvedValue({ data: preview });

      // Act
      const result = await adminService.previewFederationPeer({
        remoteUrl: "https://remote.example.com",
      });

      // Assert
      expect(mockAxiosPost).toHaveBeenCalledWith("/api/federation/handshake/preview", {
        remoteUrl: "https://remote.example.com",
      });
      expect(result).toEqual(preview);
    });

    it("startFederationHandshake posts the remote URL and invite code", async () => {
      // Arrange
      const request = {
        remoteUrl: "https://remote.example.com",
        remoteName: "Remote",
        remoteInviteCode: "invite-1",
      };
      mockAxiosPost.mockResolvedValue({ data: { instanceId: "inst-2", status: "Active" } });

      // Act
      const result = await adminService.startFederationHandshake(request);

      // Assert
      expect(mockAxiosPost).toHaveBeenCalledWith("/api/federation/handshake/start", request);
      expect(result).toEqual({ instanceId: "inst-2", status: "Active" });
    });

    it("regenerateFederationInviteCode posts without a body and returns the new code", async () => {
      // Arrange
      mockAxiosPost.mockResolvedValue({ data: { federationInviteCode: "new-code" } });

      // Act
      const result = await adminService.regenerateFederationInviteCode();

      // Assert
      expect(mockAxiosPost).toHaveBeenCalledWith("/api/federation/invite-code/regenerate");
      expect(result).toEqual({ federationInviteCode: "new-code" });
    });

    it("deleteFederatedInstance calls the API client with the instance id", async () => {
      // Arrange
      mockClient.deleteFederatedInstance_DeleteFederatedInstance.mockResolvedValue(undefined);

      // Act
      await adminService.deleteFederatedInstance("inst-1");

      // Assert
      expect(mockClient.deleteFederatedInstance_DeleteFederatedInstance).toHaveBeenCalledWith("inst-1");
    });

    it("getFederationHealth calls the API client with the instance id", async () => {
      // Arrange
      const health = { isReachable: true, responseTimeMs: 12 };
      mockClient.getFederationHealth_GetFederationHealth.mockResolvedValue(health);

      // Act
      const result = await adminService.getFederationHealth("inst-1");

      // Assert
      expect(mockClient.getFederationHealth_GetFederationHealth).toHaveBeenCalledWith("inst-1");
      expect(result).toEqual(health);
    });

    it("propagates a rejected import so the caller can report the failure", async () => {
      // Arrange
      mockAxiosPost.mockRejectedValue(new Error("Request failed with status code 400"));

      // Act
      const action = adminService.importFederatedModel({ instanceId: "inst-1", remoteModelId: "remote-9" });

      // Assert
      await expect(action).rejects.toThrow("Request failed with status code 400");
    });
  });
});
