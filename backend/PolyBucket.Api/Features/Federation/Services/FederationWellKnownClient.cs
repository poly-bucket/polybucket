using System.Net.Http.Json;
using System.Text.Json.Serialization;

namespace PolyBucket.Api.Features.Federation.Services;

public interface IFederationWellKnownClient
{
    Task<WellKnownFetchResult> FetchAsync(string publicSiteBaseUrl, CancellationToken cancellationToken = default);
}

public sealed record WellKnownFetchResult(bool IsValid, string? ErrorMessage);

public sealed class FederationWellKnownClient(IHttpClientFactory httpClientFactory) : IFederationWellKnownClient
{
    private const string SoftwareName = "PolyBucket";

    public async Task<WellKnownFetchResult> FetchAsync(string publicSiteBaseUrl, CancellationToken cancellationToken = default)
    {
        try
        {
            var httpClient = httpClientFactory.CreateClient();
            httpClient.Timeout = TimeSpan.FromSeconds(10);
            var documentUrl = $"{publicSiteBaseUrl.TrimEnd('/')}/.well-known/polybucket";
            var response = await httpClient.GetAsync(documentUrl, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return new WellKnownFetchResult(false, $"Document HTTP {(int)response.StatusCode}");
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
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            return new WellKnownFetchResult(false, ex.Message);
        }
    }

    private sealed class WellKnownDocument
    {
        [JsonPropertyName("software")]
        public string Software { get; set; } = string.Empty;

        [JsonPropertyName("federationEnabled")]
        public bool FederationEnabled { get; set; }
    }
}