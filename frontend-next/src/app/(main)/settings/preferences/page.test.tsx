import { describe, it, expect, vi } from "vitest";
import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import PreferencesPage from "./page";

const mockUpdateSettings = vi.fn().mockResolvedValue(true);

const mockSettings = {
  language: "en",
  theme: "dark",
  timeZone: "UTC",
  measurementSystem: "metric",
  autoRotateModels: true,
  dashboardViewType: "grid",
  cardSize: "medium",
  cardSpacing: "normal",
  gridColumns: 4,
  hideCollectionsSidebarOnMobile: true,
};

vi.mock("@/contexts/UserSettingsContext", () => ({
  useUserSettings: () => ({
    settings: mockSettings,
    updateSettings: mockUpdateSettings,
  }),
}));

vi.mock("@/lib/api/clientFactory", () => ({
  ApiClientFactory: {
    getApiClient: () => ({
      getPrinters_GetPrinters: vi.fn().mockResolvedValue({ printers: [] }),
    }),
  },
}));

describe("PreferencesPage", () => {
  it("renders preference sections", () => {
    render(<PreferencesPage />);
    expect(screen.getByText("Regional")).toBeInTheDocument();
    expect(screen.getByText("Auto-rotate models")).toBeInTheDocument();
  });

  it("renders hide favorites on mobile on the browse layout tab", async () => {
    const user = userEvent.setup();
    render(<PreferencesPage />);
    await user.click(screen.getByRole("tab", { name: "Browse layout" }));
    expect(screen.getByText("Hide favorites on mobile")).toBeInTheDocument();
  });
});