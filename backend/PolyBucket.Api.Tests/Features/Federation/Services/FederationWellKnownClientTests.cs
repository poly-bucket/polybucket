using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using PolyBucket.Api.Features.Federation.Services;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Federation.Services;

public class FederationWellKnownClientTests
{
    [Fact(DisplayName = "Fetch accepts a PolyBucket well-known document.")]
    public async Task Fetch_ValidDocument_ReturnsValid()
    {
        // Arrange
        var client = CreateClient(
            HttpStatusCode.OK,
            """{"software":"PolyBucket","federationEnabled":true}""",
            "application/json");

        // Act
        var result = await client.FetchAsync("https://remote.example");

        // Assert
        result.IsValid.ShouldBeTrue();
        result.ErrorMessage.ShouldBeNull();
    }

    [Fact(DisplayName = "Fetch rejects an HTML body without throwing.")]
    public async Task Fetch_HtmlBody_ReturnsInvalid()
    {
        // Arrange
        var client = CreateClient(
            HttpStatusCode.OK,
            "<!DOCTYPE html><html><body>login</body></html>",
            "text/html");

        // Act
        var result = await client.FetchAsync("https://remote.example");

        // Assert
        result.IsValid.ShouldBeFalse();
        result.ErrorMessage.ShouldBe("Document was not JSON");
    }

    [Fact(DisplayName = "Fetch rejects a JSON content type whose body is HTML.")]
    public async Task Fetch_JsonContentTypeWithHtmlBody_ReturnsInvalid()
    {
        // Arrange
        var client = CreateClient(
            HttpStatusCode.OK,
            "<html>login</html>",
            "application/json");

        // Act
        var result = await client.FetchAsync("https://remote.example");

        // Assert
        result.IsValid.ShouldBeFalse();
        result.ErrorMessage.ShouldBe("Document was not JSON");
    }

    [Fact(DisplayName = "Fetch rejects a redirect instead of following it.")]
    public async Task Fetch_Redirect_ReturnsInvalid()
    {
        // Arrange
        var client = CreateClient(HttpStatusCode.Redirect, "", "text/html");

        // Act
        var result = await client.FetchAsync("https://remote.example");

        // Assert
        result.IsValid.ShouldBeFalse();
        result.ErrorMessage.ShouldBe("Document HTTP 302");
    }

    [Fact(DisplayName = "Fetch rejects a document that is not PolyBucket.")]
    public async Task Fetch_OtherSoftware_ReturnsInvalid()
    {
        // Arrange
        var client = CreateClient(
            HttpStatusCode.OK,
            """{"software":"Other","federationEnabled":true}""",
            "application/json");

        // Act
        var result = await client.FetchAsync("https://remote.example/");

        // Assert
        result.IsValid.ShouldBeFalse();
        result.ErrorMessage.ShouldBe("Not a PolyBucket instance");
    }

    private static FederationWellKnownClient CreateClient(HttpStatusCode status, string body, string mediaType)
    {
        var handler = new StubHandler(status, body, mediaType);
        var httpClient = new HttpClient(handler);
        return new FederationWellKnownClient(new SingleClientFactory(httpClient), new FederationRemoteUrlPolicy());
    }

    private sealed class SingleClientFactory(HttpClient client) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name)
        {
            name.ShouldBe(FederationWellKnownClient.HttpClientName);
            return client;
        }
    }

    private sealed class StubHandler(HttpStatusCode status, string body, string mediaType) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            request.RequestUri!.AbsolutePath.ShouldBe("/.well-known/polybucket");
            var response = new HttpResponseMessage(status)
            {
                Content = new StringContent(body)
            };
            response.Content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(mediaType);
            return Task.FromResult(response);
        }
    }
}
