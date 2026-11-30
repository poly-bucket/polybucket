import { describe, it, expect, vi } from "vitest";
import { MODEL_QUEUE_PERMISSION, resolveModerationEntry } from "./modelQueueAccess";

const ORIGIN = "http://localhost:3000";

describe("resolveModerationEntry", () => {
  it("allows an Admin into moderation without loading permissions", async () => {
    // Arrange
    const loadPermissions = vi.fn();

    // Act
    const result = await resolveModerationEntry("/moderation/models", ORIGIN, true, ["Admin"], loadPermissions);

    // Assert
    expect(result).toBeNull();
    expect(loadPermissions).not.toHaveBeenCalled();
  });

  it("keeps a User out of admin pages without loading permissions", async () => {
    // Arrange
    const loadPermissions = vi.fn();

    // Act
    const result = await resolveModerationEntry("/admin/users", ORIGIN, true, ["User"], loadPermissions);

    // Assert
    expect(result).toBe("/dashboard");
    expect(loadPermissions).not.toHaveBeenCalled();
  });

  it("allows a custom role into moderation when the queue permission is present", async () => {
    // Arrange
    const loadPermissions = vi.fn().mockResolvedValue([MODEL_QUEUE_PERMISSION]);

    // Act
    const result = await resolveModerationEntry("/moderation", ORIGIN, true, ["Reviewer"], loadPermissions);

    // Assert
    expect(result).toBeNull();
    expect(loadPermissions).toHaveBeenCalledOnce();
  });

  it("sends a custom role to the dashboard when the queue permission is absent", async () => {
    // Arrange
    const loadPermissions = vi.fn().mockResolvedValue([]);

    // Act
    const result = await resolveModerationEntry("/moderation/models", ORIGIN, true, ["Reviewer"], loadPermissions);

    // Assert
    expect(result).toBe("/dashboard");
  });

  it("sends a custom role to the dashboard when permissions cannot be loaded", async () => {
    // Arrange
    const loadPermissions = vi.fn().mockResolvedValue(null);

    // Act
    const result = await resolveModerationEntry("/moderation/models", ORIGIN, true, ["Reviewer"], loadPermissions);

    // Assert
    expect(result).toBe("/dashboard");
  });

  it("sends an anonymous visitor to login", async () => {
    // Arrange
    const loadPermissions = vi.fn();

    // Act
    const result = await resolveModerationEntry("/moderation", ORIGIN, false, undefined, loadPermissions);

    // Assert
    expect(result).toBe("/login?redirect=%2Fmoderation");
    expect(loadPermissions).not.toHaveBeenCalled();
  });
});
