using System.Net;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using PolyBucket.Api.Common.Http;
using PolyBucket.Api.Features.Authentication.TwoFactorAuth.DisableTwoFactorAuth.Domain;
using PolyBucket.Api.Features.Authentication.TwoFactorAuth.DisableTwoFactorAuth.Http;
using PolyBucket.Api.Features.Authentication.TwoFactorAuth.DisableTwoFactorAuth.Repository;
using PolyBucket.Api.Features.Authentication.TwoFactorAuth.EnableTwoFactorAuth.Domain;
using PolyBucket.Api.Features.Authentication.TwoFactorAuth.EnableTwoFactorAuth.Http;
using PolyBucket.Api.Features.Authentication.TwoFactorAuth.EnableTwoFactorAuth.Repository;
using PolyBucket.Api.Features.Authentication.TwoFactorAuth.GetTwoFactorAuthStatus.Domain;
using PolyBucket.Api.Features.Authentication.TwoFactorAuth.GetTwoFactorAuthStatus.Http;
using PolyBucket.Api.Features.Authentication.TwoFactorAuth.GetTwoFactorAuthStatus.Repository;
using PolyBucket.Api.Features.Authentication.TwoFactorAuth.InitializeTwoFactorAuth.Domain;
using PolyBucket.Api.Features.Authentication.TwoFactorAuth.InitializeTwoFactorAuth.Http;
using PolyBucket.Api.Features.Authentication.TwoFactorAuth.InitializeTwoFactorAuth.Repository;
using PolyBucket.Api.Features.Authentication.TwoFactorAuth.RegenerateBackupCodes.Domain;
using PolyBucket.Api.Features.Authentication.TwoFactorAuth.RegenerateBackupCodes.Http;
using PolyBucket.Api.Features.Authentication.TwoFactorAuth.RegenerateBackupCodes.Repository;
using PolyBucket.Api.Tests.Features.Authentication;
using PolyBucket.Api.Tests.Testing;
using PolyBucket.Database.Entities.Models;
using PolyBucket.Database.Persistence;
using Shouldly;
using Xunit;
using TwoFactorAuthEntity = PolyBucket.Database.Entities.Authentication.TwoFactorAuth;

namespace PolyBucket.Api.Tests.Features.Authentication.TwoFactorAuth.Http;

public class GetTwoFactorAuthStatusControllerTests
{
    private readonly Mock<IGetTwoFactorAuthStatusRepository> _repository = new();

    [Fact(DisplayName = "When the token has no user id, two-factor status returns Unauthorized.")]
    public async Task GetStatus_NoUser_Returns401()
    {
        // Act
        var result = await Controller().GetStatus(CancellationToken.None);

        // Assert
        result.ShouldBeOfType<UnauthorizedObjectResult>();
    }

    [Fact(DisplayName = "When two-factor status is loaded, the controller returns Ok.")]
    public async Task GetStatus_Success_Returns200()
    {
        // Arrange
        var userId = Guid.NewGuid();
        _repository.Setup(item => item.GetByUserIdAsync(userId)).ReturnsAsync((TwoFactorAuthEntity?)null);

        // Act
        var result = await Controller(userId).GetStatus(CancellationToken.None);

        // Assert
        var ok = result.ShouldBeOfType<OkObjectResult>();
        ok.Value.ShouldBeOfType<GetTwoFactorAuthStatusResponse>().IsInitialized.ShouldBeFalse();
    }

    [Fact(DisplayName = "When loading two-factor status throws, the controller returns InternalServerError.")]
    public async Task GetStatus_Throws_Returns500()
    {
        // Arrange
        var userId = Guid.NewGuid();
        _repository.Setup(item => item.GetByUserIdAsync(userId)).ThrowsAsync(new InvalidOperationException("db"));

        // Act
        var result = await Controller(userId).GetStatus(CancellationToken.None);

        // Assert
        var status = result.ShouldBeOfType<ObjectResult>();
        status.StatusCode.ShouldBe((int)HttpStatusCode.InternalServerError);
    }

    private GetTwoFactorAuthStatusController Controller(Guid? userId = null)
    {
        var handler = new GetTwoFactorAuthStatusQueryHandler(_repository.Object, NullLogger<GetTwoFactorAuthStatusQueryHandler>.Instance);
        return new GetTwoFactorAuthStatusController(handler, NullLogger<GetTwoFactorAuthStatusController>.Instance).WithUser(userId);
    }
}

