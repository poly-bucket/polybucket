using Microsoft.AspNetCore.Authorization;

namespace PolyBucket.Api.Features.Mcp.Authorization;

public sealed class McpPermissionRequirement(params string[] permissions) : IAuthorizationRequirement
{
    public IReadOnlyList<string> Permissions { get; } = permissions;
}