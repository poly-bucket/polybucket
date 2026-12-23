const FRAGMENT_PREFIX = "pbInvite=";

export type FederationInviteLinkPayload = {
  url: string;
  code: string;
};

export function buildFederationInviteLink(
  publicBaseUrl: string,
  inviteCode: string
): string | null {
  const base = publicBaseUrl.trim().replace(/\/$/, "");
  const code = inviteCode.trim();
  if (!base || !code) {
    return null;
  }
  try {
    new URL(base);
    const payload = encodeInvitePayload({ url: base, code });
    return `${base}/admin/federation?tab=handshakes#${FRAGMENT_PREFIX}${payload}`;
  } catch {
    return null;
  }
}

export function encodeInvitePayload(payload: FederationInviteLinkPayload): string {
  const json = JSON.stringify({
    url: payload.url.trim(),
    code: payload.code.trim(),
  });
  const bytes = new TextEncoder().encode(json);
  let binary = "";
  for (const byte of bytes) {
    binary += String.fromCharCode(byte);
  }
  return btoa(binary).replace(/\+/g, "-").replace(/\//g, "_").replace(/=+$/, "");
}

export function parseFederationInviteLink(input: string): FederationInviteLinkPayload | null {
  const trimmed = input.trim();
  if (!trimmed) {
    return null;
  }

  let fragmentPayload: string | null = null;

  if (trimmed.includes("#") || trimmed.startsWith("http://") || trimmed.startsWith("https://")) {
    try {
      const url = trimmed.startsWith("http") ? new URL(trimmed) : new URL(trimmed, "https://placeholder.invalid");
      if (trimmed.startsWith("http")) {
        const hash = url.hash.startsWith("#") ? url.hash.slice(1) : url.hash;
        if (hash.startsWith(FRAGMENT_PREFIX)) {
          fragmentPayload = hash.slice(FRAGMENT_PREFIX.length);
        }
      }
    } catch {
      fragmentPayload = null;
    }
  }

  if (!fragmentPayload && trimmed.startsWith(FRAGMENT_PREFIX)) {
    fragmentPayload = trimmed.slice(FRAGMENT_PREFIX.length);
  }

  if (fragmentPayload) {
    return decodeInvitePayload(fragmentPayload);
  }

  return null;
}

function decodeInvitePayload(encoded: string): FederationInviteLinkPayload | null {
  try {
    const base64 = encoded.replace(/-/g, "+").replace(/_/g, "/");
    const padded = base64 + "=".repeat((4 - (base64.length % 4)) % 4);
    const binary = atob(padded);
    const bytes = Uint8Array.from(binary, (c) => c.charCodeAt(0));
    const json = new TextDecoder().decode(bytes);
    const data = JSON.parse(json) as { url?: string; code?: string };
    const url = typeof data.url === "string" ? data.url.trim() : "";
    const code = typeof data.code === "string" ? data.code.trim() : "";
    if (!url || !code) {
      return null;
    }
    return { url, code };
  } catch {
    return null;
  }
}