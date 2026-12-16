import { describe, it, expect, vi, beforeEach } from "vitest";
import userEvent from "@testing-library/user-event";
import { render, screen, waitFor, within } from "@/test/test-utils";
import { ModelQueueTab } from "./model-queue-tab";
import {
  approveModel,
  getModelsAwaitingModeration,
  rejectModel,
  type ModelModerationQueueItem,
  type ModelsAwaitingModerationResponse,
} from "@/lib/services/modelModerationService";

vi.mock("sonner", () => ({
  toast: {
    success: vi.fn(),
    error: vi.fn(),
  },
}));

vi.mock("@/lib/services/modelModerationService", () => ({
  getModelsAwaitingModeration: vi.fn(),
  approveModel: vi.fn(),
  rejectModel: vi.fn(),
}));

const mockGetQueue = vi.mocked(getModelsAwaitingModeration);
const mockApprove = vi.mocked(approveModel);
const mockReject = vi.mocked(rejectModel);

const queuedModel: ModelModerationQueueItem = {
  id: "model-1",
  name: "Bench hook",
  description: "A hook for the bench",
  userName: "ada",
  fileFormat: "stl",
  createdAt: "2026-12-01T12:00:00.000Z",
  status: 0,
};

function queueResponse(
  items: ModelModerationQueueItem[]
): ModelsAwaitingModerationResponse {
  return {
    items,
    page: 1,
    pageSize: 10,
    totalCount: items.length,
    totalPages: items.length === 0 ? 0 : 1,
  };
}

function deferred() {
  let resolve: () => void = () => {};
  const promise = new Promise<void>((res) => {
    resolve = res;
  });
  return { promise, resolve };
}

describe("ModelQueueTab", () => {
  beforeEach(() => {
    mockGetQueue.mockReset().mockResolvedValue(queueResponse([queuedModel]));
    mockApprove.mockReset();
    mockReject.mockReset();
  });

  it("approves one queued model and ignores a second click while the request is in flight", async () => {
    // Arrange
    const pending = deferred();
    mockApprove.mockReturnValue(pending.promise);
    const user = userEvent.setup();
    render(<ModelQueueTab />);
    const approve = await screen.findByRole("button", { name: "Approve" });

    // Act
    await user.click(approve);
    const approving = await screen.findByRole("button", { name: "Approving" });
    await user.click(approving);

    // Assert
    expect(approving).toBeDisabled();
    expect(mockApprove).toHaveBeenCalledTimes(1);
    expect(mockApprove).toHaveBeenCalledWith("model-1");

    mockGetQueue.mockResolvedValue(queueResponse([]));
    pending.resolve();
    await waitFor(() => {
      expect(screen.queryByText("Bench hook")).not.toBeInTheDocument();
    });
  });

  it("keeps the row and shows an error when approve fails", async () => {
    // Arrange
    mockApprove.mockRejectedValue(new Error("offline"));
    const user = userEvent.setup();
    render(<ModelQueueTab />);

    // Act
    await user.click(await screen.findByRole("button", { name: "Approve" }));

    // Assert
    expect(await screen.findByText("The model was not approved.")).toBeInTheDocument();
    expect(screen.getByText("Bench hook")).toBeInTheDocument();
    expect(mockApprove).toHaveBeenCalledTimes(1);
  });

  it("rejects with an empty reason as undefined and then with the entered reason", async () => {
    // Arrange
    mockReject.mockResolvedValue(undefined);
    const user = userEvent.setup();
    render(<ModelQueueTab />);
    await user.click(await screen.findByRole("button", { name: "Reject" }));

    // Act
    const dialog = await screen.findByRole("dialog", { name: "Reject model" });
    await user.click(within(dialog).getByRole("button", { name: "Reject" }));

    // Assert
    await waitFor(() => {
      expect(mockReject).toHaveBeenCalledWith("model-1", undefined);
    });
    expect(screen.queryByRole("dialog", { name: "Reject model" })).not.toBeInTheDocument();

    // Act
    await user.click(screen.getByRole("button", { name: "Reject" }));
    const reasonDialog = await screen.findByRole("dialog", { name: "Reject model" });
    await user.type(within(reasonDialog).getByLabelText("Reason"), "not printable");
    await user.click(within(reasonDialog).getByRole("button", { name: "Reject" }));

    // Assert
    await waitFor(() => {
      expect(mockReject).toHaveBeenCalledWith("model-1", "not printable");
    });
    expect(screen.queryByRole("dialog", { name: "Reject model" })).not.toBeInTheDocument();
  });

  it("does not reject when the dialog is cancelled", async () => {
    // Arrange
    const user = userEvent.setup();
    render(<ModelQueueTab />);
    await user.click(await screen.findByRole("button", { name: "Reject" }));
    const dialog = await screen.findByRole("dialog", { name: "Reject model" });

    // Act
    await user.click(within(dialog).getByRole("button", { name: "Cancel" }));

    // Assert
    expect(screen.queryByRole("dialog", { name: "Reject model" })).not.toBeInTheDocument();
    expect(mockReject).not.toHaveBeenCalled();
  });
});
