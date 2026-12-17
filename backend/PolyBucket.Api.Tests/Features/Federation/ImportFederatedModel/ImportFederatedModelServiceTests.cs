using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.Federation.ImportFederatedModel.Domain;
using PolyBucket.Api.Features.Federation.ImportFederatedModel.Http;
using PolyBucket.Api.Features.Federation.ImportFederatedModel.Repository;
using PolyBucket.Database.Entities.Models;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Federation.ImportFederatedModel;

public class ImportFederatedModelServiceTests
{
    [Fact(DisplayName = "Import returns 400 when the instance id is blank.")]
    public async Task Import_MissingInstanceId_ReturnsBadRequest()
    {
        // Arrange
        var repository = new Mock<IImportFederatedModelRepository>();
        var service = new ImportFederatedModelService(repository.Object);

        // Act
        var result = await service.ImportFederatedModelAsync(new ImportFederatedModelRequest
        {
            InstanceId = " ",
            RemoteModelId = Guid.NewGuid().ToString()
        });

        // Assert
        var badRequest = result.Result.ShouldBeOfType<BadRequestObjectResult>();
        badRequest.Value.ShouldBe("Instance ID is required");
        repository.Verify(r => r.ImportModelAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "Import returns 400 when the remote model id is blank.")]
    public async Task Import_MissingRemoteModelId_ReturnsBadRequest()
    {
        // Arrange
        var repository = new Mock<IImportFederatedModelRepository>();
        var service = new ImportFederatedModelService(repository.Object);

        // Act
        var result = await service.ImportFederatedModelAsync(new ImportFederatedModelRequest
        {
            InstanceId = Guid.NewGuid().ToString(),
            RemoteModelId = ""
        });

        // Assert
        var badRequest = result.Result.ShouldBeOfType<BadRequestObjectResult>();
        badRequest.Value.ShouldBe("Remote model ID is required");
    }

    [Fact(DisplayName = "Import returns 403 when import is not allowed.")]
    public async Task Import_Unauthorized_Returns403()
    {
        // Arrange
        var repository = new Mock<IImportFederatedModelRepository>();
        repository.Setup(r => r.ImportModelAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new UnauthorizedAccessException("Model import is disabled on this site."));
        var service = new ImportFederatedModelService(repository.Object);

        // Act
        var result = await service.ImportFederatedModelAsync(Request());

        // Assert
        var forbidden = result.Result.ShouldBeOfType<ObjectResult>();
        forbidden.StatusCode.ShouldBe(StatusCodes.Status403Forbidden);
    }

    [Fact(DisplayName = "Import returns 400 when the import operation is invalid.")]
    public async Task Import_InvalidOperation_ReturnsBadRequest()
    {
        // Arrange
        var repository = new Mock<IImportFederatedModelRepository>();
        repository.Setup(r => r.ImportModelAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Remote model was not found in peer catalog"));
        var service = new ImportFederatedModelService(repository.Object);

        // Act
        var result = await service.ImportFederatedModelAsync(Request());

        // Assert
        var badRequest = result.Result.ShouldBeOfType<BadRequestObjectResult>();
        badRequest.Value.ShouldBe("Remote model was not found in peer catalog");
    }

    [Fact(DisplayName = "Import returns 201 with the same local copy when the repository returns the existing model again.")]
    public async Task Import_AlreadyImported_ReturnsCreatedWithExistingCopy()
    {
        // Arrange
        var model = new Model
        {
            Id = Guid.NewGuid(),
            Name = "Gear",
            RemoteInstanceId = Guid.NewGuid().ToString(),
            RemoteModelId = Guid.NewGuid().ToString(),
            IsFederated = true,
            CreatedAt = DateTime.UtcNow
        };
        var repository = new Mock<IImportFederatedModelRepository>();
        repository.Setup(r => r.ImportModelAsync(model.RemoteInstanceId!, model.RemoteModelId!, It.IsAny<CancellationToken>()))
            .ReturnsAsync(model);
        var service = new ImportFederatedModelService(repository.Object);
        var request = new ImportFederatedModelRequest
        {
            InstanceId = model.RemoteInstanceId!,
            RemoteModelId = model.RemoteModelId!
        };

        // Act
        var first = await service.ImportFederatedModelAsync(request);
        var second = await service.ImportFederatedModelAsync(request);

        // Assert
        var firstBody = first.Result.ShouldBeOfType<CreatedAtActionResult>().Value.ShouldBeOfType<ImportFederatedModelResponse>();
        var secondBody = second.Result.ShouldBeOfType<CreatedAtActionResult>().Value.ShouldBeOfType<ImportFederatedModelResponse>();
        secondBody.Id.ShouldBe(firstBody.Id);
    }

    [Fact(DisplayName = "Import returns 500 when the import throws an unexpected error.")]
    public async Task Import_Unexpected_Returns500()
    {
        // Arrange
        var repository = new Mock<IImportFederatedModelRepository>();
        repository.Setup(r => r.ImportModelAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new IOException("disk full"));
        var service = new ImportFederatedModelService(repository.Object);

        // Act
        var result = await service.ImportFederatedModelAsync(Request());

        // Assert
        var error = result.Result.ShouldBeOfType<ObjectResult>();
        error.StatusCode.ShouldBe(500);
        error.Value.ShouldBe("Failed to import model: disk full");
    }

    [Fact(DisplayName = "Import returns 201 when the model is stored.")]
    public async Task Import_Success_ReturnsCreated()
    {
        // Arrange
        var model = new Model
        {
            Id = Guid.NewGuid(),
            Name = "Gear",
            Description = "Printed",
            RemoteInstanceId = Guid.NewGuid().ToString(),
            RemoteModelId = Guid.NewGuid().ToString(),
            IsFederated = true,
            CreatedAt = DateTime.UtcNow
        };
        var repository = new Mock<IImportFederatedModelRepository>();
        repository.Setup(r => r.ImportModelAsync(model.RemoteInstanceId!, model.RemoteModelId!, It.IsAny<CancellationToken>()))
            .ReturnsAsync(model);
        var service = new ImportFederatedModelService(repository.Object);

        // Act
        var result = await service.ImportFederatedModelAsync(new ImportFederatedModelRequest
        {
            InstanceId = model.RemoteInstanceId!,
            RemoteModelId = model.RemoteModelId!
        });

        // Assert
        var created = result.Result.ShouldBeOfType<CreatedAtActionResult>();
        var body = created.Value.ShouldBeOfType<ImportFederatedModelResponse>();
        body.Id.ShouldBe(model.Id);
        body.Name.ShouldBe("Gear");
        body.IsFederated.ShouldBeTrue();
    }

    private static ImportFederatedModelRequest Request() => new()
    {
        InstanceId = Guid.NewGuid().ToString(),
        RemoteModelId = Guid.NewGuid().ToString()
    };
}
