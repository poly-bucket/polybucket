import { describe, it, expect } from "vitest";
import {
  buildLoginRedirectUrl,
  resolvePrivateBrowseRedirect,
  resolveRoleProtectedRedirect,
} from "./browseAccess";

const ORIGIN = "http://localhost:3000";

describe("resolvePrivateBrowseRedirect", () => {
  it("redirects anonymous users from /dashboard when public browsing is disabled", () => {
    // Act
    const result = resolvePrivateBrowseRedirect("/dashboard", ORIGIN, false, false);

    // Assert
    expect(result).toBe("/login?redirect=%2Fdashboard");
  });

  it("allows /dashboard when public browsing is enabled", () => {
    // Act
    const result = resolvePrivateBrowseRedirect("/dashboard", ORIGIN, true, false);

    // Assert
    expect(result).toBeNull();
  });

  it("allows browse routes when the user has a valid session on a private site", () => {
    // Act
    const result = resolvePrivateBrowseRedirect("/dashboard", ORIGIN, false, true);

    // Assert
    expect(result).toBeNull();
  });

  it("does not redirect auth paths on a private site", () => {
    // Act
    const result = resolvePrivateBrowseRedirect("/login", ORIGIN, false, false);

    // Assert
    expect(result).toBeNull();
  });

  it("does not redirect /register on a private site", () => {
    // Act
    const result = resolvePrivateBrowseRedirect("/register", ORIGIN, false, false);

    // Assert
    expect(result).toBeNull();
  });

  it("does not redirect federation discovery on a private site", () => {
    // Act
    const wellKnown = resolvePrivateBrowseRedirect("/.well-known/polybucket", ORIGIN, false, false);
    const initiate = resolvePrivateBrowseRedirect("/federation/handshake/initiate", ORIGIN, false, false);

    // Assert
    expect(wellKnown).toBeNull();
    expect(initiate).toBeNull();
  });
});

describe("resolveRoleProtectedRedirect", () => {
  it("redirects unauthenticated users from /settings", () => {
    // Act
    const result = resolveRoleProtectedRedirect("/settings", ORIGIN, false, undefined);

    // Assert
    expect(result).toBe("/login?redirect=%2Fsettings");
  });

  it("sends non-admin users away from /admin", () => {
    // Act
    const result = resolveRoleProtectedRedirect("/admin/system", ORIGIN, true, ["User"]);

    // Assert
    expect(result).toBe("/dashboard");
  });

  it("redirects unauthenticated users from /collections/mine", () => {
    // Act
    const result = resolveRoleProtectedRedirect("/collections/mine", ORIGIN, false, undefined);

    // Assert
    expect(result).toBe("/login?redirect=%2Fcollections%2Fmine");
  });

  it("redirects unauthenticated users from /collections/create", () => {
    // Act
    const result = resolveRoleProtectedRedirect("/collections/create", ORIGIN, false, undefined);

    // Assert
    expect(result).toBe("/login?redirect=%2Fcollections%2Fcreate");
  });

  it("does not treat a public collection page as role protected", () => {
    // Act
    const result = resolveRoleProtectedRedirect(
      "/collections/11111111-1111-1111-1111-111111111111",
      ORIGIN,
      false,
      undefined
    );

    // Assert
    expect(result).toBeNull();
  });
});

describe("buildLoginRedirectUrl", () => {
  it("encodes the redirect query parameter", () => {
    // Act
    const result = buildLoginRedirectUrl("/models/abc", ORIGIN);

    // Assert
    expect(result).toBe("/login?redirect=%2Fmodels%2Fabc");
  });
});
