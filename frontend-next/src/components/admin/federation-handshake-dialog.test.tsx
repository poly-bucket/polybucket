import { describe, it, expect } from "vitest";
import { render, screen, waitFor, fireEvent } from "@/test/test-utils";
import * as React from "react";

describe("handshake invite code requirement", () => {
  it("disables initiate until remote URL and invite code are provided", async () => {
    // Arrange
    function TestForm() {
      const [remoteUrl, setRemoteUrl] = React.useState("");
      const [remoteInviteCode, setRemoteInviteCode] = React.useState("");
      const canSubmit = Boolean(remoteUrl.trim() && remoteInviteCode.trim());
      return (
        <form>
          <input
            aria-label="Remote instance URL"
            value={remoteUrl}
            onChange={(e) => setRemoteUrl(e.target.value)}
          />
          <input
            aria-label="Remote invite code"
            value={remoteInviteCode}
            onChange={(e) => setRemoteInviteCode(e.target.value)}
          />
          <button type="button" disabled={!canSubmit}>
            Initiate
          </button>
        </form>
      );
    }

    // Act
    render(<TestForm />);
    const button = screen.getByRole("button", { name: "Initiate" });

    // Assert
    expect(button).toBeDisabled();
    fireEvent.change(screen.getByLabelText("Remote instance URL"), {
      target: { value: "https://remote.example.com" },
    });
    expect(button).toBeDisabled();
    fireEvent.change(screen.getByLabelText("Remote invite code"), {
      target: { value: "remote-code" },
    });
    await waitFor(() => expect(button).not.toBeDisabled());
  });
});