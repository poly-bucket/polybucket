import { describe, it, expect, vi } from "vitest";
import { render, screen } from "@/test/test-utils";
import { ModelDetailsSidebar } from "./model-details-sidebar";

vi.mock("@/lib/plugins", async (importOriginal) => {
  const actual = await importOriginal<typeof import("@/lib/plugins")>();
  return {
    ...actual,
    useModelSidebarCards: () => [],
  };
});
import type { ModelWithReactions } from "@/lib/types/modelReactions";
import { LicenseTypes, PrivacySettings } from "@/lib/api/client";

function createModel(overrides: Partial<ModelWithReactions> = {}): ModelWithReactions {
  return {
    id: "model-1",
    name: "Test Model",
    downloads: 12,
    views: 48,
    privacy: PrivacySettings.Public,
    license: LicenseTypes.MIT,
    authorId: "author-1",
    author: { id: "author-1", username: "maker" },
    ...overrides,
  } as ModelWithReactions;
}

describe("ModelDetailsSidebar", () => {
  it("displays view count from the model", () => {
    render(
      <ModelDetailsSidebar
        model={createModel({ views: 48, downloads: 12 })}
        isOwner={false}
        isFederated={false}
        isAuthenticated={true}
        canDownload={true}
        isDeleting={false}
        onDownload={() => {}}
        onDelete={() => {}}
        onShare={() => {}}
      />
    );

    expect(screen.getByText("Views").nextElementSibling?.textContent).toBe("48");
    expect(screen.getByText("Downloads").nextElementSibling?.textContent).toBe(
      "12"
    );
  });

  it("tells the viewer that a pending model is not public", () => {
    render(
      <ModelDetailsSidebar
        model={createModel()}
        isOwner={true}
        isFederated={false}
        isAuthenticated={true}
        canDownload={true}
        isDeleting={false}
        onDownload={() => {}}
        onDelete={() => {}}
        onShare={() => {}}
        moderationStatus={{ status: "Pending" }}
      />
    );

    expect(
      screen.getByText("This model is not public yet. It is under moderation review.")
    ).toBeInTheDocument();
  });

  it("shows when a person approved the model", () => {
    render(
      <ModelDetailsSidebar
        model={createModel()}
        isOwner={true}
        isFederated={false}
        isAuthenticated={true}
        canDownload={true}
        isDeleting={false}
        onDownload={() => {}}
        onDelete={() => {}}
        onShare={() => {}}
        moderationStatus={{
          status: "Approved",
          reviewedAt: "2026-12-02T18:00:00.000Z",
          reviewedByUsername: "ada",
        }}
      />
    );

    expect(screen.getByText(/Approved on .+ by ada\./)).toBeInTheDocument();
  });

  it("shows each category as a badge in the admin color", () => {
    // Arrange
    const model = createModel({
      categories: [
        { id: "cat-art", name: "Art", color: "#E91E63" },
        { id: "cat-empty", name: "" },
        { id: "cat-toys", name: "Toys", color: "#FFC107" },
        { id: "cat-plain", name: "Other", color: "red" },
      ] as ModelWithReactions["categories"],
    });

    // Act
    render(
      <ModelDetailsSidebar
        model={model}
        isOwner={false}
        isFederated={false}
        isAuthenticated={true}
        canDownload={true}
        isDeleting={false}
        onDownload={() => {}}
        onDelete={() => {}}
        onShare={() => {}}
      />
    );

    // Assert
    expect(screen.getByText("Categories")).toBeInTheDocument();
    expect(screen.getByText("Art")).toHaveStyle({
      backgroundColor: "#E91E63",
      color: "#ffffff",
    });
    expect(screen.getByText("Toys")).toHaveStyle({
      backgroundColor: "#FFC107",
      color: "#1c1420",
    });
    expect(screen.getByText("Other").style.backgroundColor).toBe("");
    expect(screen.queryByText("Art, Toys, Other")).not.toBeInTheDocument();
  });

  it("omits the category label when the model has none", () => {
    // Arrange
    const model = createModel({ categories: [] });

    // Act
    render(
      <ModelDetailsSidebar
        model={model}
        isOwner={false}
        isFederated={false}
        isAuthenticated={true}
        canDownload={true}
        isDeleting={false}
        onDownload={() => {}}
        onDelete={() => {}}
        onShare={() => {}}
      />
    );

    // Assert
    expect(screen.queryByText("Categories")).not.toBeInTheDocument();
  });

  it("shows peer name and source link for a federated model", () => {
  // Arrange
    render(
      <ModelDetailsSidebar
        model={createModel({
          remoteInstanceName: "Peer Alpha",
          remoteSourceUrl: "https://peer.example/models/remote-1",
        })}
        isOwner={false}
        isFederated={true}
        isAuthenticated={true}
        canDownload={true}
        isDeleting={false}
        onDownload={() => {}}
        onDelete={() => {}}
        onShare={() => {}}
      />
    );

    // Assert
    expect(screen.getByText("Peer Alpha")).toBeInTheDocument();
    expect(screen.getByRole("link", { name: "View on source instance" })).toHaveAttribute(
      "href",
      "https://peer.example/models/remote-1"
    );
  });

  it("hides an approval that has no reviewer", () => {
    render(
      <ModelDetailsSidebar
        model={createModel()}
        isOwner={true}
        isFederated={false}
        isAuthenticated={true}
        canDownload={true}
        isDeleting={false}
        onDownload={() => {}}
        onDelete={() => {}}
        onShare={() => {}}
        moderationStatus={{ status: "Approved", reviewedAt: "2026-12-02T18:00:00.000Z" }}
      />
    );

    expect(screen.queryByText(/Approved on/)).not.toBeInTheDocument();
    expect(screen.queryByText(/under moderation review/)).not.toBeInTheDocument();
  });
});
