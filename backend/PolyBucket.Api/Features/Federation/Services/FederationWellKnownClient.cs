using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace PolyBucket.Api.Features.Federation.Services;

public interface IFederationWellKnownClient
{
    Task<WellKnownFetchResult> FetchAsync(string publicSiteBaseUrl, CancellationToken cancellationToken = default);
}

public sealed record WellKnownFetchResult(bool IsValid, string? ErrorMessage);

public sealed class FederationWellKnownClient(
    IHttpClientFactory httpClientFactory,
    FederationRemoteUrlPolicy urlPolicy) : IFederationWellKnownClient
{
    public const string HttpClientName = "federation-outbound";

    private const string SoftwareName = "PolyBucket";

    public async Task<WellKnownFetchResult> FetchAsync(string publicSiteBaseUrl, CancellationToken cancellationToken = default)
    {
        try
        {
            if (!Uri.TryCreate(publicSiteBaseUrl, UriKind.Absolute, out var siteUri) || !urlPolicy.IsAllowed(siteUri))
            {
                return new WellKnownFetchResult(false, "URL is not allowed");
            }

            var httpClient = httpClientFactory.CreateClient(HttpClientName);
            httpClient.Timeout = TimeSpan.FromSeconds(10);
            var documentUrl = $"{publicSiteBaseUrl.TrimEnd('/')}/.well-known/polybucket";
            using var response = await httpClient.GetAsync(documentUrl, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return new WellKnownFetchResult(false, $"Document HTTP {(int)response.StatusCode}");
            }

            if (!IsJsonMediaType(response.Content.Headers.ContentType?.MediaType))
            {
                return new WellKnownFetchResult(false, "Document was not JSON");
            }

            var document = await response.Content.ReadFromJsonAsync<WellKnownDocument>(cancellationToken);
            if (document == null)
            {
                return new WellKnownFetchResult(false, "Document missing");
            }

            if (!string.Equals(document.Software, SoftwareName, StringComparison.Ordinal))
            {
                return new WellKnownFetchResult(false, "Not a PolyBucket instance");
            }

            if (!document.FederationEnabled)
            {
                return new WellKnownFetchResult(false, "Federation disabled on remote instance");
            }

            return new WellKnownFetchResult(true, null);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            var message = ex is JsonException ? "Document was not JSON" : ex.Message;
            return new WellKnownFetchResult(false, message);
        }
    }

    private static bool IsJsonMediaType(string? mediaType)
    {
        if (string.IsNullOrWhiteSpace(mediaType))
        {
            return true;
        }

        return mediaType.Equals("application/json", StringComparison.OrdinalIgnoreCase)
            || mediaType.EndsWith("+json", StringComparison.OrdinalIgnoreCase);
    }

    private sealed class WellKnownDocument
    {
        [JsonPropertyName("software")]
        public string Software { get; set; } = string.Empty;

        [JsonPropertyName("federationEnabled")]
        public bool FederationEnabled { get; set; }
    }
}