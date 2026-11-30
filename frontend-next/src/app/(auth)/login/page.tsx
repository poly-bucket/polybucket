"use client";

/**
 * Login screen: user signs in with email or username and password.
 * When the account has 2FA enabled, the API returns `requiresTwoFactor` (POST /api/auth/login);
 * the same route is called again with the same password plus `twoFactorToken` (6-digit TOTP) or `backupCode`.
 * Optional query: `redirect` — safe internal path to open after a successful sign-in.
 */

import { useEffect, useRef, useState } from "react";
import Link from "next/link";
import { useSearchParams } from "next/navigation";
import { REGEXP_ONLY_DIGITS } from "input-otp";
import {
  ArrowLeft,
  ArrowRight,
  CircleAlert,
  Eye,
  EyeOff,
  KeyRound,
  Loader2,
  LockKeyhole,
  ShieldCheck,
  Smartphone,
  UserRound,
} from "lucide-react";
import { useAuth } from "@/contexts/AuthContext";
import { PolybucketAnimatedMark } from "@/components/brand/polybucket-animated-mark";
import { Alert } from "@/components/ui/glass/alert";
import { Button } from "@/components/ui/glass/button";
import { Card } from "@/components/ui/glass/card";
import { Input } from "@/components/ui/glass/input";
import {
  InputOTP,
  InputOTPGroup,
  InputOTPSeparator,
  InputOTPSlot,
} from "@/components/ui/glass/input-otp";
import { Label } from "@/components/ui/glass/label";
import { cn } from "@/lib/utils";
import type { LoginResult } from "@/contexts/AuthContext";
import { isSafeInternalRedirect } from "@/lib/bff/safeRedirect";
import { fetchRegistrationStatus } from "@/lib/services/registrationService";

type Phase = "credentials" | "twoFactor";

const TOTP_LENGTH = 6;

function normalizeTotpDigits(value: string): string {
  return value.replace(/\D/g, "").slice(0, TOTP_LENGTH);
}

function FormError({ message }: { message: string }) {
  return (
    <Alert className="flex items-start gap-2">
      <CircleAlert className="mt-0.5 size-4 shrink-0" aria-hidden />
      <span>{message}</span>
    </Alert>
  );
}

