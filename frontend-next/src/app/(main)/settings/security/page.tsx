"use client";

import { useState } from "react";
import { useForm, useWatch } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import { z } from "zod";
import { Check, Circle, Eye, EyeOff, KeyRound, ShieldCheck } from "lucide-react";
import { toast } from "sonner";
import { changePassword } from "@/lib/services/changePasswordService";
import { Button } from "@/components/primitives/button";
import { Input } from "@/components/primitives/input";
import { TwoFactorAuth } from "@/components/settings/two-factor-auth";
import { ActiveSessionsSection } from "@/components/settings/active-sessions-section";
import {
  AdminField,
  AdminPageHeader,
  AdminSection,
  AdminSectionFooter,
  AdminTabs,
  AdminTabsContent,
  AdminTabsList,
  AdminTabsTrigger,
} from "@/components/admin/kit";
import { useTabParam } from "@/lib/hooks/use-tab-param";
import { cn } from "@/lib/utils";

const TABS = ["password", "two-factor", "sessions"] as const;

const passwordSchema = z
  .object({
    currentPassword: z.string().min(1, "Current password is required"),
    newPassword: z.string().min(8, "Password must be at least 8 characters"),
    confirmPassword: z.string().min(1, "Please confirm your new password"),
  })
  .refine((data) => data.newPassword === data.confirmPassword, {
    message: "Passwords do not match",
    path: ["confirmPassword"],
  });

type PasswordFormData = z.infer<typeof passwordSchema>;
type PasswordField = keyof PasswordFormData;

const STRENGTH_RULES: { label: string; test: (value: string) => boolean }[] = [
  { label: "At least 8 characters", test: (v) => v.length >= 8 },
  { label: "Uppercase and lowercase letters", test: (v) => /[a-z]/.test(v) && /[A-Z]/.test(v) },
  { label: "At least one number", test: (v) => /\d/.test(v) },
  { label: "At least one symbol", test: (v) => /[^A-Za-z0-9]/.test(v) },
];

export default function SecuritySettingsPage() {
  const [activeTab, setActiveTab] = useTabParam("password", TABS);
  const [showPasswords, setShowPasswords] = useState<Record<PasswordField, boolean>>({
    currentPassword: false,
    newPassword: false,
    confirmPassword: false,
  });

  const {
    register,
    handleSubmit,
    reset,
    control,
    formState: { errors, isSubmitting },
  } = useForm<PasswordFormData>({
    resolver: zodResolver(passwordSchema),
    defaultValues: { currentPassword: "", newPassword: "", confirmPassword: "" },
  });

  const newPassword = useWatch({ control, name: "newPassword" }) ?? "";

  const onSubmit = async (data: PasswordFormData) => {
    const result = await changePassword(
      data.currentPassword,
      data.newPassword,
      data.confirmPassword
    );
    if (result.success) {
      reset();
      toast.success("Password changed");
    } else {
      toast.error(result.message ?? "Could not change your password. Try again.");
    }
  };

  const toggleVisibility = (field: PasswordField) => {
    setShowPasswords((prev) => ({ ...prev, [field]: !prev[field] }));
  };

  const passwordInput = (
    field: PasswordField,
    label: string,
    placeholder: string,
    autoComplete: string
  ) => (
    <div className="relative">
      <Input
        {...register(field)}
        variant="glass"
        type={showPasswords[field] ? "text" : "password"}
        aria-label={label}
        aria-invalid={!!errors[field]}
        placeholder={placeholder}
        autoComplete={autoComplete}
        error={!!errors[field]}
        className="pr-10 text-white"
      />
      <button
        type="button"
        onClick={() => toggleVisibility(field)}
        aria-label={showPasswords[field] ? `Hide ${label.toLowerCase()}` : `Show ${label.toLowerCase()}`}
        aria-pressed={showPasswords[field]}
        className="absolute right-2 top-1/2 z-10 flex size-7 -translate-y-1/2 items-center justify-center rounded text-white/50 transition-colors hover:text-white"
      >
        {showPasswords[field] ? <EyeOff className="size-4" /> : <Eye className="size-4" />}
      </button>
    </div>
  );

  return (
    <div className="min-w-0">
      <AdminPageHeader
        eyebrow="Settings / Security"
        title="Security"
        description="Change your password, turn on two-factor authentication, and see where you are signed in."
      />

      <AdminTabs value={activeTab} onValueChange={setActiveTab}>
        <AdminTabsList aria-label="Security sections">
          <AdminTabsTrigger value="password">Password</AdminTabsTrigger>
          <AdminTabsTrigger value="two-factor">Two-factor</AdminTabsTrigger>
          <AdminTabsTrigger value="sessions">Sessions</AdminTabsTrigger>
        </AdminTabsList>

        <AdminTabsContent value="password">
          <form onSubmit={handleSubmit(onSubmit)} noValidate>
            <AdminSection
              icon={KeyRound}
              title="Change password"
              description="Use a password that you do not use for other accounts. A password manager makes this easy."
            >
              <AdminField
                label="Current password"
                description="Confirms that it is you."
                error={errors.currentPassword?.message}
              >
                {passwordInput("currentPassword", "Current password", "Enter current password", "current-password")}
              </AdminField>
              <AdminField
                label="New password"
                description="Longer passwords with a mix of characters are harder to guess."
                error={errors.newPassword?.message}
              >
                <div>
                  {passwordInput("newPassword", "New password", "Enter new password", "new-password")}
                  <ul className="mt-2.5 grid gap-1 text-xs sm:grid-cols-2" aria-label="Password strength">
                    {STRENGTH_RULES.map((rule) => {
                      const passed = rule.test(newPassword);
                      const Icon = passed ? Check : Circle;
                      return (
                        <li
                          key={rule.label}
                          className={cn(
                            "flex items-center gap-1.5 transition-colors",
                            passed ? "text-emerald-300" : "text-white/45"
                          )}
                        >
                          <Icon className={cn("shrink-0", passed ? "size-3.5" : "mx-0.5 size-2.5")} aria-hidden />
                          {rule.label}
                          <span className="sr-only">{passed ? "(done)" : "(not yet)"}</span>
                        </li>
                      );
                    })}
                  </ul>
                </div>
              </AdminField>
              <AdminField
                label="Confirm new password"
                description="Type the new password again."
                error={errors.confirmPassword?.message}
              >
                {passwordInput("confirmPassword", "Confirm new password", "Confirm new password", "new-password")}
              </AdminField>

              <AdminSectionFooter>
                <Button type="submit" variant="default" size="sm" disabled={isSubmitting}>
                  {isSubmitting ? "Changing..." : "Change password"}
                </Button>
              </AdminSectionFooter>
            </AdminSection>
          </form>
        </AdminTabsContent>

        <AdminTabsContent value="two-factor">
          <AdminSection
            icon={ShieldCheck}
            title="Two-factor authentication"
            description="Ask for a 6-digit code from your authenticator app each time you sign in."
          >
            <div className="pt-4">
              <TwoFactorAuth />
            </div>
          </AdminSection>
        </AdminTabsContent>

        <AdminTabsContent value="sessions">
          <ActiveSessionsSection />
        </AdminTabsContent>
      </AdminTabs>
    </div>
  );
}
