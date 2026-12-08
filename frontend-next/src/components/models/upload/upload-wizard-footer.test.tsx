import { describe, it, expect, vi } from "vitest";
import userEvent from "@testing-library/user-event";
import { render, screen } from "@/test/test-utils";
import { UploadWizardFooter } from "./upload-wizard-footer";

function renderReviewFooter(
  overrides: Partial<{
    canAdvance: boolean;
    isUploading: boolean;
    onUpload: () => void;
  }> = {}
) {
  const onUpload = overrides.onUpload ?? vi.fn();
  render(
    <UploadWizardFooter
      currentStep="review"
      canAdvance={overrides.canAdvance ?? true}
      isUploading={overrides.isUploading ?? false}
      onBack={vi.fn()}
      onNext={vi.fn()}
      onUpload={onUpload}
      onCancel={vi.fn()}
    />
  );
  return { onUpload };
}

describe("UploadWizardFooter", () => {
  it("calls onUpload once when the review step is ready", async () => {
    // Arrange
    const user = userEvent.setup();
    const { onUpload } = renderReviewFooter();

    // Act
    const upload = screen.getByRole("button", { name: "Upload model" });
    await user.click(upload);

    // Assert
    expect(upload).toBeEnabled();
    expect(onUpload).toHaveBeenCalledTimes(1);
  });

  it("ignores a click while an upload is in progress", async () => {
    // Arrange
    const user = userEvent.setup();
    const { onUpload } = renderReviewFooter({ isUploading: true });
    const upload = screen.getByRole("button", { name: "Uploading…" });

    // Act
    await user.click(upload);

    // Assert
    expect(upload).toBeDisabled();
    expect(screen.getByRole("button", { name: "Cancel" })).toBeDisabled();
    expect(screen.getByRole("button", { name: "Back to edit" })).toBeDisabled();
    expect(onUpload).not.toHaveBeenCalled();
  });

  it("disables Upload model when the review step cannot advance", () => {
    // Arrange
    renderReviewFooter({ canAdvance: false });

    // Act
    const upload = screen.getByRole("button", { name: "Upload model" });

    // Assert
    expect(upload).toBeDisabled();
  });
});
