using System.ComponentModel;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using ModelContextProtocol.Server;
using PolyBucket.Api.Common;
using PolyBucket.Api.Features.Categories.GetCategories.Domain;
using PolyBucket.Api.Features.Collections.GetUserCollections.Domain;
using PolyBucket.Api.Features.Comments.CreateComment.Domain;
using PolyBucket.Api.Features.Mcp.Authorization;
using PolyBucket.Api.Features.Notifications.GetNotifications.Domain;
using PolyBucket.Database.Entities.Comments;
using Microsoft.AspNetCore.Http;

namespace PolyBucket.Api.Features.Mcp.Tools;

[McpServerToolType]
public sealed class McpCatalogTools(
    IMediator mediator,
    IGetUserCollectionsService collectionsService,
    IGetNotificationsService notificationsService,
    ICreateCommentService createCommentService,
    IHttpContextAccessor httpContextAccessor)
{
    [McpServerTool]
    [Description("Lists model categories with optional search and paging.")]
    [Authorize(Policy = McpAuthorizationPolicies.ListCategories)]
    public async Task<string> list_categories(
        int page = 1,
        int pageSize = 50,
        string? searchTerm = null,
        CancellationToken cancellationToken = default)
    {
        if (page < 1 || pageSize is < 1 or > 100)
        {
            return McpJson.Serialize(new { error = "Invalid paging parameters." });
        }

        var response = await mediator.Send(new GetCategoriesQuery
        {
            Page = page,
            PageSize = pageSize,
            SearchTerm = searchTerm
        }, cancellationToken);

        return McpJson.Serialize(response);
    }

    [McpServerTool]
    [Description("Lists collections for the API key owner.")]
    [Authorize(Policy = McpAuthorizationPolicies.ListCollections)]
    public async Task<string> list_collections(
        int page = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var userIdText = httpContextAccessor.HttpContext?.User.FindUserIdClaim();
        if (!Guid.TryParse(userIdText, out var userId))
        {
            return McpJson.Serialize(new { error = "Authentication required." });
        }

        if (page < 1 || pageSize is < 1 or > 100)
        {
            return McpJson.Serialize(new { error = "Invalid paging parameters." });
        }

        var query = new GetUserCollectionsQuery
        {
            TargetUserId = userId,
            RequestingUserId = userId,
            Page = page,
            PageSize = pageSize
        };

        var response = await collectionsService.GetUserCollectionsAsync(query, cancellationToken);
        return McpJson.Serialize(response);
    }

    [McpServerTool]
    [Description("Lists notifications for the API key owner.")]
    [Authorize(Policy = McpAuthorizationPolicies.GetNotifications)]
    public async Task<string> get_notifications(
        bool unreadOnly = false,
        int page = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var userIdText = httpContextAccessor.HttpContext?.User.FindUserIdClaim();
        if (!Guid.TryParse(userIdText, out var userId))
        {
            return McpJson.Serialize(new { error = "Authentication required." });
        }

        if (page < 1 || pageSize is < 1 or > 100)
        {
            return McpJson.Serialize(new { error = "Invalid paging parameters." });
        }

        var response = await notificationsService.GetNotificationsAsync(userId, unreadOnly, page, pageSize, cancellationToken);
        return McpJson.Serialize(response);
    }

    [McpServerTool]
    [Description("Adds a comment to a model.")]
    [Authorize(Policy = McpAuthorizationPolicies.AddComment)]
    public async Task<string> add_comment(
        Guid modelId,
        string content,
        Guid? parentCommentId = null,
        CancellationToken cancellationToken = default)
    {
        var userIdText = httpContextAccessor.HttpContext?.User.FindUserIdClaim();
        if (!Guid.TryParse(userIdText, out var userId))
        {
            return McpJson.Serialize(new { error = "Authentication required." });
        }

        if (string.IsNullOrWhiteSpace(content))
        {
            return McpJson.Serialize(new { error = "Comment content is required." });
        }

        var result = await createCommentService.CreateAsync(
            userId,
            CommentTarget.ForModel(modelId),
            content.Trim(),
            parentCommentId,
            isAdmin: false,
            cancellationToken);

        if (result.NotFound)
        {
            return McpJson.Serialize(new { error = "Target not found." });
        }

        if (result.ErrorMessage is not null)
        {
            return McpJson.Serialize(new { error = result.ErrorMessage });
        }

        return McpJson.Serialize(result.Comment);
    }
}