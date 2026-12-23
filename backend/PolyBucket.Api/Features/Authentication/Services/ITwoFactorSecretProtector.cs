namespace PolyBucket.Api.Features.Authentication.Services;

public interface ITwoFactorSecretProtector
{
    string ProtectSecret(string plaintextSecret);

    string UnprotectSecret(string storedSecret);

    bool IsProtected(string storedSecret);
}