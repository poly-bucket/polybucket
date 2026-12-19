namespace PolyBucket.Api.Features.ApiManagement.Authentication;

public static class ApiKeyCredentialParser
{
    public static bool TryParse(string? credential, out string publicKey, out string secret)
    {
        publicKey = string.Empty;
        secret = string.Empty;
        if (string.IsNullOrWhiteSpace(credential))
        {
            return false;
        }

        var token = credential.Trim();
        if (token.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            token = token[7..].Trim();
        }

        if (!token.StartsWith("pb_", StringComparison.Ordinal))
        {
            return false;
        }

        var dotIndex = token.IndexOf('.', 3);
        if (dotIndex <= 3 || dotIndex >= token.Length - 1)
        {
            return false;
        }

        publicKey = token[3..dotIndex];
        secret = token[(dotIndex + 1)..];
        return publicKey.Length > 0 && secret.Length > 0;
    }
}