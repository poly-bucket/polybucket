using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Moq;
using PolyBucket.Api.Features.Federation.GetCatalog.Http;
using PolyBucket.Api.Features.Federation.GetCatalogModel.Domain;
using PolyBucket.Api.Features.Federation.GetCatalogModel.Repository;
using PolyBucket.Api.Features.Federation.Services;
using PolyBucket.Database.Entities.Federation;
using PolyBucket.Database.Entities.Models;
using PolyBucket.Database.Persistence;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Federation.GetCatalogModel;

public class GetCatalogModelServiceTests
{
    private static PolyBucketDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<PolyBucketDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new PolyBucketDbContext(options);
    }

    private static Mock<IFederationPeerTokenValidator> CreateValidator(bool valid)
    {
        var validator = new Mock<IFederationPeerTokenValidator>();
        validator.Setup(v => v.ValidateAuthorizationHeaderAsync(It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(valid
                ? new FederatedInstance { Id = Guid.NewGuid(), Status = FederationStatus.Active, IsEnabled = true }
                : null);
        return validator;
    }

    private static User CreateAuthor() => new()
    {
        Id = Guid.NewGuid(),
        Username = "alice",
        Email = "alice@example.com",
        PasswordHash = "x",
        Salt = "x"
    };

    [Fact(DisplayName = "GetModel returns 401 and skips the repository when peer JWT validation fails.")]
    public async Task GetModel_InvalidToken_ReturnsUnauthorized()
    {
        // Arrange
        var repository = new Mock<IGetCatalogModelRepository>();
        var service = new GetCatalogModelService(repository.Object, CreateValidator(valid: false).Object);

        // Act
        var result = await service.GetModelAsync(Guid.NewGuid(), "Bearer bad");

        // Assert
        result.Result.ShouldBeOfType<UnauthorizedObjectResult>();
        repository.Verify(r => r.GetPublicLocalModelAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "GetModel returns the public local model with file metadata, categories, and tags.")]
    public async Task GetModel_PublicLocalModel_ReturnsCatalogDto()
    {
        // Arrange
        using var context = CreateContext();
        var author = CreateAuthor();
        var modelId = Guid.NewGuid();
        var model = new Model
        {
            Id = modelId,
            Name = "Public Widget",
            Description = "Ready to share",
            AuthorId = author.Id,
            Author = author,
            IsPublic = true,
            IsFederated = false,
            ThumbnailUrl = $"models/{modelId}/thumb.png",
            CreatedAt = DateTime.UtcNow,
            Categories = new List<Category> { new() { Name = "Tools" } },
            Tags = new List<Tag> { new() { Name = "widget" } },
            Files = new List<ModelFile>
            {
                new()
                {
                    Id = Guid.NewGuid(),
                    ModelId = modelId,
                    Name = "widget.stl",
                    Path = $"models/{modelId}/widget.stl",
                    Size = 2048,
                    MimeType = "model/stl"
                },
                new()
                {
                    Id = Guid.NewGuid(),
                    ModelId = modelId,
                    Name = "thumb.png",
                    Path = $"models/{modelId}/thumb.png",
                    Size = 512,
                    MimeType = "image/png"
                }
            }
        };
        context.Users.Add(author);
        context.Models.Add(model);
        await context.SaveChangesAsync();
        var service = new GetCatalogModelService(new GetCatalogModelRepository(context), CreateValidator(valid: true).Object);

        // Act
        var result = await service.GetModelAsync(modelId, "Bearer valid-jwt");

        // Assert
        var ok = result.Result.ShouldBeOfType<OkObjectResult>();
        var dto = ok.Value.ShouldBeOfType<CatalogModelDto>();
        dto.Id.ShouldBe(modelId.ToString());
        dto.Name.ShouldBe("Public Widget");
        dto.Author.Username.ShouldBe("alice");
        dto.FileCount.ShouldBe(2);
        dto.FilesSize.ShouldBe(2560);
        dto.Categories.ShouldBe(["Tools"]);
        dto.Tags.ShouldBe(["widget"]);
        dto.Files.Single(f => f.Name == "thumb.png").IsThumbnail.ShouldBeTrue();
        dto.Files.Single(f => f.Name == "widget.stl").IsThumbnail.ShouldBeFalse();
    }

    [Fact(DisplayName = "GetModel returns 404 for a private model, a federated copy, and an unknown id.")]
    public async Task GetModel_PrivateFederatedOrUnknown_ReturnsNotFound()
    {
        // Arrange
        using var context = CreateContext();
        var author = CreateAuthor();
        var privateModel = new Model { Id = Guid.NewGuid(), Name = "Private", AuthorId = author.Id, Author = author, IsPublic = false, IsFederated = false, CreatedAt = DateTime.UtcNow };
        var federatedModel = new Model { Id = Guid.NewGuid(), Name = "Federated", AuthorId = author.Id, Author = author, IsPublic = true, IsFederated = true, CreatedAt = DateTime.UtcNow };
        context.Users.Add(author);
        context.Models.AddRange(privateModel, federatedModel);
        await context.SaveChangesAsync();
        var service = new GetCatalogModelService(new GetCatalogModelRepository(context), CreateValidator(valid: true).Object);

        // Act
        var privateResult = await service.GetModelAsync(privateModel.Id, "Bearer valid-jwt");
        var federatedResult = await service.GetModelAsync(federatedModel.Id, "Bearer valid-jwt");
        var unknownResult = await service.GetModelAsync(Guid.NewGuid(), "Bearer valid-jwt");

        // Assert
        privateResult.Result.ShouldBeOfType<NotFoundObjectResult>();
        federatedResult.Result.ShouldBeOfType<NotFoundObjectResult>();
        unknownResult.Result.ShouldBeOfType<NotFoundObjectResult>();
    }
}
