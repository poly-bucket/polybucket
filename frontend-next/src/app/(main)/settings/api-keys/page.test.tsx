import { describe, it, expect, vi, beforeEach } from "vitest";
import userEvent from "@testing-library/user-event";
import { render, screen, waitFor } from "@/test/test-utils";
import ApiKeysSettingsPage from "./page";

const mockGetApiKeyOptions = vi.fn();
const mockListApiKeys = vi.fn();
const mockCreateApiKey = vi.fn();

vi.mock("@/lib/services/apiKeyService", () => ({
  getApiKeyOptions: () => mockGetApiKeyOptions(),
  listApiKeys: () => mockListApiKeys(),
  createApiKey: (body: unknown) => mockCreateApiKey(body),
  revokeApiKey: vi.fn(),
  getApiKeyErrorMessage: (_: unknown, fallback: string) => fallback,
}));

describe("ApiKeysSettingsPage", () => {
  beforeEach(() => {
    mockGetApiKeyOptions.mockReset();
    mockListApiKeys.mockReset();
    mockCreateApiKey.mockReset();
    mockListApiKeys.mockResolvedValue([]);
  });

  it("hides create when canCreate is false", async () => {
    // Arrange
    mockGetApiKeyOptions.mockResolvedValue({
      canCreate: false,
      maxAuthLevel: "read",
      scopes: [],
    });

    // Act
    render(<ApiKeysSettingsPage />);

    // Assert
    await waitFor(() => {
      expect(screen.getByText(/turned off API keys/i)).toBeInTheDocument();
    });
    expect(screen.queryByRole("button", { name: /create api key/i })).not.toBeInTheDocument();
  });

  it("shows one-time secret after create", async () => {
    // Arrange
    const user = userEvent.setup();
    mockGetApiKeyOptions.mockResolvedValue({
      canCreate: true,
      maxAuthLevel: "read",
      scopes: [
        { id: "catalog.read", label: "Catalog read", authLevel: "read", mcpTools: ["search_models"] },
      ],
    });
    mockCreateApiKey.mockResolvedValue({
      id: "1",
      name: "Agent",
      key: "abc",
      secret: "shhh",
      bearerToken: "pb_abc.shhh",
      scopes: ["catalog.read"],
      permissions: [],
      rateLimitPerHour: 1000,
      rateLimitPerDay: 10000,
      createdAt: new Date().toISOString(),
    });

    // Act
    render(<ApiKeysSettingsPage />);
    await waitFor(() => {
      expect(screen.getByLabelText(/catalog read/i)).toBeInTheDocument();
    });
    await user.type(screen.getByRole("textbox"), "Agent");
    await user.click(screen.getByLabelText(/catalog read/i));
    await user.click(screen.getByRole("button", { name: /create api key/i }));

    // Assert
    await waitFor(() => {
      expect(screen.getByText("shhh")).toBeInTheDocument();
    });
  });
});