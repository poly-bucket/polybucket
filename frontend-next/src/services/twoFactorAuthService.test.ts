import { beforeEach, describe, expect, it, vi } from "vitest";
import { DisableTwoFactorAuthCommand } from "@/lib/api/client";
import { ApiClientFactory } from "@/lib/api/clientFactory";
import { twoFactorAuthService } from "./twoFactorAuthService";

vi.mock("@/lib/api/clientFactory", () => ({
  ApiClientFactory: {
    getApiClient: vi.fn(),
  },
}));

describe("twoFactorAuthService", () => {
  beforeEach(() => {
    vi.clearAllMocks();
  });

  it("getStatus calls getTwoFactorAuthStatus_GetStatus", async () => {
    // Arrange
    const getTwoFactorAuthStatus_GetStatus = vi.fn().mockResolvedValue({
      isEnabled: false,
      isInitialized: false,
      remainingBackupCodes: 0,
    });
    vi.mocked(ApiClientFactory.getApiClient).mockReturnValue({
      getTwoFactorAuthStatus_GetStatus,
    } as unknown as ReturnType<typeof ApiClientFactory.getApiClient>);

    // Act
    await twoFactorAuthService.getStatus();

    // Assert
    expect(getTwoFactorAuthStatus_GetStatus).toHaveBeenCalledTimes(1);
  });

  it("initialize calls initializeTwoFactorAuth_Initialize", async () => {
    // Arrange
    const initializeTwoFactorAuth_Initialize = vi.fn().mockResolvedValue({
      qrCodeUrl: "otpauth://totp/bench",
      secretKey: "secret",
    });
    vi.mocked(ApiClientFactory.getApiClient).mockReturnValue({
      initializeTwoFactorAuth_Initialize,
    } as unknown as ReturnType<typeof ApiClientFactory.getApiClient>);

    // Act
    await twoFactorAuthService.initialize();

    // Assert
    expect(initializeTwoFactorAuth_Initialize).toHaveBeenCalledTimes(1);
  });

  it("enable calls enableTwoFactorAuth_Enable with the token", async () => {
    // Arrange
    const enableTwoFactorAuth_Enable = vi.fn().mockResolvedValue({
      success: true,
      message: "enabled",
    });
    vi.mocked(ApiClientFactory.getApiClient).mockReturnValue({
      enableTwoFactorAuth_Enable,
    } as unknown as ReturnType<typeof ApiClientFactory.getApiClient>);

    // Act
    await twoFactorAuthService.enable("123456");

    // Assert
    expect(enableTwoFactorAuth_Enable).toHaveBeenCalledWith(
      expect.objectContaining({ token: "123456" })
    );
  });

  it("disable calls disableTwoFactorAuth_Disable and does not send a password", async () => {
    // Arrange
    const disableTwoFactorAuth_Disable = vi.fn().mockResolvedValue({
      success: true,
      message: "disabled",
    });
    vi.mocked(ApiClientFactory.getApiClient).mockReturnValue({
      disableTwoFactorAuth_Disable,
    } as unknown as ReturnType<typeof ApiClientFactory.getApiClient>);

    // Act
    await twoFactorAuthService.disable();

    // Assert
    expect(disableTwoFactorAuth_Disable).toHaveBeenCalledTimes(1);
    const command = disableTwoFactorAuth_Disable.mock.calls[0]?.[0] as DisableTwoFactorAuthCommand;
    expect(command).toBeInstanceOf(DisableTwoFactorAuthCommand);
    expect(command).not.toHaveProperty("password");
    expect(command.toJSON()).toEqual({ userId: undefined });
  });
});
