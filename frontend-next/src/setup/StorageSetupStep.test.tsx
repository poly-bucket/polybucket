import { describe, it, expect, vi, beforeEach } from "vitest";
import userEvent from "@testing-library/user-event";
import { render, screen, waitFor } from "@/test/test-utils";
import type { UpdateStorageSettingsRequest } from "@/lib/services/storageService";
import StorageSetupStep from "./StorageSetupStep";

const mockTest = vi.fn();
const mockUpdate = vi.fn();
const mockApply = vi.fn();
const mockHealth = vi.fn();

vi.mock("sonner", () => ({
  toast: { success: vi.fn(), error: vi.fn(), info: vi.fn() },
}));

vi.mock("@/lib/services/storageService", async (importOriginal) => {
  const actual = await importOriginal<typeof import("@/lib/services/storageService")>();
  return {
    ...actual,
    testStorageConfiguration: (...args: unknown[]) => mockTest(...args),
    updateStorageSettings: (...args: unknown[]) => mockUpdate(...args),
    applyStorageSetup: () => mockApply(),
    waitForApiHealth: (...args: unknown[]) => mockHealth(...args),
  };
});

vi.mock("@/components/admin/storage-settings-form", async (importOriginal) => {
  const actual = await importOriginal<typeof import("@/components/admin/storage-settings-form")>();
  return {
    ...actual,
    StorageSettingsForm: ({
      form,
      onChange,
    }: {
      form: UpdateStorageSettingsRequest;
      onChange: (next: UpdateStorageSettingsRequest) => void;
    }) => (
      <button type="button" onClick={() => onChange({ ...form, provider: "minio" })}>
        Choose MinIO
      </button>
    ),
  };
});

describe("StorageSetupStep", () => {
  beforeEach(() => {
    mockTest.mockReset();
    mockUpdate.mockReset().mockResolvedValue({});
    mockApply.mockReset().mockResolvedValue({ success: true, message: "Applied" });
    mockHealth.mockReset().mockResolvedValue(true);
  });

  it("does not finish storage before a successful connection test", async () => {
    // Arrange
    const onComplete = vi.fn();
    const user = userEvent.setup();
    render(<StorageSetupStep onComplete={onComplete} onBack={vi.fn()} />);

    // Act
    await user.click(screen.getByRole("button", { name: "Choose MinIO" }));

    // Assert
    expect(screen.getByRole("button", { name: "Save and apply" })).toBeDisabled();
    expect(onComplete).not.toHaveBeenCalled();
    expect(mockUpdate).not.toHaveBeenCalled();
  });

  it("finishes storage after a successful test and a healthy API", async () => {
    // Arrange
    mockTest.mockResolvedValue({ success: true, message: "Connected" });
    const onComplete = vi.fn();
    const user = userEvent.setup();
    render(<StorageSetupStep onComplete={onComplete} onBack={vi.fn()} />);
    await user.click(screen.getByRole("button", { name: "Choose MinIO" }));
    await user.click(screen.getByRole("button", { name: "Test connection" }));
    await waitFor(() =>
      expect(screen.getByRole("button", { name: "Save and apply" })).toBeEnabled()
    );

    // Act
    await user.click(screen.getByRole("button", { name: "Save and apply" }));

    // Assert
    await waitFor(() => expect(onComplete).toHaveBeenCalledTimes(1));
    expect(onComplete).toHaveBeenCalledWith({ storageConfigured: true });
    expect(mockUpdate).toHaveBeenCalledTimes(1);
    expect(mockApply).toHaveBeenCalledTimes(1);
    expect(mockHealth).toHaveBeenCalledTimes(1);
  });
});
