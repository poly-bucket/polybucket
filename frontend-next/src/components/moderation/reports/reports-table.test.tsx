import { describe, it, expect, vi, beforeEach } from "vitest";
import userEvent from "@testing-library/user-event";
import { render, screen, waitFor, within } from "@/test/test-utils";
import { ReportsTable } from "./reports-table";
import { getAllReports, resolveReport } from "@/lib/services/moderationService";
import type { Report, ReportsResponse } from "@/lib/api/client";

vi.mock("@/lib/services/moderationService", () => ({
  getAllReports: vi.fn(),
  resolveReport: vi.fn(),
}));

const mockGetReports = vi.mocked(getAllReports);
const mockResolve = vi.mocked(resolveReport);

const openReport = {
  id: "report-1",
  type: "Model",
  reason: "Spam",
  description: "Spam model upload",
  isResolved: false,
  createdAt: new Date("2026-12-01T12:00:00.000Z"),
} as Report;

function reportsResponse() {
  return {
    reports: [openReport],
    totalCount: 1,
    page: 1,
    pageSize: 10,
    totalPages: 1,
  } as ReportsResponse;
}

describe("ReportsTable", () => {
  beforeEach(() => {
    mockGetReports.mockReset().mockResolvedValue(reportsResponse());
    mockResolve.mockReset().mockResolvedValue(undefined);
  });

  it("resolves a report with the trimmed notes", async () => {
    // Arrange
    const onResolved = vi.fn();
    const user = userEvent.setup();
    render(<ReportsTable canHandleReports onResolved={onResolved} />);
    await user.click(await screen.findByRole("button", { name: "Resolve" }));
    const dialog = await screen.findByRole("dialog", { name: "Resolve Report" });

    // Act
    await user.type(
      within(dialog).getByPlaceholderText("Describe the action taken..."),
      "  removed the file  "
    );
    await user.click(within(dialog).getByRole("button", { name: "Resolve Report" }));

    // Assert
    await waitFor(() => {
      expect(mockResolve).toHaveBeenCalledWith("report-1", "removed the file");
    });
    expect(onResolved).toHaveBeenCalledTimes(1);
  });

  it("does not resolve a report when the notes are blank", async () => {
    // Arrange
    const user = userEvent.setup();
    render(<ReportsTable canHandleReports />);
    await user.click(await screen.findByRole("button", { name: "Resolve" }));
    const dialog = await screen.findByRole("dialog", { name: "Resolve Report" });
    const confirm = within(dialog).getByRole("button", { name: "Resolve Report" });
    const notes = within(dialog).getByPlaceholderText("Describe the action taken...");

    // Act
    await user.click(confirm);
    await user.type(notes, "   ");
    await user.click(confirm);

    // Assert
    expect(confirm).toBeDisabled();
    expect(mockResolve).not.toHaveBeenCalled();
  });

  it("keeps the dialog open when resolve fails", async () => {
    // Arrange
    mockResolve.mockRejectedValue(new Error("offline"));
    const user = userEvent.setup();
    render(<ReportsTable canHandleReports />);
    await user.click(await screen.findByRole("button", { name: "Resolve" }));
    const dialog = await screen.findByRole("dialog", { name: "Resolve Report" });

    // Act
    await user.type(
      within(dialog).getByPlaceholderText("Describe the action taken..."),
      "removed the file"
    );
    await user.click(within(dialog).getByRole("button", { name: "Resolve Report" }));

    // Assert
    expect(await screen.findByText("Failed to resolve report")).toBeInTheDocument();
    expect(screen.getByRole("dialog", { name: "Resolve Report" })).toBeInTheDocument();
    expect(screen.getByText("Spam model upload")).toBeInTheDocument();
  });

  it("hides resolve when the user cannot handle reports", async () => {
    // Arrange
    // Act
    render(<ReportsTable canHandleReports={false} />);

    // Assert
    expect(await screen.findByText("Spam model upload")).toBeInTheDocument();
    expect(screen.queryByRole("button", { name: "Resolve" })).not.toBeInTheDocument();
  });
});
