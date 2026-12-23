using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PolyBucket.Api.Features.SystemSettings.Services;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Tests.Features.ACL;

namespace PolyBucket.Api.Tests.Features.Comments;

public abstract class CommentsIntegrationTest : global::PolyBucket.Api.Tests.BaseIntegrationTest
{
    protected const string Password = "TestPassword123!";

    protected CommentsIntegrationTest(global::PolyBucket.Api.Tests.TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    protected async Task<User> CreateUserWithUsername(string email, string username, DateTime? deletedAt = null)
    {
        var user = await CreateTestUser(email, Password);
        user.Username = username;
        if (deletedAt.HasValue)
        {
            user.DeletedAt = deletedAt;
        }

        await DbContext.SaveChangesAsync();
        return user;
    }

    protected async Task<HttpClient> ClientFor(string email, string roleName)
    {
        var user = await CreateTestUser(email, Password);
        var role = await AclIntegrationUsers.RequireRole(DbContext, roleName);
        await AclIntegrationUsers.SetPrimaryRole(DbContext, user.Id, role.Id);
        return await AuthorizedClient(email);
    }

    protected async Task<User> CreateUserWithPermissionsAsync(string email, params string[] permissions)
    {
        var user = await CreateTestUser(email, Password);
        var role = await AclIntegrationUsers.AddRole(DbContext, $"cmt-{Guid.NewGuid():N}"[..16], priority: 400);
        foreach (var permission in permissions)
        {
            await AclIntegrationUsers.Grant(DbContext, role.Id, permission);
        }

        await AclIntegrationUsers.SetPrimaryRole(DbContext, user.Id, role.Id);
        return user;
    }

    protected Task<HttpClient> ClientForUser(User user) => AuthorizedClient(user.Email);

    protected async Task<HttpClient> AuthorizedClient(string email)
    {
        var client = Factory.CreateClient();
        var token = await GetAuthTokenWithClient(client, email, Password);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    protected async Task<SeededComment> SeedCommentAsync(
        string? authorEmail = null,
        string content = "Great print",
        bool hidden = false,
        bool moderated = false)
    {
        var author = await CreateTestUser(authorEmail, Password);
        var model = await ModelFactory.CreateTestModel("Comment model", "desc", author.Id);
        var comment = await AddCommentAsync(author, model.Id, content, hidden: hidden, moderated: moderated);
        return new SeededComment(comment, author, model);
    }

    protected async Task<EnhancedComment> AddCommentAsync(
        User author,
        Guid targetId,
        string content,
        Guid? parentId = null,
        bool hidden = false,
        bool moderated = false,
        DateTime? moderatedAt = null,
        CommentTargetType targetType = CommentTargetType.Model,
        int likes = 0,
        int dislikes = 0,
        DateTime? createdAt = null)
    {
        var now = createdAt ?? DateTime.UtcNow;
        var comment = new EnhancedComment
        {
            Id = Guid.NewGuid(),
            Content = content,
            AuthorId = author.Id,
            TargetId = targetId,
            TargetType = targetType,
            ParentCommentId = parentId,
            Likes = likes,
            Dislikes = dislikes,
            CreatedAt = now,
            CreatedById = author.Id,
            UpdatedAt = now,
            UpdatedById = author.Id
        };
        if (moderated)
        {
            comment.MarkAsModerated(author.Id, "seed");
            if (moderatedAt.HasValue)
            {
                comment.ModeratedAt = moderatedAt;
            }
        }

        if (hidden)
        {
            comment.IsHidden = true;
        }

        DbContext.EnhancedComments.Add(comment);
        await DbContext.SaveChangesAsync();
        return comment;
    }

    protected async Task SetCommentsAccess(bool enabled, FeatureDisabledMode mode)
    {
        var settings = await DbContext.ModelSettings.SingleAsync();
        settings.EnableModelComments = enabled;
        settings.CommentsDisabledMode = mode;
        await DbContext.SaveChangesAsync();
        ServiceScope.ServiceProvider.GetRequiredService<ISiteModelFeaturePolicy>().Invalidate();
    }

    protected async Task SetReporting(bool enabled, bool requireDetails)
    {
        var settings = await DbContext.ModelSettings.SingleAsync();
        settings.EnableModelReporting = enabled;
        settings.RequireReportDetails = requireDetails;
        await DbContext.SaveChangesAsync();
        ServiceScope.ServiceProvider.GetRequiredService<ISiteModelAdvancedPolicy>().Invalidate();
    }

    protected async Task RequireEmailVerificationAsync()
    {
        DbContext.SystemSettings.AddRange(
            new SystemSetting { Key = EmailSystemSettingKeys.EmailTransport, Value = nameof(EmailTransportKind.Log) },
            new SystemSetting { Key = EmailSystemSettingKeys.EmailFromAddress, Value = "noreply@polybucket.test" },
            new SystemSetting { Key = EmailSystemSettingKeys.EmailPublicBaseUrl, Value = "https://models.polybucket.test" },
            new SystemSetting { Key = EmailSystemSettingKeys.EmailRequireVerification, Value = "true" });
        await DbContext.SaveChangesAsync();
        ServiceScope.ServiceProvider.GetRequiredService<IEmailSettingsResolver>().Invalidate();
    }

    protected async Task<HttpClient> UnverifiedClient(User user)
    {
        user.EmailVerifiedAt = null;
        await DbContext.SaveChangesAsync();
        return await AuthorizedClient(user.Email);
    }

    protected async Task<EnhancedComment?> FindCommentAsync(Guid commentId)
    {
        DbContext.ChangeTracker.Clear();
        return await DbContext.EnhancedComments.AsNoTracking().FirstOrDefaultAsync(comment => comment.Id == commentId);
    }

    protected async Task<int> CountCommentReactionsAsync(Guid commentId)
    {
        DbContext.ChangeTracker.Clear();
        return await DbContext.CommentReactions.AsNoTracking().CountAsync(reaction => reaction.CommentId == commentId);
    }

    protected async Task AddCommentReactionAsync(Guid commentId, Guid userId, CommentReactionType type)
    {
        DbContext.CommentReactions.Add(new CommentReaction
        {
            Id = Guid.NewGuid(),
            CommentId = commentId,
            UserId = userId,
            Type = type,
            CreatedAt = DateTime.UtcNow
        });
        await DbContext.SaveChangesAsync();
    }

    protected Task<User> GetUserByEmailAsync(string email) =>
        DbContext.Users.AsNoTracking().SingleAsync(user => user.Email == email);

    protected async Task<int> CountNotificationsAsync(Guid userId, NotificationType type)
    {
        DbContext.ChangeTracker.Clear();
        return await DbContext.Notifications.AsNoTracking().CountAsync(notification => notification.UserId == userId && notification.Type == type);
    }

    protected async Task<int> CountReportsAsync(Guid commentId)
    {
        DbContext.ChangeTracker.Clear();
        return await DbContext.Reports.AsNoTracking().CountAsync(report => report.TargetId == commentId && report.Type == ReportType.Comment);
    }

    protected static object CommentBody(Guid targetId, string content, Guid? parentCommentId = null, string targetType = "Model") =>
        new { target = new { targetId, targetType }, content, parentCommentId };

    protected static async Task<JsonElement> ReadBody(HttpResponseMessage response)
    {
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return document.RootElement.Clone();
    }

    protected sealed record SeededComment(EnhancedComment Comment, User Author, Model Model);
}
