using Microsoft.EntityFrameworkCore;
using PolyBucket.Database.Entities.Models;
using PolyBucket.Database.Entities.Models.Enums;
using PolyBucket.Database.Persistence;
using PolyBucket.Api.Features.ModelModeration.Domain;
using PolyBucket.Api.Features.ModelModeration.GetModelsAwaitingModeration.Repository;
using Shouldly;
using System;
using System.Threading.Tasks;
using Xunit;

namespace PolyBucket.Api.Tests.Features.ModelModeration;

public class GetModelsAwaitingModerationRepositoryTests : IDisposable
{
    private readonly PolyBucketDbContext _context;
    private readonly GetModelsAwaitingModerationRepository _repository;

    public GetModelsAwaitingModerationRepositoryTests()
    {
        var options = new DbContextOptionsBuilder<PolyBucketDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _context = new PolyBucketDbContext(options);
        _repository = new GetModelsAwaitingModerationRepository(_context);
    }

    [Fact]
    public async Task GetPendingAsync_ReturnsOnlyPendingModels()
    {
        // Arrange
        var authorId = Guid.NewGuid();
        _context.Users.Add(new User
        {
            Id = authorId,
            Email = "author@test.com",
            Username = "author",
            PasswordHash = "x",
            Salt = "x"
        });

        var pendingModel = new Model
        {
            Id = Guid.NewGuid(),
            Name = "Pending",
            Description = "Pending model",
            AuthorId = authorId,
            Privacy = PrivacySettings.Public,
            IsPublic = false
        };
        var approvedModel = new Model
        {
            Id = Guid.NewGuid(),
            Name = "Approved",
            Description = "Approved model",
            AuthorId = authorId,
            Privacy = PrivacySettings.Public,
            IsPublic = true
        };

        _context.Models.AddRange(pendingModel, approvedModel);
        _context.ModelModerationRecords.AddRange(
            new ModelModerationRecord { Id = Guid.NewGuid(), ModelId = pendingModel.Id, Status = ModelModerationStatus.Pending },
            new ModelModerationRecord { Id = Guid.NewGuid(), ModelId = approvedModel.Id, Status = ModelModerationStatus.Approved });
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetPendingAsync(1, 20);

        // Assert
        result.TotalCount.ShouldBe(1);
        result.Items.Count.ShouldBe(1);
        result.Items[0].Name.ShouldBe("Pending");
        result.Items[0].UserName.ShouldBe("author");
    }

    [Fact(DisplayName = "A soft-deleted pending model is absent from the queue.")]
    public async Task GetPendingAsync_ExcludesDeletedModels()
    {
        // Arrange
        var authorId = Guid.NewGuid();
        _context.Users.Add(new User
        {
            Id = authorId,
            Email = "author@test.com",
            Username = "author",
            PasswordHash = "x",
            Salt = "x"
        });
        var deleted = new Model
        {
            Id = Guid.NewGuid(),
            Name = "Deleted Pending",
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
            Status = ModelModerationStatus.Pending
        });
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetPendingAsync(1, 20);

        // Assert
        result.TotalCount.ShouldBe(0);
        result.Items.ShouldBeEmpty();
    }

    [Fact(DisplayName = "A page past the last page is empty and keeps the total count.")]
    public async Task GetPendingAsync_PagePastEnd_ReturnsEmptyPage()
    {
        // Arrange
        var authorId = Guid.NewGuid();
        _context.Users.Add(new User
        {
            Id = authorId,
            Email = "author@test.com",
            Username = "author",
            PasswordHash = "x",
            Salt = "x"
        });
        var pending = new Model
        {
            Id = Guid.NewGuid(),
            Name = "Pending",
            Description = "Still waiting",
            AuthorId = authorId,
            Privacy = PrivacySettings.Public
        };
        _context.Models.Add(pending);
        _context.ModelModerationRecords.Add(new ModelModerationRecord
        {
            Id = Guid.NewGuid(),
            ModelId = pending.Id,
            Status = ModelModerationStatus.Pending
        });
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetPendingAsync(2, 20);

        // Assert
        result.Items.ShouldBeEmpty();
        result.TotalCount.ShouldBe(1);
    }

    public void Dispose()
    {
        _context.Dispose();
    }
}
