import { NavigationBar } from "@/components/layout/navigation-bar";
import { EmailVerificationBanner } from "@/components/auth/email-verification-banner";
import { ImpersonationBanner } from "@/components/auth/impersonation-banner";
import { UserSettingsProvider } from "@/contexts/UserSettingsContext";
import { UserPreferencesApplier } from "@/components/theme/user-preferences-applier";
import { SiteThemedShell } from "@/components/theme/site-themed-shell";

export default function MainLayout({
  children,
}: {
  children: React.ReactNode;
}) {
  return (
    <UserSettingsProvider>
      <UserPreferencesApplier />
      <SiteThemedShell>
        <NavigationBar />
        <main className="app-header-offset">
          <ImpersonationBanner />
          <EmailVerificationBanner />
          {children}
        </main>
      </SiteThemedShell>
    </UserSettingsProvider>
  );
}
