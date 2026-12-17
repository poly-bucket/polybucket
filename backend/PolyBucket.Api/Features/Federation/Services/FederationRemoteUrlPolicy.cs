using System.Net;
using System.Net.Sockets;

namespace PolyBucket.Api.Features.Federation.Services;

public class FederationRemoteUrlPolicy
{
    public const string AllowPrivatePeerUrlsConfigKey = "Federation:AllowPrivatePeerUrls";

    private static readonly string[] BlockedHostSuffixes = [".localhost", ".local", ".internal", ".localdomain"];

    public FederationRemoteUrlPolicy() : this(false)
    {
    }

    public FederationRemoteUrlPolicy(bool allowPrivateHosts)
    {
        AllowPrivateHosts = allowPrivateHosts;
    }

    public bool AllowPrivateHosts { get; }

    public bool IsAllowed(Uri uri)
    {
        if (!string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (AllowPrivateHosts)
        {
            return true;
        }

        var host = uri.DnsSafeHost;
        if (string.IsNullOrWhiteSpace(host))
        {
            return false;
        }

        if (IPAddress.TryParse(host, out var address))
        {
            return IsAddressAllowed(address);
        }

        return !IsBlockedHostName(host);
    }

    public bool IsAddressAllowed(IPAddress address)
    {
        return AllowPrivateHosts || !IsBlockedAddress(address);
    }

    private static bool IsBlockedHostName(string host)
    {
        var normalized = host.TrimEnd('.');
        if (normalized.Equals("localhost", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return BlockedHostSuffixes.Any(suffix => normalized.EndsWith(suffix, StringComparison.OrdinalIgnoreCase));
    }

    private static bool IsBlockedAddress(IPAddress address)
    {
        if (address.IsIPv4MappedToIPv6)
        {
            address = address.MapToIPv4();
        }

        if (IPAddress.IsLoopback(address)
            || address.Equals(IPAddress.Any)
            || address.Equals(IPAddress.IPv6Any)
            || address.Equals(IPAddress.IPv6None))
        {
            return true;
        }

        var bytes = address.GetAddressBytes();

        if (address.AddressFamily == AddressFamily.InterNetwork && bytes.Length == 4)
        {
            return bytes[0] == 0
                || bytes[0] == 10
                || (bytes[0] == 100 && bytes[1] >= 64 && bytes[1] <= 127)
                || (bytes[0] == 169 && bytes[1] == 254)
                || (bytes[0] == 172 && bytes[1] >= 16 && bytes[1] <= 31)
                || (bytes[0] == 192 && bytes[1] == 0 && bytes[2] == 0)
                || (bytes[0] == 192 && bytes[1] == 168)
                || (bytes[0] == 198 && (bytes[1] == 18 || bytes[1] == 19))
                || bytes[0] >= 224;
        }

        if (address.AddressFamily == AddressFamily.InterNetworkV6 && bytes.Length == 16)
        {
            return address.IsIPv6LinkLocal
                || address.IsIPv6SiteLocal
                || address.IsIPv6Multicast
                || (bytes[0] & 0xFE) == 0xFC;
        }

        return false;
    }
}
