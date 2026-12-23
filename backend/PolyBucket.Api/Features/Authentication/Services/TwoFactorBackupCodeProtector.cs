using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;

namespace PolyBucket.Api.Features.Authentication.Services;

public sealed class TwoFactorBackupCodeProtector(IDataProtectionProvider dataProtectionProvider) : ITwoFactorBackupCodeProtector
{
    public const string Purpose = "PolyBucket.TwoFactorAuth.BackupCode.Hash";
    public const string Prefix = "enc:v1:";

    private readonly IDataProtector _protector = dataProtectionProvider.CreateProtector(Purpose);

    public string ProtectHash(string codeHash)
    {
        ArgumentException.ThrowIfNullOrEmpty(codeHash);
        return Prefix + _protector.Protect(codeHash);
    }

    public string UnprotectHash(string protectedHash)
    {
        ArgumentException.ThrowIfNullOrEmpty(protectedHash);
        if (!protectedHash.StartsWith(Prefix, StringComparison.Ordinal))
        {
            throw new CryptographicException("Two-factor backup code hash is not in the expected protected format.");
        }

        return _protector.Unprotect(protectedHash[Prefix.Length..]);
    }

    public bool IsProtectedHash(string storedCode)
    {
        return !string.IsNullOrEmpty(storedCode)
            && storedCode.StartsWith(Prefix, StringComparison.Ordinal);
    }
}