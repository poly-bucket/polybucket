using Microsoft.EntityFrameworkCore;
using PolyBucket.Api.Features.ModelModeration.GetRejectedModels.Repository;
using PolyBucket.Database.Entities.Models.Enums;
using Shouldly;
using System;
using System.Threading.Tasks;
using Xunit;

namespace PolyBucket.Api.Tests.Features.ModelModeration;

public class GetRejectedModelsRepositoryTests : IDisposable
{
    private readonly PolyBucketDbContext _context;
    private readonly GetRejectedModelsRepository _repository;

    public GetRejectedModelsRepositoryTests()
    {
        var options = new DbContextOptionsBuilder<PolyBucketDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _context = new PolyBucketDbContext(options);
        _repository = new GetRejectedModelsRepository(_context);
    }

    [Fact(DisplayName = "The rejected list includes the upload date, the reviewer, and the reason.")]
    public async Task GetRejectedAsync_ReturnsRejectionRecord()
    {
        // Arrange
        var authorId = Guid.NewGuid();
        var reviewerId = Guid.NewGuid();
        var uploadedAt = new DateTime(2026, 11, 18, 8, 15, 0, DateTimeKind.Utc);
        var rejectedAt = new DateTime(2026, 11, 19, 16, 40, 0, DateTimeKind.Utc);

        _context.Users.AddRange(
            new User
            {
                Id = authorId,
                Email = "author@test.com",
                Username = "author",
                PasswordHash = "x",
                Salt = "x"
            },
            new User
            {
                Id = reviewerId,
                Email = "reviewer@test.com",
                Username = "ada",
                PasswordHash = "x",
                Salt = "x"
            });

        var turnedAway = new Model
        {
            Id = Guid.NewGuid(),
            Name = "Loose joint",
            Description = "Rejected for a broken mesh",
            AuthorId = authorId,
            CreatedAt = uploadedAt,
            Privacy = PrivacySettings.Public,
            IsPublic = false
        };
        var waiting = new Model
        {
            Id = Guid.NewGuid(),
            Name = "Waiting",
            Description = "Still pending",
            AuthorId = authorId,
            Privacy = PrivacySettings.Public,
            IsPublic = false
        };
        var removed = new Model
        {
            Id = Guid.NewGuid(),
            Name = "Removed",
            Description = "Deleted model",
            AuthorId = authorId,
            Privacy = PrivacySettings.Public,
            IsPublic = false,
            DeletedAt = rejectedAt
        };

        _context.Models.AddRange(turnedAway, waiting, removed);
        _context.ModelModerationRecords.AddRange(
            new ModelModerationRecord
            {
                Id = Guid.NewGuid(),
                ModelId = turnedAway.Id,
                Status = ModelModerationStatus.Rejected,
                ReviewedAt = rejectedAt,
                ReviewedByUserId = reviewerId,
                RejectionReason = "The mesh is not manifold."
            },
            new ModelModerationRecord
            {
                Id = Guid.NewGuid(),
                ModelId = waiting.Id,
                Status = ModelModerationStatus.Pending
            },
            new ModelModerationRecord
            {
                Id = Guid.NewGuid(),
                ModelId = removed.Id,
                Status = ModelModerationStatus.Rejected,
                ReviewedAt = rejectedAt,
                ReviewedByUserId = reviewerId,
                RejectionReason = "Removed from the library."
            });
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetRejectedAsync(1, 20);

        // Assert
        result.TotalCount.ShouldBe(1);
        result.Items.Count.ShouldBe(1);
        result.Items[0].Name.ShouldBe("Loose joint");
        result.Items[0].AuthorUsername.ShouldBe("author");
        result.Items[0].CreatedAt.ShouldBe(uploadedAt);
        result.Items[0].ReviewedAt.ShouldBe(rejectedAt);
        result.Items[0].ReviewedByUsername.ShouldBe("ada");
        result.Items[0].RejectionReason.ShouldBe("The mesh is not manifold.");
    }

    [Fact(DisplayName = "A page past the last page is empty and keeps the total count.")]
    public async Task GetRejectedAsync_PagePastEnd_ReturnsEmptyPage()
    {
        // Arrange
        var authorId = Guid.NewGuid();
        var reviewerId = Guid.NewGuid();
        _context.Users.AddRange(
            new User { Id = authorId, Email = "author@test.com", Username = "author", PasswordHash = "x", Salt = "x" },
            new User { Id = reviewerId, Email = "reviewer@test.com", Username = "ada", PasswordHash = "x", Salt = "x" });
        var model = new Model
        {
            Id = Guid.NewGuid(),
            Name = "Rejected",
            Description = "Turned away",
            AuthorId = authorId,
            Privacy = PrivacySettings.Public
        };
        _context.Models.Add(model);
        _context.ModelModerationRecords.Add(new ModelModerationRecord
        {
            Id = Guid.NewGuid(),
            ModelId = model.Id,
            Status = ModelModerationStatus.Rejected,
            ReviewedByUserId = reviewerId,
            ReviewedAt = DateTime.UtcNow,
            RejectionReason = "Broken mesh"
        });
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetRejectedAsync(2, 20);

        // Assert
        result.Items.ShouldBeEmpty();
        result.TotalCount.ShouldBe(1);
    }

    public void Dispose()
    {
        _context.Dispose();
    }
}
