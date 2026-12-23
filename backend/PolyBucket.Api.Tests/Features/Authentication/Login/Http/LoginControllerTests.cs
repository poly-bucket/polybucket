using System.Net;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using PolyBucket.Api.Features.Authentication.Domain;
using PolyBucket.Api.Features.Authentication.Login.Domain;
using PolyBucket.Api.Features.Authentication.Login.Http;
using PolyBucket.Api.Features.Authentication.Login.Repository;
using PolyBucket.Api.Features.Authentication.Repository;
using PolyBucket.Api.Features.Authentication.Services;
using PolyBucket.Api.Features.SystemSettings.Domain;
using PolyBucket.Api.Features.SystemSettings.Services;
using PolyBucket.Database.Entities.ACL;
using PolyBucket.Database.Entities.Models;
using PolyBucket.Database.Persistence;
using Shouldly;
using Xunit;
using TwoFactorAuthEntity = PolyBucket.Database.Entities.Authentication.TwoFactorAuth;

namespace PolyBucket.Api.Tests.Features.Authentication.Login.Http;

public class LoginControllerTests : IDisposable
{
    private readonly PolyBucketDbContext _context = new(new DbContextOptionsBuilder<PolyBucketDbContext>()
        .UseInMemoryDatabase(Guid.NewGuid().ToString())
        .Options);
    private readonly Mock<IAuthenticationRepository> _repository = new();
    private readonly Mock<ITokenService> _tokens = new();
    private readonly Mock<IPasswordHasher> _hasher = new();
    private readonly Mock<ILoginTwoFactorAuthService> _twoFactor = new();
    private readonly Mock<ILoginTwoFactorAuthRepository> _twoFactorRepository = new();
    private readonly Mock<IAuthenticationSettingsService> _settings = new();

    public LoginControllerTests()
    {
        _settings.Setup(item => item.GetAuthenticationSettingsAsync()).ReturnsAsync(new AuthenticationSettings
        {
            AllowEmailLogin = true,
            AllowUsernameLogin = true,
            MaxFailedLoginAttempts = 0
        });
    }

    [Fact(DisplayName = "When email and password are missing, login returns BadRequest.")]
    public async Task Login_MissingCredentials_Returns400()
    {
        // Act
        var result = await CreateController().Login(new LoginCommand(), CancellationToken.None);

        // Assert
        var badRequest = result.ShouldBeOfType<BadRequestObjectResult>();
        badRequest.Value.ShouldNotBeNull();
        badRequest.Value!.ToString().ShouldContain("Email/username and password are required");
    }

    [Fact(DisplayName = "When email login is disabled, login returns Unauthorized.")]
    public async Task Login_EmailDisabled_Returns401()
    {
        // Arrange
        _settings.Setup(item => item.GetAuthenticationSettingsAsync()).ReturnsAsync(new AuthenticationSettings
        {
            AllowEmailLogin = false,
            AllowUsernameLogin = true,
            MaxFailedLoginAttempts = 0
        });

        // Act
        var result = await CreateController().Login(new LoginCommand
        {
            EmailOrUsername = "user@example.com",
            Password = "Password123!"
        }, CancellationToken.None);

        // Assert
        result.ShouldBeOfType<UnauthorizedObjectResult>();
        Message(result).ShouldContain(AuthenticationAccountState.InvalidCredentialsMessage);
    }

    [Fact(DisplayName = "When username login is disabled, login returns Unauthorized.")]
    public async Task Login_UsernameDisabled_Returns401()
    {
        // Arrange
        _settings.Setup(item => item.GetAuthenticationSettingsAsync()).ReturnsAsync(new AuthenticationSettings
        {
            AllowEmailLogin = true,
            AllowUsernameLogin = false,
            MaxFailedLoginAttempts = 0
        });

        // Act
        var result = await CreateController().Login(new LoginCommand
        {
            EmailOrUsername = "plainname",
            Password = "Password123!"
        }, CancellationToken.None);

        // Assert
        result.ShouldBeOfType<UnauthorizedObjectResult>();
        Message(result).ShouldContain(AuthenticationAccountState.InvalidCredentialsMessage);
    }

