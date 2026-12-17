import type { EmailSettings } from "@/lib/services/emailService";

const VERIFICATION_TEST_WINDOW_MS = 24 * 60 * 60 * 1000;

export function isEmailVerificationEligible(settings: EmailSettings | null): boolean {
  if (!settings?.enabled) return false;
  if (!settings.publicBaseUrl?.trim()) return false;
  if (!settings.lastSuccessfulTestAt) return false;
  const testedAt = new Date(settings.lastSuccessfulTestAt).getTime();
  if (Number.isNaN(testedAt)) return false;
  return Date.now() - testedAt <= VERIFICATION_TEST_WINDOW_MS;
}
