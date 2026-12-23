using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using PolyBucket.Api.Features.Comments.LikeComment.Domain;
using PolyBucket.Api.Features.Comments.LikeComment.Repository;
using PolyBucket.Api.Features.Comments.Plugins;
using PolyBucket.Api.Features.Notifications.Domain;
using PolyBucket.Api.Features.Reports.Domain;
using PolyBucket.Database.Entities.ACL;
using PolyBucket.Database.Entities.Models;
using PolyBucket.Database.Entities.Models.Enums;
using PolyBucket.Database.Persistence;
using PolyBucket.Api.Features.ACL.Domain;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Comments.Plugins;

public class EnhancedCommentsPluginMentionTests : IDisposable
{
    private readonly PolyBucketDbContext _context;
    private readonly Mock<INotificationPublisher> _publisher = new();
    private readonly EnhancedCommentsPlugin _plugin;

    public EnhancedCommentsPluginMentionTests()
    {
        _context = new PolyBucketDbContext(new DbContextOptionsBuilder<PolyBucketDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);
        _plugin = new EnhancedCommentsPlugin(
            _context,
            Mock.Of<IReportingPlugin>(),
            Mock.Of<ICommentReactionOperations>(),
            Mock.Of<ICommentReactionPersistence>(),
            _publisher.Object,
            NullLogger<EnhancedCommentsPlugin>.Instance);
    }

    [Fact(DisplayName = "When mention notification publish fails, the comment is still saved.")]
    public async Task AddCommentAsync_MentionPublishFails_StillPersistsComment()
    {
        // Arrange
        var modelOwner = await SeedUserAsync("owner@test.com", "modelowner");
        var commenter = await SeedUserAsync("commenter@test.com", "commenter");
        await SeedUserAsync("cody@test.com", "Cody");
        var model = await SeedModelAsync(modelOwner.Id);
        _publisher.Setup(p => p.PublishAsync(It.IsAny<NotificationRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _publisher.Setup(p => p.PublishAsync(
                It.Is<NotificationRequest>(r => r.Type == NotificationType.UserMentioned),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("publish failed"));

        // Act
        var comment = await _plugin.AddCommentAsync(
            CommentTarget.ForModel(model.Id),
            commenter.Id,
            "Hey @cody check this");

        // Assert
        _context.ChangeTracker.Clear();
        var stored = await _context.EnhancedComments.AsNoTracking().SingleAsync(c => c.Id == comment.Id);
        stored.Content.ShouldBe("Hey @cody check this");
    }

    [Fact(DisplayName = "When a mention matches one user case-insensitively, one UserMentioned notification is published.")]
    public async Task AddCommentAsync_UniqueCaseInsensitiveMention_PublishesOnce()
    {
        // Arrange
        var modelOwner = await SeedUserAsync("owner2@test.com", "owner2");
        var commenter = await SeedUserAsync("commenter2@test.com", "commenter2");
        var cody = await SeedUserAsync("cody2@test.com", "Cody");
        var model = await SeedModelAsync(modelOwner.Id);
        _publisher.Setup(p => p.PublishAsync(It.IsAny<NotificationRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        await _plugin.AddCommentAsync(
            CommentTarget.ForModel(model.Id),
            commenter.Id,
            "Thanks @cody");

        // Assert
        _publisher.Verify(
            p => p.PublishAsync(
                It.Is<NotificationRequest>(r => r.Type == NotificationType.UserMentioned && r.RecipientUserId == cody.Id),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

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
            Name = "Mention model",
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

    public void Dispose() => _context.Dispose();
}