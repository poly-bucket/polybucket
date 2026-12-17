"use client";

import { useEffect, useMemo, useState } from "react";
import { Button } from "@/components/primitives/button";
import { Input } from "@/components/primitives/input";
import { ApiClientFactory } from "@/lib/api/clientFactory";
import {
  getModelConfigurationSettings,
  updateModelConfigurationSettings,
} from "@/lib/services/adminService";
import {
  getEmailSettings,
  updateEmailSettings,
  getEmailApiErrorMessage,
} from "@/lib/services/emailService";
import { toEmailForm } from "@/components/admin/email-settings-section";
import {
  accessOptions,
  applySurveyPatch,
  audienceOptions,
  deriveSettingRows,
  initialSurveyState,
  isSurveyReady,
  uploadOptions,
  visibleAccountOptions,
  type SurveyState,
} from "./surveyModel";
import { isEmailVerificationEligible } from "./surveyEmail";
import {
  buildModelConfigurationCommand,
  buildUpdateSiteSettingsCommand,
  deriveSiteFlags,
} from "./surveyApply";

interface SiteSetupLedgerStepProps {
  onComplete: (data: Record<string, unknown>) => void;
  onBack: () => void;
  defaultContactEmail: string;
}

const groups = ["Access", "Accounts", "Models", "Federation", "Passwords"] as const;

