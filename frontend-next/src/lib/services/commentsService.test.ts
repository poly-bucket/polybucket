import { describe, it, expect } from "vitest";
import {
  applyReaction,
  removeCommentFromTree,
  updateCommentInTree,
  type CommentItem,
} from "./commentsService";

function comment(overrides: Partial<CommentItem> = {}): CommentItem {
  return {
    id: "c1",
    content: "Parent text",
    authorId: "author-1",
    authorUsername: "printer",
    target: { targetId: "model-1", targetType: "Model" },
    likes: 1,
    dislikes: 0,
    isEdited: false,
    isModerated: false,
    isHidden: false,
    parentCommentId: null,
    createdAt: "2026-09-01T00:00:00Z",
    lastEditedAt: null,
    userHasLiked: false,
    userHasDisliked: false,
    canEdit: false,
    canDelete: false,
    replies: [],
    ...overrides,
  };
}

describe("updateCommentInTree", () => {
  it("updates a nested reply and leaves the parent text unchanged", () => {
    // Arrange
    const parent = comment({
      replies: [
        comment({ id: "r1", content: "Old reply", parentCommentId: "c1" }),
        comment({ id: "r2", content: "Sibling", parentCommentId: "c1" }),
      ],
    });

    // Act
    const next = updateCommentInTree([parent], "r1", (item) => ({
      ...item,
      content: "New reply",
    }));

    // Assert
    expect(next[0].content).toBe("Parent text");
    expect(next[0].replies[0].content).toBe("New reply");
    expect(next[0].replies[1].content).toBe("Sibling");
  });
});

describe("removeCommentFromTree", () => {
  it("removes a nested reply and keeps sibling replies", () => {
    // Arrange
    const parent = comment({
      replies: [
        comment({ id: "r1", content: "Old reply", parentCommentId: "c1" }),
        comment({ id: "r2", content: "Sibling", parentCommentId: "c1" }),
      ],
    });

    // Act
    const next = removeCommentFromTree([parent], "r1");

    // Assert
    expect(next).toHaveLength(1);
    expect(next[0].content).toBe("Parent text");
    expect(next[0].replies.map((item) => item.id)).toEqual(["r2"]);
  });
});

describe("applyReaction", () => {
  it("copies like and dislike flags from the server result", () => {
    // Arrange
    const item = comment({ likes: 1, dislikes: 0, userHasLiked: false, userHasDisliked: false });

    // Act
    const next = applyReaction(item, {
      likes: 2,
      dislikes: 4,
      userHasLiked: true,
      userHasDisliked: true,
      changed: true,
    });

    // Assert
    expect(next.likes).toBe(2);
    expect(next.dislikes).toBe(4);
    expect(next.userHasLiked).toBe(true);
    expect(next.userHasDisliked).toBe(true);
    expect(next.content).toBe("Parent text");
  });
});