public class InitializeTwoFactorAuthControllerTests : IDisposable
{
    private readonly PolyBucketDbContext _context = new(new DbContextOptionsBuilder<PolyBucketDbContext>()
        .UseInMemoryDatabase(Guid.NewGuid().ToString())
        .Options);
    private readonly Mock<IInitializeTwoFactorAuthService> _service = new();
    private readonly Mock<IInitializeTwoFactorAuthRepository> _repository = new();
    private readonly Mock<IInitializeTwoFactorAuthUserReadRepository> _users = new();

    [Fact(DisplayName = "When the token has no user id, initialize two-factor auth returns Unauthorized.")]
    public async Task Initialize_NoUser_Returns401()
    {
        // Act
        var result = await Controller().Initialize(new InitializeTwoFactorAuthCommand(), CancellationToken.None);

        // Assert
        result.ShouldBeOfType<UnauthorizedObjectResult>();
    }

    [Fact(DisplayName = "When the user does not exist, initialize two-factor auth returns BadRequest.")]
    public async Task Initialize_UserMissing_Returns400()
    {
        // Arrange
        var userId = Guid.NewGuid();
        _users.Setup(item => item.GetByIdAsync(userId, It.IsAny<CancellationToken>())).ReturnsAsync((User?)null);

        // Act
        var result = await Controller(userId).Initialize(new InitializeTwoFactorAuthCommand(), CancellationToken.None);

        // Assert
        result.ShouldBeOfType<BadRequestObjectResult>().Value!.ToString().ShouldContain("User not found");
    }

    [Fact(DisplayName = "When two-factor auth is already enabled, initialize returns BadRequest.")]
    public async Task Initialize_AlreadyEnabled_Returns400()
    {
        // Arrange
        var user = new User { Id = Guid.NewGuid(), Email = "user@test.com" };
        _users.Setup(item => item.GetByIdAsync(user.Id, It.IsAny<CancellationToken>())).ReturnsAsync(user);
        _repository.Setup(item => item.GetByUserIdAsync(user.Id)).ReturnsAsync(new TwoFactorAuthEntity
        {
            UserId = user.Id,
            IsEnabled = true,
            SecretKey = "secret"
        });

        // Act
        var result = await Controller(user.Id).Initialize(new InitializeTwoFactorAuthCommand(), CancellationToken.None);

        // Assert
        result.ShouldBeOfType<BadRequestObjectResult>().Value!.ToString().ShouldContain("already initialized");
    }

    [Fact(DisplayName = "When initialize succeeds, the controller returns Ok with the secret.")]
    public async Task Initialize_Success_Returns200()
    {
        // Arrange
        var user = new User { Id = Guid.NewGuid(), Email = "user@test.com" };
        var record = new TwoFactorAuthEntity { UserId = user.Id, SecretKey = "SECRET", IsEnabled = false };
        _users.Setup(item => item.GetByIdAsync(user.Id, It.IsAny<CancellationToken>())).ReturnsAsync(user);
        _repository.Setup(item => item.GetByUserIdAsync(user.Id)).ReturnsAsync((TwoFactorAuthEntity?)null);
        _service.Setup(item => item.InitializeTwoFactorAuthAsync(user)).ReturnsAsync(record);
        _service.Setup(item => item.GenerateQrCodeAsync(record, user.Email)).ReturnsAsync("otpauth://test");
        _repository.Setup(item => item.CreateAsync(record)).ReturnsAsync(record);

        // Act
        var result = await Controller(user.Id).Initialize(new InitializeTwoFactorAuthCommand(), CancellationToken.None);

        // Assert
        var ok = result.ShouldBeOfType<OkObjectResult>();
        var body = ok.Value.ShouldBeOfType<InitializeTwoFactorAuthResponse>();
        body.SecretKey.ShouldBe("SECRET");
        body.QrCodeUrl.ShouldBe("otpauth://test");
    }

    public void Dispose() => _context.Dispose();

    private InitializeTwoFactorAuthController Controller(Guid? userId = null)
    {
        var handler = new InitializeTwoFactorAuthCommandHandler(
            _service.Object,
            _repository.Object,
            _users.Object,
            _context,
            TwoFactorAuthCryptoTestSupport.CreateSecretProtector(),
            NullLogger<InitializeTwoFactorAuthCommandHandler>.Instance);
        return new InitializeTwoFactorAuthController(handler, NullLogger<InitializeTwoFactorAuthController>.Instance).WithUser(userId);
    }
}

