export type Audience = "solo" | "invited" | "public";
export type Access = "signin" | "browse" | "open";
export type Accounts = "created" | "register" | "verified";
export type Uploads = "immediate" | "review";

export type SurveyState = {
  audience: Audience | null;
  access: Access | null;
  accounts: Accounts | null;
  uploads: Uploads | null;
  federation: boolean | null;
  siteName: string;
  contactEmail: string;
  emailVerificationEligible: boolean;
};

export type SettingGroup = "Access" | "Accounts" | "Models" | "Federation" | "Passwords";

export type SettingRow = {
  group: SettingGroup;
  key: string;
  value: string;
  reason: string;
  pending: boolean;
};

export const audienceOptions: { value: Audience; label: string; detail: string }[] = [
  {
    value: "solo",
    label: "Only me",
    detail: "A private library on this machine.",
  },
  {
    value: "invited",
    label: "People I invite",
    detail: "A household, a lab, or a small group.",
  },
  {
    value: "public",
    label: "Anyone on the internet",
    detail: "People you do not know can reach this site.",
  },
];

export const accessOptions: { value: Access; label: string; detail: string }[] = [
  {
    value: "signin",
    label: "Nothing. They sign in first.",
    detail: "The catalog stays behind an account.",
  },
  {
    value: "browse",
    label: "They can browse. They sign in to download.",
    detail: "Listings are public. Files are not.",
  },
  {
    value: "open",
    label: "They can browse and download with no account.",
    detail: "Public models can be saved by anyone.",
  },
];

export const accountOptions: { value: Accounts; label: string; detail: string }[] = [
  {
    value: "created",
    label: "I create every account.",
    detail: "Registration stays closed.",
  },
  {
    value: "register",
    label: "People register themselves.",
    detail: "No email check before they sign in.",
  },
  {
    value: "verified",
    label: "People register, and they must verify email first.",
    detail: "Requires a successful test email from the email step.",
  },
];

export const uploadOptions: { value: Uploads; label: string; detail: string }[] = [
  {
    value: "immediate",
    label: "It appears immediately.",
    detail: "You trust everyone who can upload.",
  },
  {
    value: "review",
    label: "I approve it before anyone else can see it.",
    detail: "New models wait in the moderation queue.",
  },
];

export function initialSurveyState(contactEmail: string): SurveyState {
  return {
    audience: null,
    access: null,
    accounts: null,
    uploads: null,
    federation: null,
    siteName: "PolyBucket",
    contactEmail: contactEmail.trim() || "",
    emailVerificationEligible: false,
  };
}

export function applySurveyPatch(
  prev: SurveyState,
  patch: Partial<SurveyState>
): SurveyState {
  const next: SurveyState = { ...prev, ...patch };
  if (patch.audience === "solo") {
    next.access = null;
    next.accounts = null;
    next.uploads = null;
  }
  if (next.accounts === "verified" && !next.emailVerificationEligible) {
    next.accounts = null;
  }
  return next;
}

export function visibleAccountOptions(emailVerificationEligible: boolean) {
  if (emailVerificationEligible) return accountOptions;
  return accountOptions.filter((option) => option.value !== "verified");
}

function row(
  group: SettingGroup,
  key: string,
  value: string,
  reason: string,
  pending = false
): SettingRow {
  return { group, key, value, reason, pending };
}

function waiting(group: SettingGroup, key: string, reason = "Waiting for an answer."): SettingRow {
  return row(group, key, "—", reason, true);
}

function passwordRows(): SettingRow[] {
  const reason = "The same password preset for every audience.";
  return [
    row("Passwords", "RequireStrongPasswords", "true", reason),
    row("Passwords", "PasswordMinLength", "8", reason),
    row("Passwords", "MaxFailedLoginAttempts", "5", reason),
    row("Passwords", "LockoutDurationMinutes", "15", reason),
  ];
}

function federationRows(state: SurveyState): SettingRow[] {
  if (state.federation === null) {
    return [
      waiting("Federation", "EnableFederation", "Say whether this site exchanges catalogs."),
      waiting("Federation", "InstanceName", "Set when federation is on."),
      waiting("Federation", "AdminContact", "Set when federation is on."),
    ];
  }
  if (!state.federation) {
    return [
      row("Federation", "EnableFederation", "false", "This site does not exchange catalogs."),
      row("Federation", "InstanceName", "not used", "Federation is off."),
      row("Federation", "AdminContact", "not used", "Federation is off."),
    ];
  }
  return [
    row(
      "Federation",
      "EnableFederation",
      "true",
      "You will connect specific sites yourself. Peers need a URL that can reach this site."
    ),
    row("Federation", "InstanceName", state.siteName.trim() || "—", "Copied from the site name."),
    row(
      "Federation",
      "AdminContact",
      state.contactEmail.trim() || "—",
      "Copied from the contact email."
    ),
  ];
}

function soloRows(state: SurveyState): SettingRow[] {
  return [
    row("Access", "AllowPublicBrowsing", "false", "Only you use this site."),
    row("Access", "AllowAnonDownloads", "false", "Downloads require a sign-in."),
    row("Access", "AllowAnonUploads", "false", "Anonymous uploads stay off."),
    row("Access", "RequireLoginForUpload", "true", "An account is required to upload."),
    row("Accounts", "AllowUserRegistration", "false", "Nobody registers."),
    row("Accounts", "RequireEmailVerification", "false", "A single-user site does not verify email."),
    row(
      "Models",
      "DefaultModelPrivacy",
      "Private",
      "A later decision to open the site does not publish the archive."
    ),
    row("Models", "RequireModeration", "false", "Uploads appear immediately."),
    row("Models", "RequireUploadModeration", "false", "Uploads appear immediately."),
    row("Models", "RequireModeratorApproval", "false", "Uploads appear immediately."),
    row("Models", "AutoApproveModels", "true", "Uploads appear immediately."),
    row("Models", "AutoApproveVerifiedUsers", "false", "Not used while approval is off."),
    row("Models", "EnableModelComments", "false", "Comments are off on a single-user site."),
    row("Models", "EnableModelLikes", "false", "Likes are off on a single-user site."),
    row("Models", "EnableModelCollections", "true", "Collections stay on. This site is still a library."),
    ...federationRows(state),
    ...passwordRows(),
  ];
}

