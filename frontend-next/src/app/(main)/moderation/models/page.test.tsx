import { useEffect } from "react";
import { describe, it, expect, vi } from "vitest";
import userEvent from "@testing-library/user-event";
import { render, screen, waitFor } from "@/test/test-utils";
import ModerationModelsPage from "./page";

vi.mock("@/components/moderation/model-queue-tab", () => ({
  ModelQueueTab: ({
    onTotalCountChange,
  }: {
    onTotalCountChange?: (count: number) => void;
  }) => {
    useEffect(() => {
      onTotalCountChange?.(4);
    }, [onTotalCountChange]);
    return <div>Model Queue Tab</div>;
  },
}));

vi.mock("@/components/moderation/approved-models-list", () => ({
  ApprovedModelsList: () => <div>Approved Models List</div>,
}));

vi.mock("@/components/moderation/rejected-models-list", () => ({
  RejectedModelsList: () => <div>Rejected Models List</div>,
}));

describe("ModerationModelsPage", () => {
  it("shows the queue table on the Queue tab", () => {
    // Arrange
    // Act
    render(<ModerationModelsPage />);

    // Assert
    const queueTab = screen.getByRole("tab", { name: /^Queue/ });
    expect(queueTab).toBeInTheDocument();
    expect(queueTab).toHaveTextContent("4");
    expect(screen.getByRole("tab", { name: "Approved" })).toBeInTheDocument();
    expect(screen.getByRole("tab", { name: "Rejected" })).toBeInTheDocument();
    expect(screen.getByText("Model Queue Tab")).toBeInTheDocument();
  });

  it("shows the approved table when Approved is selected", async () => {
    // Arrange
    const user = userEvent.setup();
    render(<ModerationModelsPage />);

    // Act
    await user.click(screen.getByRole("tab", { name: "Approved" }));

    // Assert
    await waitFor(() => {
      expect(screen.getByText("Approved Models List")).toBeInTheDocument();
    });
  });

  it("shows the rejected table when Rejected is selected", async () => {
    // Arrange
    const user = userEvent.setup();
    render(<ModerationModelsPage />);

    // Act
    await user.click(screen.getByRole("tab", { name: "Rejected" }));

    // Assert
    await waitFor(() => {
      expect(screen.getByText("Rejected Models List")).toBeInTheDocument();
    });
  });
});
