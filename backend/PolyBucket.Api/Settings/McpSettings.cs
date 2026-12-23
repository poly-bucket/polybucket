namespace PolyBucket.Api.Settings;

public class McpSettings
{
    public const string SectionName = "Mcp";

    public bool Enabled { get; set; }
    public string EndpointPath { get; set; } = "/mcp";
    public string[] AllowedHosts { get; set; } = Array.Empty<string>();
    public string[] CorsAllowedOrigins { get; set; } = Array.Empty<string>();
    public string[] NormalizedAllowedHosts { get; set; } = Array.Empty<string>();
    public string[] EffectiveCorsOrigins { get; set; } = Array.Empty<string>();
}