export default function SiteSetupLedgerStep({
  onComplete,
  onBack,
  defaultContactEmail,
}: SiteSetupLedgerStepProps) {
  const [state, setState] = useState(() => initialSurveyState(defaultContactEmail));
  const [emailPublicBaseUrl, setEmailPublicBaseUrl] = useState("");
  const [loadingEmail, setLoadingEmail] = useState(true);
  const [isSaving, setIsSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    let cancelled = false;
    (async () => {
      try {
        const settings = await getEmailSettings();
        if (cancelled) return;
        const eligible = isEmailVerificationEligible(settings);
        setEmailPublicBaseUrl(settings.publicBaseUrl ?? "");
        setState((prev) =>
          applySurveyPatch(prev, {
            emailVerificationEligible: eligible,
            accounts:
              prev.accounts === "verified" && !eligible ? null : prev.accounts,
          })
        );
      } catch {
        if (!cancelled) {
          setState((prev) => applySurveyPatch(prev, { emailVerificationEligible: false }));
        }
      } finally {
        if (!cancelled) setLoadingEmail(false);
      }
    })();
    return () => {
      cancelled = true;
    };
  }, []);

  const rows = useMemo(() => deriveSettingRows(state), [state]);
  const ready = isSurveyReady(state, rows);
  const shared = state.audience === "invited" || state.audience === "public";
  const accounts = visibleAccountOptions(state.emailVerificationEligible);
  const showFederationUrlNotice =
    state.federation === true && !emailPublicBaseUrl.trim();

  const onChange = (patch: Partial<SurveyState>) => {
    setState((prev) => applySurveyPatch(prev, patch));
    setError(null);
  };

  const handleSave = async () => {
    if (!ready) return;
    setIsSaving(true);
    setError(null);
    try {
      const flags = deriveSiteFlags(state);
      const emailSettings = await getEmailSettings();
      const form = toEmailForm(emailSettings);
      await updateEmailSettings({
        transport: form.transport,
        smtpHost: form.smtpHost,
        smtpPort: form.smtpPort,
        smtpSecurity: form.smtpSecurity,
        smtpUsername: form.smtpUsername,
        smtpPassword: form.smtpPassword || undefined,
        clearPassword: form.clearPassword,
        allowInvalidCertificates: form.allowInvalidCertificates,
        fromAddress: form.fromAddress,
        fromName: form.fromName,
        replyTo: form.replyTo || undefined,
        publicBaseUrl: form.publicBaseUrl,
        requireEmailVerification: flags.wantsEmailVerificationOnEmailSettings,
      });

      const modelResponse = await getModelConfigurationSettings();
      const existing = modelResponse?.settings;
      if (!existing) {
        setError("Model settings are unavailable.");
        return;
      }
      const modelCommand = buildModelConfigurationCommand(existing, state);
      const modelResult = await updateModelConfigurationSettings(modelCommand);
      if (!modelResult?.success) {
        setError(modelResult?.message ?? "Failed to save model settings");
        return;
      }

      const client = ApiClientFactory.getApiClient();
      const siteCommand = buildUpdateSiteSettingsCommand(state);
      const siteResult = await client.updateSiteSettings_UpdateSiteSettings(siteCommand);
      if (!siteResult?.success) {
        setError(siteResult?.message ?? "Failed to save site settings");
        return;
      }

      onComplete({
        siteName: state.siteName,
        contactEmail: state.contactEmail,
        audience: state.audience,
      });
    } catch (err: unknown) {
      setError(getEmailApiErrorMessage(err, "Failed to save setup defaults"));
    } finally {
      setIsSaving(false);
    }
  };

  return (
    <div className="flex min-h-[min(70vh,720px)] flex-col lg:min-h-[min(75vh,800px)]">
      <div className="grid min-h-0 flex-1 grid-cols-1 lg:grid-cols-[minmax(0,1fr)_22rem]">
        <div className="min-h-0 overflow-y-auto pr-0 lg:pr-4">
          <p className="text-sm text-white/50">Site setup</p>
          <h3 className="mt-2 text-xl font-semibold text-white">
            Answer on the left. The column on the right is what will be saved.
          </h3>

          <fieldset className="mt-6" disabled={loadingEmail}>
            <legend className="text-base font-medium text-white">
              Who is this site for?
            </legend>
            <RadioList
              name="audience"
              value={state.audience}
              options={audienceOptions}
              onChange={(audience) => onChange({ audience })}
            />
          </fieldset>

          {state.audience === "solo" && (
            <p className="mt-6 border-t border-white/10 pt-4 text-sm text-white/70">
              Sign-in rules, registration, and upload review do not apply. This site is only
              for you. New models stay private.
            </p>
          )}

          {shared && (
            <>
              <fieldset className="mt-6" disabled={loadingEmail}>
                <legend className="text-base font-medium text-white">
                  What can someone do before they sign in?
                </legend>
                <RadioList
                  name="access"
                  value={state.access}
                  options={accessOptions}
                  onChange={(access) => onChange({ access })}
                />
              </fieldset>
              <fieldset className="mt-6" disabled={loadingEmail}>
                <legend className="text-base font-medium text-white">
                  How does someone get an account?
                </legend>
                {!state.emailVerificationEligible && (
                  <p className="mt-2 text-sm text-white/50">
                    Email verification stays off until mail delivery is configured, a public
                    site URL is set, and a test email succeeds.
                  </p>
                )}
                <RadioList
                  name="accounts"
                  value={state.accounts}
                  options={accounts}
                  onChange={(accountsChoice) => onChange({ accounts: accountsChoice })}
                />
              </fieldset>
              <fieldset className="mt-6" disabled={loadingEmail}>
                <legend className="text-base font-medium text-white">
                  When someone uploads a model, what happens?
                </legend>
                <RadioList
                  name="uploads"
                  value={state.uploads}
                  options={uploadOptions}
                  onChange={(uploads) => onChange({ uploads })}
                />
              </fieldset>
            </>
          )}

          {state.audience && (
            <fieldset className="mt-6" disabled={loadingEmail}>
              <legend className="text-base font-medium text-white">
                Will this site exchange catalogs with other PolyBucket sites?
              </legend>
              <RadioList
                name="federation"
                value={state.federation === null ? null : state.federation ? "yes" : "no"}
                options={[
                  { value: "no", label: "No.", detail: "The catalog stays on this site." },
                  {
                    value: "yes",
                    label: "Yes. I will connect specific sites myself.",
                    detail: "Peers need a URL that can reach this site.",
                  },
                ]}
                onChange={(value) => onChange({ federation: value === "yes" })}
              />
              {showFederationUrlNotice && (
                <p className="mt-2 text-sm text-amber-200/90">
                  Peers cannot reach this site until a public site URL is set under Admin →
                  System (Email).
                </p>
              )}
            </fieldset>
          )}

          <div className="mt-6 grid gap-3 border-t border-white/10 pt-4">
            <label className="text-sm text-white/70" htmlFor="ledger-site-name">
              Site name
            </label>
            <Input
              id="ledger-site-name"
              value={state.siteName}
              onChange={(event) => onChange({ siteName: event.target.value })}
              className="border-white/20 bg-white/5 text-white"
            />
            <label className="text-sm text-white/70" htmlFor="ledger-contact-email">
              Contact email
            </label>
            <Input
              id="ledger-contact-email"
              type="email"
              value={state.contactEmail}
              onChange={(event) => onChange({ contactEmail: event.target.value })}
              className="border-white/20 bg-white/5 text-white"
            />
          </div>
        </div>

        <aside className="mt-6 min-h-0 overflow-y-auto border-t border-white/10 pt-6 lg:mt-0 lg:border-t-0 lg:border-l lg:pl-5 lg:pt-0">
          <p className="text-xs uppercase tracking-[0.16em] text-white/40">Would save</p>
          {groups.map((group) => {
            const items = rows.filter((item) => item.group === group);
            if (items.length === 0) return null;
            return (
              <section key={group} className="mt-4">
                <h4 className="text-sm text-white/50">{group}</h4>
                <ul className="mt-1">
                  {items.map((item) => (
                    <li key={item.key} className="border-b border-white/10 py-2">
                      <div className="flex items-baseline justify-between gap-3">
                        <span className="text-xs text-white/70">{item.key}</span>
                        <span
                          className={`text-xs ${item.pending ? "text-white/30" : "text-white"}`}
                        >
                          {item.value}
                        </span>
                      </div>
                      <p className="mt-0.5 text-[11px] text-white/40">{item.reason}</p>
                    </li>
                  ))}
                </ul>
              </section>
            );
          })}
        </aside>
      </div>

      {error && (
        <div className="mt-4 rounded-md border border-red-500/50 bg-red-500/10 px-3 py-2 text-sm text-red-300">
          {error}
        </div>
      )}

      <div className="mt-6 flex justify-between border-t border-white/10 pt-4">
        <Button
          type="button"
          variant="outline"
          onClick={onBack}
          className="border-white/20 text-white hover:bg-white/10"
        >
          Back
        </Button>
        <Button type="button" disabled={!ready || isSaving || loadingEmail} onClick={handleSave}>
          {isSaving ? (
            <>
              <div className="size-4 animate-spin rounded-full border-2 border-white/30 border-t-white" />
              Saving...
            </>
          ) : (
            "Use these defaults"
          )}
        </Button>
      </div>
    </div>
  );
}

function RadioList<T extends string>({
  name,
  value,
  options,
  onChange,
}: {
  name: string;
  value: T | null;
  options: { value: T; label: string; detail: string }[];
  onChange: (value: T) => void;
}) {
  return (
    <div className="mt-2" role="radiogroup" aria-label={name}>
      {options.map((option) => (
        <label
          key={option.value}
          className="flex cursor-pointer gap-3 border-b border-white/10 py-2.5"
        >
          <input
            type="radio"
            name={name}
            className="mt-1"
            checked={value === option.value}
            onChange={() => onChange(option.value)}
          />
          <span>
            <span className="block text-sm text-white">{option.label}</span>
            <span className="block text-xs text-white/45">{option.detail}</span>
          </span>
        </label>
      ))}
    </div>
  );
}