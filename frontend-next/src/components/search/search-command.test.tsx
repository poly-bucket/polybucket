import { describe, it, expect, vi, beforeEach } from "vitest";
import { render, screen, waitFor, act, fireEvent } from "@/test/test-utils";
import { SearchType, type SearchResults } from "@/lib/services/searchService";
import { SearchCommand } from "./search-command";

const mockPush = vi.fn();
const mockQuickSearch = vi.fn();

vi.mock("next/navigation", () => ({
  useRouter: () => ({ push: mockPush }),
}));

vi.mock("@/lib/services/searchService", async (importOriginal) => {
  const actual = await importOriginal<typeof import("@/lib/services/searchService")>();
  return {
    ...actual,
    quickSearch: (...args: unknown[]) => mockQuickSearch(...args),
  };
});

function hits(): SearchResults {
  return {
    results: [
      { id: "m1", title: "Alpha Hook", kind: "model", relevanceScore: 1 },
      {
        id: "user-1",
        title: "Hook Maker",
        username: "maker",
        kind: "user",
        relevanceScore: 1,
      },
      { id: "c1", title: "Hooks", kind: "collection", relevanceScore: 1 },
    ],
    totalCount: 3,
    page: 1,
    pageSize: 8,
    totalPages: 1,
    query: "hook",
    type: SearchType.All,
  };
}

function typeQuery(value: string) {
  fireEvent.change(screen.getByPlaceholderText("Search models, users, collections"), {
    target: { value },
  });
}

describe("SearchCommand", () => {
  beforeEach(() => {
    mockPush.mockReset();
    mockQuickSearch.mockReset();
  });

  it("resets the query and aborts the in-flight search when the dialog closes", async () => {
    // Arrange
    let resolveSearch: (value: SearchResults) => void = () => {};
    mockQuickSearch.mockReturnValue(
      new Promise<SearchResults>((resolve) => {
        resolveSearch = resolve;
      })
    );
    const onOpenChange = vi.fn();
    const view = render(<SearchCommand open onOpenChange={onOpenChange} />);
    typeQuery("hook");
    await waitFor(() => expect(mockQuickSearch).toHaveBeenCalledWith("hook"));
    const abort = vi.spyOn(AbortController.prototype, "abort");

    // Act
    view.rerender(<SearchCommand open={false} onOpenChange={onOpenChange} />);
    await waitFor(() => expect(abort).toHaveBeenCalled());
    resolveSearch(hits());
    await act(async () => {
      await Promise.resolve();
    });
    view.rerender(<SearchCommand open onOpenChange={onOpenChange} />);

    // Assert
    expect(screen.getByPlaceholderText("Search models, users, collections")).toHaveValue("");
    expect(screen.queryByText("Alpha Hook")).not.toBeInTheDocument();
    expect(await screen.findByText("Start typing to search")).toBeInTheDocument();
  });

  it("shows model, user, and collection groups and opens the user profile", async () => {
    // Arrange
    mockQuickSearch.mockResolvedValue(hits());
    const onOpenChange = vi.fn();
    render(<SearchCommand open onOpenChange={onOpenChange} />);
    typeQuery("hook");

    // Act
    await screen.findByText("Alpha Hook");
    fireEvent.click(screen.getByRole("option", { name: /maker's avatar maker/ }));

    // Assert
    expect(screen.getByText("Models")).toBeInTheDocument();
    expect(screen.getByText("Users")).toBeInTheDocument();
    expect(screen.getByText("Collections")).toBeInTheDocument();
    expect(mockPush).toHaveBeenCalledWith("/profile/maker");
  });

  it("shows the empty state when quick search fails", async () => {
    // Arrange
    mockQuickSearch.mockRejectedValue(new Error("offline"));
    render(<SearchCommand open onOpenChange={vi.fn()} />);
    typeQuery("hook");

    // Act
    const empty = await screen.findByText("No results found");

    // Assert
    expect(empty).toBeInTheDocument();
    expect(screen.queryByText("Alpha Hook")).not.toBeInTheDocument();
  });
});
