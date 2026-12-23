import { describe, it, expect } from "vitest";
import {
  buildFederationInviteLink,
  encodeInvitePayload,
  parseFederationInviteLink,
} from "./inviteLink";

describe("inviteLink", () => {
  it("builds a link with fragment payload on the public origin", () => {
    // Arrange
    const publicUrl = "https://models.example.com/";
    const code = "invite-secret";

    // Act
    const link = buildFederationInviteLink(publicUrl, code);

    // Assert
    expect(link).toMatch(
      /^https:\/\/models\.example\.com\/admin\/federation\?tab=handshakes#pbInvite=/
    );
    const parsed = parseFederationInviteLink(link!);
    expect(parsed).toEqual({ url: "https://models.example.com", code: "invite-secret" });
  });

  it("returns null when base url or code is empty", () => {
    // Arrange / Act / Assert
    expect(buildFederationInviteLink("", "code")).toBeNull();
    expect(buildFederationInviteLink("https://x.example", "")).toBeNull();
  });

  it("parses a full pasted invite link", () => {
    // Arrange
    const payload = encodeInvitePayload({
      url: "https://peer.example",
      code: "abc-123",
    });
    const link = `https://any-host.example/admin/federation?tab=handshakes#pbInvite=${payload}`;

    // Act
    const parsed = parseFederationInviteLink(link);

    // Assert
    expect(parsed).toEqual({ url: "https://peer.example", code: "abc-123" });
  });

  it("rejects payload missing url or code", () => {
    // Arrange
    const missingCode = encodeInvitePayload({ url: "https://peer.example", code: "" });
    const missingUrl = encodeInvitePayload({ url: "", code: "x" });

    // Act / Assert
    expect(parseFederationInviteLink(`#pbInvite=${missingCode}`)).toBeNull();
    expect(parseFederationInviteLink(`#pbInvite=${missingUrl}`)).toBeNull();
    expect(parseFederationInviteLink("not-a-link")).toBeNull();
  });
});