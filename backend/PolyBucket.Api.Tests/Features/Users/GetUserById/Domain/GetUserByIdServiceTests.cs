using System;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using PolyBucket.Api.Features.Users.GetUserById.Domain;
using PolyBucket.Api.Features.Users.GetUserById.Repository;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Users.GetUserById.Domain;

public class GetUserByIdServiceTests
{
    private readonly Mock<IGetUserByIdRepository> _repository = new();

    [Fact(DisplayName = "When show email is false, a stranger does not receive email.")]
    public async Task GetUserById_ShowEmailOff_Stranger_EmailHidden()
    {
        // Arrange
        var targetId = Guid.NewGuid();
        var strangerId = Guid.NewGuid();
        _repository.Setup(r => r.GetByIdAsNoTrackingAsync(targetId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new User
            {
                Id = targetId,
                Username = "target",
                Email = "target@example.com",
                FirstName = "T",
                LastName = "User",
                IsProfilePublic = true,
                ShowEmail = false
            });
        var service = new GetUserByIdService(_repository.Object);

        // Act
        var result = await service.GetUserByIdAsync(new GetUserByIdQuery
        {
            Id = targetId,
            RequestingUserId = strangerId,
            CanViewUserDetails = false
        });

        // Assert
        result.Email.ShouldBeNull();
        result.Username.ShouldBe("target");
        result.FirstName.ShouldBe("T");
    }

    [Fact(DisplayName = "When the caller is the profile owner, email is returned.")]
    public async Task GetUserById_Self_ReturnsEmail()
    {
        // Arrange
        var targetId = Guid.NewGuid();
        _repository.Setup(r => r.GetByIdAsNoTrackingAsync(targetId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new User
            {
                Id = targetId,
                Username = "self",
                Email = "self@example.com",
                IsProfilePublic = true,
                ShowEmail = false
            });
        var service = new GetUserByIdService(_repository.Object);

        // Act
        var result = await service.GetUserByIdAsync(new GetUserByIdQuery
        {
            Id = targetId,
            RequestingUserId = targetId,
            CanViewUserDetails = false
        });

        // Assert
        result.Email.ShouldBe("self@example.com");
    }

    [Fact(DisplayName = "When the caller has admin view user details, email is returned.")]
    public async Task GetUserById_AdminView_ReturnsEmail()
    {
        // Arrange
        var targetId = Guid.NewGuid();
        _repository.Setup(r => r.GetByIdAsNoTrackingAsync(targetId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new User
            {
                Id = targetId,
                Username = "locked",
                Email = "locked@example.com",
                ShowEmail = false,
                IsProfilePublic = true
            });
        var service = new GetUserByIdService(_repository.Object);

        // Act
        var result = await service.GetUserByIdAsync(new GetUserByIdQuery
        {
            Id = targetId,
            RequestingUserId = Guid.NewGuid(),
            CanViewUserDetails = true
        });

        // Assert
        result.Email.ShouldBe("locked@example.com");
    }

    [Fact(DisplayName = "When show email is true, a stranger receives email on a public profile.")]
    public async Task GetUserById_ShowEmailOn_Stranger_ReturnsEmail()
    {
        // Arrange
        var targetId = Guid.NewGuid();
        _repository.Setup(r => r.GetByIdAsNoTrackingAsync(targetId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new User
            {
                Id = targetId,
                Username = "open",
                Email = "open@example.com",
                ShowEmail = true,
                IsProfilePublic = true
            });
        var service = new GetUserByIdService(_repository.Object);

        // Act
        var result = await service.GetUserByIdAsync(new GetUserByIdQuery
        {
            Id = targetId,
            RequestingUserId = Guid.NewGuid(),
            CanViewUserDetails = false
        });

        // Assert
        result.Email.ShouldBe("open@example.com");
    }

    [Fact(DisplayName = "When the profile is private, strangers receive only the username.")]
    public async Task GetUserById_PrivateProfile_Stranger_ReturnsUsernameOnly()
    {
        // Arrange
        var targetId = Guid.NewGuid();
        _repository.Setup(r => r.GetByIdAsNoTrackingAsync(targetId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new User
            {
                Id = targetId,
                Username = "ghost",
                Email = "ghost@example.com",
                FirstName = "Hidden",
                LastName = "Name",
                IsProfilePublic = false,
                ShowEmail = true
            });
        var service = new GetUserByIdService(_repository.Object);

        // Act
        var result = await service.GetUserByIdAsync(new GetUserByIdQuery
        {
            Id = targetId,
            RequestingUserId = Guid.NewGuid(),
            CanViewUserDetails = false
        });

        // Assert
        result.Username.ShouldBe("ghost");
        result.Email.ShouldBeNull();
        result.FirstName.ShouldBeNull();
        result.LastName.ShouldBeNull();
    }
}