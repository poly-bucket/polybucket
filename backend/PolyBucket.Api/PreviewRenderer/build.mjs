import * as esbuild from "esbuild";
import { copyFileSync, mkdirSync } from "node:fs";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";

const root = dirname(fileURLToPath(import.meta.url));
const outDir = join(root, "..", "wwwroot", "model-preview");

mkdirSync(outDir, { recursive: true });

await esbuild.build({
  entryPoints: [join(root, "src", "preview-renderer.ts")],
  bundle: true,
  format: "iife",
  platform: "browser",
  target: ["chrome100"],
  outfile: join(outDir, "preview-renderer.js"),
  logLevel: "info",
});

copyFileSync(join(root, "src", "shell.html"), join(outDir, "shell.html"));

console.log(`Wrote ${outDir}`);