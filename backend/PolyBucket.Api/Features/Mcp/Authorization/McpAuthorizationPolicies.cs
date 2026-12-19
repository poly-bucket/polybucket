using PolyBucket.Api.Features.ACL.Domain;

namespace PolyBucket.Api.Features.Mcp.Authorization;

public static class McpAuthorizationPolicies
{
    public const string McpAccess = "McpAccess";
    public const string McpRead = "McpRead";
    public const string McpWrite = "McpWrite";
    public const string SearchModels = "McpSearchModels";
    public const string GetModel = "McpGetModel";
    public const string ListCategories = "McpListCategories";
    public const string ListCollections = "McpListCollections";
    public const string GetNotifications = "McpGetNotifications";
    public const string DownloadModel = "McpDownloadModel";
    public const string AddComment = "McpAddComment";
    public const string UploadModel = "McpUploadModel";

    public static readonly string[] ReadPermissions =
    [
        PermissionConstants.API_READ_ACCESS
    ];

    public static readonly string[] WritePermissions =
    [
        PermissionConstants.API_WRITE_ACCESS
    ];
}