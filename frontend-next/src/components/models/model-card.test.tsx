import { describe, it, expect } from "vitest";
import { render, screen } from "@/test/test-utils";
import type { Model } from "@/lib/api/client";
import { ModelCard } from "./model-card";

const baseModel = {
  id: "m1",
  name: "Test Model",
  author: { id: "u1", username: "alice" },
  likes: 0,
  downloads: 0,
  comments: [],
} as unknown as Model;

describe("ModelCard", () => {
  it("renders an image when the thumbnail is an image URL", () => {
    const model = {
      ...baseModel,
      thumbnailUrl: "http://localhost:9000/bucket/models/m1/preview.png?X-Amz-Signature=abc",
    } as unknown as Model;

    render(<ModelCard model={model} />);

    const img = screen.getByRole("img", { name: "Test Model" });
    expect(img).toHaveAttribute(
      "src",
      "http://localhost:9000/bucket/models/m1/preview.png?X-Amz-Signature=abc"
    );
  });

  it("renders the placeholder when the thumbnail is a 3D mesh file", () => {
    const model = {
      ...baseModel,
      thumbnailUrl: "http://localhost:9000/bucket/models/m1/part.stl?X-Amz-Signature=abc",
    } as unknown as Model;

    render(<ModelCard model={model} />);

    expect(screen.queryByRole("img", { name: "Test Model" })).not.toBeInTheDocument();
    expect(screen.getByText("Test Model")).toBeInTheDocument();
  });

  it("renders the placeholder when there is no thumbnail", () => {
    render(<ModelCard model={baseModel} />);

    expect(screen.queryByRole("img", { name: "Test Model" })).not.toBeInTheDocument();
  });

  it("shows inspection stamps, license, file mark, and views when the model has them", () => {
    const model = {
      ...baseModel,
      wip: true,
      aiGenerated: true,
      nsfw: true,
      isRemix: true,
      license: "MIT",
      views: 24,
      createdAt: new Date("2020-01-01"),
      files: [{ name: "bracket.stl" }, { name: "bracket-v2.stl" }],
    } as unknown as Model;

    render(<ModelCard model={model} />);

    expect(screen.getByText("WIP")).toBeInTheDocument();
    expect(screen.getByText("AI")).toBeInTheDocument();
    expect(screen.getByText("NSFW")).toBeInTheDocument();
    expect(screen.getByText("Remix")).toBeInTheDocument();
    expect(screen.getByText("MIT")).toBeInTheDocument();
    expect(screen.getByText("STL · 2")).toBeInTheDocument();
    expect(screen.getByTitle("Views")).toHaveTextContent("24");
  });

  it("shows a via peer stamp for a federated model", () => {
    const model = {
      ...baseModel,
      isFederated: true,
      remoteInstanceName: "Peer Alpha",
    } as unknown as Model;

    render(<ModelCard model={model} />);

    expect(screen.getByText("via Peer Alpha")).toBeInTheDocument();
  });

  it("hides stamps and views when those fields are absent", () => {
    render(<ModelCard model={baseModel} />);

    expect(screen.queryByText("WIP")).not.toBeInTheDocument();
    expect(screen.queryByText("AI")).not.toBeInTheDocument();
    expect(screen.queryByText("NSFW")).not.toBeInTheDocument();
    expect(screen.queryByText("Remix")).not.toBeInTheDocument();
    expect(screen.queryByTitle("Views")).not.toBeInTheDocument();
  });

  it("applies small size shell classes when size is small", () => {
    const { container } = render(<ModelCard model={baseModel} size="small" />);
    const link = container.querySelector("a");
    expect(link?.className).toContain("h-60");
  });
});
