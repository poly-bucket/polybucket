using System.Net;
using System.Net.Sockets;
using PolyBucket.Api.Features.Federation.Services;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Federation.Services;

public class FederationOutboundConnectorTests
{
    [Theory(DisplayName = "The connector refuses to connect to an internal address.")]
    [InlineData("127.0.0.1")]
    [InlineData("10.0.0.8")]
    [InlineData("169.254.169.254")]
    [InlineData("::1")]
    [InlineData("::ffff:127.0.0.1")]
    public async Task ConnectAsync_InternalAddress_Throws(string host)
    {
        // Arrange
        var connector = new FederationOutboundConnector(new FederationRemoteUrlPolicy());
        var endPoint = new DnsEndPoint(host, 443);

        // Act
        var error = await Should.ThrowAsync<HttpRequestException>(async () =>
            await connector.ConnectAsync(endPoint, CancellationToken.None));

        // Assert
        error.Message.ShouldBe("Federation outbound host resolves to an address that is not allowed.");
    }

    [Fact(DisplayName = "With private hosts allowed, the connector opens a connection to a loopback listener.")]
    public async Task ConnectAsync_PrivateHostsAllowed_Connects()
    {
        // Arrange
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        try
        {
            var port = ((IPEndPoint)listener.LocalEndpoint).Port;
            var connector = new FederationOutboundConnector(new FederationRemoteUrlPolicy(allowPrivateHosts: true));
            var accept = listener.AcceptTcpClientAsync();

            // Act
            await using var stream = await connector.ConnectAsync(new DnsEndPoint("127.0.0.1", port), CancellationToken.None);
            using var accepted = await accept;

            // Assert
            stream.ShouldNotBeNull();
            accepted.Connected.ShouldBeTrue();
        }
        finally
        {
            listener.Stop();
        }
    }
}
