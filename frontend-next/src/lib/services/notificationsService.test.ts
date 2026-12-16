import { describe, expect, it } from "vitest";
import { formatNotificationTime } from "./notificationsService";

const now = new Date("2026-06-15T12:00:00.000Z");

function createdAtSecondsBefore(seconds: number): string {
  return new Date(now.getTime() - seconds * 1000).toISOString();
}

describe("formatNotificationTime", () => {
  it("returns just now when the notification is under 60 seconds", () => {
    // Arrange
    const createdAt = createdAtSecondsBefore(30);

    // Act
    const label = formatNotificationTime(createdAt, now, "UTC");

    // Assert
    expect(label).toBe("just now");
  });

  it("returns 5m ago at five minutes", () => {
    // Arrange
    const createdAt = createdAtSecondsBefore(5 * 60);

    // Act
    const label = formatNotificationTime(createdAt, now, "UTC");

    // Assert
    expect(label).toBe("5m ago");
  });

  it("returns 3h ago at three hours", () => {
    // Arrange
    const createdAt = createdAtSecondsBefore(3 * 60 * 60);

    // Act
    const label = formatNotificationTime(createdAt, now, "UTC");

    // Assert
    expect(label).toBe("3h ago");
  });

  it("returns 6d ago at six days", () => {
    // Arrange
    const createdAt = createdAtSecondsBefore(6 * 24 * 60 * 60);

    // Act
    const label = formatNotificationTime(createdAt, now, "UTC");

    // Assert
    expect(label).toBe("6d ago");
  });

  it("returns a short calendar date at seven days", () => {
    // Arrange
    const createdAt = createdAtSecondsBefore(7 * 24 * 60 * 60);
    const calendarDate = new Intl.DateTimeFormat(undefined, {
      timeZone: "UTC",
      month: "short",
      day: "numeric",
    }).format(new Date(createdAt));

    // Act
    const label = formatNotificationTime(createdAt, now, "UTC");

    // Assert
    expect(label).toBe(calendarDate);
  });

  it("returns just now for a future timestamp", () => {
    // Arrange
    const createdAt = new Date(now.getTime() + 60 * 1000).toISOString();

    // Act
    const label = formatNotificationTime(createdAt, now, "UTC");

    // Assert
    expect(label).toBe("just now");
  });
});
