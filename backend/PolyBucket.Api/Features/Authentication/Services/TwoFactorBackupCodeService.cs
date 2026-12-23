using System.Security.Cryptography;
using System.Text;
using PolyBucket.Database.Entities.Authentication;

namespace PolyBucket.Api.Features.Authentication.Services;

public sealed class TwoFactorBackupCodeService(ITwoFactorBackupCodeProtector protector) : ITwoFactorBackupCodeService
{
    private const int CodeMaxExclusive = 100_000_000;

    public string GenerateCode()
    {
        Span<byte> randomBytes = stackalloc byte[4];
        while (true)
        {
            RandomNumberGenerator.Fill(randomBytes);
            var value = BitConverter.ToUInt32(randomBytes);
            if (value < CodeMaxExclusive)
            {
                return value.ToString("D8");
            }
        }
    }

    public IReadOnlyList<string> GenerateUniqueCodes(int count)
    {
        if (count <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(count));
        }

        var codes = new List<string>(count);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        while (codes.Count < count)
        {
            var code = GenerateCode();
            if (seen.Add(code))
            {
                codes.Add(code);
            }
        }

        return codes;
    }

    public string ProtectForStorage(string plaintextCode)
    {
        var normalized = NormalizeBackupCode(plaintextCode);
        var hash = TokenHasher.Hash(normalized);
        return protector.ProtectHash(hash);
    }

    public bool TryMatch(BackupCode backupCode, string rawCode)
    {
        if (backupCode.IsUsed || string.IsNullOrWhiteSpace(rawCode))
        {
            return false;
        }

        string normalized;
        try
        {
            normalized = NormalizeBackupCode(rawCode);
        }
        catch (ArgumentException)
        {
            return false;
        }

        if (protector.IsProtectedHash(backupCode.Code))
        {
            return MatchProtectedHash(backupCode.Code, normalized);
        }

        return MatchLegacyPlaintext(backupCode.Code, normalized);
    }

    internal static string NormalizeBackupCode(string rawCode)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rawCode);
        var trimmed = rawCode.Trim();
        var builder = new StringBuilder(trimmed.Length);
        foreach (var ch in trimmed)
        {
            if (ch is '-' or ' ')
            {
                continue;
            }

            if (!char.IsDigit(ch))
            {
                throw new ArgumentException("Backup code must contain only digits.", nameof(rawCode));
            }

            builder.Append(ch);
        }

        if (builder.Length == 0)
        {
            throw new ArgumentException("Backup code is empty after normalization.", nameof(rawCode));
        }

        return builder.ToString();
    }

    private bool MatchProtectedHash(string storedProtectedHash, string normalizedCandidate)
    {
        string storedHash;
        try
        {
            storedHash = protector.UnprotectHash(storedProtectedHash);
        }
        catch (CryptographicException)
        {
            return false;
        }

        var candidateHash = TokenHasher.Hash(normalizedCandidate);
        var storedBytes = Encoding.UTF8.GetBytes(storedHash);
        var candidateBytes = Encoding.UTF8.GetBytes(candidateHash);
        return storedBytes.Length == candidateBytes.Length
            && CryptographicOperations.FixedTimeEquals(storedBytes, candidateBytes);
    }

    private static bool MatchLegacyPlaintext(string storedPlaintext, string normalizedCandidate)
    {
        var storedNormalized = storedPlaintext.Trim();
        if (storedNormalized.Length != normalizedCandidate.Length)
        {
            return false;
        }

        var storedBytes = Encoding.UTF8.GetBytes(storedNormalized);
        var candidateBytes = Encoding.UTF8.GetBytes(normalizedCandidate);
        return CryptographicOperations.FixedTimeEquals(
            storedBytes.AsSpan(),
            candidateBytes.AsSpan());
    }
}