public class EnableTwoFactorAuthControllerTests : IDisposable
{
    private readonly PolyBucketDbContext _context = new(new DbContextOptionsBuilder<PolyBucketDbContext>()
        .UseInMemoryDatabase(Guid.NewGuid().ToString())
        .Options);
    private readonly Mock<IEnableTwoFactorAuthService> _service = new();
    private readonly Mock<IEnableTwoFactorAuthRepository> _repository = new();
    private readonly Mock<IEnableTwoFactorAuthUserReadRepository> _users = new();
    private readonly Mock<IAccountEmailService> _email = new();

    [Fact(DisplayName = "When the token has no user id, enable two-factor auth returns Unauthorized.")]
    public async Task Enable_NoUser_Returns401()
    {
        // Act
        var result = await Controller().Enable(new EnableTwoFactorAuthCommand { Token = "123456" }, CancellationToken.None);

        // Assert
        result.ShouldBeOfType<UnauthorizedObjectResult>();
    }

    [Fact(DisplayName = "When two-factor auth is not initialized, enable returns BadRequest.")]
    public async Task Enable_NotInitialized_Returns400()
    {
        // Arrange
        var user = new User { Id = Guid.NewGuid(), Email = "user@test.com" };
        _users.Setup(item => item.GetByIdAsync(user.Id, It.IsAny<CancellationToken>())).ReturnsAsync(user);
        _repository.Setup(item => item.GetByUserIdAsync(user.Id)).ReturnsAsync((TwoFactorAuthEntity?)null);

        // Act
        var result = await Controller(user.Id).Enable(new EnableTwoFactorAuthCommand { Token = "123456" }, CancellationToken.None);

        // Assert
        result.ShouldBeOfType<BadRequestObjectResult>().Value!.ToString().ShouldContain("not initialized");
    }

    [Fact(DisplayName = "When two-factor auth is already enabled, enable returns BadRequest.")]
    public async Task Enable_AlreadyEnabled_Returns400()
    {
        // Arrange
        var user = new User { Id = Guid.NewGuid(), Email = "user@test.com" };
        _users.Setup(item => item.GetByIdAsync(user.Id, It.IsAny<CancellationToken>())).ReturnsAsync(user);
        var record = Tracked(user.Id, enabled: true);
        _repository.Setup(item => item.GetByUserIdAsync(user.Id)).ReturnsAsync(record);

        // Act
        var result = await Controller(user.Id).Enable(new EnableTwoFactorAuthCommand { Token = "123456" }, CancellationToken.None);

        // Assert
        result.ShouldBeOfType<BadRequestObjectResult>().Value!.ToString().ShouldContain("already enabled");
    }

    [Fact(DisplayName = "When the authenticator token is invalid, enable returns BadRequest.")]
    public async Task Enable_InvalidToken_Returns400()
    {
        // Arrange
        var user = new User { Id = Guid.NewGuid(), Email = "user@test.com" };
        _users.Setup(item => item.GetByIdAsync(user.Id, It.IsAny<CancellationToken>())).ReturnsAsync(user);
        var record = Tracked(user.Id, enabled: false);
        _repository.Setup(item => item.GetByUserIdAsync(user.Id)).ReturnsAsync(record);
        _service.Setup(item => item.ValidateTokenAsync(record, "000000", true)).ReturnsAsync(false);

        // Act
        var result = await Controller(user.Id).Enable(new EnableTwoFactorAuthCommand { Token = "000000" }, CancellationToken.None);

        // Assert
        var badRequest = result.ShouldBeOfType<BadRequestObjectResult>();
        badRequest.Value.ShouldBeOfType<EnableTwoFactorAuthResponse>().Success.ShouldBeFalse();
    }

