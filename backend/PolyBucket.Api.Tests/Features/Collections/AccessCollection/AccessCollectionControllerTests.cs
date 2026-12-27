using System;
using System.Reflection;
using System.Threading.Tasks;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Moq;
using PolyBucket.Api.Extensions;
using PolyBucket.Api.Features.Collections.AccessCollection.Domain;
using PolyBucket.Api.Features.Collections.AccessCollection.Http;
using PolyBucket.Api.Tests.Testing;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Collections.AccessCollection;

public class AccessCollectionControllerTests
{
    private readonly Mock<IMediator> _mediator = new();
    private readonly AccessCollectionController _controller;

    public AccessCollectionControllerTests() => _controller = new(_mediator.Object);

    [Fact(DisplayName = "When route and body collection ids differ, AccessCollection returns BadRequest.")]
    public async Task AccessCollection_IdMismatch_ReturnsBadRequest()
    {
        // Act
        var result = await _controller.AccessCollection(Guid.NewGuid(), new AccessCollectionCommand
        {
            CollectionId = Guid.NewGuid()
        });

        // Assert
        result.ShouldBeOfType<BadRequestObjectResult>();
    }

    [Fact(DisplayName = "When access succeeds, AccessCollection returns Ok with the collection.")]
    public async Task AccessCollection_Success_ReturnsOk()
    {
        // Arrange
        var id = Guid.NewGuid();
        var collection = new AccessCollectionCollectionDto { Id = id, Name = "Secret" };
        _mediator.SetupSend<AccessCollectionCommand, AccessCollectionResponse>(
            new AccessCollectionResponse { Success = true, Collection = collection });

        // Act
        var result = await _controller.AccessCollection(id, new AccessCollectionCommand { CollectionId = id });

        // Assert
        result.ShouldBeOfType<OkObjectResult>().Value.ShouldBe(collection);
    }

    [Fact(DisplayName = "When a password is required, AccessCollection returns Unauthorized.")]
    public async Task AccessCollection_RequiresPassword_ReturnsUnauthorized()
    {
        // Arrange
        var id = Guid.NewGuid();
        _mediator.SetupSend<AccessCollectionCommand, AccessCollectionResponse>(
            new AccessCollectionResponse { Success = false, RequiresPassword = true, Message = "Password required" });

        // Act
        var result = await _controller.AccessCollection(id, new AccessCollectionCommand { CollectionId = id });

        // Assert
        result.ShouldBeOfType<UnauthorizedObjectResult>();
    }

    [Fact(DisplayName = "When the collection is not found, AccessCollection returns NotFound.")]
    public async Task AccessCollection_NotFound_ReturnsNotFound()
    {
        // Arrange
        var id = Guid.NewGuid();
        _mediator.SetupSend<AccessCollectionCommand, AccessCollectionResponse>(
            new AccessCollectionResponse { Success = false, Message = "Not found" });

        // Act
        var result = await _controller.AccessCollection(id, new AccessCollectionCommand { CollectionId = id });

        // Assert
        result.ShouldBeOfType<NotFoundObjectResult>();
    }

    [Fact(DisplayName = "AccessCollection uses the collection-access rate limiting policy.")]
    public void AccessCollection_ShouldHaveCollectionAccessRateLimiting()
    {
        // Arrange
        var method = typeof(AccessCollectionController).GetMethod(nameof(AccessCollectionController.AccessCollection));

        // Act
        var attribute = method!.GetCustomAttribute<EnableRateLimitingAttribute>();

        // Assert
        attribute.ShouldNotBeNull();
        attribute!.PolicyName.ShouldBe(RequestSecurityServiceCollectionExtensions.CollectionAccessPolicy);
    }
}
