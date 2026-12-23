using System.Linq;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using PolyBucket.Api.Features.Notifications.Domain;
using PolyBucket.Database.Entities.Collections;
using PolyBucket.Database.Entities.Collections.Enums;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Comments;

[Collection("TestCollection")]
public class CommentTargetNotificationIntegrationTests : CommentsIntegrationTest
{
    public CommentTargetNotificationIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When a user comments on another profile, the profile owner receives a notification with a profile link.")]
    public async Task CreateComment_OnProfile_NotifiesOwnerWithActionUrl()
    {
        // Arrange
        await ResetStateAsync();
        var owner = await CreateTestUser("profile-notify-owner@test.com", Password);
        owner.Username = "notifyowner";
        var commenter = await CreateTestUser("profile-notify-commenter@test.com", Password);
        await DbContext.SaveChangesAsync();
        using var client = await AuthorizedClient(commenter.Email);

        // Act
        var response = await client.PostAsJsonAsync("/api/comments", new
        {
            target = new { targetId = owner.Id, targetType = "UserProfile" },
            content = "Hello on your wall"
        });

        // Assert
        response.IsSuccessStatusCode.ShouldBeTrue();
        var notification = await DbContext.Notifications.AsNoTracking()
            .SingleAsync(n => n.UserId == owner.Id && n.Type == NotificationType.CommentAdded);
        notification.ActionUrl.ShouldBe("/profile/notifyowner");
    }

    [Fact(DisplayName = "When a user comments on a public collection, the collection owner receives a notification with a collection link.")]
    public async Task CreateComment_OnCollection_NotifiesOwnerWithActionUrl()
    {
        // Arrange
        await ResetStateAsync();
        var owner = await CreateTestUser("collection-notify-owner@test.com", Password);
        var commenter = await CreateTestUser("collection-notify-commenter@test.com", Password);
        var collection = new Collection
        {
            Id = Guid.NewGuid(),
            Name = "Notify collection",
            OwnerId = owner.Id,
            Visibility = CollectionVisibility.Public,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            CreatedById = owner.Id,
            UpdatedById = owner.Id
        };
        DbContext.Collections.Add(collection);
        await DbContext.SaveChangesAsync();
        using var client = await AuthorizedClient(commenter.Email);

        // Act
        var response = await client.PostAsJsonAsync("/api/comments", new
        {
            target = new { targetId = collection.Id, targetType = "Collection" },
            content = "Nice picks"
        });

        // Assert
        response.IsSuccessStatusCode.ShouldBeTrue();
        var notification = await DbContext.Notifications.AsNoTracking()
            .SingleAsync(n => n.UserId == owner.Id && n.Type == NotificationType.CommentAdded);
        notification.ActionUrl.ShouldBe($"/collections/{collection.Id}");
    }
}