function moderationRows(uploads: Uploads | null): SettingRow[] {
  if (uploads === null) {
    return [
      waiting("Models", "RequireModeration"),
      waiting("Models", "RequireUploadModeration"),
      waiting("Models", "RequireModeratorApproval"),
      waiting("Models", "AutoApproveModels"),
      waiting("Models", "AutoApproveVerifiedUsers"),
    ];
  }
  if (uploads === "immediate") {
    const reason = "You trust everyone who can upload.";
    return [
      row("Models", "RequireModeration", "false", reason),
      row("Models", "RequireUploadModeration", "false", reason),
      row("Models", "RequireModeratorApproval", "false", reason),
      row("Models", "AutoApproveModels", "true", reason),
      row("Models", "AutoApproveVerifiedUsers", "false", "Not used while approval is off."),
    ];
  }
  const reason = "A model waits until you approve it. All three moderation flags must be on.";
  return [
    row("Models", "RequireModeration", "true", reason),
    row("Models", "RequireUploadModeration", "true", reason),
    row("Models", "RequireModeratorApproval", "true", reason),
    row("Models", "AutoApproveModels", "false", reason),
    row("Models", "AutoApproveVerifiedUsers", "false", "Verified users do not skip the queue."),
  ];
}

function groupRows(state: SurveyState): SettingRow[] {
  const browsing =
    state.access === null
      ? waiting("Access", "AllowPublicBrowsing")
      : row(
          "Access",
          "AllowPublicBrowsing",
          state.access === "signin" ? "false" : "true",
          state.access === "signin"
            ? "Visitors sign in before they see the catalog."
            : "Visitors can browse before they sign in."
        );
  const downloads =
    state.access === null
      ? waiting("Access", "AllowAnonDownloads")
      : row(
          "Access",
          "AllowAnonDownloads",
          state.access === "open" ? "true" : "false",
          state.access === "open"
            ? "Anonymous visitors can download public models."
            : "Downloads require an account."
        );
  const registration =
    state.accounts === null
      ? waiting("Accounts", "AllowUserRegistration")
      : row(
          "Accounts",
          "AllowUserRegistration",
          state.accounts === "created" ? "false" : "true",
          state.accounts === "created" ? "You create every account." : "People can register."
        );
  const verification =
    state.accounts === null
      ? waiting("Accounts", "RequireEmailVerification")
      : row(
          "Accounts",
          "RequireEmailVerification",
          state.accounts === "verified" ? "true" : "false",
          state.accounts === "verified"
            ? "Registration requires a verified email."
            : "Email verification stays off."
        );

  return [
    browsing,
    downloads,
    row("Access", "AllowAnonUploads", "false", "The survey leaves anonymous uploads off."),
    row("Access", "RequireLoginForUpload", "true", "An account is required to upload."),
    registration,
    verification,
    row(
      "Models",
      "DefaultModelPrivacy",
      "Public",
      "Public means visible to people who can already see the site."
    ),
    ...moderationRows(state.uploads),
    row("Models", "EnableModelComments", "true", "A shared site keeps comments."),
    row("Models", "EnableModelLikes", "true", "A shared site keeps likes."),
    row("Models", "EnableModelCollections", "true", "Collections stay on."),
    ...federationRows(state),
    ...passwordRows(),
  ];
}

export function deriveSettingRows(state: SurveyState): SettingRow[] {
  if (!state.audience) {
    return [
      waiting("Access", "AllowPublicBrowsing", "Choose who the site is for."),
      waiting("Access", "AllowAnonDownloads", "Choose who the site is for."),
      waiting("Access", "AllowAnonUploads", "Choose who the site is for."),
      waiting("Access", "RequireLoginForUpload", "Choose who the site is for."),
      waiting("Accounts", "AllowUserRegistration", "Choose who the site is for."),
      waiting("Accounts", "RequireEmailVerification", "Choose who the site is for."),
      waiting("Models", "DefaultModelPrivacy", "Choose who the site is for."),
      waiting("Models", "RequireModeration", "Choose who the site is for."),
      waiting("Models", "RequireUploadModeration", "Choose who the site is for."),
      waiting("Models", "RequireModeratorApproval", "Choose who the site is for."),
      waiting("Models", "AutoApproveModels", "Choose who the site is for."),
      waiting("Models", "EnableModelComments", "Choose who the site is for."),
      waiting("Models", "EnableModelLikes", "Choose who the site is for."),
      waiting("Models", "EnableModelCollections", "Choose who the site is for."),
      ...federationRows({ ...state, federation: null }),
      ...passwordRows(),
    ];
  }
  if (state.audience === "solo") return soloRows(state);
  return groupRows(state);
}

export function isSurveyReady(state: SurveyState, rows: SettingRow[]): boolean {
  if (!state.audience) return false;
  if (!state.siteName.trim() || !/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(state.contactEmail)) {
    return false;
  }
  if (state.federation === null) return false;
  if (rows.some((item) => item.pending)) return false;
  return true;
}