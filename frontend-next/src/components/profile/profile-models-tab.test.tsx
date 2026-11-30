import { describe, it, expect, vi, beforeEach } from "vitest";
import { render, screen, waitFor } from "@/test/test-utils";
import { ProfileModelsTab } from "./profile-models-tab";

const mockFetchUserModels = vi.fn();

vi.mock("@/lib/services/userProfileService", () => ({
  fetchUserModels: (...args: unknown[]) => mockFetchUserModels(...args),
}));

vi.mock("@/components/models/model-card", () => ({
  ModelCard: ({ model }: { model: { name?: string } }) => (
    <div data-testid="model-card">{model.name}</div>
  ),
  ModelCardSkeleton: () => <div data-testid="model-skeleton" />,
}));

const emptyPage = { models: [], totalCount: 0, page: 1, pageSize: 12, totalPages: 0 };

describe("ProfileModelsTab", () => {
  beforeEach(() => {
    mockFetchUserModels.mockReset();
  });

  it("passes the search text to the models request", async () => {
    // Arrange
    mockFetchUserModels.mockResolvedValue({
      models: [{ id: "m1", name: "Radiator bracket" }],
      totalCount: 1,
      page: 1,
      pageSize: 12,
      totalPages: 1,
    });

    // Act
    render(
      <ProfileModelsTab
        username="maker"
        profileUsername="maker"
        page={1}
        q="bracket"
        onPageChange={() => {}}
        onSearchChange={() => {}}
      />
    );

    // Assert
    await waitFor(() =>
      expect(mockFetchUserModels).toHaveBeenCalledWith("maker", 1, 12, "bracket")
    );
    expect(await screen.findByTestId("model-card")).toHaveTextContent("Radiator bracket");
    expect(screen.getByRole("searchbox", { name: "Search models" })).toHaveValue("bracket");
  });

  it("shows an upload action when the owner has no models", async () => {
    // Arrange
    mockFetchUserModels.mockResolvedValue(emptyPage);

    // Act
    render(
      <ProfileModelsTab
        username="maker"
        profileUsername="maker"
        page={1}
        isOwnProfile
        onPageChange={() => {}}
        onSearchChange={() => {}}
      />
    );

    // Assert
    const link = await screen.findByRole("link", { name: /Upload model/ });
    expect(link.getAttribute("href")).toBe("/models/upload");
  });

  it("does not show an upload action to visitors when there are no models", async () => {
    // Arrange
    mockFetchUserModels.mockResolvedValue(emptyPage);

    // Act
    render(
      <ProfileModelsTab
        username="maker"
        profileUsername="maker"
        page={1}
        onPageChange={() => {}}
        onSearchChange={() => {}}
      />
    );

    // Assert
    expect(await screen.findByText("No models found")).toBeInTheDocument();
    expect(screen.queryByRole("link", { name: /Upload model/ })).not.toBeInTheDocument();
  });
});
