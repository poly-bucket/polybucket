using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using PolyBucket.Api.Common;
using PolyBucket.Api.Features.ModelModeration.Domain;
using PolyBucket.Api.Features.ModelModeration.ModeratorEditModel.Domain;
using PolyBucket.Api.Features.ModelModeration.ModeratorEditModel.Http;
using PolyBucket.Api.Features.ModelModeration.ModeratorEditModel.Repository;
using PolyBucket.Database.Entities.Models;
using PolyBucket.Database.Entities.Models.Enums;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.ModelModeration.ModeratorEditModel;

public class ModeratorEditModelServiceTests
{
    private readonly Mock<IModeratorEditModelRepository> _repository = new();
    private readonly Mock<IModerationAuditLogWriter> _audit = new();

    public ModeratorEditModelServiceTests()
    {
        _repository.Setup(repository => repository.SaveChangesAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        _audit.Setup(audit => audit.WriteAsync(
            It.IsAny<Guid>(),
            It.IsAny<Guid>(),
            It.IsAny<ModerationAction>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
    }

    [Fact(DisplayName = "When the model is missing, edit does not save or write an audit row.")]
    public async Task EditModelAsync_WhenMissing_ThrowsNotFound()
    {
        // Arrange
        var modelId = Guid.NewGuid();
        _repository.Setup(repository => repository.GetModelForEditAsync(modelId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Model?)null);
        var service = CreateService();

        // Act
        var act = () => service.EditModelAsync(modelId, Guid.NewGuid(), EditRequest("Name here", "A long enough description"), null, null);

        // Assert
        await act.ShouldThrowAsync<NotFoundException>();
        _repository.Verify(repository => repository.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        _audit.Verify(audit => audit.WriteAsync(
            It.IsAny<Guid>(),
            It.IsAny<Guid>(),
            It.IsAny<ModerationAction>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "When tag and category lists are empty, the current values stay.")]
    public async Task EditModelAsync_WhenListsEmpty_KeepsTagsAndCategories()
    {
        // Arrange
        var model = EditableModel("Old bench");
        model.Tags.Add(new Tag { Id = Guid.NewGuid(), Name = "keep" });
        model.Categories.Add(new Category { Id = Guid.NewGuid(), Name = "tools" });
        SetupModel(model);
        var request = EditRequest("New bench", "A long enough description");
        var service = CreateService();

        // Act
        var result = await service.EditModelAsync(model.Id, Guid.NewGuid(), request, null, null);

        // Assert
        model.Tags.ShouldContain(tag => tag.Name == "keep");
        model.Categories.ShouldContain(category => category.Name == "tools");
        result.Name.ShouldBe("New bench");
        _repository.Verify(repository => repository.FindTagByNameAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        _repository.Verify(repository => repository.FindCategoryByNameAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "When names are supplied, blank names are skipped, known names are reused, and new names are added.")]
    public async Task EditModelAsync_WhenNamesSupplied_ReusesKnownAndAddsUnknown()
    {
        // Arrange
        var model = EditableModel("Old bench");
        var knownTag = new Tag { Id = Guid.NewGuid(), Name = "known" };
        var knownCategory = new Category { Id = Guid.NewGuid(), Name = "known-cat" };
        SetupModel(model);
        _repository.Setup(repository => repository.FindTagByNameAsync("known", It.IsAny<CancellationToken>())).ReturnsAsync(knownTag);
        _repository.Setup(repository => repository.FindTagByNameAsync("fresh", It.IsAny<CancellationToken>())).ReturnsAsync((Tag?)null);
        _repository.Setup(repository => repository.FindCategoryByNameAsync("known-cat", It.IsAny<CancellationToken>())).ReturnsAsync(knownCategory);
        _repository.Setup(repository => repository.FindCategoryByNameAsync("fresh-cat", It.IsAny<CancellationToken>())).ReturnsAsync((Category?)null);
        var request = EditRequest("New bench", "A long enough description");
        request.Tags = new List<string> { "  ", "known", "fresh" };
        request.Categories = new List<string> { " ", "known-cat", "fresh-cat" };
        var service = CreateService();

        // Act
        await service.EditModelAsync(model.Id, Guid.NewGuid(), request, null, null);

        // Assert
        model.Tags.ShouldContain(knownTag);
        model.Tags.ShouldContain(tag => tag.Name == "fresh");
        model.Tags.ShouldNotContain(tag => string.IsNullOrWhiteSpace(tag.Name));
        model.Categories.ShouldContain(knownCategory);
        model.Categories.ShouldContain(category => category.Name == "fresh-cat");
        _repository.Verify(repository => repository.AddTag(It.Is<Tag>(tag => tag.Name == "fresh")), Times.Once);
        _repository.Verify(repository => repository.AddCategory(It.Is<Category>(category => category.Name == "fresh-cat")), Times.Once);
        _repository.Verify(repository => repository.FindTagByNameAsync("  ", It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "When edit succeeds, the audit row stores the old name, the new name, and the notes.")]
    public async Task EditModelAsync_WhenSaved_WritesAudit()
    {
        // Arrange
        var model = EditableModel("Old bench");
        var moderatorId = Guid.NewGuid();
        SetupModel(model);
        var request = EditRequest("New bench", "A long enough description");
        request.ModerationNotes = "fixed the title";
        var service = CreateService();

        // Act
        await service.EditModelAsync(model.Id, moderatorId, request, "10.0.0.1", "agent");

        // Assert
        _audit.Verify(audit => audit.WriteAsync(
            model.Id,
            moderatorId,
            ModerationAction.Edit,
            It.Is<string?>(value => value != null && value.Contains("Old bench")),
            It.Is<string?>(value => value != null && value.Contains("New bench")),
            "fixed the title",
            "10.0.0.1",
            "agent",
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact(DisplayName = "When the model is missing, get for moderation returns null.")]
    public async Task GetModelForModerationAsync_WhenMissing_ReturnsNull()
    {
        // Arrange
        var modelId = Guid.NewGuid();
        _repository.Setup(repository => repository.GetModelForEditAsync(modelId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Model?)null);
        var service = CreateService();

        // Act
        var result = await service.GetModelForModerationAsync(modelId);

        // Assert
        result.ShouldBeNull();
    }

    [Fact(DisplayName = "When the model exists, get for moderation returns the response DTO.")]
    public async Task GetModelForModerationAsync_WhenFound_ReturnsDto()
    {
        // Arrange
        var model = EditableModel("Pending bench");
        _repository.Setup(repository => repository.GetModelForEditAsync(model.Id, It.IsAny<CancellationToken>())).ReturnsAsync(model);
        var service = CreateService();

        // Act
        var result = await service.GetModelForModerationAsync(model.Id);

        // Assert
        result.ShouldNotBeNull();
        result.Id.ShouldBe(model.Id);
        result.Name.ShouldBe("Pending bench");
    }

    private void SetupModel(Model model)
    {
        _repository.Setup(repository => repository.GetModelForEditAsync(model.Id, It.IsAny<CancellationToken>())).ReturnsAsync(model);
    }

    private ModeratorEditModelService CreateService() => new(_repository.Object, _audit.Object);

    private static Model EditableModel(string name) => new()
    {
        Id = Guid.NewGuid(),
        Name = name,
        Description = "Original description",
        Privacy = PrivacySettings.Public
    };

    private static ModeratorEditModelRequestDto EditRequest(string name, string description) => new()
    {
        Name = name,
        Description = description,
        Privacy = PrivacySettings.Public,
        Action = ModerationAction.Edit
    };
}
