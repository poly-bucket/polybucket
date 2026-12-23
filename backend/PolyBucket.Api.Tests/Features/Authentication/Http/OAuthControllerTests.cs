using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Moq;
using PolyBucket.Api.Features.Authentication.Domain;
using PolyBucket.Api.Features.Authentication.OAuthCallback.Domain;
using PolyBucket.Api.Features.Authentication.OAuthAuthorize.Http;
using PolyBucket.Api.Features.Authentication.OAuthCallback.Http;
using PolyBucket.Api.Features.Authentication.Services;
using Shouldly;
using System;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Authentication.Http
{
    public class OAuthAuthorizeControllerTests
    {
        private readonly Mock<IOAuthService> _oauthServiceMock;
        private readonly IOAuthStateStore _oauthStateStore;
        private readonly Mock<ILogger<OAuthAuthorizeController>> _authorizeLoggerMock;
        private readonly OAuthAuthorizeController _controller;

        public OAuthAuthorizeControllerTests()
        {
            _oauthServiceMock = new Mock<IOAuthService>();
            _oauthStateStore = new OAuthStateStore(new MemoryCache(new MemoryCacheOptions()));
            _authorizeLoggerMock = new Mock<ILogger<OAuthAuthorizeController>>();

            _controller = new OAuthAuthorizeController(
                _oauthServiceMock.Object,
                _oauthStateStore,
                _authorizeLoggerMock.Object)
            {
                ControllerContext = new ControllerContext
                {
                    HttpContext = new DefaultHttpContext()
                }
            };
        }

        [Fact(DisplayName = "When requesting an authorization URL for a valid provider, the OAuth controller returns Ok with the authorization URL.")]
        public async Task GetAuthorizationUrl_ValidProvider_ShouldReturnOkWithAuthUrl()
        {
            // Arrange
            var provider = "google";
            var redirectUri = "http://localhost:3000/auth/callback";
            var clientState = "client-supplied-state";
            var expectedAuthUrl = "https://accounts.google.com/oauth/authorize?client_id=test&redirect_uri=http://localhost:3000/auth/callback";
            string? serverState = null;

            _oauthServiceMock.Setup(x => x.GetAuthorizationUrlAsync(provider, redirectUri, It.IsAny<string>()))
                .Callback<string, string, string>((_, _, state) => serverState = state)
                .ReturnsAsync(expectedAuthUrl);

            // Act
            var result = await _controller.GetAuthorizationUrl(provider, redirectUri, clientState);

            // Assert
            result.ShouldBeOfType<OkObjectResult>();
            var okResult = (OkObjectResult)result;
            var response = okResult.Value;
            response.ShouldNotBeNull();

            var responseObject = response!.GetType();
            var authUrlProperty = responseObject.GetProperty("authorizationUrl");
            var stateProperty = responseObject.GetProperty("state");
            
            authUrlProperty.ShouldNotBeNull();
            stateProperty.ShouldNotBeNull();
            authUrlProperty.GetValue(response).ShouldBe(expectedAuthUrl);
            var returnedState = stateProperty.GetValue(response) as string;
            returnedState.ShouldNotBeNullOrEmpty();
            returnedState.ShouldNotBe(clientState);
            returnedState.ShouldBe(serverState);

            _oauthServiceMock.Verify(x => x.GetAuthorizationUrlAsync(provider, redirectUri, returnedState!), Times.Once);
        }

        [Fact(DisplayName = "When requesting an authorization URL without providing a state, the OAuth controller returns Ok with a generated state.")]
        public async Task GetAuthorizationUrl_WithoutState_ShouldReturnOkWithGeneratedState()
        {
            // Arrange
            var provider = "github";
            var redirectUri = "http://localhost:3000/auth/callback";
            var expectedAuthUrl = "https://github.com/login/oauth/authorize?client_id=test&redirect_uri=http://localhost:3000/auth/callback";

            _oauthServiceMock.Setup(x => x.GetAuthorizationUrlAsync(provider, redirectUri, It.IsAny<string>()))
                .ReturnsAsync(expectedAuthUrl);

            // Act
            var result = await _controller.GetAuthorizationUrl(provider, redirectUri, null);

            // Assert
            result.ShouldBeOfType<OkObjectResult>();
            var okResult = (OkObjectResult)result;
            var response = okResult.Value;
            response.ShouldNotBeNull();

            // Verify state was generated
            var responseObject = response.GetType();
            var stateProperty = responseObject.GetProperty("state");
            stateProperty.ShouldNotBeNull();
            var stateValue = stateProperty.GetValue(response) as string;
            stateValue.ShouldNotBeNullOrEmpty();

            // Verify service was called with generated state
            _oauthServiceMock.Verify(x => x.GetAuthorizationUrlAsync(provider, redirectUri, It.IsAny<string>()), Times.Once);
        }

        [Fact(DisplayName = "When requesting an authorization URL for an invalid provider, the OAuth controller returns BadRequest.")]
        public async Task GetAuthorizationUrl_InvalidProvider_ShouldReturnBadRequest()
        {
            // Arrange
            var provider = "invalid-provider";
            var redirectUri = "http://localhost:3000/auth/callback";
            _oauthServiceMock.Setup(x => x.GetAuthorizationUrlAsync(provider, redirectUri, It.IsAny<string>()))
                .ThrowsAsync(new Exception("Invalid OAuth provider"));

            // Act
            var result = await _controller.GetAuthorizationUrl(provider, redirectUri, "ignored-state");

            // Assert
            result.ShouldBeOfType<BadRequestObjectResult>();
            var badRequestResult = (BadRequestObjectResult)result;
            badRequestResult.Value.ShouldNotBeNull();

            // Verify service was called
            _oauthServiceMock.Verify(x => x.GetAuthorizationUrlAsync(provider, redirectUri, It.IsAny<string>()), Times.Once);
        }

        [Theory(DisplayName = "When requesting an authorization URL for a supported OAuth provider, the OAuth controller returns Ok")]
        [InlineData("google")]
        [InlineData("github")]
        [InlineData("microsoft")]
        public async Task GetAuthorizationUrl_SupportedProviders_ShouldReturnOk(string provider)
        {
            // Arrange
            var redirectUri = "http://localhost:3000/auth/callback";
            var expectedAuthUrl = $"https://{provider}.com/oauth/authorize";

            _oauthServiceMock.Setup(x => x.GetAuthorizationUrlAsync(provider, redirectUri, It.IsAny<string>()))
                .ReturnsAsync(expectedAuthUrl);

            // Act
            var result = await _controller.GetAuthorizationUrl(provider, redirectUri, null);

            // Assert
            result.ShouldBeOfType<OkObjectResult>();

            _oauthServiceMock.Verify(x => x.GetAuthorizationUrlAsync(provider, redirectUri, It.IsAny<string>()), Times.Once);
        }
    }

    public class OAuthCallbackControllerTests
    {
        private readonly Mock<IOAuthService> _oauthServiceMock;
        private readonly IOAuthStateStore _oauthStateStore;
        private readonly Mock<IConfiguration> _configurationMock;
        private readonly Mock<ILogger<OAuthCallbackController>> _loggerMock;
        private readonly OAuthCallbackController _controller;

        public OAuthCallbackControllerTests()
        {
            _oauthServiceMock = new Mock<IOAuthService>();
            _oauthStateStore = new OAuthStateStore(new MemoryCache(new MemoryCacheOptions()));
            _configurationMock = new Mock<IConfiguration>();
            _loggerMock = new Mock<ILogger<OAuthCallbackController>>();

            _controller = new OAuthCallbackController(
                _oauthServiceMock.Object,
                _oauthStateStore,
                _configurationMock.Object,
                _loggerMock.Object)
            {
                ControllerContext = new ControllerContext
                {
                    HttpContext = new DefaultHttpContext()
                }
            };
        }

        [Fact(DisplayName = "When handling an OAuth callback with a valid authorization code, the OAuth controller returns Ok with authentication data.")]
        public async Task OAuthCallback_ValidCode_ShouldReturnOkWithAuthentication()
        {
            // Arrange
            var provider = "google";
            var state = _oauthStateStore.CreateState(provider);
            var command = new OAuthCallbackCommand
            {
                Provider = provider,
                Code = "valid-auth-code",
                State = state,
                UserAgent = "Test User Agent"
            };

            var authResponse = new AuthenticationResponse
            {
                AccessToken = "test-access-token",
                RefreshToken = "test-refresh-token",
                User = new UserInfo
                {
                    Id = Guid.NewGuid(),
                    Email = "test@example.com",
                    Username = "testuser",
                    Role = "User"
                }
            };

            _configurationMock.Setup(x => x["AppSettings:Frontend:BaseUrl"])
                .Returns("http://localhost:3000");
            _oauthServiceMock.Setup(x => x.AuthenticateWithOAuthAsync(
                provider, 
                command.Code, 
                "http://localhost:3000/auth/callback", 
                It.IsAny<string>()))
                .ReturnsAsync(authResponse);

            // Act
            var result = await _controller.OAuthCallback(provider, command, CancellationToken.None);

            // Assert
            result.ShouldBeOfType<OkObjectResult>();
            var okResult = (OkObjectResult)result;
            var response = okResult.Value.ShouldBeOfType<OAuthCallbackCommandResponse>();
            response.Authentication.ShouldNotBeNull();
            response.Authentication.AccessToken.ShouldBe("test-access-token");
            response.Provider.ShouldBe(provider);

            // Verify service was called correctly
            _oauthServiceMock.Verify(x => x.AuthenticateWithOAuthAsync(
                provider, 
                command.Code, 
                "http://localhost:3000/auth/callback", 
                It.IsAny<string>()), Times.Once);
        }

        [Fact(DisplayName = "When handling an OAuth callback with a provider that does not match the route, the OAuth controller returns BadRequest.")]
        public async Task OAuthCallback_ProviderMismatch_ShouldReturnBadRequest()
        {
            // Arrange
            var provider = "google";
            var command = new OAuthCallbackCommand
            {
                Provider = "github", // Different provider
                Code = "valid-auth-code",
                State = "test-state",
                UserAgent = "Test User Agent"
            };

            // Act
            var result = await _controller.OAuthCallback(provider, command, CancellationToken.None);

            // Assert
            result.ShouldBeOfType<BadRequestObjectResult>();
            var badRequestResult = (BadRequestObjectResult)result;
            badRequestResult.Value.ShouldNotBeNull();

            // Verify service was not called
            _oauthServiceMock.Verify(x => x.AuthenticateWithOAuthAsync(
                It.IsAny<string>(), 
                It.IsAny<string>(), 
                It.IsAny<string>(), 
                It.IsAny<string>()), Times.Never);
        }

        [Fact(DisplayName = "When handling an OAuth callback that contains an error, the OAuth controller returns BadRequest with the error description.")]
        public async Task OAuthCallback_WithError_ShouldReturnBadRequest()
        {
            // Arrange
            var provider = "google";
            var command = new OAuthCallbackCommand
            {
                Provider = provider,
                Code = "",
                Error = "access_denied",
                ErrorDescription = "User denied access",
                UserAgent = "Test User Agent"
            };

            // Act
            var result = await _controller.OAuthCallback(provider, command, CancellationToken.None);

            // Assert
            result.ShouldBeOfType<BadRequestObjectResult>();
            var badRequestResult = (BadRequestObjectResult)result;
            badRequestResult.Value.ShouldNotBeNull();

            // Verify error was included in response
            var errorResponse = badRequestResult.Value?.GetType().GetProperty("message");
            errorResponse.ShouldNotBeNull();
            errorResponse!.GetValue(badRequestResult.Value).ShouldBe("User denied access");

            // Verify service was not called
            _oauthServiceMock.Verify(x => x.AuthenticateWithOAuthAsync(
                It.IsAny<string>(), 
                It.IsAny<string>(), 
                It.IsAny<string>(), 
                It.IsAny<string>()), Times.Never);
        }

        [Fact(DisplayName = "When handling an OAuth callback with an invalid model state, the OAuth controller returns BadRequest.")]
        public async Task OAuthCallback_InvalidModelState_ShouldReturnBadRequest()
        {
            // Arrange
            var provider = "google";
            var command = new OAuthCallbackCommand
            {
                Provider = "", // Invalid empty provider
                Code = "", // Invalid empty code
                UserAgent = "Test User Agent"
            };

            _controller.ModelState.AddModelError("Provider", "Provider is required");
            _controller.ModelState.AddModelError("Code", "Code is required");

            // Act
            var result = await _controller.OAuthCallback(provider, command, CancellationToken.None);

            // Assert
            result.ShouldBeOfType<BadRequestObjectResult>();
            var badRequestResult = (BadRequestObjectResult)result;
            badRequestResult.Value.ShouldNotBeNull();

            // Verify service was not called
            _oauthServiceMock.Verify(x => x.AuthenticateWithOAuthAsync(
                It.IsAny<string>(), 
                It.IsAny<string>(), 
                It.IsAny<string>(), 
                It.IsAny<string>()), Times.Never);
        }

        [Fact(DisplayName = "When handling an OAuth callback and authentication fails, the OAuth controller returns Unauthorized.")]
        public async Task OAuthCallback_AuthenticationFails_ShouldReturnUnauthorized()
        {
            // Arrange
            var provider = "google";
            var state = _oauthStateStore.CreateState(provider);
            var command = new OAuthCallbackCommand
            {
                Provider = provider,
                Code = "invalid-auth-code",
                State = state,
                UserAgent = "Test User Agent"
            };

            _configurationMock.Setup(x => x["AppSettings:Frontend:BaseUrl"])
                .Returns("http://localhost:3000");
            _oauthServiceMock.Setup(x => x.AuthenticateWithOAuthAsync(
                provider, 
                command.Code, 
                "http://localhost:3000/auth/callback", 
                It.IsAny<string>()))
                .ThrowsAsync(new UnauthorizedAccessException("Invalid authorization code"));

            // Act
            var result = await _controller.OAuthCallback(provider, command, CancellationToken.None);

            // Assert
            result.ShouldBeOfType<UnauthorizedObjectResult>();
            var unauthorizedResult = (UnauthorizedObjectResult)result;
            unauthorizedResult.Value.ShouldNotBeNull();

            // Verify service was called
            _oauthServiceMock.Verify(x => x.AuthenticateWithOAuthAsync(
                provider, 
                command.Code, 
                "http://localhost:3000/auth/callback", 
                It.IsAny<string>()), Times.Once);
        }

        [Fact(DisplayName = "When handling an OAuth callback and the service throws an unexpected exception, the OAuth controller returns InternalServerError.")]
        public async Task OAuthCallback_ServiceThrowsException_ShouldReturnInternalServerError()
        {
            // Arrange
            var provider = "google";
            var state = _oauthStateStore.CreateState(provider);
            var command = new OAuthCallbackCommand
            {
                Provider = provider,
                Code = "valid-auth-code",
                State = state,
                UserAgent = "Test User Agent"
            };

            _configurationMock.Setup(x => x["AppSettings:Frontend:BaseUrl"])
                .Returns("http://localhost:3000");
            _oauthServiceMock.Setup(x => x.AuthenticateWithOAuthAsync(
                provider, 
                command.Code, 
                "http://localhost:3000/auth/callback", 
                It.IsAny<string>()))
                .ThrowsAsync(new Exception("OAuth service unavailable"));

            // Act
            var result = await _controller.OAuthCallback(provider, command, CancellationToken.None);

            // Assert
            result.ShouldBeOfType<ObjectResult>();
            var errorResult = (ObjectResult)result;
            errorResult.StatusCode.ShouldBe(500);
            errorResult.Value.ShouldNotBeNull();

            // Verify service was called
            _oauthServiceMock.Verify(x => x.AuthenticateWithOAuthAsync(
                provider, 
                command.Code, 
                "http://localhost:3000/auth/callback", 
                It.IsAny<string>()), Times.Once);
        }

        [Fact(DisplayName = "When handling an OAuth callback that has an error without a description, the OAuth controller returns BadRequest with a generic message.")]
        public async Task OAuthCallback_EmptyErrorDescription_ShouldUseGenericMessage()
        {
            // Arrange
            var provider = "google";
            var command = new OAuthCallbackCommand
            {
                Provider = provider,
                Code = "",
                Error = "server_error",
                ErrorDescription = null,
                UserAgent = "Test User Agent"
            };

            // Act
            var result = await _controller.OAuthCallback(provider, command, CancellationToken.None);

            // Assert
            result.ShouldBeOfType<BadRequestObjectResult>();
            var badRequestResult = (BadRequestObjectResult)result;
            var errorResponse = badRequestResult.Value?.GetType().GetProperty("message");
            errorResponse!.GetValue(badRequestResult.Value).ShouldBe("OAuth authentication failed");
        }

        [Fact(DisplayName = "When OAuth callback state is missing, the OAuth controller returns Unauthorized.")]
        public async Task OAuthCallback_MissingState_ReturnsUnauthorized()
        {
            // Arrange
            var provider = "google";
            var command = new OAuthCallbackCommand
            {
                Provider = provider,
                Code = "valid-auth-code",
                State = null,
                UserAgent = "Test User Agent"
            };

            // Act
            var result = await _controller.OAuthCallback(provider, command, CancellationToken.None);

            // Assert
            result.ShouldBeOfType<UnauthorizedObjectResult>();
            _oauthServiceMock.Verify(
                x => x.AuthenticateWithOAuthAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()),
                Times.Never);
        }

        [Fact(DisplayName = "When OAuth callback state is unknown, the OAuth controller returns Unauthorized.")]
        public async Task OAuthCallback_WrongState_ReturnsUnauthorized()
        {
            // Arrange
            var provider = "google";
            var command = new OAuthCallbackCommand
            {
                Provider = provider,
                Code = "valid-auth-code",
                State = "not-a-valid-state",
                UserAgent = "Test User Agent"
            };

            // Act
            var result = await _controller.OAuthCallback(provider, command, CancellationToken.None);

            // Assert
            result.ShouldBeOfType<UnauthorizedObjectResult>();
            _oauthServiceMock.Verify(
                x => x.AuthenticateWithOAuthAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()),
                Times.Never);
        }

        [Fact(DisplayName = "When OAuth callback state is reused, the OAuth controller returns Unauthorized.")]
        public async Task OAuthCallback_ReusedState_ReturnsUnauthorized()
        {
            // Arrange
            var provider = "google";
            var state = _oauthStateStore.CreateState(provider);
            _oauthStateStore.TryConsumeState(provider, state).ShouldBeTrue();
            var command = new OAuthCallbackCommand
            {
                Provider = provider,
                Code = "valid-auth-code",
                State = state,
                UserAgent = "Test User Agent"
            };

            // Act
            var result = await _controller.OAuthCallback(provider, command, CancellationToken.None);

            // Assert
            result.ShouldBeOfType<UnauthorizedObjectResult>();
            _oauthServiceMock.Verify(
                x => x.AuthenticateWithOAuthAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()),
                Times.Never);
        }
    }
}