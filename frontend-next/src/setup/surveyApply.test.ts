import { describe, expect, it } from "vitest";
import {
  PrivacySettings,
  type ModelConfigurationSettingsData,
} from "@/lib/api/client";
import {
  defaultNonSecuritySiteSettings,
  defaultSecuritySiteSettings,
} from "./setupSiteDefaults";
import {
  buildModelConfigurationCommand,
  buildUpdateSiteSettingsCommand,
  deriveSiteFlags,
} from "./surveyApply";
import type { Access, Accounts, SurveyState, Uploads } from "./surveyModel";

function baseState(overrides: Partial<SurveyState>): SurveyState {
  return {
    audience: "public",
    access: "browse",
    accounts: "register",
    uploads: "review",
    federation: false,
    siteName: "Bench",
    contactEmail: "admin@example.com",
    emailVerificationEligible: false,
    ...overrides,
  };
}

function storedModelSettings(): ModelConfigurationSettingsData {
  return {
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
  } as ModelConfigurationSettingsData;
}

type SharedSelection = {
  access: Access;
  accounts: Accounts;
  uploads: Uploads;
  allowPublicBrowsing: boolean;
  allowAnonDownloads: boolean;
  allowUserRegistration: boolean;
  requireEmailVerification: boolean;
  requireModeration: boolean;
  autoApproveModels: boolean;
  requireUploadModeration: boolean;
  requireModeratorApproval: boolean;
};

function sharedSelections(): SharedSelection[] {
  const accesses: Pick<
    SharedSelection,
    "access" | "allowPublicBrowsing" | "allowAnonDownloads"
  >[] = [
    { access: "signin", allowPublicBrowsing: false, allowAnonDownloads: false },
    { access: "browse", allowPublicBrowsing: true, allowAnonDownloads: false },
    { access: "open", allowPublicBrowsing: true, allowAnonDownloads: true },
  ];
  const accounts: Pick<
    SharedSelection,
    "accounts" | "allowUserRegistration" | "requireEmailVerification"
  >[] = [
    { accounts: "created", allowUserRegistration: false, requireEmailVerification: false },
    { accounts: "register", allowUserRegistration: true, requireEmailVerification: false },
    { accounts: "verified", allowUserRegistration: true, requireEmailVerification: true },
  ];
  const uploads: Pick<
    SharedSelection,
    | "uploads"
    | "requireModeration"
    | "autoApproveModels"
    | "requireUploadModeration"
    | "requireModeratorApproval"
  >[] = [
    {
      uploads: "immediate",
      requireModeration: false,
      autoApproveModels: true,
      requireUploadModeration: false,
      requireModeratorApproval: false,
    },
    {
      uploads: "review",
      requireModeration: true,
      autoApproveModels: false,
      requireUploadModeration: true,
      requireModeratorApproval: true,
    },
  ];

  return accesses.flatMap((access) =>
    accounts.flatMap((account) =>
      uploads.map((upload) => ({
        ...access,
        ...account,
        ...upload,
      }))
    )
  );
}

describe("deriveSiteFlags", () => {
  it("maps a solo site to a private closed instance", () => {
    // Arrange
    const state = baseState({
      audience: "solo",
      access: null,
      accounts: null,
      uploads: null,
    });

    // Act
    const flags = deriveSiteFlags(state);

    // Assert
    expect(flags.allowPublicBrowsing).toBe(false);
    expect(flags.defaultModelPrivacy).toBe(PrivacySettings.Private);
    expect(flags.enableModelComments).toBe(false);
    expect(flags.requireModeration).toBe(false);
  });

  it("maps a public browse site with review to the expected access flags", () => {
    // Arrange
    const state = baseState({
      audience: "public",
      access: "browse",
      accounts: "created",
      uploads: "review",
    });

    // Act
    const flags = deriveSiteFlags(state);

    // Assert
    expect(flags.allowPublicBrowsing).toBe(true);
    expect(flags.allowAnonDownloads).toBe(false);
    expect(flags.allowUserRegistration).toBe(false);
    expect(flags.requireModeration).toBe(true);
    expect(flags.requireUploadModeration).toBe(true);
  });
});

