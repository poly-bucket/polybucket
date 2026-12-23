using Microsoft.Extensions.Options;

namespace PolyBucket.Api.Settings;

public sealed class McpSettingsValidator : IValidateOptions<McpSettings>
{
    public ValidateOptionsResult Validate(string? name, McpSettings options)
    {
        var failures = new List<string>();

        foreach (var entry in options.AllowedHosts)
        {
            if (!McpSettingsNormalizer.TryParseAllowedHost(entry, out _, out var error) && error is not null)
            {
                failures.Add(error);
            }
        }

        foreach (var entry in options.CorsAllowedOrigins)
        {
            if (!McpSettingsNormalizer.TryNormalizeCorsOrigin(entry, out _, out var error) && error is not null)
            {
                failures.Add(error);
            }
        }

        return failures.Count == 0
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail(failures);
    }
}