using Microsoft.EntityFrameworkCore;
using PolyBucket.Api.Features.ModelModeration.GetApprovedModels.Repository;
using PolyBucket.Database.Entities.Models.Enums;
using Shouldly;
using System;
using System.Threading.Tasks;
using Xunit;

namespace PolyBucket.Api.Tests.Features.ModelModeration;

public class GetApprovedModelsRepositoryTests : IDisposable
{
    private readonly PolyBucketDbContext _context;
    private readonly GetApprovedModelsRepository _repository;

    public GetApprovedModelsRepositoryTests()
    {
        var options = new DbContextOptionsBuilder<PolyBucketDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _context = new PolyBucketDbContext(options);
        _repository = new GetApprovedModelsRepository(_context);
    }

    [Fact(DisplayName = "The approved list includes a human approval and excludes a row with no reviewer.")]
    public async Task GetApprovedAsync_ExcludesRowsWithNoReviewer()
    {
        // Arrange
        var authorId = Guid.NewGuid();
        var reviewerId = Guid.NewGuid();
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

        var humanApproved = new Model
        {
            Id = Guid.NewGuid(),
            Name = "Reviewed",
            Description = "A person approved this model",
            AuthorId = authorId,
            CreatedAt = new DateTime(2026, 11, 20, 9, 30, 0, DateTimeKind.Utc),
            Privacy = PrivacySettings.Public,
            IsPublic = true
        };
        var autoApproved = new Model
        {
            Id = Guid.NewGuid(),
            Name = "Automatic",
            Description = "No reviewer",
            AuthorId = authorId,
            Privacy = PrivacySettings.Public,
            IsPublic = true
        };
        var pending = new Model
        {
            Id = Guid.NewGuid(),
            Name = "Waiting",
            Description = "Still pending",
            AuthorId = authorId,
            Privacy = PrivacySettings.Public,
            IsPublic = false
        };
        var older = new Model
        {
            Id = Guid.NewGuid(),
            Name = "Older",
            Description = "Approved earlier",
            AuthorId = authorId,
            Privacy = PrivacySettings.Public,
            IsPublic = true
        };

        _context.Models.AddRange(humanApproved, autoApproved, pending, older);
        _context.ModelModerationRecords.AddRange(
            new ModelModerationRecord
            {
                Id = Guid.NewGuid(),
                ModelId = humanApproved.Id,
                Status = ModelModerationStatus.Approved,
                ReviewedAt = new DateTime(2026, 12, 2, 18, 0, 0, DateTimeKind.Utc),
                ReviewedByUserId = reviewerId
            },
            new ModelModerationRecord
            {
                Id = Guid.NewGuid(),
                ModelId = older.Id,
                Status = ModelModerationStatus.Approved,
                ReviewedAt = new DateTime(2026, 12, 1, 18, 0, 0, DateTimeKind.Utc),
                ReviewedByUserId = reviewerId
            },
            new ModelModerationRecord
            {
                Id = Guid.NewGuid(),
                ModelId = autoApproved.Id,
                Status = ModelModerationStatus.Approved,
                ReviewedAt = new DateTime(2026, 12, 2, 19, 0, 0, DateTimeKind.Utc)
            },
            new ModelModerationRecord
            {
                Id = Guid.NewGuid(),
                ModelId = pending.Id,
                Status = ModelModerationStatus.Pending
            });
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetApprovedAsync(1, 20);

        // Assert
        result.TotalCount.ShouldBe(2);
        result.Items.Count.ShouldBe(2);
        result.Items[0].Name.ShouldBe("Reviewed");
        result.Items[0].AuthorUsername.ShouldBe("author");
        result.Items[0].CreatedAt.ShouldBe(new DateTime(2026, 11, 20, 9, 30, 0, DateTimeKind.Utc));
        result.Items[0].ReviewedByUsername.ShouldBe("ada");
        result.Items[1].Name.ShouldBe("Older");
    }

    [Fact(DisplayName = "A soft-deleted approved model is absent from the approved list.")]
    public async Task GetApprovedAsync_ExcludesDeletedModels()
    {
        // Arrange
        var authorId = Guid.NewGuid();
        var reviewerId = Guid.NewGuid();
        _context.Users.AddRange(
            new User { Id = authorId, Email = "author@test.com", Username = "author", PasswordHash = "x", Salt = "x" },
            new User { Id = reviewerId, Email = "reviewer@test.com", Username = "ada", PasswordHash = "x", Salt = "x" });
        var deleted = new Model
        {
            Id = Guid.NewGuid(),
            Name = "Deleted Approved",
            Description = "Gone",
            AuthorId = authorId,
            Privacy = PrivacySettings.Public,
            DeletedAt = DateTime.UtcNow
        };
        _context.Models.Add(deleted);
        _context.ModelModerationRecords.Add(new ModelModerationRecord
        {
            Id = Guid.NewGuid(),
            ModelId = deleted.Id,
            Status = ModelModerationStatus.Approved,
            ReviewedByUserId = reviewerId,
            ReviewedAt = DateTime.UtcNow
        });
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetApprovedAsync(1, 20);

        // Assert
        result.TotalCount.ShouldBe(0);
        result.Items.ShouldBeEmpty();
    }

    [Fact(DisplayName = "A page past the last page is empty and keeps the total count.")]
    public async Task GetApprovedAsync_PagePastEnd_ReturnsEmptyPage()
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
            Name = "Reviewed",
            Description = "Approved",
            AuthorId = authorId,
            Privacy = PrivacySettings.Public
        };
        _context.Models.Add(model);
        _context.ModelModerationRecords.Add(new ModelModerationRecord
        {
            Id = Guid.NewGuid(),
            ModelId = model.Id,
            Status = ModelModerationStatus.Approved,
            ReviewedByUserId = reviewerId,
            ReviewedAt = DateTime.UtcNow
        });
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetApprovedAsync(2, 20);

        // Assert
        result.Items.ShouldBeEmpty();
        result.TotalCount.ShouldBe(1);
    }

    public void Dispose()
    {
        _context.Dispose();
    }
}
