using Microsoft.AspNetCore.DataProtection;
using PolyBucket.Api.Features.Authentication.Services;

namespace PolyBucket.Api.Tests.Features.Authentication;

public static class TwoFactorAuthCryptoTestSupport
{
    public static ITwoFactorSecretProtector CreateSecretProtector() =>
        new TwoFactorSecretProtector(new EphemeralDataProtectionProvider());

    public static ITwoFactorBackupCodeService CreateBackupCodeService() =>
        new TwoFactorBackupCodeService(new TwoFactorBackupCodeProtector(new EphemeralDataProtectionProvider()));
}