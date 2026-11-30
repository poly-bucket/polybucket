import { describe, it, expect, vi, beforeEach } from "vitest";
import { render, screen, waitFor } from "@/test/test-utils";
import userEvent from "@testing-library/user-event";
import { FollowingHistoryChart } from "./following-history-chart";

const mockFetchFollowingHistory = vi.fn();

vi.mock("@/lib/services/userFollowService", () => ({
  fetchFollowingHistory: (...args: unknown[]) => mockFetchFollowingHistory(...args),
}));

describe("FollowingHistoryChart", () => {
  beforeEach(() => {
    mockFetchFollowingHistory.mockReset();
    mockFetchFollowingHistory.mockResolvedValue({
      days: 30,
      points: [
        { date: "2026-01-01T00:00:00Z", followingCount: 1 },
        { date: "2026-01-02T00:00:00Z", followingCount: 4 },
      ],
    });
  });

  it("loads following history for the profile owner and shows the current count", async () => {
    // Arrange
    const userId = "owner-1";

    // Act
    render(<FollowingHistoryChart userId={userId} />);

    // Assert
    expect(screen.getByText("Following over time")).toBeInTheDocument();
    await waitFor(() => expect(mockFetchFollowingHistory).toHaveBeenCalledWith("owner-1", 30));
    expect(await screen.findByText("4")).toBeInTheDocument();
    expect(screen.getByText("+3 in 30 days")).toBeInTheDocument();
  });

  it("reloads history when a different time range is selected", async () => {
    // Arrange
    const user = userEvent.setup();
    render(<FollowingHistoryChart userId="owner-1" />);
    await waitFor(() => expect(mockFetchFollowingHistory).toHaveBeenCalledTimes(1));

    // Act
    await user.click(screen.getByRole("button", { name: "7d" }));

    // Assert
    await waitFor(() => expect(mockFetchFollowingHistory).toHaveBeenCalledWith("owner-1", 7));
    expect(screen.getByRole("button", { name: "7d" })).toHaveAttribute("aria-pressed", "true");
  });
});
