using System;
using System.Collections.Generic;
using System.Reflection;
using System.Security.Claims;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;
using PolyBucket.Api.Features.Models.GetModelByUserId.Domain;
using PolyBucket.Api.Features.Models.GetModelByUserId.Http;
using PolyBucket.Database.Entities.Models;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Models.GetModelByUserId;

public class GetModelByUserIdControllerTests
{
    private readonly Mock<IGetModelByUserIdService> _service = new();
    private readonly GetModelByUserIdController _controller;

    public GetModelByUserIdControllerTests()
    {
        _controller = new GetModelByUserIdController(_service.Object, new Mock<ILogger<GetModelByUserIdController>>().Object);
    }

    [Fact(DisplayName = "When the service returns models, the controller returns Ok.")]
    public async Task GetModels_Success_ReturnsOk()
    {
        // Arrange
        var response = new GetModelByUserIdResponse { Models = [], TotalCount = 0, Page = 1, Take = 20, TotalPages = 0 };
        _service.Setup(s => s.GetModelsByUserIdAsync(It.IsAny<Guid>(), It.IsAny<GetModelByUserIdRequest>(), It.IsAny<ClaimsPrincipal?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);

        // Act
        var result = await _controller.GetModelsByUserId(Guid.NewGuid(), new GetModelByUserIdRequest(), CancellationToken.None);

        // Assert
        result.Result.ShouldBeOfType<OkObjectResult>().Value.ShouldBe(response);
    }

    [Fact(DisplayName = "When the service throws ValidationException, the controller returns BadRequest.")]
    public async Task GetModels_ValidationException_ReturnsBadRequest()
    {
        // Arrange
        _service.Setup(s => s.GetModelsByUserIdAsync(It.IsAny<Guid>(), It.IsAny<GetModelByUserIdRequest>(), It.IsAny<ClaimsPrincipal?>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ValidationException("denied"));

        // Act
        var result = await _controller.GetModelsByUserId(Guid.NewGuid(), new GetModelByUserIdRequest(), CancellationToken.None);

        // Assert
        result.Result.ShouldBeOfType<BadRequestObjectResult>().Value.ShouldBe("denied");
    }

    [Fact(DisplayName = "When the service throws an unexpected error, the controller returns 500.")]
    public async Task GetModels_Unexpected_Returns500()
    {
        // Arrange
        _service.Setup(s => s.GetModelsByUserIdAsync(It.IsAny<Guid>(), It.IsAny<GetModelByUserIdRequest>(), It.IsAny<ClaimsPrincipal?>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("db"));

        // Act
        var result = await _controller.GetModelsByUserId(Guid.NewGuid(), new GetModelByUserIdRequest(), CancellationToken.None);

        // Assert
        var status = result.Result.ShouldBeOfType<ObjectResult>();
        status.StatusCode.ShouldBe(StatusCodes.Status500InternalServerError);
        status.Value.ShouldBe("An error occurred while retrieving the models");
    }

    [Fact(DisplayName = "When the public page is below 1, the controller requests page 1.")]
    public async Task GetPublicModels_PageBelowOne_UsesPageOne()
    {
        // Arrange
        GetModelByUserIdRequest? captured = null;
        _service.Setup(s => s.GetModelsByUserIdAsync(It.IsAny<Guid>(), It.IsAny<GetModelByUserIdRequest>(), null, It.IsAny<CancellationToken>()))
            .Callback<Guid, GetModelByUserIdRequest, ClaimsPrincipal?, CancellationToken>((_, request, _, _) => captured = request)
            .ReturnsAsync(new GetModelByUserIdResponse());

        // Act
        await _controller.GetPublicModelsByUserId(Guid.NewGuid(), page: 0, pageSize: 12);

        // Assert
        captured.ShouldNotBeNull();
        captured!.Page.ShouldBe(1);
        captured.Take.ShouldBe(12);
    }

    [Theory(DisplayName = "When the public page size is outside 1 to 100, the controller uses 12.")]
    [InlineData(0)]
    [InlineData(101)]
    public async Task GetPublicModels_PageSizeOutOfRange_UsesTwelve(int pageSize)
    {
        // Arrange
        GetModelByUserIdRequest? captured = null;
        _service.Setup(s => s.GetModelsByUserIdAsync(It.IsAny<Guid>(), It.IsAny<GetModelByUserIdRequest>(), null, It.IsAny<CancellationToken>()))
            .Callback<Guid, GetModelByUserIdRequest, ClaimsPrincipal?, CancellationToken>((_, request, _, _) => captured = request)
            .ReturnsAsync(new GetModelByUserIdResponse());

        // Act
        await _controller.GetPublicModelsByUserId(Guid.NewGuid(), page: 1, pageSize: pageSize);

        // Assert
        captured!.Take.ShouldBe(12);
    }

    [Fact(DisplayName = "When a search query is present, the public list keeps matching names and descriptions.")]
    public async Task GetPublicModels_Search_FiltersModels()
    {
        // Arrange
        _service.Setup(s => s.GetModelsByUserIdAsync(It.IsAny<Guid>(), It.IsAny<GetModelByUserIdRequest>(), null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new GetModelByUserIdResponse
            {
                Models =
                [
                    new Model { Name = "Boat", Description = "hull" },
                    new Model { Name = "Car", Description = "a small boat part" },
                    new Model { Name = "Plane", Description = "wing" }
                ]
            });

        // Act
        var result = await _controller.GetPublicModelsByUserId(Guid.NewGuid(), searchQuery: "boat");

        // Assert
        var names = Names(result);
        names.ShouldBe(new[] { "Boat", "Car" });
    }

    [Fact(DisplayName = "When the search query is blank, the public list is not filtered.")]
    public async Task GetPublicModels_BlankSearch_ReturnsAllModels()
    {
        // Arrange
        _service.Setup(s => s.GetModelsByUserIdAsync(It.IsAny<Guid>(), It.IsAny<GetModelByUserIdRequest>(), null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new GetModelByUserIdResponse
            {
                Models = [new Model { Name = "Boat" }, new Model { Name = "Car" }]
            });

        // Act
        var result = await _controller.GetPublicModelsByUserId(Guid.NewGuid(), searchQuery: "  ");

        // Assert
        Names(result).Count.ShouldBe(2);
    }

    [Fact(DisplayName = "When the public list service throws, the controller returns 500.")]
    public async Task GetPublicModels_Unexpected_Returns500()
    {
        // Arrange
        _service.Setup(s => s.GetModelsByUserIdAsync(It.IsAny<Guid>(), It.IsAny<GetModelByUserIdRequest>(), null, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("db"));

        // Act
        var result = await _controller.GetPublicModelsByUserId(Guid.NewGuid());

        // Assert
        var status = result.ShouldBeOfType<ObjectResult>();
        status.StatusCode.ShouldBe(StatusCodes.Status500InternalServerError);
    }

    [Fact(DisplayName = "When reading the public models action, anonymous callers are allowed.")]
    public void GetPublicModels_AllowsAnonymous()
    {
        // Arrange
        var method = typeof(GetModelByUserIdController).GetMethod(nameof(GetModelByUserIdController.GetPublicModelsByUserId));

        // Act
        var allow = method!.GetCustomAttribute<AllowAnonymousAttribute>();

        // Assert
        allow.ShouldNotBeNull();
    }

    private static List<string> Names(IActionResult result)
    {
        var json = JsonSerializer.Serialize(result.ShouldBeOfType<OkObjectResult>().Value);
        using var doc = JsonDocument.Parse(json);
        var names = new List<string>();
        foreach (var model in doc.RootElement.GetProperty("models").EnumerateArray())
        {
            names.Add(model.GetProperty("Name").GetString()!);
        }

        return names;
    }
}
