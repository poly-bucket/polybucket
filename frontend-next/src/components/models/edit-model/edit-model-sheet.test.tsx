import { describe, it, expect, vi, beforeEach } from "vitest";
import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { LicenseTypes, PrivacySettings, type Model } from "@/lib/api/client";
import { EditModelSheet } from "./edit-model-sheet";

vi.mock("next/dynamic", () => ({
  default: () =>
    function DynamicStub() {
      return null;
    },
}));

vi.mock("@/lib/bff/fetchSiteAccessPolicy", async () => {
  const { defaultModelMetadataRules } = await import("@/lib/models/model-metadata");
  return {
    fetchSiteAccessPolicy: vi.fn().mockResolvedValue({
      modelMetadataRules: defaultModelMetadataRules,
    }),
  };
});

vi.mock("@/lib/services/fileTypeSettingsService", async () => {
  const actual = await vi.importActual<typeof import("@/lib/services/fileTypeSettingsService")>(
    "@/lib/services/fileTypeSettingsService"
  );
  return {
    ...actual,
    getModelUploadConfig: vi.fn().mockResolvedValue({
      fileTypes: [],
      maxFilesPerUpload: 20,
      siteMaxFileSizeBytes: 100 * 1024 * 1024,
    }),
  };
});

vi.mock("sonner", () => ({
  toast: {
    error: vi.fn(),
    success: vi.fn(),
    warning: vi.fn(),
  },
}));

const model = {
  id: "model-1",
  name: "TwistLock Clamp",
  description: "The TwistLock clamp is fully 3D printable.",
  privacy: PrivacySettings.Public,
  license: LicenseTypes.MIT,
  aiGenerated: false,
  wip: false,
  nsfw: false,
  isRemix: false,
  categories: [{ id: "cat-tools", name: "Tools" }],
  tags: [],
  versions: [],
} as Model;

describe("EditModelSheet", () => {
  beforeEach(() => {
    vi.clearAllMocks();
  });

  it("Arrange: details mode; Act: open the sheet; Assert: one job, with the other modes as links", () => {
    render(
      <EditModelSheet model={model} open onOpenChange={vi.fn()} initialTab="edit" />
    );

    expect(screen.getByRole("dialog", { name: "TwistLock Clamp" })).toBeInTheDocument();
    expect(screen.getByText("Model details")).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "New version" })).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Edit versions" })).toBeInTheDocument();
    expect(screen.queryByRole("tab", { name: /edit details/i })).not.toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Save changes" })).toBeDisabled();
  });

  it("Arrange: a clean sheet; Act: close it; Assert: it closes without a discard prompt", async () => {
    const user = userEvent.setup();
    const onOpenChange = vi.fn();

    render(<EditModelSheet model={model} open onOpenChange={onOpenChange} />);

    await user.click(screen.getByRole("button", { name: "Close" }));

    expect(screen.queryByRole("heading", { name: "Discard unsaved changes?" })).not.toBeInTheDocument();
    expect(onOpenChange).toHaveBeenCalledWith(false);
  });

  it("Arrange: unsaved title; Act: close, then keep editing; Assert: the sheet stays open", async () => {
    const user = userEvent.setup();
    const onOpenChange = vi.fn();

    render(<EditModelSheet model={model} open onOpenChange={onOpenChange} />);

    await user.type(screen.getByPlaceholderText("Enter model title"), "!");
    await user.click(screen.getByRole("button", { name: "Close" }));

    expect(screen.getByRole("heading", { name: "Discard unsaved changes?" })).toBeInTheDocument();

    await user.click(screen.getByRole("button", { name: "Keep editing" }));

    expect(screen.queryByRole("heading", { name: "Discard unsaved changes?" })).not.toBeInTheDocument();
    expect(onOpenChange).not.toHaveBeenCalledWith(false);
    expect(screen.getByRole("dialog", { name: "TwistLock Clamp" })).toBeInTheDocument();
  });

  it("Arrange: unsaved title; Act: discard; Assert: the sheet closes", async () => {
    const user = userEvent.setup();
    const onOpenChange = vi.fn();

    render(<EditModelSheet model={model} open onOpenChange={onOpenChange} />);

    await user.type(screen.getByPlaceholderText("Enter model title"), "!");
    await user.click(screen.getByRole("button", { name: "Close" }));
    await user.click(screen.getByRole("button", { name: "Discard" }));

    expect(onOpenChange).toHaveBeenCalledWith(false);
  });

  it("Arrange: details mode; Act: choose New version; Assert: the publisher replaces the details form", async () => {
    const user = userEvent.setup();

    render(
      <EditModelSheet model={model} open onOpenChange={vi.fn()} initialTab="edit" />
    );

    await user.click(screen.getByRole("button", { name: "New version" }));

    expect(screen.getByLabelText("Version name")).toBeInTheDocument();
    expect(screen.getByText("New version")).toBeInTheDocument();
    expect(screen.queryByPlaceholderText("Enter model title")).not.toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Model details" })).toBeInTheDocument();
  });

  it("Arrange: a dirty details form; Act: switch mode and discard; Assert: the version publisher opens", async () => {
    const user = userEvent.setup();

    render(<EditModelSheet model={model} open onOpenChange={vi.fn()} />);

    await user.type(screen.getByPlaceholderText("Enter model title"), "!");
    await user.click(screen.getByRole("button", { name: "New version" }));
    await user.click(screen.getByRole("button", { name: "Discard" }));

    expect(screen.getByLabelText("Version name")).toBeInTheDocument();
    expect(screen.queryByPlaceholderText("Enter model title")).not.toBeInTheDocument();
  });
});
