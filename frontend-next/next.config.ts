import type { NextConfig } from "next";
import { securityResponseHeaders } from "./src/lib/security/securityHeaders";

const nextConfig: NextConfig = {
  output: "standalone",
  env: {
    E2E_SITE_ACCESS_OVERRIDE: process.env.E2E_SITE_ACCESS_OVERRIDE ?? "",
  },
  experimental: {
    // Default is 10MB; model uploads are proxied through /api/polybucket and can exceed that.
    proxyClientMaxBodySize: "1gb",
  },
  async headers() {
    return [
      {
        source: "/:path*",
        headers: securityResponseHeaders(),
      },
    ];
  },
  async rewrites() {
    return [
      { source: "/apple-touch-icon.png", destination: "/brand/apple-touch-icon.png" },
      { source: "/apple-touch-icon-precomposed.png", destination: "/brand/apple-touch-icon.png" },
    ];
  },
  async redirects() {
    return [
      { source: "/upload-model", destination: "/models/upload", permanent: true },
      { source: "/my-collections", destination: "/collections/mine", permanent: true },
      { source: "/my-collections/create", destination: "/collections/create", permanent: true },
      { source: "/my-collections/:id", destination: "/collections/:id", permanent: true },
      { source: "/my-collections/:id/edit", destination: "/collections/:id/edit", permanent: true },
      { source: "/moderation-dashboard", destination: "/moderation/reports", permanent: true },
    ];
  },
};

export default nextConfig;
