namespace PolyBucket.Api.Features.Authentication.Services;

public interface ITwoFactorBackupCodeProtector
{
    string ProtectHash(string codeHash);

    string UnprotectHash(string protectedHash);

    bool IsProtectedHash(string storedCode);
}