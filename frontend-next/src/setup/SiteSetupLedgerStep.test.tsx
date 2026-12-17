import { describe, it, expect, vi, beforeEach } from "vitest";
import userEvent from "@testing-library/user-event";
import { fireEvent, render, screen, waitFor } from "@/test/test-utils";
import {
  PrivacySettings,
  type UpdateModelConfigurationSettingsCommand,
  type UpdateSiteSettingsCommand,
} from "@/lib/api/client";
import {
  defaultNonSecuritySiteSettings,
  defaultSecuritySiteSettings,
} from "./setupSiteDefaults";
import SiteSetupLedgerStep from "./SiteSetupLedgerStep";

const mockGetEmail = vi.fn();
const mockUpdateEmail = vi.fn();
const mockGetModel = vi.fn();
const mockUpdateModel = vi.fn();
const mockUpdateSite = vi.fn();

vi.mock("@/lib/services/emailService", () => ({
  getEmailSettings: () => mockGetEmail(),
  updateEmailSettings: (...args: unknown[]) => mockUpdateEmail(...args),
  getEmailApiErrorMessage: (_e: unknown, fallback: string) => fallback,
}));

vi.mock("@/lib/services/adminService", () => ({
  getModelConfigurationSettings: () => mockGetModel(),
  updateModelConfigurationSettings: (...args: unknown[]) => mockUpdateModel(...args),
}));

vi.mock("@/lib/api/clientFactory", () => ({
  ApiClientFactory: {
    getApiClient: () => ({
      updateSiteSettings_UpdateSiteSettings: (...args: unknown[]) => mockUpdateSite(...args),
    }),
  },
}));

const storedModelSettings = {
  allowAnonUploads: true,
  allowAnonDownloads: true,
  enableModelComments: false,
  commentsDisabledMode: "Hidden",
  enableModelLikes: false,
  enableModelCollections: false,
  requireUploadModeration: true,
  requireModeratorApproval: true,
  autoApproveVerifiedUsers: true,
  limitTotalModels: 1000,
  enableModelDownloads: false,
  collectionsDisabledMode: "Hidden",
  maxModelsPerUser: 25,
};

const verifiedEmailSettings = {
  enabled: true,
  transport: "Log" as const,
  smtpHost: "",
  smtpPort: 587,
  smtpSecurity: "Auto" as const,
  smtpUsername: "",
  hasPassword: false,
  allowInvalidCertificates: false,
  fromAddress: "noreply@example.com",
  fromName: "PolyBucket",
  replyTo: "",
  publicBaseUrl: "https://models.example.com",
  requireEmailVerification: false,
  isConfigured: true,
  lastSuccessfulTestAt: new Date().toISOString(),
  validationErrors: [] as string[],
  sources: {},
  managedByEnvironment: [] as string[],
};

const audienceOnlyMe = /Only me/i;
const audienceInvited = /People I invite/i;
const audiencePublic = /Anyone on the internet/i;
const accessSignIn = /Nothing\. They sign in first/i;
const accessBrowse = /They can browse\. They sign in to download/i;
const accessOpen = /They can browse and download with no account/i;
const accountsCreated = /I create every account/i;
const accountsRegister = /People register themselves/i;
const accountsVerified = /People register, and they must verify email first/i;
const uploadsImmediate = /It appears immediately/i;
const uploadsReview = /I approve it before anyone else can see it/i;
const federationNo = /No\. The catalog stays on this site/i;
const federationYes = /Yes\. I will connect specific sites myself/i;

type Answers = {
  audience: RegExp;
  access?: RegExp;
  accounts?: RegExp;
  uploads?: RegExp;
  federation: RegExp;
  siteName?: string;
  contactEmail?: string;
};

function ledgerValue(key: string): string {
  const label = screen.getByText(key);
  const value = label.nextElementSibling;
  if (!value) {
    throw new Error(`Missing ledger value for ${key}`);
  }
  return value.textContent ?? "";
}

