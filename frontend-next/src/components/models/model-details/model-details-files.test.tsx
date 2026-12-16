import { describe, it, expect, vi } from "vitest";
import userEvent from "@testing-library/user-event";
import { render, screen } from "@/test/test-utils";
import type { ModelFile } from "@/lib/api/client";
import { ModelDetailsFileList } from "./model-details-files";

function file(id: string, name: string): ModelFile {
  return { id, name, size: 2048 } as ModelFile;
}

const files = [file("file-1", "hook.stl"), file("file-2", "plate.stl")];

describe("ModelDetailsFileList", () => {
  it("disables each download button when the visitor cannot download", async () => {
    // Arrange
    const onFileDownload = vi.fn();
    const user = userEvent.setup();
    render(
      <ModelDetailsFileList
        files={files}
        downloadingFileIds={new Set()}
        canDownload={false}
        onFileDownload={onFileDownload}
      />
    );

    // Act
    const buttons = screen.getAllByRole("button", { name: /^Download / });
    await user.click(buttons[0]);

    // Assert
    expect(buttons).toHaveLength(2);
    expect(buttons[0]).toBeDisabled();
    expect(buttons[1]).toBeDisabled();
    expect(onFileDownload).not.toHaveBeenCalled();
  });

  it("shows the downloading label on the active row and leaves the other row enabled", () => {
    // Arrange
    const onFileDownload = vi.fn();

    // Act
    render(
      <ModelDetailsFileList
        files={files}
        downloadingFileIds={new Set(["file-1"])}
        canDownload={true}
        onFileDownload={onFileDownload}
      />
    );

    // Assert
    expect(screen.getByRole("button", { name: "Downloading hook.stl" })).toBeDisabled();
    expect(screen.getByRole("button", { name: "Download plate.stl" })).toBeEnabled();
  });
});