export default function LoginPage() {
  const [phase, setPhase] = useState<Phase>("credentials");
  const [emailOrUsername, setEmailOrUsername] = useState("");
  const [password, setPassword] = useState("");
  const [showPassword, setShowPassword] = useState(false);
  const [totpCode, setTotpCode] = useState("");
  const [backupCode, setBackupCode] = useState("");
  const [useBackupCode, setUseBackupCode] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [codeInputInvalid, setCodeInputInvalid] = useState(false);

  const totpInputRef = useRef<HTMLInputElement>(null);
  const backupInputRef = useRef<HTMLInputElement>(null);

  const [registrationOpen, setRegistrationOpen] = useState<boolean | null>(null);

  const { login } = useAuth();
  const searchParams = useSearchParams();
  const redirectTo = searchParams.get("redirect");

  useEffect(() => {
    let active = true;
    void fetchRegistrationStatus().then((allowed) => {
      if (active) {
        setRegistrationOpen(allowed);
      }
    });
    return () => {
      active = false;
    };
  }, []);

  useEffect(() => {
    if (phase !== "twoFactor") {
      return;
    }
    const t = window.setTimeout(() => {
      if (useBackupCode) {
        backupInputRef.current?.focus();
      } else {
        totpInputRef.current?.focus();
      }
    }, 0);
    return () => window.clearTimeout(t);
  }, [phase, useBackupCode]);

  const navigateAfterSuccess = (result: LoginResult) => {
    if (typeof window === "undefined") {
      return;
    }
    if (result.requiresFirstTimeSetup && result.isAdmin) {
      window.location.assign("/setup");
      return;
    }
    if (redirectTo && isSafeInternalRedirect(redirectTo, window.location.origin)) {
      window.location.assign(redirectTo);
      return;
    }
    window.location.assign("/");
  };

  const handleCredentialsSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setError(null);
    setIsSubmitting(true);

    const result = await login(emailOrUsername, password);

    setIsSubmitting(false);

    if (result.success) {
      navigateAfterSuccess(result);
      return;
    }
    if (result.requiresTwoFactor) {
      setPhase("twoFactor");
      setTotpCode("");
      setBackupCode("");
      setUseBackupCode(false);
      setCodeInputInvalid(false);
      return;
    }
    setError(result.error ?? "Login failed");
  };

  const verifyTotp = async (code: string) => {
    if (isSubmitting) {
      return;
    }
    setError(null);
    setCodeInputInvalid(false);

    const digits = normalizeTotpDigits(code);
    if (digits.length !== TOTP_LENGTH) {
      setError("Enter the 6-digit code from your authenticator app.");
      setCodeInputInvalid(true);
      return;
    }

    setIsSubmitting(true);
    const result = await login(emailOrUsername, password, { twoFactorToken: digits });
    setIsSubmitting(false);

    if (result.success) {
      navigateAfterSuccess(result);
      return;
    }
    if (result.requiresTwoFactor) {
      setError("Sign in again and enter your password, then the code from your app.");
      return;
    }
    setError(result.error ?? "Invalid code");
    setCodeInputInvalid(true);
    setTotpCode("");
    totpInputRef.current?.focus();
  };

  const verifyBackupCode = async () => {
    setError(null);
    setCodeInputInvalid(false);

    const trimmed = backupCode.trim();
    if (!trimmed) {
      setError("Enter a backup code.");
      setCodeInputInvalid(true);
      return;
    }
    setIsSubmitting(true);
    const result = await login(emailOrUsername, password, { backupCode: trimmed });
    setIsSubmitting(false);
    if (result.success) {
      navigateAfterSuccess(result);
      return;
    }
    if (result.requiresTwoFactor) {
      setError("Sign in again and enter your password, then the backup code.");
      return;
    }
    setError(result.error ?? "Verification failed");
    setCodeInputInvalid(true);
  };

  const handleTwoFactorSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (useBackupCode) {
      await verifyBackupCode();
      return;
    }
    await verifyTotp(totpCode);
  };

  const handleBackToCredentials = () => {
    setPhase("credentials");
    setTotpCode("");
    setBackupCode("");
    setUseBackupCode(false);
    setError(null);
    setCodeInputInvalid(false);
  };

  const handleToggleBackupCode = () => {
    setUseBackupCode((prev) => !prev);
    setError(null);
    setCodeInputInvalid(false);
  };

  const handleTotpChange = (value: string) => {
    setTotpCode(normalizeTotpDigits(value));
    if (codeInputInvalid) {
      setCodeInputInvalid(false);
    }
  };

  return (
    <>
      <div className="login-plate" aria-hidden />

      <div className="relative mx-auto grid min-h-screen w-full max-w-[400px] grid-rows-[33dvh_auto_minmax(0,1fr)]">
        <header className="flex flex-col items-center justify-end text-center">
          <PolybucketAnimatedMark priority className="mb-5 h-28 w-auto sm:h-32" />
          <p className="font-mono text-[11px] uppercase tracking-[0.2em] text-white/45">Polybucket</p>
          <h1 className="mt-2 text-[28px] font-semibold leading-tight tracking-tight text-white text-balance">
            Welcome back
          </h1>
          <p className="mt-1.5 text-sm text-white/60">
            {phase === "credentials"
              ? "Sign in to your model library."
              : "One more step to confirm it is you."}
          </p>
        </header>

        <div className="flex w-full justify-center pt-6">
          <Card
            variant="glass"
            className="w-full gap-0 border-white/15 py-0 shadow-[0_32px_64px_-32px_rgba(0,0,0,0.7)]"
          >
          {phase === "credentials" ? (
            <form
              key="credentials"
              onSubmit={handleCredentialsSubmit}
              className="space-y-5 p-5 sm:p-6 motion-safe:animate-in motion-safe:fade-in-0 motion-safe:duration-300"
            >
              <div className="space-y-2">
                <Label htmlFor="emailOrUsername" className="text-white/85">
                  Email or username
                </Label>
                <Input
                  id="emailOrUsername"
                  name="emailOrUsername"
                  type="text"
                  autoComplete="username"
                  autoCapitalize="none"
                  spellCheck={false}
                  placeholder="name@example.com"
                  value={emailOrUsername}
                  onChange={(e) => setEmailOrUsername(e.target.value)}
                  required
                  icon={<UserRound className="size-4 text-white/45" />}
                  className="h-10"
                />
              </div>

              <div className="space-y-2">
                <Label htmlFor="password" className="text-white/85">
                  Password
                </Label>
                <div className="relative">
                  <Input
                    id="password"
                    name="password"
                    type={showPassword ? "text" : "password"}
                    autoComplete="current-password"
                    value={password}
                    onChange={(e) => setPassword(e.target.value)}
                    required
                    icon={<LockKeyhole className="size-4 text-white/45" />}
                    className="h-10 pr-10"
                  />
                  <button
                    type="button"
                    tabIndex={-1}
                    aria-label={showPassword ? "Hide password" : "Show password"}
                    aria-pressed={showPassword}
                    onClick={() => setShowPassword((prev) => !prev)}
                    className="absolute right-1.5 top-1/2 z-10 flex size-7 -translate-y-1/2 items-center justify-center rounded-md text-white/55 transition-colors hover:bg-white/10 hover:text-white focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring/60"
                  >
                    {showPassword ? <EyeOff className="size-4" /> : <Eye className="size-4" />}
                  </button>
                </div>
              </div>

              {error && <FormError message={error} />}

              <Button
                type="submit"
                variant="default"
                size="lg"
                disabled={isSubmitting}
                className="w-full font-semibold"
              >
                {isSubmitting ? (
                  <>
                    <Loader2 className="animate-spin" aria-hidden />
                    Signing in…
                  </>
                ) : (
                  <>
                    Sign in
                    <ArrowRight aria-hidden />
                  </>
                )}
              </Button>
            </form>
          ) : (
            <form
              key="twoFactor"
              onSubmit={handleTwoFactorSubmit}
              className="space-y-6 p-5 sm:p-6 motion-safe:animate-in motion-safe:fade-in-0 motion-safe:slide-in-from-bottom-1 motion-safe:duration-300"
            >
              <div className="flex items-start gap-3">
                <span className="flex size-10 shrink-0 items-center justify-center rounded-lg border border-primary/30 bg-primary/10 text-primary">
                  {useBackupCode ? <KeyRound className="size-5" /> : <ShieldCheck className="size-5" />}
                </span>
                <div className="min-w-0">
                  <p className="font-mono text-[11px] uppercase tracking-[0.16em] text-white/45">
                    Step 2 of 2
                  </p>
                  <h2 className="mt-1 text-base font-semibold text-white">
                    {useBackupCode ? "Enter a backup code" : "Enter your authenticator code"}
                  </h2>
                  <p className="mt-1 text-sm text-white/60">
                    {useBackupCode ? (
                      "Use one of the backup codes you saved when you turned on two-step verification."
                    ) : (
                      <>
                        Open your authenticator app and enter the 6-digit code for{" "}
                        <span className="break-all text-white/85">{emailOrUsername}</span>.
                      </>
                    )}
                  </p>
                </div>
              </div>

              {useBackupCode ? (
                <div className="space-y-2">
                  <Label htmlFor="backupCode" className="text-white/85">
                    Backup code
                  </Label>
                  <Input
                    ref={backupInputRef}
                    id="backupCode"
                    name="backupCode"
                    type="text"
                    autoComplete="off"
                    autoCapitalize="characters"
                    spellCheck={false}
                    value={backupCode}
                    onChange={(e) => {
                      setBackupCode(e.target.value);
                      if (codeInputInvalid) {
                        setCodeInputInvalid(false);
                      }
                    }}
                    aria-invalid={codeInputInvalid}
                    icon={<KeyRound className="size-4 text-white/45" />}
                    className={cn(
                      "h-10 font-mono tracking-wider",
                      codeInputInvalid && "border-red-400/70!"
                    )}
                  />
                </div>
              ) : (
                <div className="space-y-2">
                  <Label htmlFor="totpCode" className="sr-only">
                    Authentication code
                  </Label>
                  <InputOTP
                    ref={totpInputRef}
                    id="totpCode"
                    name="totpCode"
                    maxLength={TOTP_LENGTH}
                    pattern={REGEXP_ONLY_DIGITS}
                    inputMode="numeric"
                    autoComplete="one-time-code"
                    value={totpCode}
                    onChange={handleTotpChange}
                    onComplete={(value: string) => void verifyTotp(value)}
                    pasteTransformer={normalizeTotpDigits}
                    aria-invalid={codeInputInvalid}
                    containerClassName="justify-center"
                  >
                    <InputOTPGroup>
                      {[0, 1, 2].map((index) => (
                        <InputOTPSlot key={index} index={index} invalid={codeInputInvalid} />
                      ))}
                    </InputOTPGroup>
                    <InputOTPSeparator />
                    <InputOTPGroup>
                      {[3, 4, 5].map((index) => (
                        <InputOTPSlot key={index} index={index} invalid={codeInputInvalid} />
                      ))}
                    </InputOTPGroup>
                  </InputOTP>
                  <p className="text-center text-xs text-white/45">
                    The code is checked when you enter the last digit.
                  </p>
                </div>
              )}

              {error && <FormError message={error} />}

              <div className="flex flex-col-reverse gap-2 sm:flex-row">
                <Button
                  type="button"
                  variant="ghost"
                  disabled={isSubmitting}
                  className="text-white/75 hover:bg-white/10 hover:text-white"
                  onClick={handleBackToCredentials}
                >
                  <ArrowLeft aria-hidden />
                  Back
                </Button>
                <Button
                  type="submit"
                  variant="default"
                  disabled={isSubmitting}
                  className="font-semibold sm:flex-1"
                >
                  {isSubmitting ? (
                    <>
                      <Loader2 className="animate-spin" aria-hidden />
                      Verifying…
                    </>
                  ) : (
                    "Verify"
                  )}
                </Button>
              </div>

              <div className="border-t border-white/10 pt-4 text-center">
                <button
                  type="button"
                  className="inline-flex items-center gap-1.5 rounded-sm text-sm text-primary underline-offset-4 hover:underline focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring/60"
                  onClick={handleToggleBackupCode}
                >
                  {useBackupCode ? (
                    <>
                      <Smartphone className="size-4" aria-hidden />
                      Use authenticator app instead
                    </>
                  ) : (
                    <>
                      <KeyRound className="size-4" aria-hidden />
                      Use a backup code instead
                    </>
                  )}
                </button>
              </div>
            </form>
          )}

          {phase === "credentials" && (
            <div className="flex items-center justify-center gap-x-3 border-t border-white/10 bg-white/[0.02] px-4 text-center text-[13px] leading-5 sm:gap-x-4 sm:px-6 sm:text-sm">
              <Link
                href="/forgot-password"
                className="inline-flex min-h-11 items-center rounded-sm text-white/55 underline-offset-4 transition-colors hover:text-primary hover:underline focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring/60"
              >
                Forgot password?
              </Link>
              {registrationOpen === true && (
                <p className="inline-flex min-h-11 items-center gap-1 text-white/60">
                  <span>No account?</span>
                  <Link
                    href="/register"
                    className="inline-flex min-h-11 items-center rounded-sm font-medium text-primary underline-offset-4 hover:underline focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring/60"
                  >
                    Create an account
                  </Link>
                </p>
              )}
            </div>
          )}
        </Card>
        </div>
      </div>
    </>
  );
}
