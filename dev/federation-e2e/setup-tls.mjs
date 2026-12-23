#!/usr/bin/env node
import { spawnSync } from "node:child_process";
import fs from "node:fs";
import path from "node:path";
import { fileURLToPath } from "node:url";

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const certsDir = path.join(__dirname, "certs");
const siteCert = path.join(certsDir, "site.pem");
const siteKey = path.join(certsDir, "site-key.pem");
const rootCa = path.join(certsDir, "rootCA.pem");

const force = process.argv.includes("--force");

function mkcertAvailable() {
  const check = spawnSync("mkcert", ["-CAROOT"], { encoding: "utf8", shell: true });
  if (check.error?.code === "ENOENT") {
    return false;
  }
  return check.status === 0;
}

function runMkcert(args, opts = {}) {
  const result = spawnSync("mkcert", args, {
    encoding: "utf8",
    shell: true,
    cwd: opts.cwd ?? __dirname,
    stdio: "inherit",
    ...opts,
  });
  if (result.error) {
    console.error(result.error.message);
    process.exit(1);
  }
  if (result.status !== 0) {
    process.exit(result.status ?? 1);
  }
}

function copyRootCa() {
  const caroot = spawnSync("mkcert", ["-CAROOT"], {
    encoding: "utf8",
    shell: true,
  });
  if (caroot.status !== 0 || !caroot.stdout?.trim()) {
    console.error("Could not locate mkcert CA root (mkcert -CAROOT failed).");
    process.exit(1);
  }
  const src = path.join(caroot.stdout.trim(), "rootCA.pem");
  if (!fs.existsSync(src)) {
    console.error(`Missing ${src}`);
    process.exit(1);
  }
  fs.copyFileSync(src, rootCa);
}

function printInstallHints() {
  console.error(`
mkcert is not installed or not on PATH.

Install:
  Windows (Chocolatey):  choco install mkcert
  Windows (Scoop):       scoop install mkcert
  macOS (Homebrew):      brew install mkcert
  Linux:                 see https://github.com/FiloSottile/mkcert#installation

Then re-run: node dev/federation-e2e/setup-tls.mjs
`);
}

if (!mkcertAvailable()) {
  printInstallHints();
  process.exit(1);
}

if (!force && fs.existsSync(siteCert) && fs.existsSync(siteKey) && fs.existsSync(rootCa)) {
  console.log("TLS files already exist in dev/federation-e2e/certs (use --force to regenerate).");
  process.exit(0);
}

fs.mkdirSync(certsDir, { recursive: true });

console.log("Installing mkcert root CA into the system trust store (may prompt for elevation)...");
runMkcert(["-install"], { stdio: "inherit" });

const certBase = path.join(certsDir, "site");
if (fs.existsSync(`${certBase}.pem`)) {
  fs.unlinkSync(`${certBase}.pem`);
}
if (fs.existsSync(`${certBase}-key.pem`)) {
  fs.unlinkSync(`${certBase}-key.pem`);
}

console.log("Generating site certificate for host.docker.internal and localhost...");
runMkcert(["-cert-file", `${certBase}.pem`, "-key-file", `${certBase}-key.pem`, "host.docker.internal", "localhost"]);

copyRootCa();
console.log("Done. Certificates are in dev/federation-e2e/certs/");
console.log("Start the stack: docker compose -f docker-compose.yml -f docker-compose.federation-e2e.yml up -d");