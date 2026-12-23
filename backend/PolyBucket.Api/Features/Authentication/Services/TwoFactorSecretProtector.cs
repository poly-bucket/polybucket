using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;

namespace PolyBucket.Api.Features.Authentication.Services;

public sealed class TwoFactorSecretProtector(IDataProtectionProvider dataProtectionProvider) : ITwoFactorSecretProtector
{
    public const string Purpose = "PolyBucket.TwoFactorAuth.SecretKey";
    public const string Prefix = "enc:v1:";

    private readonly IDataProtector _protector = dataProtectionProvider.CreateProtector(Purpose);

    public string ProtectSecret(string plaintextSecret)
    {
        ArgumentException.ThrowIfNullOrEmpty(plaintextSecret);
        return Prefix + _protector.Protect(plaintextSecret);
    }

    public string UnprotectSecret(string storedSecret)
    {
        ArgumentException.ThrowIfNullOrEmpty(storedSecret);
        if (!storedSecret.StartsWith(Prefix, StringComparison.Ordinal))
        {
            return storedSecret;
        }

        return _protector.Unprotect(storedSecret[Prefix.Length..]);
    }

    public bool IsProtected(string storedSecret)
    {
        return !string.IsNullOrEmpty(storedSecret)
            && storedSecret.StartsWith(Prefix, StringComparison.Ordinal);
    }
}