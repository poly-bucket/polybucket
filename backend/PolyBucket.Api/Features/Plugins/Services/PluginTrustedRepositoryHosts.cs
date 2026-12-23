namespace PolyBucket.Api.Features.Plugins.Services;

public interface IPluginTrustedRepositoryHosts
{
    IReadOnlyList<string> TrustedHosts { get; }
}

public sealed class PluginTrustedRepositoryHosts(IConfiguration configuration) : IPluginTrustedRepositoryHosts
{
    private static readonly string[] DefaultHosts = ["github.com", "www.github.com"];

    public IReadOnlyList<string> TrustedHosts { get; } = Build(configuration);

    private static IReadOnlyList<string> Build(IConfiguration configuration)
    {
        var configured = configuration.GetSection("Plugins:TrustedHosts").Get<string[]>();
        if (configured is null or { Length: 0 })
        {
            return DefaultHosts;
        }

        var merged = new HashSet<string>(DefaultHosts, StringComparer.OrdinalIgnoreCase);
        foreach (var host in configured)
        {
            if (!string.IsNullOrWhiteSpace(host))
            {
                merged.Add(host.Trim());
            }
        }

        return merged.ToList();
    }
}