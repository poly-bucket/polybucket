import { describe, expect, it } from "vitest";
import { getDefaultSettings } from "./userSettingsService";

describe("getDefaultSettings", () => {
  it("turns email notifications on and uses the browse layout defaults", () => {
    // Arrange
    const browseLayout = {
      dashboardViewType: "grid",
      cardSize: "medium",
      cardSpacing: "normal",
      gridColumns: 4,
    };

    // Act
    const settings = getDefaultSettings();

    // Assert
    expect(settings.emailNotifications).toBe(true);
    expect(settings.notifyOnMentions).toBe(true);
    expect(settings.notifyOnFollows).toBe(true);
    expect(settings.notifyOnLikes).toBe(true);
    expect(settings.notifyOnComments).toBe(true);
    expect(settings.dashboardViewType).toBe(browseLayout.dashboardViewType);
    expect(settings.cardSize).toBe(browseLayout.cardSize);
    expect(settings.cardSpacing).toBe(browseLayout.cardSpacing);
    expect(settings.gridColumns).toBe(browseLayout.gridColumns);
  });
});
