using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.Federation.GetStagedFederatedModels.Domain;
using PolyBucket.Api.Features.Federation.GetStagedFederatedModels.Http;
using PolyBucket.Api.Tests.Testing;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Federation.GetStagedFederatedModels;

public class GetStagedFederatedModelsControllerTests
{
    private readonly Mock<IGetStagedFederatedModelsService> _service = new();

    [Fact(DisplayName = "GetStagedFederatedModels returns staged catalog entries from the service.")]
    public async Task GetStagedFederatedModels_ValidInstance_ReturnsOk()
    {
        // Arrange
        var instanceId = Guid.NewGuid();
        var items = new List<StagedFederatedModelDto>
        {
            new() { Id = Guid.NewGuid(), FederatedInstanceId = instanceId, RemoteModelName = "Remote Cube", SyncStatus = "Synced" }
        };
        _service.Setup(s => s.GetByInstanceAsync(instanceId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new OkObjectResult(items));

        var controller = new GetStagedFederatedModelsController(_service.Object).WithUser(Guid.NewGuid());

        // Act
        var result = await controller.GetStagedFederatedModels(instanceId);

        // Assert
        var ok = result.Result.ShouldBeOfType<OkObjectResult>();
        ok.Value.ShouldBe(items);
    }

    [Fact(DisplayName = "GetStagedFederatedModels forwards NotFound when instance is missing.")]
    public async Task GetStagedFederatedModels_MissingInstance_ReturnsNotFound()
    {
        // Arrange
        var instanceId = Guid.NewGuid();
        _service.Setup(s => s.GetByInstanceAsync(instanceId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new NotFoundObjectResult("missing"));

        var controller = new GetStagedFederatedModelsController(_service.Object).WithUser(Guid.NewGuid());

        // Act
        var result = await controller.GetStagedFederatedModels(instanceId);

        // Assert
        result.Result.ShouldBeOfType<NotFoundObjectResult>();
    }
}
