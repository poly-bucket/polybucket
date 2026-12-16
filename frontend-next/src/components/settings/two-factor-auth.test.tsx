import { describe, it, expect, vi, beforeEach } from "vitest";
import userEvent from "@testing-library/user-event";
import { render, screen, within } from "@/test/test-utils";
import { TwoFactorAuth } from "./two-factor-auth";
import { twoFactorAuthService } from "@/services/twoFactorAuthService";

vi.mock("@/services/twoFactorAuthService", () => ({
  twoFactorAuthService: {
    getStatus: vi.fn(),
    initialize: vi.fn(),
    enable: vi.fn(),
    disable: vi.fn(),
  },
}));

const mockGetStatus = vi.mocked(twoFactorAuthService.getStatus);
const mockInitialize = vi.mocked(twoFactorAuthService.initialize);
const mockEnable = vi.mocked(twoFactorAuthService.enable);
const mockDisable = vi.mocked(twoFactorAuthService.disable);

const offStatus = {
  isEnabled: false,
  isInitialized: false,
  remainingBackupCodes: 0,
};

describe("TwoFactorAuth", () => {
  beforeEach(() => {
    mockGetStatus.mockReset().mockResolvedValue(offStatus);
    mockInitialize.mockReset();
    mockEnable.mockReset();
    mockDisable.mockReset();
  });

  it("shows enable when two-factor is off and hides disable", async () => {
    // Arrange
    mockGetStatus.mockResolvedValue({
      isEnabled: false,
      isInitialized: true,
      remainingBackupCodes: 0,
    });

    // Act
    const view = render(<TwoFactorAuth />);

    // Assert
    expect(await screen.findByRole("button", { name: "Enable 2FA" })).toBeInTheDocument();
    expect(screen.queryByRole("button", { name: "Disable 2FA" })).not.toBeInTheDocument();

    // Arrange
    view.unmount();
    mockGetStatus.mockResolvedValue(offStatus);

    // Act
    render(<TwoFactorAuth />);

    // Assert
    expect(await screen.findByRole("button", { name: "Set up 2FA" })).toBeInTheDocument();
    expect(screen.queryByRole("button", { name: "Disable 2FA" })).not.toBeInTheDocument();
  });

  it("shows the secret and the QR code when setup starts", async () => {
    // Arrange
    mockInitialize.mockResolvedValue({
      secretKey: "SECRET123",
      qrCodeUrl: "otpauth://totp/PolyBucket:ada?secret=SECRET123",
    });
    const user = userEvent.setup();
    render(<TwoFactorAuth />);

    // Act
    await user.click(await screen.findByRole("button", { name: "Set up 2FA" }));

    // Assert
    const dialog = await screen.findByRole("dialog", { name: "Setup Two-Factor Authentication" });
    expect(within(dialog).getByText("SECRET123")).toBeInTheDocument();
    expect(dialog.querySelector("svg")).toBeTruthy();
  });

  it("enables two-factor with a six-digit code and lists backup codes", async () => {
    // Arrange
    mockGetStatus.mockResolvedValue({
      isEnabled: false,
      isInitialized: true,
      remainingBackupCodes: 0,
    });
    mockEnable.mockResolvedValue({
      success: true,
      message: "",
      backupCodes: ["code-1", "code-2"],
    });
    const user = userEvent.setup();
    render(<TwoFactorAuth />);
    await user.click(await screen.findByRole("button", { name: "Enable 2FA" }));
    const dialog = await screen.findByRole("dialog", { name: "Enable Two-Factor Authentication" });
    const code = within(dialog).getByPlaceholderText("000000");
    const confirm = within(dialog).getByRole("button", { name: "Enable 2FA" });

    // Act
    await user.type(code, "12345");

    // Assert
    expect(confirm).toBeDisabled();

    // Act
    await user.type(code, "6");
    await user.click(confirm);

    // Assert
    expect(mockEnable).toHaveBeenCalledWith("123456");
    const codes = await screen.findByRole("dialog", { name: "Backup Codes" });
    expect(within(codes).getByText("code-1")).toBeInTheDocument();
    expect(within(codes).getByText("code-2")).toBeInTheDocument();
  });

  it("keeps two-factor off when enable is rejected", async () => {
    // Arrange
    mockInitialize.mockResolvedValue({
      secretKey: "SECRET123",
      qrCodeUrl: "otpauth://totp/PolyBucket:ada?secret=SECRET123",
    });
    mockEnable.mockResolvedValue({
      success: false,
      message: "Code rejected",
    });
    const user = userEvent.setup();
    render(<TwoFactorAuth />);
    await user.click(await screen.findByRole("button", { name: "Set up 2FA" }));
    const setup = await screen.findByRole("dialog", { name: "Setup Two-Factor Authentication" });
    await user.click(within(setup).getByRole("button", { name: "Enable 2FA" }));
    const dialog = await screen.findByRole("dialog", { name: "Enable Two-Factor Authentication" });

    // Act
    await user.type(within(dialog).getByPlaceholderText("000000"), "123456");
    await user.click(within(dialog).getByRole("button", { name: "Enable 2FA" }));

    // Assert
    expect(await screen.findByText("Code rejected")).toBeInTheDocument();
    expect(within(dialog).getByPlaceholderText("000000")).toHaveValue("123456");
    expect(screen.getByText("Off")).toBeInTheDocument();
    expect(mockGetStatus).toHaveBeenCalledTimes(1);
  });

  it("disables two-factor with no password argument", async () => {
    // Arrange
    mockGetStatus.mockResolvedValue({
      isEnabled: true,
      isInitialized: true,
      remainingBackupCodes: 4,
    });
    mockDisable.mockResolvedValue({ success: true, message: "" });
    const user = userEvent.setup();
    render(<TwoFactorAuth />);
    await user.click(await screen.findByRole("button", { name: "Disable 2FA" }));
    const dialog = await screen.findByRole("dialog", { name: "Disable Two-Factor Authentication" });

    // Act
    await user.click(within(dialog).getByRole("button", { name: "Disable 2FA" }));

    // Assert
    expect(mockDisable).toHaveBeenCalledTimes(1);
    expect(mockDisable).toHaveBeenCalledWith();
  });

  it("shows an error and does not reload status when disable fails", async () => {
    // Arrange
    mockGetStatus.mockResolvedValue({
      isEnabled: true,
      isInitialized: true,
      remainingBackupCodes: 4,
    });
    mockDisable.mockRejectedValue(new Error("offline"));
    const user = userEvent.setup();
    render(<TwoFactorAuth />);
    await user.click(await screen.findByRole("button", { name: "Disable 2FA" }));
    const dialog = await screen.findByRole("dialog", { name: "Disable Two-Factor Authentication" });

    // Act
    await user.click(within(dialog).getByRole("button", { name: "Disable 2FA" }));

    // Assert
    expect(await screen.findByText("Failed to disable 2FA")).toBeInTheDocument();
    expect(mockGetStatus).toHaveBeenCalledTimes(1);
  });

  it("does not disable two-factor when the dialog is cancelled", async () => {
    // Arrange
    mockGetStatus.mockResolvedValue({
      isEnabled: true,
      isInitialized: true,
      remainingBackupCodes: 4,
    });
    const user = userEvent.setup();
    render(<TwoFactorAuth />);
    await user.click(await screen.findByRole("button", { name: "Disable 2FA" }));
    const dialog = await screen.findByRole("dialog", { name: "Disable Two-Factor Authentication" });

    // Act
    await user.click(within(dialog).getByRole("button", { name: "Cancel" }));

    // Assert
    expect(screen.queryByRole("dialog", { name: "Disable Two-Factor Authentication" })).not.toBeInTheDocument();
    expect(mockDisable).not.toHaveBeenCalled();
  });
});