    [Fact(DisplayName = "When the authenticator token is valid, enable returns Ok with backup codes.")]
    public async Task Enable_ValidToken_Returns200()
    {
        // Arrange
        var user = new User { Id = Guid.NewGuid(), Email = "user@test.com" };
        _users.Setup(item => item.GetByIdAsync(user.Id, It.IsAny<CancellationToken>())).ReturnsAsync(user);
        var record = Tracked(user.Id, enabled: false);
        _repository.Setup(item => item.GetByUserIdAsync(user.Id)).ReturnsAsync(record);
        _repository.Setup(item => item.UpdateAsync(record)).ReturnsAsync(record);
        _service.Setup(item => item.ValidateTokenAsync(record, "123456", true)).ReturnsAsync(true);
        _service.Setup(item => item.GenerateBackupCodesAsync(record)).ReturnsAsync(new List<string> { "CODE-1" });
        _email.Setup(item => item.SendTwoFactorChangedAsync(user, true, It.IsAny<ClientRequestInfo>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(EmailEnqueueOutcome.Queued);

        // Act
        var result = await Controller(user.Id).Enable(new EnableTwoFactorAuthCommand { Token = "123456" }, CancellationToken.None);

        // Assert
        var ok = result.ShouldBeOfType<OkObjectResult>();
        var body = ok.Value.ShouldBeOfType<EnableTwoFactorAuthResponse>();
        body.Success.ShouldBeTrue();
        body.BackupCodes.ShouldBe(new[] { "CODE-1" });
    }

    public void Dispose() => _context.Dispose();

    private TwoFactorAuthEntity Tracked(Guid userId, bool enabled)
    {
        var record = new TwoFactorAuthEntity
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            SecretKey = "SECRET",
            IsEnabled = enabled,
            CreatedAt = DateTime.UtcNow,
            CreatedById = userId,
            UpdatedById = userId
        };
        _context.TwoFactorAuths.Add(record);
        _context.SaveChanges();
        return record;
    }

    private EnableTwoFactorAuthController Controller(Guid? userId = null)
    {
        var handler = new EnableTwoFactorAuthCommandHandler(
            _service.Object,
            _repository.Object,
            _users.Object,
            _context,
            _email.Object,
            NullLogger<EnableTwoFactorAuthCommandHandler>.Instance);
        return new EnableTwoFactorAuthController(handler, NullLogger<EnableTwoFactorAuthController>.Instance).WithUser(userId);
    }
}

public class DisableTwoFactorAuthControllerTests : IDisposable
{
    private readonly PolyBucketDbContext _context = new(new DbContextOptionsBuilder<PolyBucketDbContext>()
        .UseInMemoryDatabase(Guid.NewGuid().ToString())
        .Options);
    private readonly Mock<IDisableTwoFactorAuthRepository> _repository = new();
    private readonly Mock<IDisableTwoFactorAuthService> _service = new();

    [Fact(DisplayName = "When the token has no user id, disable two-factor auth returns Unauthorized.")]
    public async Task Disable_NoUser_Returns401()
    {
        // Act
        var result = await Controller().Disable(new DisableTwoFactorAuthCommand(), CancellationToken.None);

        // Assert
        result.ShouldBeOfType<UnauthorizedObjectResult>();
    }

    [Fact(DisplayName = "When two-factor auth is missing, disable returns BadRequest.")]
    public async Task Disable_Missing_Returns400()
    {
        // Arrange
        var userId = Guid.NewGuid();
        _repository.Setup(item => item.GetByUserIdAsync(userId)).ReturnsAsync((TwoFactorAuthEntity?)null);

        // Act
        var result = await Controller(userId).Disable(new DisableTwoFactorAuthCommand(), CancellationToken.None);

        // Assert
        result.ShouldBeOfType<BadRequestObjectResult>().Value!.ToString().ShouldContain("not found");
    }

    [Fact(DisplayName = "When two-factor auth is already disabled, disable returns BadRequest.")]
    public async Task Disable_AlreadyDisabled_Returns400()
    {
        // Arrange
        var userId = Guid.NewGuid();
        _repository.Setup(item => item.GetByUserIdAsync(userId)).ReturnsAsync(new TwoFactorAuthEntity
        {
            UserId = userId,
            IsEnabled = false,
            SecretKey = "secret"
        });

        // Act
        var result = await Controller(userId).Disable(new DisableTwoFactorAuthCommand(), CancellationToken.None);

        // Assert
        result.ShouldBeOfType<BadRequestObjectResult>().Value!.ToString().ShouldContain("not enabled");
    }

    [Fact(DisplayName = "When two-factor auth is enabled, disable returns Ok.")]
    public async Task Disable_Enabled_Returns200()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var record = new TwoFactorAuthEntity { Id = Guid.NewGuid(), UserId = userId, IsEnabled = true, SecretKey = "secret" };
        _repository.Setup(item => item.GetByUserIdAsync(userId)).ReturnsAsync(record);
        _repository.Setup(item => item.UpdateAsync(record)).ReturnsAsync(record);
        _service.Setup(item => item.DisableTwoFactorAuthAsync(record)).ReturnsAsync(true);

        // Act
        var result = await Controller(userId).Disable(new DisableTwoFactorAuthCommand(), CancellationToken.None);

        // Assert
        var ok = result.ShouldBeOfType<OkObjectResult>();
        ok.Value.ShouldBeOfType<DisableTwoFactorAuthResponse>().Success.ShouldBeTrue();
    }

    public void Dispose() => _context.Dispose();

