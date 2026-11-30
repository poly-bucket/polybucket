import { describe, it, expect, vi } from "vitest";
import { render, screen } from "@/test/test-utils";
import userEvent from "@testing-library/user-event";
import { ProfileTabToolbar } from "./profile-tab-toolbar";

describe("ProfileTabToolbar", () => {
  it("reports typed text through onQueryChange", async () => {
    // Arrange
    const user = userEvent.setup();
    const onQueryChange = vi.fn();
    render(
      <ProfileTabToolbar
        query=""
        onQueryChange={onQueryChange}
        placeholder="Search models"
        countNoun={{ one: "model", other: "models" }}
      />
    );

    // Act
    await user.type(screen.getByRole("searchbox", { name: "Search models" }), "a");

    // Assert
    expect(onQueryChange).toHaveBeenCalledWith("a");
  });

  it("clears the query when the clear button is pressed", async () => {
    // Arrange
    const user = userEvent.setup();
    const onQueryChange = vi.fn();
    render(
      <ProfileTabToolbar
        query="bracket"
        onQueryChange={onQueryChange}
        placeholder="Search models"
        countNoun={{ one: "model", other: "models" }}
      />
    );

    // Act
    await user.click(screen.getByRole("button", { name: "Clear search" }));

    // Assert
    expect(onQueryChange).toHaveBeenCalledWith("");
  });

  it("uses the singular noun when the total count is one", () => {
    // Arrange
    const props = {
      query: "",
      onQueryChange: vi.fn(),
      placeholder: "Search models",
      countNoun: { one: "model", other: "models" },
    };

    // Act
    render(<ProfileTabToolbar {...props} totalCount={1} />);

    // Assert
    expect(screen.getByText("1 model")).toBeInTheDocument();
  });
});
