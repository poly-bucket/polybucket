import fs from "node:fs";
import path from "node:path";

type ImpersonationFile = {
  Impersonation?: {
    Enabled?: boolean;
  };
};

export function isImpersonationEnabled(): boolean {
  const override = readEnvFlag(process.env.IMPERSONATION_ENABLED);
  if (override !== undefined) {
    return override;
  }
  return readAppSettingFlag();
}

function readEnvFlag(value: string | undefined): boolean | undefined {
  if (value === undefined || value.trim() === "") {
    return undefined;
  }
  const normalized = value.trim().toLowerCase();
  if (normalized === "true" || normalized === "1" || normalized === "yes" || normalized === "on") {
    return true;
  }
  if (normalized === "false" || normalized === "0" || normalized === "no" || normalized === "off") {
    return false;
  }
  return undefined;
}

function readAppSettingFlag(): boolean {
  const preferred =
    process.env.NODE_ENV === "production" ? "appsettings.json" : "appsettings.Development.json";
  const candidates = [path.join(process.cwd(), preferred), path.join(process.cwd(), "appsettings.json")];
  for (const candidate of candidates) {
    const enabled = readEnabled(candidate);
    if (enabled !== undefined) {
      return enabled;
    }
  }
  return false;
}

function readEnabled(filePath: string): boolean | undefined {
  try {
    if (!fs.existsSync(filePath)) {
      return undefined;
    }
    const parsed = JSON.parse(fs.readFileSync(filePath, "utf8")) as ImpersonationFile;
    if (typeof parsed.Impersonation?.Enabled === "boolean") {
      return parsed.Impersonation.Enabled;
    }
    return undefined;
  } catch {
    return undefined;
  }
}
