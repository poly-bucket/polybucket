import { describe, it, expect, vi, beforeEach } from "vitest";
import userEvent from "@testing-library/user-event";
import { render, screen, waitFor } from "@/test/test-utils";
import { ApiKeyPolicySection } from "./api-key-policy-section";

const mockGetApiKeyPolicy = vi.fn();
const mockUpdateApiKeyPolicy = vi.fn();

vi.mock("@/lib/services/apiKeyService", () => ({
  getApiKeyPolicy: () => mockGetApiKeyPolicy(),
  updateApiKeyPolicy: (policy: unknown) => mockUpdateApiKeyPolicy(policy),
  getApiKeyErrorMessage: (_: unknown, fallback: string) => fallback,
}));

const defaultPolicy = {
  creationAudience: "allUsers" as const,
  ceilings: {
    User: { maxAuthLevel: "read" as const, scopes: ["catalog.read", "models.download"] },
    Moderator: { maxAuthLevel: "write" as const, scopes: ["catalog.read"] },
    Admin: { maxAuthLevel: "admin" as const, scopes: ["catalog.read", "models.write"] },
  },
};

describe("ApiKeyPolicySection", () => {
  beforeEach(() => {
    mockGetApiKeyPolicy.mockReset();
    mockUpdateApiKeyPolicy.mockReset();
  });

  it("saves when audience changes", async () => {
    // Arrange
    const user = userEvent.setup();
    mockGetApiKeyPolicy.mockResolvedValue(defaultPolicy);
    mockUpdateApiKeyPolicy.mockResolvedValue({
      ...defaultPolicy,
      creationAudience: "off",
    });

    // Act
    render(<ApiKeyPolicySection />);
    await waitFor(() => {
      expect(screen.getByRole("button", { name: "Everyone" })).toBeInTheDocument();
    });
    await user.click(screen.getByRole("button", { name: "Off" }));
    await user.click(screen.getByRole("button", { name: /save policy/i }));

    // Assert
    await waitFor(() => {
      expect(mockUpdateApiKeyPolicy).toHaveBeenCalled();
    });
  });

  it("restores audience when update fails", async () => {
    // Arrange
    const user = userEvent.setup();
    mockGetApiKeyPolicy.mockResolvedValue(defaultPolicy);
    mockUpdateApiKeyPolicy.mockRejectedValue(new Error("fail"));

    // Act
    render(<ApiKeyPolicySection />);
    await waitFor(() => {
      expect(screen.getByRole("button", { name: "Everyone" })).toBeInTheDocument();
    });
    await user.click(screen.getByRole("button", { name: "Off" }));
    await user.click(screen.getByRole("button", { name: /save policy/i }));

    // Assert
    await waitFor(() => {
      expect(screen.getByText("Failed to save API key policy")).toBeInTheDocument();
    });
    expect(screen.getByRole("button", { name: "Everyone" })).toBeInTheDocument();
  });
});