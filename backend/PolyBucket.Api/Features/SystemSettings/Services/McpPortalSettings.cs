namespace PolyBucket.Api.Features.SystemSettings.Services;

public sealed class McpPortalSettings
{
    public bool Enabled { get; set; }
    public bool DeploymentEnabled { get; set; }
    public string EndpointPath { get; set; } = "/mcp";
    public bool CanToggle { get; set; }
}

public sealed class UpdateMcpPortalSettingsCommand
{
    public bool Enabled { get; set; }
}