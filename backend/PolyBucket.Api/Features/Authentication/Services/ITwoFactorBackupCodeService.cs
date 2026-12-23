using PolyBucket.Database.Entities.Authentication;

namespace PolyBucket.Api.Features.Authentication.Services;

public interface ITwoFactorBackupCodeService
{
    string GenerateCode();

    IReadOnlyList<string> GenerateUniqueCodes(int count);

    string ProtectForStorage(string plaintextCode);

    bool TryMatch(BackupCode backupCode, string rawCode);
}