    [Fact(DisplayName = "When the user is unknown, login returns the same invalid-credentials message.")]
    public async Task Login_UnknownUser_Returns401()
    {
        // Arrange
        _repository.Setup(item => item.GetUserByEmailAsync("missing@example.com")).ReturnsAsync((User?)null);

        // Act
        var result = await CreateController().Login(new LoginCommand
        {
            EmailOrUsername = "missing@example.com",
            Password = "Password123!"
        }, CancellationToken.None);

        // Assert
        result.ShouldBeOfType<UnauthorizedObjectResult>();
        Message(result).ShouldContain("Invalid credentials");
    }

    [Fact(DisplayName = "When the handler throws an unexpected error, login returns InternalServerError.")]
    public async Task Login_UnexpectedError_Returns500()
    {
        // Arrange
        _settings.Setup(item => item.GetAuthenticationSettingsAsync()).ThrowsAsync(new InvalidOperationException("boom"));

        // Act
        var result = await CreateController().Login(new LoginCommand
        {
            EmailOrUsername = "user@example.com",
            Password = "Password123!"
        }, CancellationToken.None);

        // Assert
        var status = result.ShouldBeOfType<ObjectResult>();
        status.StatusCode.ShouldBe((int)HttpStatusCode.InternalServerError);
        status.Value!.ToString().ShouldContain("An unexpected error occurred");
    }

    [Fact(DisplayName = "When two-factor authentication is required, login returns Ok without an access token.")]
    public async Task Login_RequiresTwoFactor_Returns200WithoutToken()
    {
        // Arrange
        var user = new User { Id = Guid.NewGuid(), Email = "user@example.com", PasswordHash = "hash", Role = new Role { Name = "User" } };
        _repository.Setup(item => item.GetUserByEmailAsync(user.Email)).ReturnsAsync(user);
        _hasher.Setup(item => item.VerifyPassword("Password123!", "hash")).Returns(true);
        _twoFactorRepository.Setup(item => item.GetByUserIdAsync(user.Id)).ReturnsAsync(new TwoFactorAuthEntity
        {
            UserId = user.Id,
            IsEnabled = true,
            SecretKey = "secret"
        });

        // Act
        var result = await CreateController().Login(new LoginCommand
        {
            EmailOrUsername = user.Email,
            Password = "Password123!"
        }, CancellationToken.None);

        // Assert
        var ok = result.ShouldBeOfType<OkObjectResult>();
        var response = ok.Value.ShouldBeOfType<LoginCommandResponse>();
        response.RequiresTwoFactor.ShouldBeTrue();
        response.Token.ShouldBeNullOrEmpty();
    }

    [Fact(DisplayName = "When the user must change their password, login returns that flag.")]
    public async Task Login_RequiresPasswordChange_ReturnsFlag()
    {
        // Arrange
        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = "user@example.com",
            PasswordHash = "hash",
            RequiresPasswordChange = true,
            Role = new Role { Name = "User" }
        };
        _repository.Setup(item => item.GetUserByEmailAsync(user.Email)).ReturnsAsync(user);
        _hasher.Setup(item => item.VerifyPassword("Password123!", "hash")).Returns(true);
        _twoFactorRepository.Setup(item => item.GetByUserIdAsync(user.Id)).ReturnsAsync((TwoFactorAuthEntity?)null);
        _tokens.Setup(item => item.GenerateAuthenticationResponse(user)).Returns(new AuthenticationResponse
        {
            AccessToken = "access",
            RefreshToken = "refresh",
            AccessTokenExpiresAt = DateTime.UtcNow.AddHours(1),
            RefreshTokenExpiresAt = DateTime.UtcNow.AddDays(7)
        });

        // Act
        var result = await CreateController().Login(new LoginCommand
        {
            EmailOrUsername = user.Email,
            Password = "Password123!"
        }, CancellationToken.None);

        // Assert
        var ok = result.ShouldBeOfType<OkObjectResult>();
        ok.Value.ShouldBeOfType<LoginCommandResponse>().RequiresPasswordChange.ShouldBeTrue();
    }

    public void Dispose() => _context.Dispose();

    private LoginController CreateController()
    {
        var handler = new LoginCommandHandler(
            _repository.Object,
            _tokens.Object,
            _hasher.Object,
            Mock.Of<IConfiguration>(),
            NullLogger<LoginCommandHandler>.Instance,
            _context,
            _twoFactor.Object,
            _twoFactorRepository.Object,
            _settings.Object);
        return new LoginController(handler, NullLogger<LoginController>.Instance)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };
    }

    private static string Message(IActionResult result)
    {
        var value = result.ShouldBeAssignableTo<ObjectResult>().Value;
        return value?.ToString() ?? string.Empty;
    }
}
