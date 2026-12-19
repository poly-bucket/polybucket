namespace PolyBucket.Api.Features.ApiManagement.Domain;

public static class ApiKeyPolicyDefaults
{
    private static readonly string[] UserScopes = ["catalog.read", "models.download"];
    private static readonly string[] ModeratorScopes = ["catalog.read", "models.download", "account.read", "comments.write"];
    private static readonly string[] AdminScopes =
    [
        "catalog.read",
        "models.download",
        "account.read",
        "comments.write",
        "models.write"
    ];

    public static ApiKeyPolicyDocument Create()
    {
        return new ApiKeyPolicyDocument
        {
            CreationAudience = ApiKeyCreationAudience.AllUsers,
            Ceilings = new Dictionary<string, ApiKeyRoleCeiling>(StringComparer.Ordinal)
            {
                [nameof(ApiKeyOwnerRoleTier.User)] = new ApiKeyRoleCeiling
                {
                    MaxAuthLevel = ApiKeyAuthLevel.Read,
                    Scopes = UserScopes.ToArray()
                },
                [nameof(ApiKeyOwnerRoleTier.Moderator)] = new ApiKeyRoleCeiling
                {
                    MaxAuthLevel = ApiKeyAuthLevel.Write,
                    Scopes = ModeratorScopes.ToArray()
                },
                [nameof(ApiKeyOwnerRoleTier.Admin)] = new ApiKeyRoleCeiling
                {
                    MaxAuthLevel = ApiKeyAuthLevel.Admin,
                    Scopes = AdminScopes.ToArray()
                }
            }
        };
    }
}