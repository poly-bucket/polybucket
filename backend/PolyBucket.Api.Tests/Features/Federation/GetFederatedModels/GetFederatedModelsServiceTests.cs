using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Moq;
using PolyBucket.Api.Features.Federation.GetFederatedModels.Domain;
using PolyBucket.Api.Features.Federation.GetFederatedModels.Http;
using PolyBucket.Api.Features.Federation.GetFederatedModels.Repository;
using PolyBucket.Database.Entities.Models;
using PolyBucket.Database.Persistence;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Federation.GetFederatedModels;

public class GetFederatedModelsServiceTests
{
    [Fact(DisplayName = "GetFederatedModels clamps page below 1 to 1 and pageSize above 100 to 50.")]
    public async Task GetModels_InvalidPage_Clamps()
    {
        // Arrange
        using var context = await SeedAsync(federatedCount: 51, localCount: 1);
        var service = Service(context);

        // Act
        var (result, total) = await service.GetFederatedModelsAsync(null, page: 0, pageSize: 200);

        // Assert
        total.ShouldBe(51);
        var ok = result.Result.ShouldBeOfType<OkObjectResult>();
        var models = ok.Value.ShouldBeOfType<List<FederatedModelDto>>();
        models.Count.ShouldBe(50);
        models.ShouldAllBe(model => model.Name != "Local");
    }

    [Fact(DisplayName = "GetFederatedModels clamps pageSize below 1 to 50.")]
    public async Task GetModels_PageSizeZero_ClampsTo50()
    {
        // Arrange
        using var context = await SeedAsync(federatedCount: 51, localCount: 0);
        var service = Service(context);

        // Act
        var (result, total) = await service.GetFederatedModelsAsync(null, page: 1, pageSize: 0);

        // Assert
        total.ShouldBe(51);
        var ok = result.Result.ShouldBeOfType<OkObjectResult>();
        ok.Value.ShouldBeOfType<List<FederatedModelDto>>().Count.ShouldBe(50);
    }

    [Fact(DisplayName = "GetFederatedModels limits the list to the requested instance and omits local models.")]
    public async Task GetModels_InstanceFilter_OmitsLocalAndOtherPeers()
    {
        // Arrange
        using var context = await SeedAsync(federatedCount: 2, localCount: 1, otherInstanceCount: 1);
        var service = Service(context);

        // Act
        var (result, total) = await service.GetFederatedModelsAsync("peer-1", page: 1, pageSize: 50);

        // Assert
        total.ShouldBe(2);
        var ok = result.Result.ShouldBeOfType<OkObjectResult>();
        var models = ok.Value.ShouldBeOfType<List<FederatedModelDto>>();
        models.Count.ShouldBe(2);
        models.ShouldAllBe(model => model.RemoteInstanceId == "peer-1");
    }

    private static GetFederatedModelsService Service(PolyBucketDbContext context)
    {
        var repository = new Mock<IGetFederatedModelsRepository>();
        repository.Setup(r => r.Context).Returns(context);
        return new GetFederatedModelsService(repository.Object);
    }

    private static async Task<PolyBucketDbContext> SeedAsync(int federatedCount, int localCount, int otherInstanceCount = 0)
    {
        var options = new DbContextOptionsBuilder<PolyBucketDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var context = new PolyBucketDbContext(options);
        var author = new User
        {
            Id = Guid.NewGuid(),
            Username = "maker",
            Email = "maker@example.com",
            PasswordHash = "x",
            Salt = "x"
        };
        context.Users.Add(author);

        for (var index = 0; index < federatedCount; index++)
        {
            context.Models.Add(ModelRow(author, $"Fed{index:D2}", true, "peer-1", DateTime.UtcNow.AddMinutes(-index)));
        }

        for (var index = 0; index < otherInstanceCount; index++)
        {
            context.Models.Add(ModelRow(author, $"Other{index}", true, "peer-2", DateTime.UtcNow.AddMinutes(-index)));
        }

        for (var index = 0; index < localCount; index++)
        {
            context.Models.Add(ModelRow(author, "Local", false, null, DateTime.UtcNow));
        }

        await context.SaveChangesAsync();
        return context;
    }

    private static Model ModelRow(User author, string name, bool federated, string? instanceId, DateTime createdAt) =>
        new()
        {
            Id = Guid.NewGuid(),
            Name = name,
            AuthorId = author.Id,
            Author = author,
            IsFederated = federated,
            IsPublic = true,
            RemoteInstanceId = instanceId,
            CreatedAt = createdAt
        };
}