function expectLedgerMatchesUpdate(
  site: UpdateSiteSettingsCommand,
  model: UpdateModelConfigurationSettingsCommand
) {
  const siteFlags: [string, boolean | undefined][] = [
    ["AllowPublicBrowsing", site.allowPublicBrowsing],
    ["RequireLoginForUpload", site.requireLoginForUpload],
    ["AllowUserRegistration", site.allowUserRegistration],
    ["RequireEmailVerification", site.requireEmailVerification],
    ["RequireModeration", site.requireModeration],
    ["AutoApproveModels", site.autoApproveModels],
    ["EnableFederation", site.enableFederation],
    ["RequireStrongPasswords", site.requireStrongPasswords],
  ];
  for (const [key, value] of siteFlags) {
    expect(ledgerValue(key)).toBe(String(value));
  }
  expect(ledgerValue("DefaultModelPrivacy")).toBe(String(site.defaultModelPrivacy));
  expect(ledgerValue("PasswordMinLength")).toBe(String(site.passwordMinLength));
  expect(ledgerValue("MaxFailedLoginAttempts")).toBe(String(site.maxFailedLoginAttempts));
  expect(ledgerValue("LockoutDurationMinutes")).toBe(String(site.lockoutDurationMinutes));
  if (site.enableFederation) {
    expect(ledgerValue("InstanceName")).toBe(site.instanceName);
    expect(ledgerValue("AdminContact")).toBe(site.adminContact);
  } else {
    expect(ledgerValue("InstanceName")).toBe("not used");
    expect(ledgerValue("AdminContact")).toBe("not used");
    expect(site.instanceName).toBe("");
    expect(site.adminContact).toBeUndefined();
  }

  const modelFlags: [string, boolean | undefined][] = [
    ["AllowAnonDownloads", model.allowAnonDownloads],
    ["AllowAnonUploads", model.allowAnonUploads],
    ["RequireUploadModeration", model.requireUploadModeration],
    ["RequireModeratorApproval", model.requireModeratorApproval],
    ["AutoApproveVerifiedUsers", model.autoApproveVerifiedUsers],
    ["EnableModelComments", model.enableModelComments],
    ["EnableModelLikes", model.enableModelLikes],
    ["EnableModelCollections", model.enableModelCollections],
  ];
  for (const [key, value] of modelFlags) {
    expect(ledgerValue(key)).toBe(String(value));
  }
}

function expectCompleteSiteWrite(site: UpdateSiteSettingsCommand) {
  expect(site).toMatchObject({
    siteDescription: defaultNonSecuritySiteSettings.siteDescription,
    disableEmailSettings: defaultNonSecuritySiteSettings.disableEmailSettings,
    maxFileSizeBytes: defaultNonSecuritySiteSettings.maxFileSizeBytes,
    allowedFileTypes: defaultNonSecuritySiteSettings.allowedFileTypes,
    maxFilesPerUpload: defaultNonSecuritySiteSettings.maxFilesPerUpload,
    enableFileCompression: defaultNonSecuritySiteSettings.enableFileCompression,
    autoGeneratePreviews: defaultNonSecuritySiteSettings.autoGeneratePreviews,
    defaultUserRole: defaultNonSecuritySiteSettings.defaultUserRole,
    allowCustomRoles: defaultNonSecuritySiteSettings.allowCustomRoles,
    defaultTheme: defaultNonSecuritySiteSettings.defaultTheme,
    defaultLanguage: defaultNonSecuritySiteSettings.defaultLanguage,
    showAdvancedOptions: false,
    requireLoginForUpload: true,
    instanceDescription: "",
    maxFailedLoginAttempts: defaultSecuritySiteSettings.maxFailedLoginAttempts,
    lockoutDurationMinutes: defaultSecuritySiteSettings.lockoutDurationMinutes,
    requireStrongPasswords: defaultSecuritySiteSettings.requireStrongPasswords,
    passwordMinLength: defaultSecuritySiteSettings.passwordMinLength,
  });
}

