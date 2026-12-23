import { describe, expect, it } from "vitest";
import {
  ADMIN_SYSTEM_SETTINGS_PERMISSION,
  hasAdminSystemSettings,
  isPermissionGatedBrowsePath,
} from "./adminAccess";

describe("adminAccess", () => {
  it("detects permission-gated browse paths", () => {
    expect(isPermissionGatedBrowsePath("/admin")).toBe(true);
    expect(isPermissionGatedBrowsePath("/admin/users")).toBe(true);
    expect(isPermissionGatedBrowsePath("/setup")).toBe(true);
    expect(isPermissionGatedBrowsePath("/moderation/queue")).toBe(true);
    expect(isPermissionGatedBrowsePath("/dashboard")).toBe(false);
  });

  it("grants admin UI when effective permissions include admin.system.settings", () => {
    expect(hasAdminSystemSettings([ADMIN_SYSTEM_SETTINGS_PERMISSION])).toBe(true);
    expect(hasAdminSystemSettings(["moderation.view.queue"])).toBe(false);
  });
});