using System.Security.Cryptography;

namespace PolyBucket.Api.Features.ApiManagement.Domain;

public static class ApiKeyCredentialGenerator
{
    public static (string PublicKey, string Secret, string BearerToken) Generate()
    {
        var publicKey = ToBase64Url(RandomNumberGenerator.GetBytes(16));
        var secret = ToBase64Url(RandomNumberGenerator.GetBytes(32));
        var bearerToken = $"pb_{publicKey}.{secret}";
        return (publicKey, secret, bearerToken);
    }

    private static string ToBase64Url(byte[] data) =>
        Convert.ToBase64String(data).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}