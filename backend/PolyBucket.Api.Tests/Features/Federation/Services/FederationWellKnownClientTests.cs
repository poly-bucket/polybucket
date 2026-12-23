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
        result.InstanceName.ShouldBe("");
        result.Software.ShouldBe("PolyBucket");
        result.FederationEnabled.ShouldBeTrue();
    }

    [Fact(DisplayName = "Fetch returns parsed identity fields on success.")]
    public async Task Fetch_ValidDocument_ReturnsIdentityFields()
    {
        // Arrange
        var client = CreateClient(
            HttpStatusCode.OK,
            """{"software":"PolyBucket","instanceName":"Remote Node","federationEnabled":true}""",
            "application/json");

        // Act
        var result = await client.FetchAsync("https://remote.example");

        // Assert
        result.IsValid.ShouldBeTrue();
        result.InstanceName.ShouldBe("Remote Node");
        result.Software.ShouldBe("PolyBucket");
        result.FederationEnabled.ShouldBeTrue();
    }

    [Fact(DisplayName = "Fetch rejects federation disabled on the remote instance.")]
    public async Task Fetch_FederationDisabled_ReturnsInvalid()
    {
        // Arrange
        var client = CreateClient(
            HttpStatusCode.OK,
            """{"software":"PolyBucket","instanceName":"Remote","federationEnabled":false}""",
            "application/json");

        // Act
        var result = await client.FetchAsync("https://remote.example");

        // Assert
        result.IsValid.ShouldBeFalse();
        result.ErrorMessage.ShouldBe("Federation disabled on remote instance");
        result.FederationEnabled.ShouldBeFalse();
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

    [Theory(DisplayName = "Fetch rejects an internal or non-HTTPS URL before it sends a request.")]
    [InlineData("https://127.0.0.1")]
    [InlineData("https://10.0.0.8")]
    [InlineData("https://localhost")]
    [InlineData("http://remote.example")]
    public async Task Fetch_DisallowedUrl_ReturnsInvalidWithoutRequest(string url)
    {
        // Arrange
        var handler = new StubHandler(HttpStatusCode.OK, """{"software":"PolyBucket","federationEnabled":true}""", "application/json");
        var client = new FederationWellKnownClient(new SingleClientFactory(new HttpClient(handler)), new FederationRemoteUrlPolicy());

        // Act
        var result = await client.FetchAsync(url);

        // Assert
        result.IsValid.ShouldBeFalse();
        result.ErrorMessage.ShouldBe("URL is not allowed");
    }

    [Fact(DisplayName = "Fetch accepts a private HTTPS URL when private peer URLs are allowed.")]
    public async Task Fetch_PrivateUrlAllowedByPolicy_ReturnsValid()
    {
        // Arrange
        var handler = new StubHandler(HttpStatusCode.OK, """{"software":"PolyBucket","federationEnabled":true}""", "application/json");
        var client = new FederationWellKnownClient(
            new SingleClientFactory(new HttpClient(handler)),
            new FederationRemoteUrlPolicy(allowPrivateHosts: true));

        // Act
        var result = await client.FetchAsync("https://10.0.0.8");

        // Assert
        result.IsValid.ShouldBeTrue();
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