describe("setup wizard step 4 update commands", () => {
  it.each(sharedSelections())(
    "sends public $access / $accounts / $uploads on the site and model updates",
    (selection) => {
      // Arrange
      const state = baseState({
        audience: "public",
        access: selection.access,
        accounts: selection.accounts,
        uploads: selection.uploads,
        federation: false,
        siteName: "  Bench  ",
        contactEmail: "admin@example.com",
      });
      const stored = storedModelSettings();

      // Act
      const site = buildUpdateSiteSettingsCommand(state);
      const model = buildModelConfigurationCommand(stored, state);
      const flags = deriveSiteFlags(state);

      // Assert
      expect(site).toMatchObject({
        siteName: "Bench",
        contactEmail: "admin@example.com",
        allowPublicBrowsing: selection.allowPublicBrowsing,
        allowUserRegistration: selection.allowUserRegistration,
        requireLoginForUpload: true,
        requireEmailVerification: selection.requireEmailVerification,
        defaultModelPrivacy: PrivacySettings.Public,
        autoApproveModels: selection.autoApproveModels,
        requireModeration: selection.requireModeration,
        enableFederation: false,
        instanceName: "",
        instanceDescription: "",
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
        maxFailedLoginAttempts: defaultSecuritySiteSettings.maxFailedLoginAttempts,
        lockoutDurationMinutes: defaultSecuritySiteSettings.lockoutDurationMinutes,
        requireStrongPasswords: defaultSecuritySiteSettings.requireStrongPasswords,
        passwordMinLength: defaultSecuritySiteSettings.passwordMinLength,
      });
      expect(site.adminContact).toBeUndefined();
      expect(model).toMatchObject({
        allowAnonUploads: false,
        allowAnonDownloads: selection.allowAnonDownloads,
        enableModelComments: true,
        commentsDisabledMode: "ReadOnly",
        enableModelLikes: true,
        enableModelCollections: true,
        requireUploadModeration: selection.requireUploadModeration,
        requireModeratorApproval: selection.requireModeratorApproval,
        autoApproveVerifiedUsers: false,
        limitTotalModels: 1000,
        enableModelDownloads: false,
        collectionsDisabledMode: "Hidden",
        maxModelsPerUser: 25,
      });
      expect(flags.wantsEmailVerificationOnEmailSettings).toBe(
        selection.accounts === "verified"
      );
    }
  );

  it("sends the same site and model update for invited and public audiences", () => {
    // Arrange
    const stored = storedModelSettings();
    const selections = sharedSelections();

    // Act
    const updates = selections.map((selection) => {
      const shared = {
        access: selection.access,
        accounts: selection.accounts,
        uploads: selection.uploads,
        federation: false as const,
        siteName: "  Bench  ",
        contactEmail: "admin@example.com",
      };
      const invited = baseState({ ...shared, audience: "invited" });
      const open = baseState({ ...shared, audience: "public" });
      return {
        invitedSite: buildUpdateSiteSettingsCommand(invited),
        publicSite: buildUpdateSiteSettingsCommand(open),
        invitedModel: buildModelConfigurationCommand(stored, invited),
        publicModel: buildModelConfigurationCommand(stored, open),
      };
    });

    // Assert
    for (const update of updates) {
      expect(update.invitedSite).toEqual(update.publicSite);
      expect(update.invitedModel).toEqual(update.publicModel);
    }
  });

  it("sends the site name and contact email when federation is on", () => {
    // Arrange
    const state = baseState({
      audience: "invited",
      access: "browse",
      accounts: "register",
      uploads: "immediate",
      federation: true,
      siteName: "  Lab Bench  ",
      contactEmail: "owner@lab.test",
    });

    // Act
    const site = buildUpdateSiteSettingsCommand(state);

    // Assert
    expect(site.enableFederation).toBe(true);
    expect(site.instanceName).toBe("Lab Bench");
    expect(site.adminContact).toBe("owner@lab.test");
    expect(site.instanceDescription).toBe("");
  });

  it("sends private solo settings and ignores leftover shared answers", () => {
    // Arrange
    const state = baseState({
      audience: "solo",
      access: "open",
      accounts: "verified",
      uploads: "review",
      federation: false,
      siteName: "  Solo  ",
      contactEmail: "solo@example.com",
    });
    const stored = storedModelSettings();

    // Act
    const site = buildUpdateSiteSettingsCommand(state);
    const model = buildModelConfigurationCommand(stored, state);

    // Assert
    expect(site).toMatchObject({
      siteName: "Solo",
      contactEmail: "solo@example.com",
      allowPublicBrowsing: false,
      allowUserRegistration: false,
      requireLoginForUpload: true,
      requireEmailVerification: false,
      defaultModelPrivacy: PrivacySettings.Private,
      autoApproveModels: true,
      requireModeration: false,
      enableFederation: false,
      instanceName: "",
    });
    expect(site.adminContact).toBeUndefined();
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
      limitTotalModels: 1000,
      collectionsDisabledMode: "Hidden",
    });
  });

  it("sends federation identity with the private solo settings", () => {
    // Arrange
    const state = baseState({
      audience: "solo",
      access: null,
      accounts: null,
      uploads: null,
      federation: true,
      siteName: "Solo Library",
      contactEmail: "solo@example.com",
    });

    // Act
    const site = buildUpdateSiteSettingsCommand(state);

    // Assert
    expect(site.allowPublicBrowsing).toBe(false);
    expect(site.defaultModelPrivacy).toBe(PrivacySettings.Private);
    expect(site.enableFederation).toBe(true);
    expect(site.instanceName).toBe("Solo Library");
    expect(site.adminContact).toBe("solo@example.com");
  });
});
