import { describe, it, expect, vi, beforeEach } from "vitest";
import userEvent from "@testing-library/user-event";
import { render, screen, waitFor } from "@/test/test-utils";
import { McpSettingsSection } from "./mcp-settings-section";

const mockGetMcpSettings = vi.fn();
const mockUpdateMcpSettings = vi.fn();

vi.mock("@/lib/services/adminService", () => ({
  getMcpSettings: () => mockGetMcpSettings(),
  updateMcpSettings: (enabled: boolean) => mockUpdateMcpSettings(enabled),
  getAdminApiErrorMessage: (_: unknown, fallback: string) => fallback,
}));

describe("McpSettingsSection", () => {
  beforeEach(() => {
    mockGetMcpSettings.mockReset();
    mockUpdateMcpSettings.mockReset();
  });

  it("shows locked state when deployment does not enable MCP", async () => {
  // Arrange
    mockGetMcpSettings.mockResolvedValue({
      deploymentEnabled: false,
      enabled: false,
      endpointPath: "/mcp",
      canToggle: false,
    });

    // Act
    render(<McpSettingsSection />);

    // Assert
    await waitFor(() => {
      expect(screen.getByText("Locked")).toBeInTheDocument();
    });
    expect(screen.getByText(/Mcp__Enabled=true/i)).toBeInTheDocument();
    expect(screen.getByRole("switch", { name: /enable mcp/i })).toBeDisabled();
  });

  it("saves when the toggle changes and deployment allows MCP", async () => {
    // Arrange
    const user = userEvent.setup();
    mockGetMcpSettings.mockResolvedValue({
      deploymentEnabled: true,
      enabled: true,
      endpointPath: "/mcp",
      canToggle: true,
    });
    mockUpdateMcpSettings.mockResolvedValue(undefined);

    // Act
    render(<McpSettingsSection />);
    await waitFor(() => {
      expect(screen.getByText("On")).toBeInTheDocument();
    });
    await user.click(screen.getByRole("switch", { name: /enable mcp/i }));

    // Assert
    await waitFor(() => {
      expect(mockUpdateMcpSettings).toHaveBeenCalledWith(false);
    });
  });
});