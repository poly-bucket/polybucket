import { describe, it, expect, vi, beforeEach } from "vitest";
import { render, screen, waitFor } from "@/test/test-utils";
import { LikeHistoryChart } from "./like-history-chart";

const mockFetchLikeHistory = vi.fn();

vi.mock("@/lib/services/userLikedModelsService", () => ({
  fetchLikeHistory: (...args: unknown[]) => mockFetchLikeHistory(...args),
}));

describe("LikeHistoryChart", () => {
  beforeEach(() => {
    mockFetchLikeHistory.mockReset();
  });

  it("loads like history for the profile owner", async () => {
    // Arrange
    mockFetchLikeHistory.mockResolvedValue({
      days: 30,
      points: [{ date: "2026-01-01T00:00:00Z", likeCount: 2 }],
    });

    // Act
    render(<LikeHistoryChart userId="owner-1" />);

    // Assert
    expect(screen.getByText("Likes over time")).toBeInTheDocument();
    await waitFor(() => expect(mockFetchLikeHistory).toHaveBeenCalledWith("owner-1", 30));
    expect(await screen.findByText("No change in 30 days")).toBeInTheDocument();
  });

  it("shows an error message when like history fails to load", async () => {
    // Arrange
    mockFetchLikeHistory.mockRejectedValue(new Error("boom"));

    // Act
    render(<LikeHistoryChart userId="owner-1" />);

    // Assert
    expect(await screen.findByText("Could not load like history.")).toBeInTheDocument();
  });
});
