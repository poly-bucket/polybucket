import { useEffect } from "react";
import { describe, it, expect, vi } from "vitest";
import { fireEvent, render, screen } from "@/test/test-utils";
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
    expect(screen.getByRole("tab", { name: "Queue 4" })).toBeInTheDocument();
    expect(screen.getByRole("tab", { name: "Approved" })).toBeInTheDocument();
    expect(screen.getByRole("tab", { name: "Rejected" })).toBeInTheDocument();
    expect(screen.getByText("Model Queue Tab")).toBeInTheDocument();
  });

  it("shows the approved table when Approved is selected", () => {
    // Arrange
    render(<ModerationModelsPage />);

    // Act
    fireEvent.click(screen.getByRole("tab", { name: "Approved" }));

    // Assert
    expect(screen.getByText("Approved Models List")).toBeInTheDocument();
  });

  it("shows the rejected table when Rejected is selected", () => {
    // Arrange
    render(<ModerationModelsPage />);

    // Act
    fireEvent.click(screen.getByRole("tab", { name: "Rejected" }));

    // Assert
    expect(screen.getByText("Rejected Models List")).toBeInTheDocument();
  });
});
