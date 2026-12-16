import { describe, it, expect, vi, beforeEach } from "vitest";
import { render, screen, within } from "@/test/test-utils";
import { RECENT_MODELS_SKELETON_COUNT } from "@/lib/services/modelsService";
import { RecentModelsSection } from "./recent-models-section";

const mockFetchRecentModels = vi.fn();

vi.mock("@/lib/services/modelsService", async (importOriginal) => {
  const actual = await importOriginal<typeof import("@/lib/services/modelsService")>();
  return {
    ...actual,
    fetchRecentModels: (...args: unknown[]) => mockFetchRecentModels(...args),
  };
});

vi.mock("@/lib/layout/use-model-browse-layout", () => ({
  useModelBrowseLayout: () => ({
    viewType: "grid",
    containerClassName: "grid grid-cols-1",
    gapClassName: "gap-4",
    cardSize: "medium",
  }),
}));

function section() {
  const node = screen.getByRole("heading", { name: "Recent Models" }).closest("section");
  expect(node).not.toBeNull();
  return node as HTMLElement;
}

describe("RecentModelsSection", () => {
  beforeEach(() => {
    mockFetchRecentModels.mockReset();
  });

  it("shows one skeleton for each recent-model slot while loading", () => {
    // Arrange
    mockFetchRecentModels.mockReturnValue(new Promise(() => {}));

    // Act
    render(<RecentModelsSection />, { mockAuth: { user: null } });

    // Assert
    const grid = section().children[1];
    expect(grid.childElementCount).toBe(RECENT_MODELS_SKELETON_COUNT);
  });

  it("shows the empty state when there are no models", async () => {
    // Arrange
    mockFetchRecentModels.mockResolvedValue({ models: [] });

    // Act
    render(<RecentModelsSection />, { mockAuth: { user: null } });

    // Assert
    expect(await screen.findByText("No models yet.")).toBeInTheDocument();
    expect(within(section()).queryByRole("link")).not.toBeInTheDocument();
  });

  it("links each model card to the detail route", async () => {
    // Arrange
    mockFetchRecentModels.mockResolvedValue({
      models: [
        { id: "model-a", name: "Alpha Hook" },
        { id: "model-b", name: "Beta Hook" },
      ],
    });

    // Act
    render(<RecentModelsSection />, { mockAuth: { user: null } });

    // Assert
    expect(await screen.findByRole("link", { name: /Alpha Hook/ })).toHaveAttribute(
      "href",
      "/models/model-a"
    );
    expect(screen.getByRole("link", { name: /Beta Hook/ })).toHaveAttribute(
      "href",
      "/models/model-b"
    );
  });

  it("shows the error state when the fetch fails", async () => {
    // Arrange
    mockFetchRecentModels.mockRejectedValue(new Error("Could not load models"));

    // Act
    render(<RecentModelsSection />, { mockAuth: { user: null } });

    // Assert
    expect(await screen.findByText("Could not load models")).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Retry" })).toBeInTheDocument();
  });
});
