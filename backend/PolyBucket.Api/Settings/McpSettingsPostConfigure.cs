using Microsoft.Extensions.Options;

namespace PolyBucket.Api.Settings;

public sealed class McpSettingsPostConfigure : IPostConfigureOptions<McpSettings>
{
    public void PostConfigure(string? name, McpSettings options)
    {
        options.NormalizedAllowedHosts = options.AllowedHosts.Length == 0
            ? Array.Empty<string>()
            : McpSettingsNormalizer.NormalizeAllowedHosts(options.AllowedHosts);

        options.EffectiveCorsOrigins = options.CorsAllowedOrigins.Length == 0
            ? Array.Empty<string>()
            : McpSettingsNormalizer.NormalizeCorsOrigins(options.CorsAllowedOrigins);
    }
}