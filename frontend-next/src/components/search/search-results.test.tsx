import { describe, it, expect, vi } from "vitest";
import { render, screen } from "@/test/test-utils";
import { SearchType, type SearchResult } from "@/lib/services/searchService";
import { SearchResults } from "./search-results";

vi.mock("@/lib/layout/use-model-browse-layout", () => ({
  useModelBrowseLayout: () => ({
    viewType: "grid",
    containerClassName: "grid grid-cols-1",
    gapClassName: "gap-4",
    cardSize: "medium",
  }),
}));

function result(overrides: Partial<SearchResult>): SearchResult {
  return {
    id: "id-1",
    title: "Result",
    kind: "model",
    relevanceScore: 1,
    ...overrides,
  };
}

describe("SearchResults", () => {
  it("links a user to their profile", () => {
    // Arrange
    const user = result({
      id: "user-1",
      title: "Maker",
      username: "maker",
      kind: "user",
    });

    // Act
    render(<SearchResults results={[user]} searchType={SearchType.Users} />, {
      mockAuth: { user: null },
    });

    // Assert
    expect(screen.getByRole("link", { name: /maker/ })).toHaveAttribute(
      "href",
      "/profile/maker"
    );
  });

  it("links a collection to its page", () => {
    // Arrange
    const collection = result({
      id: "col-1",
      title: "Bench Hooks",
      kind: "collection",
    });

    // Act
    render(<SearchResults results={[collection]} searchType={SearchType.Collections} />, {
      mockAuth: { user: null },
    });

    // Assert
    expect(screen.getByRole("link", { name: /Bench Hooks/ })).toHaveAttribute(
      "href",
      "/collections/col-1"
    );
  });

  it("renders a federated model stamp in the grid", () => {
    // Arrange
    const federated = result({
      id: "model-fed",
      title: "Fed Hull",
      kind: "model",
      isFederated: true,
      remoteInstanceName: "Peer Alpha",
    });

    // Act
    render(<SearchResults results={[federated]} searchType={SearchType.Models} />, {
      mockAuth: { user: null },
    });

    // Assert
    expect(screen.getByText("via Peer Alpha")).toBeInTheDocument();
  });

  it("shows the empty state when there are no results", () => {
    // Arrange
    const results: SearchResult[] = [];

    // Act
    render(<SearchResults results={results} />, { mockAuth: { user: null } });

    // Assert
    expect(screen.getByText("No results found.")).toBeInTheDocument();
  });
});