    private DisableTwoFactorAuthController Controller(Guid? userId = null)
    {
        var handler = new DisableTwoFactorAuthCommandHandler(
            _service.Object,
            _repository.Object,
            _context,
            Mock.Of<IAccountEmailService>(),
            NullLogger<DisableTwoFactorAuthCommandHandler>.Instance);
        return new DisableTwoFactorAuthController(handler, NullLogger<DisableTwoFactorAuthController>.Instance).WithUser(userId);
    }
}

public class RegenerateBackupCodesControllerTests : IDisposable
{
    private readonly PolyBucketDbContext _context = new(new DbContextOptionsBuilder<PolyBucketDbContext>()
        .UseInMemoryDatabase(Guid.NewGuid().ToString())
        .Options);
    private readonly Mock<IRegenerateBackupCodesRepository> _repository = new();
    private readonly Mock<IRegenerateBackupCodesService> _service = new();

    public RegenerateBackupCodesControllerTests()
    {
        _repository.Setup(item => item.LockByUserIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        _repository.Setup(item => item.DeleteBackupCodesForTwoFactorAuthAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        _repository.Setup(item => item.SaveChangesAsync()).Returns(Task.CompletedTask);
    }

    [Fact(DisplayName = "When the token has no user id, regenerate backup codes returns Unauthorized.")]
    public async Task Regenerate_NoUser_Returns401()
    {
        // Act
        var result = await Controller().RegenerateBackupCodes(new RegenerateBackupCodesCommand(), CancellationToken.None);

        // Assert
        result.ShouldBeOfType<UnauthorizedObjectResult>();
    }

    [Fact(DisplayName = "When two-factor auth is not initialized, regenerate backup codes returns BadRequest.")]
    public async Task Regenerate_NotInitialized_Returns400()
    {
        // Arrange
        var userId = Guid.NewGuid();
        _repository.Setup(item => item.GetByUserIdAsync(userId)).ReturnsAsync((TwoFactorAuthEntity?)null);

        // Act
        var result = await Controller(userId).RegenerateBackupCodes(new RegenerateBackupCodesCommand(), CancellationToken.None);

        // Assert
        result.ShouldBeOfType<BadRequestObjectResult>().Value!.ToString().ShouldContain("not initialized");
    }

    [Fact(DisplayName = "When two-factor auth is disabled, regenerate backup codes returns BadRequest.")]
    public async Task Regenerate_Disabled_Returns400()
    {
        // Arrange
        var userId = Guid.NewGuid();
        _repository.Setup(item => item.GetByUserIdAsync(userId)).ReturnsAsync(new TwoFactorAuthEntity
        {
            UserId = userId,
            IsEnabled = false,
            SecretKey = "secret"
        });

        // Act
        var result = await Controller(userId).RegenerateBackupCodes(new RegenerateBackupCodesCommand(), CancellationToken.None);

        // Assert
        result.ShouldBeOfType<BadRequestObjectResult>().Value!.ToString().ShouldContain("not enabled");
    }

    [Fact(DisplayName = "When two-factor auth is enabled, regenerate backup codes returns Ok.")]
    public async Task Regenerate_Enabled_Returns200()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var record = new TwoFactorAuthEntity { Id = Guid.NewGuid(), UserId = userId, IsEnabled = true, SecretKey = "secret" };
        _repository.Setup(item => item.GetByUserIdAsync(userId)).ReturnsAsync(record);
        _service.Setup(item => item.RegenerateBackupCodesAsync(record, true)).ReturnsAsync(new List<string> { "NEW" });

        // Act
        var result = await Controller(userId).RegenerateBackupCodes(new RegenerateBackupCodesCommand(), CancellationToken.None);

        // Assert
        var ok = result.ShouldBeOfType<OkObjectResult>();
        ok.Value.ShouldBeOfType<RegenerateBackupCodesResponse>().BackupCodes.ShouldBe(new[] { "NEW" });
        _repository.Verify(item => item.DeleteBackupCodesForTwoFactorAuthAsync(record.Id, It.IsAny<CancellationToken>()), Times.Once);
    }

    public void Dispose() => _context.Dispose();

    private RegenerateBackupCodesController Controller(Guid? userId = null)
    {
        var handler = new RegenerateBackupCodesCommandHandler(
            _service.Object,
            _repository.Object,
            _context,
            NullLogger<RegenerateBackupCodesCommandHandler>.Instance);
        return new RegenerateBackupCodesController(handler, NullLogger<RegenerateBackupCodesController>.Instance).WithUser(userId);
    }
}
