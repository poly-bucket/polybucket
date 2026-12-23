using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using PolyBucket.Api.Features.Comments.LikeComment.Domain;
using PolyBucket.Api.Features.Comments.LikeComment.Repository;
using PolyBucket.Api.Features.Comments.Plugins;
using PolyBucket.Api.Features.Notifications.Domain;
using PolyBucket.Api.Features.Reports.Domain;
using PolyBucket.Database.Entities.ACL;
using PolyBucket.Database.Entities.Collections;
using PolyBucket.Database.Entities.Collections.Enums;
using PolyBucket.Database.Entities.Comments;
using PolyBucket.Database.Entities.Models;
using PolyBucket.Database.Entities.Models.Enums;
using PolyBucket.Database.Entities.Reports;
using PolyBucket.Database.Persistence;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Comments.Plugins;

public class EnhancedCommentsPluginPolishTests : IDisposable
{
    private readonly PolyBucketDbContext _context;
    private readonly Mock<IReportingPlugin> _reporting = new();
    private readonly Mock<INotificationPublisher> _publisher = new();
    private readonly Mock<ILogger<EnhancedCommentsPlugin>> _logger = new();
    private readonly EnhancedCommentsPlugin _plugin;

    public EnhancedCommentsPluginPolishTests()
    {
        _context = new PolyBucketDbContext(new DbContextOptionsBuilder<PolyBucketDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);
        _publisher.Setup(p => p.PublishAsync(It.IsAny<NotificationRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _plugin = new EnhancedCommentsPlugin(
            _context,
            _reporting.Object,
            Mock.Of<ICommentReactionOperations>(),
            Mock.Of<ICommentReactionPersistence>(),
            _publisher.Object,
            _logger.Object);
    }

    [Fact(DisplayName = "When a comment is reported, SubmitReportAsync receives the categorized reason.")]
    public async Task ReportCommentAsync_PassesReasonToReportingPlugin()
    {
        // Arrange
        var author = await SeedUserAsync("report-author@test.com", "reportauthor");
        var reporter = await SeedUserAsync("reporter@test.com", "reporter");
        var model = await SeedModelAsync(author.Id);
        var comment = await _plugin.AddCommentAsync(CommentTarget.ForModel(model.Id), author.Id, "offensive");

        ReportReason? capturedReason = null;
        _reporting.Setup(r => r.SubmitReportAsync(ReportType.Comment, comment.Id, reporter.Id, It.IsAny<ReportReason>(), It.IsAny<string>()))
            .Callback<ReportType, Guid, Guid, ReportReason, string>((_, _, _, reason, _) => capturedReason = reason)
            .ReturnsAsync(CreateReport(comment.Id, reporter.Id, ReportReason.Spam, "details"));

        // Act
        var reported = await _plugin.ReportCommentAsync(comment.Id, reporter.Id, ReportReason.Spam, "details");

        // Assert
        reported.ShouldBeTrue();
        capturedReason.ShouldBe(ReportReason.Spam);
    }

    [Fact(DisplayName = "When report submission throws, ReportCommentAsync logs and returns false.")]
    public async Task ReportCommentAsync_SubmitFailure_ReturnsFalseAndLogs()
    {
        // Arrange
        var author = await SeedUserAsync("fail-author@test.com", "failauthor");
        var reporter = await SeedUserAsync("fail-reporter@test.com", "failreporter");
        var model = await SeedModelAsync(author.Id);
        var comment = await _plugin.AddCommentAsync(CommentTarget.ForModel(model.Id), author.Id, "text");
        _reporting.Setup(r => r.SubmitReportAsync(ReportType.Comment, comment.Id, reporter.Id, ReportReason.Other, It.IsAny<string>()))
            .ThrowsAsync(new InvalidOperationException("report failed"));

        // Act
        var reported = await _plugin.ReportCommentAsync(comment.Id, reporter.Id, ReportReason.Other, "details");

        // Assert
        reported.ShouldBeFalse();
        _logger.Verify(
            x => x.Log(
                LogLevel.Error,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((state, _) => state.ToString()!.Contains("Failed to submit report")),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    [Fact(DisplayName = "When an admin bulk-deletes comments, an information log records the actor and count.")]
    public async Task DeleteAllCommentsForTargetAsync_LogsActorAndCount()
    {
        // Arrange
        var author = await SeedUserAsync("bulk-author@test.com", "bulkauthor");
        var adminId = Guid.NewGuid();
        var model = await SeedModelAsync(author.Id);
        await _plugin.AddCommentAsync(CommentTarget.ForModel(model.Id), author.Id, "one");
        await _plugin.AddCommentAsync(CommentTarget.ForModel(model.Id), author.Id, "two");

        // Act
        await _plugin.DeleteAllCommentsForTargetAsync(CommentTarget.ForModel(model.Id), adminId);

        // Assert
        _logger.Verify(
            x => x.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((state, _) =>
                    state.ToString()!.Contains("Deleted 2 comments")
                    && state.ToString()!.Contains(adminId.ToString())),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    [Fact(DisplayName = "When someone comments on a profile, the profile owner receives a notification with a profile link.")]
    public async Task AddCommentAsync_OnProfile_NotifiesOwnerWithActionUrl()
    {
        // Arrange
        var owner = await SeedUserAsync("profile-owner@test.com", "profileowner");
        var commenter = await SeedUserAsync("profile-commenter@test.com", "visitor");

        // Act
        await _plugin.AddCommentAsync(CommentTarget.ForUserProfile(owner.Id), commenter.Id, "Nice profile");

        // Assert
        _publisher.Verify(
            p => p.PublishAsync(
                It.Is<NotificationRequest>(r =>
                    r.Type == NotificationType.CommentAdded
                    && r.RecipientUserId == owner.Id
                    && r.ActionUrl == "/profile/profileowner"),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact(DisplayName = "When someone comments on a collection, the collection owner receives a notification with a collection link.")]
    public async Task AddCommentAsync_OnCollection_NotifiesOwnerWithActionUrl()
    {
        // Arrange
        var owner = await SeedUserAsync("collection-owner@test.com", "colowner");
        var commenter = await SeedUserAsync("collection-commenter@test.com", "colvisitor");
        var collection = await SeedCollectionAsync(owner.Id, "My picks");

        // Act
        await _plugin.AddCommentAsync(CommentTarget.ForCollection(collection.Id), commenter.Id, "Great list");

        // Assert
        _publisher.Verify(
            p => p.PublishAsync(
                It.Is<NotificationRequest>(r =>
                    r.Type == NotificationType.CommentAdded
                    && r.RecipientUserId == owner.Id
                    && r.ActionUrl == $"/collections/{collection.Id}"),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact(DisplayName = "When a comment targets a report entity, creation is rejected as unsupported.")]
    public async Task AddCommentAsync_ReportTarget_ThrowsUnsupported()
    {
        // Arrange
        var author = await SeedUserAsync("report-target@test.com", "reporttarget");

        // Act
        var act = () => _plugin.AddCommentAsync(CommentTarget.ForReport(Guid.NewGuid()), author.Id, "discussion");

        // Assert
        var error = await Should.ThrowAsync<InvalidOperationException>(act);
        error.Message.ShouldContain("not supported");
    }

    private static Report CreateReport(Guid targetId, Guid reporterId, ReportReason reason, string description) =>
        new()
        {
            Id = Guid.NewGuid(),
            Type = ReportType.Comment,
            TargetId = targetId,
            ReporterId = reporterId,
            Reason = reason,
            Description = description,
            IsResolved = false,
            Resolution = string.Empty,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            CreatedById = reporterId,
            UpdatedById = reporterId
        };

    private async Task<User> SeedUserAsync(string email, string username)
    {
        var role = await _context.Roles.FirstOrDefaultAsync(r => r.Name == "User");
        if (role == null)
        {
            role = new Role
            {
                Id = Guid.NewGuid(),
                Name = "User",
                IsActive = true,
                IsDefault = true,
                IsSystemRole = true,
                CanBeDeleted = false,
                Priority = 100
            };
            _context.Roles.Add(role);
            await _context.SaveChangesAsync();
        }

        var salt = BCrypt.Net.BCrypt.GenerateSalt(4);
        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = email,
            Username = username,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("pass", salt),
            Salt = salt,
            RoleId = role.Id,
            EmailVerifiedAt = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            CreatedById = Guid.Empty,
            UpdatedById = Guid.Empty
        };
        UserRoleMembership.EnsurePrimaryMembership(user);
        _context.Users.Add(user);
        await _context.SaveChangesAsync();
        return user;
    }

    private async Task<Model> SeedModelAsync(Guid authorId)
    {
        var model = new Model
        {
            Id = Guid.NewGuid(),
            Name = "Polish model",
            Description = "desc",
            AuthorId = authorId,
            Privacy = PrivacySettings.Public,
            License = LicenseTypes.MIT,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            CreatedById = authorId,
            UpdatedById = authorId
        };
        _context.Models.Add(model);
        await _context.SaveChangesAsync();
        return model;
    }

    private async Task<Collection> SeedCollectionAsync(Guid ownerId, string name)
    {
        var collection = new Collection
        {
            Id = Guid.NewGuid(),
            Name = name,
            OwnerId = ownerId,
            Visibility = CollectionVisibility.Public,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            CreatedById = ownerId,
            UpdatedById = ownerId
        };
        _context.Collections.Add(collection);
        await _context.SaveChangesAsync();
        return collection;
    }

    public void Dispose() => _context.Dispose();
}