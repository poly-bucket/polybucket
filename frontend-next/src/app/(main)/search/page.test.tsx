import { describe, it, expect, vi, beforeEach } from "vitest";
import userEvent from "@testing-library/user-event";
import { render, screen, waitFor } from "@/test/test-utils";
import { SearchType } from "@/lib/services/searchService";
import SearchPage from "./page";

const queryState = vi.hoisted(() => ({
  q: "",
  type: null as string | null,
  sortBy: null as string | null,
  page: null as string | null,
}));

const mockSearch = vi.hoisted(() => vi.fn());
const mockReplace = vi.hoisted(() => vi.fn());

vi.mock("next/navigation", () => ({
  useRouter: () => ({ replace: mockReplace, push: vi.fn() }),
  useSearchParams: () => ({
    get: (key: string) => {
      if (key === "q") return queryState.q;
      if (key === "type") return queryState.type;
      if (key === "sortBy") return queryState.sortBy;
      if (key === "page") return queryState.page;
      return null;
    },
    toString: () => "",
  }),
}));

vi.mock("@/lib/services/searchService", async (importOriginal) => {
  const actual = await importOriginal<typeof import("@/lib/services/searchService")>();
  return {
    ...actual,
    search: (...args: unknown[]) => mockSearch(...args),
  };
});

describe("SearchPage", () => {
  beforeEach(() => {
    queryState.q = "";
    queryState.type = null;
    queryState.sortBy = null;
    queryState.page = null;
    mockReplace.mockReset();
    mockSearch.mockReset().mockResolvedValue({
      results: [],
      totalCount: 0,
      page: 1,
      pageSize: 20,
      totalPages: 0,
      query: "",
      type: SearchType.All,
    });
  });

  it("searches with the type, sort, page, and page size from the query string", async () => {
    // Arrange
    queryState.q = "hook";
    queryState.type = "Users";
    queryState.sortBy = "downloads";
    queryState.page = "2";

    // Act
    render(<SearchPage />, { mockAuth: { user: null } });

    // Assert
    await waitFor(() => expect(mockSearch).toHaveBeenCalledTimes(1));
    expect(mockSearch).toHaveBeenCalledWith({
      query: "hook",
      page: 2,
      pageSize: 20,
      type: SearchType.Users,
      sortBy: "downloads",
      sortDescending: true,
    });
  });

  it("falls back to all types when the type parameter is unknown", async () => {
    // Arrange
    queryState.q = "hook";
    queryState.type = "NotAType";
    queryState.sortBy = "relevance";

    // Act
    render(<SearchPage />, { mockAuth: { user: null } });

    // Assert
    await waitFor(() => expect(mockSearch).toHaveBeenCalledTimes(1));
    expect(mockSearch).toHaveBeenCalledWith({
      query: "hook",
      page: 1,
      pageSize: 20,
      type: SearchType.All,
      sortBy: "relevance",
      sortDescending: false,
    });
  });

  it("keeps the model type when sort changes before the address updates", async () => {
    // Arrange
    queryState.q = "hook";
    const user = userEvent.setup();
    render(<SearchPage />, { mockAuth: { user: null } });
    await screen.findByRole("heading", { name: /Results for/ });

    // Act
    await user.click(screen.getByRole("button", { name: "Models", exact: true }));
    await user.selectOptions(screen.getByRole("combobox"), "downloads");

    // Assert
    const lastUrl = String(mockReplace.mock.calls.at(-1)?.[0]);
    expect(lastUrl).toContain("type=Models");
    expect(lastUrl).toContain("sortBy=downloads");
  });

  it("does not search when the query is blank", async () => {
    // Arrange
    queryState.q = "   ";

    // Act
    render(<SearchPage />, { mockAuth: { user: null } });
    await screen.findByRole("heading", { name: /Results for/ });

    // Assert
    expect(mockSearch).not.toHaveBeenCalled();
  });
});
