using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Moq;
using PolyBucket.Api.Features.Federation.GetCatalog.Domain;
using PolyBucket.Api.Features.Federation.GetCatalog.Http;
using PolyBucket.Api.Features.Federation.GetCatalog.Repository;
using PolyBucket.Api.Features.Federation.Services;
using PolyBucket.Database.Entities.Federation;
using PolyBucket.Database.Entities.Models;
using PolyBucket.Database.Persistence;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Federation.GetCatalog;

public class GetCatalogServiceTests
{
    [Fact(DisplayName = "GetCatalog returns 401 when peer JWT validation fails.")]
    public async Task GetCatalog_InvalidToken_ReturnsUnauthorized()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<PolyBucketDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        using var context = new PolyBucketDbContext(options);
        var repository = new GetCatalogRepository(context);
        var identity = new Mock<IFederationInstanceIdentity>();
        var validator = new Mock<IFederationPeerTokenValidator>();
        validator.Setup(v => v.ValidateAuthorizationHeaderAsync(It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((FederatedInstance?)null);

        var service = new GetCatalogService(repository, identity.Object, validator.Object);

        // Act
        var result = await service.GetCatalogAsync(1, 50, null, "Bearer fake");

        // Assert
        result.Result.ShouldBeOfType<UnauthorizedObjectResult>();
    }

    [Fact(DisplayName = "GetCatalog returns only public local models with real file counts, sizes, and file metadata.")]
    public async Task GetCatalog_ValidToken_ReturnsPublicLocalModelsWithFiles()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<PolyBucketDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        using var context = new PolyBucketDbContext(options);

        var author = new User
        {
            Id = Guid.NewGuid(),
            Username = "alice",
            Email = "alice@example.com",
            PasswordHash = "x",
            Salt = "x"
        };
        context.Users.Add(author);

        var publicModelId = Guid.NewGuid();
        var publicModel = new Model
        {
            Id = publicModelId,
            Name = "Public Widget",
            Description = "Ready to share",
            AuthorId = author.Id,
            Author = author,
            IsPublic = true,
            IsFederated = false,
            ThumbnailUrl = $"models/{publicModelId}/thumb.png",
            CreatedAt = DateTime.UtcNow,
            Files = new List<ModelFile>
            {
                new()
                {
                    Id = Guid.NewGuid(),
                    ModelId = publicModelId,
                    Name = "widget.stl",
                    Path = $"models/{publicModelId}/widget.stl",
                    Size = 2048,
                    MimeType = "model/stl"
                },
                new()
                {
                    Id = Guid.NewGuid(),
                    ModelId = publicModelId,
                    Name = "thumb.png",
                    Path = $"models/{publicModelId}/thumb.png",
                    Size = 512,
                    MimeType = "image/png"
                }
            }
        };

        var privateModel = new Model
        {
            Id = Guid.NewGuid(),
            Name = "Private Model",
            AuthorId = author.Id,
            Author = author,
            IsPublic = false,
            IsFederated = false,
            CreatedAt = DateTime.UtcNow
        };

        var federatedModel = new Model
        {
            Id = Guid.NewGuid(),
            Name = "Federated Copy",
            AuthorId = author.Id,
            Author = author,
            IsPublic = true,
            IsFederated = true,
            CreatedAt = DateTime.UtcNow
        };

        context.Models.AddRange(publicModel, privateModel, federatedModel);
        await context.SaveChangesAsync();

        var repository = new GetCatalogRepository(context);
        var identity = new Mock<IFederationInstanceIdentity>();
        identity.Setup(i => i.GetSnapshotAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FederationInstanceIdentitySnapshot(
                Guid.NewGuid(),
                "Local Site",
                "Desc",
                "admin@local.example",
                "https://local.example",
                true));

        var validator = new Mock<IFederationPeerTokenValidator>();
        validator.Setup(v => v.ValidateAuthorizationHeaderAsync("Bearer valid-jwt", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FederatedInstance { Id = Guid.NewGuid(), Status = FederationStatus.Active, IsEnabled = true });

        var service = new GetCatalogService(repository, identity.Object, validator.Object);

        // Act
        var result = await service.GetCatalogAsync(1, 50, null, "Bearer valid-jwt");

        // Assert
        var ok = result.Result.ShouldBeOfType<OkObjectResult>();
        var catalog = ok.Value.ShouldBeOfType<CatalogResponse>();
        catalog.TotalModels.ShouldBe(1);
        catalog.Models.Count.ShouldBe(1);

        var dto = catalog.Models.Single();
        dto.Name.ShouldBe("Public Widget");
        dto.FileCount.ShouldBe(2);
        dto.FilesSize.ShouldBe(2560);
        dto.Files.Count.ShouldBe(2);
        dto.Files.Single(f => f.Name == "thumb.png").IsThumbnail.ShouldBeTrue();
        dto.Files.Single(f => f.Name == "widget.stl").IsThumbnail.ShouldBeFalse();
    }
}