function expectStoredModelFieldsKept(model: UpdateModelConfigurationSettingsCommand) {
  expect(model.limitTotalModels).toBe(storedModelSettings.limitTotalModels);
  expect(model.enableModelDownloads).toBe(storedModelSettings.enableModelDownloads);
  expect(model.collectionsDisabledMode).toBe(storedModelSettings.collectionsDisabledMode);
  expect(model.maxModelsPerUser).toBe(storedModelSettings.maxModelsPerUser);
}

async function answerSurvey(user: ReturnType<typeof userEvent.setup>, answers: Answers) {
  await waitFor(() =>
    expect(screen.getByRole("radio", { name: answers.audience })).toBeEnabled()
  );
  await user.click(screen.getByRole("radio", { name: answers.audience }));
  if (answers.access) {
    await user.click(await screen.findByRole("radio", { name: answers.access }));
  }
  if (answers.accounts) {
    await user.click(await screen.findByRole("radio", { name: answers.accounts }));
  }
  if (answers.uploads) {
    await user.click(await screen.findByRole("radio", { name: answers.uploads }));
  }
  await user.click(await screen.findByRole("radio", { name: answers.federation }));
  if (answers.siteName !== undefined) {
    fireEvent.change(screen.getByLabelText("Site name"), {
      target: { value: answers.siteName },
    });
  }
  if (answers.contactEmail !== undefined) {
    fireEvent.change(screen.getByLabelText("Contact email"), {
      target: { value: answers.contactEmail },
    });
  }
  const save = screen.getByRole("button", { name: "Use these defaults" });
  await waitFor(() => expect(save).toBeEnabled());
}

async function saveSurvey(requireEmailVerification: boolean) {
  const user = userEvent.setup();
  await user.click(screen.getByRole("button", { name: "Use these defaults" }));
  await waitFor(() => expect(mockUpdateSite).toHaveBeenCalledTimes(1));
  expect(mockUpdateEmail).toHaveBeenCalledTimes(1);
  expect(mockUpdateEmail).toHaveBeenCalledWith(
    expect.objectContaining({ requireEmailVerification })
  );
  expect(mockUpdateModel).toHaveBeenCalledTimes(1);
  expect(mockUpdateEmail.mock.invocationCallOrder[0]).toBeLessThan(
    mockUpdateModel.mock.invocationCallOrder[0]
  );
  expect(mockUpdateModel.mock.invocationCallOrder[0]).toBeLessThan(
    mockUpdateSite.mock.invocationCallOrder[0]
  );
  return {
    site: mockUpdateSite.mock.calls[0][0] as UpdateSiteSettingsCommand,
    model: mockUpdateModel.mock.calls[0][0] as UpdateModelConfigurationSettingsCommand,
  };
}

