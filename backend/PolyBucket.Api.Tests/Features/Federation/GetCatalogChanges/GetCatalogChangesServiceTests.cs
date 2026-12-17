using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Moq;
using PolyBucket.Api.Features.Federation.GetCatalogChanges.Http;
using PolyBucket.Api.Features.Federation.GetCatalogChanges.Domain;
using PolyBucket.Api.Features.Federation.GetCatalogChanges.Repository;
using PolyBucket.Api.Features.Federation.Services;
using PolyBucket.Database.Entities.Federation;
using PolyBucket.Database.Entities.Models;
using PolyBucket.Database.Persistence;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Federation.GetCatalogChanges;

public class GetCatalogChangesServiceTests
{
    [Fact(DisplayName = "GetChanges returns 401 when peer JWT validation fails.")]
    public async Task GetChanges_InvalidToken_ReturnsUnauthorized()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<PolyBucketDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        using var context = new PolyBucketDbContext(options);
        var repository = new GetCatalogChangesRepository(context);
        var validator = new Mock<IFederationPeerTokenValidator>();
        validator.Setup(v => v.ValidateAuthorizationHeaderAsync(It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((FederatedInstance?)null);

        var service = new GetCatalogChangesService(repository, validator.Object);

        // Act
        var result = await service.GetChangesAsync(DateTime.UtcNow.AddHours(-1), "Bearer invalid");

        // Assert
        result.Result.ShouldBeOfType<UnauthorizedObjectResult>();
    }

    [Fact(DisplayName = "GetChanges returns only public local models modified or created since the given timestamp.")]
    public async Task GetChanges_ValidToken_ReturnsOnlyPublicLocalChanges()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<PolyBucketDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        using var context = new PolyBucketDbContext(options);
        var since = DateTime.UtcNow.AddHours(-2);
        var author = new User
        {
            Id = Guid.NewGuid(),
            Username = "bob",
            Email = "bob@example.com",
            PasswordHash = "x",
            Salt = "x"
        };
        context.Users.Add(author);

        context.Models.AddRange(
            new Model
            {
                Id = Guid.NewGuid(),
                Name = "New Public",
                AuthorId = author.Id,
                IsPublic = true,
                IsFederated = false,
                CreatedAt = DateTime.UtcNow.AddHours(-1)
            },
            new Model
            {
                Id = Guid.NewGuid(),
                Name = "New Private",
                AuthorId = author.Id,
                IsPublic = false,
                IsFederated = false,
                CreatedAt = DateTime.UtcNow.AddHours(-1)
            },
            new Model
            {
                Id = Guid.NewGuid(),
                Name = "New Federated",
                AuthorId = author.Id,
                IsPublic = true,
                IsFederated = true,
                CreatedAt = DateTime.UtcNow.AddHours(-1)
            });
        await context.SaveChangesAsync();

        var repository = new GetCatalogChangesRepository(context);
        var validator = new Mock<IFederationPeerTokenValidator>();
        validator.Setup(v => v.ValidateAuthorizationHeaderAsync("Bearer valid-jwt", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FederatedInstance { Id = Guid.NewGuid(), Status = FederationStatus.Active, IsEnabled = true });

        var service = new GetCatalogChangesService(repository, validator.Object);

        // Act
        var result = await service.GetChangesAsync(since, "Bearer valid-jwt");

        // Assert
        var ok = result.Result.ShouldBeOfType<OkObjectResult>();
        var response = ok.Value.ShouldBeOfType<CatalogChangesResponse>();
        response.NewModels.ShouldBe(1);
        response.Models.Count.ShouldBe(1);
    }

    [Fact(DisplayName = "GetChanges returns created, updated, and deleted public local models.")]
    public async Task GetChanges_ReturnsCreatedUpdatedAndDeleted()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<PolyBucketDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        using var context = new PolyBucketDbContext(options);
        var since = DateTime.UtcNow.AddHours(-2);
        var authorId = Guid.NewGuid();
        context.Users.Add(new User
        {
            Id = authorId,
            Username = "bob",
            Email = "bob@example.com",
            PasswordHash = "x",
            Salt = "x"
        });

        var createdId = Guid.NewGuid();
        var updatedId = Guid.NewGuid();
        var deletedId = Guid.NewGuid();
        context.Models.AddRange(
            new Model
            {
                Id = createdId,
                Name = "Created",
                AuthorId = authorId,
                IsPublic = true,
                IsFederated = false,
                CreatedAt = DateTime.UtcNow.AddHours(-1)
            },
            new Model
            {
                Id = updatedId,
                Name = "Updated",
                AuthorId = authorId,
                IsPublic = true,
                IsFederated = false,
                CreatedAt = DateTime.UtcNow.AddDays(-2),
                UpdatedAt = DateTime.UtcNow.AddHours(-1)
            },
            new Model
            {
                Id = deletedId,
                Name = "Deleted",
                AuthorId = authorId,
                IsPublic = true,
                IsFederated = false,
                CreatedAt = DateTime.UtcNow.AddDays(-2),
                DeletedAt = DateTime.UtcNow.AddHours(-1)
            });
        await context.SaveChangesAsync();

        var repository = new GetCatalogChangesRepository(context);
        var validator = new Mock<IFederationPeerTokenValidator>();
        validator.Setup(v => v.ValidateAuthorizationHeaderAsync("Bearer valid-jwt", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FederatedInstance { Id = Guid.NewGuid(), Status = FederationStatus.Active, IsEnabled = true });
        var service = new GetCatalogChangesService(repository, validator.Object);

        // Act
        var result = await service.GetChangesAsync(since, "Bearer valid-jwt");

        // Assert
        var ok = result.Result.ShouldBeOfType<OkObjectResult>();
        var response = ok.Value.ShouldBeOfType<CatalogChangesResponse>();
        response.NewModels.ShouldBe(1);
        response.UpdatedModels.ShouldBe(1);
        response.DeletedModels.ShouldBe(1);
        response.Models.Count.ShouldBe(3);
        response.Models.ShouldContain(c => c.Id == deletedId.ToString() && c.Action == "deleted");
    }
}
