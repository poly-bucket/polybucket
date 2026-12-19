using PolyBucket.Api.Features.ACL.Domain;

namespace PolyBucket.Api.Features.ApiManagement.Domain;

public static class ApiKeyAllowedPermissions
{
    public static readonly string[] All =
    [
        PermissionConstants.API_READ_ACCESS,
        PermissionConstants.API_WRITE_ACCESS,
        PermissionConstants.MODEL_VIEW_PUBLIC,
        PermissionConstants.MODEL_VIEW_PRIVATE,
        PermissionConstants.MODEL_DOWNLOAD,
        PermissionConstants.MODEL_CREATE,
        PermissionConstants.MODEL_UPLOAD_FILES,
        PermissionConstants.COLLECTION_VIEW_PUBLIC,
        PermissionConstants.COLLECTION_VIEW_PRIVATE,
        PermissionConstants.COMMENT_CREATE,
        PermissionConstants.COMMENT_VIEW,
    ];

    public static bool IsAllowed(string permission) =>
        All.Contains(permission, StringComparer.Ordinal);
}