describe("SiteSetupLedgerStep", () => {
  beforeEach(() => {
    mockGetEmail.mockReset().mockResolvedValue({
      enabled: false,
      publicBaseUrl: "",
      lastSuccessfulTestAt: null,
    });
    mockUpdateEmail.mockReset().mockResolvedValue(verifiedEmailSettings);
    mockGetModel.mockReset().mockResolvedValue({ settings: storedModelSettings });
    mockUpdateModel.mockReset().mockResolvedValue({ success: true });
    mockUpdateSite.mockReset().mockResolvedValue({ success: true });
  });

  it("keeps save disabled until shared questions are answered", async () => {
    // Arrange
    const onComplete = vi.fn();
    render(
      <SiteSetupLedgerStep
        onComplete={onComplete}
        onBack={vi.fn()}
        defaultContactEmail="admin@example.com"
      />
    );

    // Act
    const save = await screen.findByRole("button", { name: "Use these defaults" });

    // Assert
    expect(save).toBeDisabled();
    expect(mockUpdateSite).not.toHaveBeenCalled();
    expect(mockUpdateModel).not.toHaveBeenCalled();
    expect(onComplete).not.toHaveBeenCalled();
  });

  it("does not send an update when People I invite is the only answer", async () => {
    // Arrange
    const user = userEvent.setup();
    const onComplete = vi.fn();
    render(
      <SiteSetupLedgerStep
        onComplete={onComplete}
        onBack={vi.fn()}
        defaultContactEmail="admin@example.com"
      />
    );
    await waitFor(() =>
      expect(screen.getByRole("radio", { name: audienceInvited })).toBeEnabled()
    );

    // Act
    await user.click(screen.getByRole("radio", { name: audienceInvited }));

    // Assert
    expect(screen.getByRole("button", { name: "Use these defaults" })).toBeDisabled();
    expect(ledgerValue("AllowPublicBrowsing")).toBe("—");
    expect(ledgerValue("AllowAnonDownloads")).toBe("—");
    expect(ledgerValue("AllowAnonUploads")).toBe("false");
    expect(ledgerValue("RequireLoginForUpload")).toBe("true");
    expect(ledgerValue("AllowUserRegistration")).toBe("—");
    expect(ledgerValue("RequireEmailVerification")).toBe("—");
    expect(ledgerValue("DefaultModelPrivacy")).toBe("Public");
    expect(ledgerValue("RequireModeration")).toBe("—");
    expect(ledgerValue("EnableModelComments")).toBe("true");
    expect(ledgerValue("EnableModelLikes")).toBe("true");
    expect(ledgerValue("EnableModelCollections")).toBe("true");
    expect(ledgerValue("EnableFederation")).toBe("—");
    expect(mockUpdateSite).not.toHaveBeenCalled();
    expect(mockUpdateModel).not.toHaveBeenCalled();
    expect(mockUpdateEmail).not.toHaveBeenCalled();
    expect(onComplete).not.toHaveBeenCalled();
  });

  it("does not send solo settings until federation is answered", async () => {
    // Arrange
    const user = userEvent.setup();
    render(
      <SiteSetupLedgerStep
        onComplete={vi.fn()}
        onBack={vi.fn()}
        defaultContactEmail="admin@example.com"
      />
    );
    await waitFor(() =>
      expect(screen.getByRole("radio", { name: audienceOnlyMe })).toBeEnabled()
    );

    // Act
    await user.click(screen.getByRole("radio", { name: audienceOnlyMe }));

    // Assert
    expect(screen.getByRole("button", { name: "Use these defaults" })).toBeDisabled();
    expect(ledgerValue("AllowPublicBrowsing")).toBe("false");
    expect(ledgerValue("DefaultModelPrivacy")).toBe("Private");
    expect(ledgerValue("EnableModelComments")).toBe("false");
    expect(ledgerValue("EnableFederation")).toBe("—");
    expect(mockUpdateSite).not.toHaveBeenCalled();
    expect(mockUpdateModel).not.toHaveBeenCalled();
  });

  it("sends the private solo settings on the site and model updates", async () => {
    // Arrange
    const user = userEvent.setup();
    const onComplete = vi.fn();
    render(
      <SiteSetupLedgerStep
        onComplete={onComplete}
        onBack={vi.fn()}
        defaultContactEmail="admin@example.com"
      />
    );

    // Act
    await answerSurvey(user, {
      audience: audienceOnlyMe,
      federation: federationNo,
    });
    const { site, model } = await saveSurvey(false);

    // Assert
    expect(site).toMatchObject({
      siteName: "PolyBucket",
      contactEmail: "admin@example.com",
      allowPublicBrowsing: false,
      allowUserRegistration: false,
      requireEmailVerification: false,
      defaultModelPrivacy: PrivacySettings.Private,
      autoApproveModels: true,
      requireModeration: false,
      enableFederation: false,
    });
    expect(model).toMatchObject({
      allowAnonUploads: false,
      allowAnonDownloads: false,
      enableModelComments: false,
      commentsDisabledMode: "Hidden",
      enableModelLikes: false,
      enableModelCollections: true,
      requireUploadModeration: false,
      requireModeratorApproval: false,
      autoApproveVerifiedUsers: false,
    });
    expectCompleteSiteWrite(site);
    expectStoredModelFieldsKept(model);
    expectLedgerMatchesUpdate(site, model);
    expect(onComplete).toHaveBeenCalledWith({
      siteName: "PolyBucket",
      contactEmail: "admin@example.com",
      audience: "solo",
    });
  });

  it("sends federation identity with the private solo settings", async () => {
    // Arrange
    const user = userEvent.setup();
    const onComplete = vi.fn();
    render(
      <SiteSetupLedgerStep
        onComplete={onComplete}
        onBack={vi.fn()}
        defaultContactEmail="admin@example.com"
      />
    );

    // Act
    await answerSurvey(user, {
      audience: audienceOnlyMe,
      federation: federationYes,
      siteName: "  Solo Library  ",
    });
    const { site, model } = await saveSurvey(false);

    // Assert
    expect(site).toMatchObject({
      siteName: "Solo Library",
      contactEmail: "admin@example.com",
      allowPublicBrowsing: false,
      defaultModelPrivacy: PrivacySettings.Private,
      enableFederation: true,
      instanceName: "Solo Library",
      adminContact: "admin@example.com",
    });
    expect(model.enableModelComments).toBe(false);
    expect(model.allowAnonDownloads).toBe(false);
    expectLedgerMatchesUpdate(site, model);
    expect(onComplete).toHaveBeenCalledWith({
      siteName: "  Solo Library  ",
      contactEmail: "admin@example.com",
      audience: "solo",
    });
  });

  it("sends a closed invited site when visitors must sign in and the owner creates accounts", async () => {
    // Arrange
    const user = userEvent.setup();
    const onComplete = vi.fn();
    render(
      <SiteSetupLedgerStep
        onComplete={onComplete}
        onBack={vi.fn()}
        defaultContactEmail="admin@example.com"
      />
    );

    // Act
    await answerSurvey(user, {
      audience: audienceInvited,
      access: accessSignIn,
      accounts: accountsCreated,
      uploads: uploadsImmediate,
      federation: federationNo,
    });
    const { site, model } = await saveSurvey(false);

    // Assert
    expect(site).toMatchObject({
      allowPublicBrowsing: false,
      allowUserRegistration: false,
      requireEmailVerification: false,
      defaultModelPrivacy: PrivacySettings.Public,
      autoApproveModels: true,
      requireModeration: false,
      enableFederation: false,
    });
    expect(model).toMatchObject({
      allowAnonUploads: false,
      allowAnonDownloads: false,
      enableModelComments: true,
      commentsDisabledMode: "ReadOnly",
      enableModelLikes: true,
      enableModelCollections: true,
      requireUploadModeration: false,
      requireModeratorApproval: false,
      autoApproveVerifiedUsers: false,
    });
    expectCompleteSiteWrite(site);
    expectStoredModelFieldsKept(model);
    expectLedgerMatchesUpdate(site, model);
    expect(onComplete).toHaveBeenCalledWith({
      siteName: "PolyBucket",
      contactEmail: "admin@example.com",
      audience: "invited",
    });
  });

  it("sends browse, registration, review, and federation for an invited site", async () => {
    // Arrange
    const user = userEvent.setup();
    const onComplete = vi.fn();
    render(
      <SiteSetupLedgerStep
        onComplete={onComplete}
        onBack={vi.fn()}
        defaultContactEmail="admin@example.com"
      />
    );

    // Act
    await answerSurvey(user, {
      audience: audienceInvited,
      access: accessBrowse,
      accounts: accountsRegister,
      uploads: uploadsReview,
      federation: federationYes,
      siteName: "  Lab Bench  ",
      contactEmail: "owner@lab.test",
    });
    const { site, model } = await saveSurvey(false);

    // Assert
    expect(site).toMatchObject({
      siteName: "Lab Bench",
      contactEmail: "owner@lab.test",
      allowPublicBrowsing: true,
      allowUserRegistration: true,
      requireEmailVerification: false,
      defaultModelPrivacy: PrivacySettings.Public,
      autoApproveModels: false,
      requireModeration: true,
      enableFederation: true,
      instanceName: "Lab Bench",
      adminContact: "owner@lab.test",
    });
    expect(model).toMatchObject({
      allowAnonDownloads: false,
      allowAnonUploads: false,
      requireUploadModeration: true,
      requireModeratorApproval: true,
      autoApproveVerifiedUsers: false,
      enableModelComments: true,
      enableModelLikes: true,
      enableModelCollections: true,
    });
    expectCompleteSiteWrite(site);
    expectStoredModelFieldsKept(model);
    expectLedgerMatchesUpdate(site, model);
    expect(onComplete).toHaveBeenCalledWith({
      siteName: "  Lab Bench  ",
      contactEmail: "owner@lab.test",
      audience: "invited",
    });
  });

  it("sends anonymous downloads for a public site that lets people register", async () => {
    // Arrange
    const user = userEvent.setup();
    const onComplete = vi.fn();
    render(
      <SiteSetupLedgerStep
        onComplete={onComplete}
        onBack={vi.fn()}
        defaultContactEmail="admin@example.com"
      />
    );

    // Act
    await answerSurvey(user, {
      audience: audiencePublic,
      access: accessOpen,
      accounts: accountsRegister,
      uploads: uploadsImmediate,
      federation: federationNo,
    });
    const { site, model } = await saveSurvey(false);

    // Assert
    expect(site).toMatchObject({
      allowPublicBrowsing: true,
      allowUserRegistration: true,
      requireEmailVerification: false,
      defaultModelPrivacy: PrivacySettings.Public,
      requireModeration: false,
      autoApproveModels: true,
      enableFederation: false,
    });
    expect(model).toMatchObject({
      allowAnonDownloads: true,
      allowAnonUploads: false,
      requireUploadModeration: false,
      requireModeratorApproval: false,
      enableModelComments: true,
      enableModelLikes: true,
      enableModelCollections: true,
    });
    expectLedgerMatchesUpdate(site, model);
    expect(onComplete).toHaveBeenCalledWith({
      siteName: "PolyBucket",
      contactEmail: "admin@example.com",
      audience: "public",
    });
  });

  it("sends email verification and moderation when public registration requires a verified email", async () => {
    // Arrange
    mockGetEmail.mockResolvedValue(verifiedEmailSettings);
    const user = userEvent.setup();
    const onComplete = vi.fn();
    render(
      <SiteSetupLedgerStep
        onComplete={onComplete}
        onBack={vi.fn()}
        defaultContactEmail="admin@example.com"
      />
    );

    // Act
    await answerSurvey(user, {
      audience: audiencePublic,
      access: accessBrowse,
      accounts: accountsVerified,
      uploads: uploadsReview,
      federation: federationYes,
    });
    const { site, model } = await saveSurvey(true);

    // Assert
    expect(mockUpdateEmail).toHaveBeenCalledTimes(1);
    expect(mockUpdateEmail).toHaveBeenCalledWith(
      expect.objectContaining({
        transport: "Log",
        fromAddress: "noreply@example.com",
        fromName: "PolyBucket",
        publicBaseUrl: "https://models.example.com",
        requireEmailVerification: true,
      })
    );
    expect(mockUpdateEmail.mock.invocationCallOrder[0]).toBeLessThan(
      mockUpdateModel.mock.invocationCallOrder[0]
    );
    expect(site).toMatchObject({
      siteName: "PolyBucket",
      contactEmail: "admin@example.com",
      allowPublicBrowsing: true,
      allowUserRegistration: true,
      requireEmailVerification: true,
      defaultModelPrivacy: PrivacySettings.Public,
      requireModeration: true,
      autoApproveModels: false,
      enableFederation: true,
      instanceName: "PolyBucket",
      adminContact: "admin@example.com",
    });
    expect(model).toMatchObject({
      allowAnonDownloads: false,
      allowAnonUploads: false,
      requireUploadModeration: true,
      requireModeratorApproval: true,
      autoApproveVerifiedUsers: false,
      enableModelComments: true,
      commentsDisabledMode: "ReadOnly",
    });
    expectLedgerMatchesUpdate(site, model);
    expect(onComplete).toHaveBeenCalledWith({
      siteName: "PolyBucket",
      contactEmail: "admin@example.com",
      audience: "public",
    });
  });
});
