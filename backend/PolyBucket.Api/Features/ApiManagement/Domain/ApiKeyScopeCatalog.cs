using PolyBucket.Api.Features.ACL.Domain;

namespace PolyBucket.Api.Features.ApiManagement.Domain;

public static class ApiKeyScopeCatalog
{
    public static readonly IReadOnlyList<ApiKeyScopeDefinition> All =
    [
        new(
            "catalog.read",
            "Catalog read",
            ApiKeyAuthLevel.Read,
            [PermissionConstants.API_READ_ACCESS, PermissionConstants.MODEL_VIEW_PUBLIC],
            ["search_models", "get_model", "list_categories"]),
        new(
            "models.download",
            "Model download",
            ApiKeyAuthLevel.Read,
            [PermissionConstants.API_READ_ACCESS, PermissionConstants.MODEL_DOWNLOAD],
            ["download_model"]),
        new(
            "account.read",
            "Account read",
            ApiKeyAuthLevel.Read,
            [PermissionConstants.API_READ_ACCESS, PermissionConstants.COLLECTION_VIEW_PUBLIC],
            ["list_collections", "get_notifications"]),
        new(
            "comments.write",
            "Comments write",
            ApiKeyAuthLevel.Write,
            [PermissionConstants.API_WRITE_ACCESS, PermissionConstants.COMMENT_CREATE],
            ["add_comment"]),
        new(
            "models.write",
            "Models write",
            ApiKeyAuthLevel.Write,
            [PermissionConstants.API_WRITE_ACCESS, PermissionConstants.MODEL_CREATE, PermissionConstants.MODEL_UPLOAD_FILES],
            ["upload_model"])
    ];

    public static bool TryGet(string scopeId, out ApiKeyScopeDefinition? definition)
    {
        definition = All.FirstOrDefault(s => s.Id.Equals(scopeId, StringComparison.Ordinal));
        return definition != null;
    }

    public static IReadOnlyList<string> ExpandPermissions(IEnumerable<string> scopeIds)
    {
        var permissions = new HashSet<string>(StringComparer.Ordinal);
        foreach (var scopeId in scopeIds.Distinct(StringComparer.Ordinal))
        {
            if (!TryGet(scopeId, out var definition))
            {
                continue;
            }

            foreach (var permission in definition.Permissions)
            {
                permissions.Add(permission);
            }
        }

        return permissions.ToList();
    }

    public static bool IsAuthLevelAllowed(ApiKeyAuthLevel scopeLevel, ApiKeyAuthLevel maxLevel) =>
        scopeLevel <= maxLevel;
}