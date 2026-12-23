import { describe, it, expect, vi } from "vitest";
import { SearchResultType, SearchType } from "@/lib/api/client";

vi.mock("@/lib/api/clientFactory", () => ({
  ApiClientFactory: {
    getApiClient: () => ({
      search_Search: vi.fn().mockResolvedValue({
        results: [
          {
            id: "44444444-4444-4444-4444-444444444444",
            title: "Fed Hull",
            type: SearchResultType.Model,
            relevanceScore: 1,
            isFederated: true,
            remoteInstanceName: "Peer Alpha",
            remoteSourceUrl: "https://peer.example/models/remote-1",
          },
        ],
        totalCount: 1,
        page: 1,
        pageSize: 20,
        totalPages: 1,
        query: "fed",
        type: SearchType.All,
        counts: { models: 1, users: 0, collections: 0 },
      }),
    }),
  },
}));

describe("searchService", () => {
  it("maps federated provenance fields from the API response", async () => {
    // Arrange
    const { search } = await import("./searchService");

    // Act
    const data = await search({ query: "fed", page: 1, pageSize: 20, type: SearchType.All });

    // Assert
    expect(data.results).toHaveLength(1);
    expect(data.results[0].isFederated).toBe(true);
    expect(data.results[0].remoteInstanceName).toBe("Peer Alpha");
    expect(data.results[0].remoteSourceUrl).toBe("https://peer.example/models/remote-1");
  });
});