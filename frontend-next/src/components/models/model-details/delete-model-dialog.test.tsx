import { describe, it, expect, vi } from "vitest";
import userEvent from "@testing-library/user-event";
import { render, screen } from "@/test/test-utils";
import { DeleteModelDialog } from "./delete-model-dialog";

describe("DeleteModelDialog", () => {
  it("does not render when closed", () => {
    // Arrange
    const onClose = vi.fn();

    // Act
    render(
      <DeleteModelDialog
        isOpen={false}
        modelName="Bench Hook"
        isDeleting={false}
        onClose={onClose}
        onConfirm={vi.fn()}
      />
    );

    // Assert
    expect(screen.queryByRole("dialog")).not.toBeInTheDocument();
  });

  it("closes on Escape unless a delete is in progress", async () => {
    // Arrange
    const user = userEvent.setup();
    const onClose = vi.fn();
    const { rerender } = render(
      <DeleteModelDialog
        isOpen
        modelName="Bench Hook"
        isDeleting={false}
        onClose={onClose}
        onConfirm={vi.fn()}
      />
    );

    // Act
    await user.keyboard("{Escape}");

    // Assert
    expect(onClose).toHaveBeenCalledTimes(1);

    // Arrange
    onClose.mockClear();
    rerender(
      <DeleteModelDialog
        isOpen
        modelName="Bench Hook"
        isDeleting
        onClose={onClose}
        onConfirm={vi.fn()}
      />
    );

    // Act
    await user.keyboard("{Escape}");

    // Assert
    expect(onClose).not.toHaveBeenCalled();
  });
});
