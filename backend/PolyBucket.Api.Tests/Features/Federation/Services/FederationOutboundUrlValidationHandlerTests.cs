using System.Net;
using PolyBucket.Api.Features.Federation.Services;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Federation.Services;

public class FederationOutboundUrlValidationHandlerTests
{
    [Theory(DisplayName = "The handler blocks internal and non-HTTPS URLs before the request is sent.")]
    [InlineData("https://127.0.0.1/federation/catalog")]
    [InlineData("https://10.0.0.8/federation/catalog")]
    [InlineData("https://169.254.169.254/latest/meta-data")]
    [InlineData("https://localhost/federation/catalog")]
    [InlineData("http://peer.example.com/federation/catalog")]
    public async Task SendAsync_BlockedUrl_ThrowsAndSkipsInnerHandler(string url)
    {
        // Arrange
        var inner = new CountingHandler();
        using var invoker = CreateInvoker(new FederationRemoteUrlPolicy(), inner);
        using var request = new HttpRequestMessage(HttpMethod.Get, url);

        // Act
        var error = await Should.ThrowAsync<InvalidOperationException>(() => invoker.SendAsync(request, CancellationToken.None));

        // Assert
        error.Message.ShouldBe("Federation outbound URL is not allowed.");
        inner.CallCount.ShouldBe(0);
    }

    [Fact(DisplayName = "The handler forwards a public HTTPS URL to the inner handler.")]
    public async Task SendAsync_PublicUrl_ForwardsRequest()
    {
        // Arrange
        var inner = new CountingHandler();
        using var invoker = CreateInvoker(new FederationRemoteUrlPolicy(), inner);
        using var request = new HttpRequestMessage(HttpMethod.Get, "https://peer.example.com/federation/catalog");

        // Act
        using var response = await invoker.SendAsync(request, CancellationToken.None);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        inner.CallCount.ShouldBe(1);
    }

    [Fact(DisplayName = "With private hosts allowed, the handler forwards an internal HTTPS URL.")]
    public async Task SendAsync_PrivateHostsAllowed_ForwardsRequest()
    {
        // Arrange
        var inner = new CountingHandler();
        using var invoker = CreateInvoker(new FederationRemoteUrlPolicy(allowPrivateHosts: true), inner);
        using var request = new HttpRequestMessage(HttpMethod.Get, "https://10.0.0.8/federation/catalog");

        // Act
        using var response = await invoker.SendAsync(request, CancellationToken.None);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        inner.CallCount.ShouldBe(1);
    }

    private static HttpMessageInvoker CreateInvoker(FederationRemoteUrlPolicy policy, HttpMessageHandler inner)
    {
        var handler = new FederationOutboundUrlValidationHandler(policy) { InnerHandler = inner };
        return new HttpMessageInvoker(handler);
    }

    private sealed class CountingHandler : HttpMessageHandler
    {
        public int CallCount { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            CallCount++;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));
        }
    }
}
