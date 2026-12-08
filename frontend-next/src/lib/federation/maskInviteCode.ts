export function maskInviteCode(code: string): string {
  const trimmed = code.trim();
  if (trimmed.length <= 8) {
    return "••••••••";
  }
  const head = trimmed.slice(0, 4);
  const tail = trimmed.slice(-4);
  return `${head}${"•".repeat(Math.max(8, trimmed.length - 8))}${tail}`;
}