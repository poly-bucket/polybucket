using System.Net;

namespace PolyBucket.Api.Tests.Features.Federation;

public sealed class FederationOutboundStub
{
    public Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>>? Responder { get; set; }

    public void Clear() => Responder = null;

    public Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (Responder == null)
        {
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound)
            {
                RequestMessage = request
            });
        }

        return Responder(request, cancellationToken);
    }
}

public sealed class FederationOutboundDispatchHandler : HttpMessageHandler
{
    private readonly FederationOutboundStub _stub;

    public FederationOutboundDispatchHandler(FederationOutboundStub stub) => _stub = stub;

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
        _stub.SendAsync(request, cancellationToken);
}

public sealed class FederationOutboundScope : IDisposable
{
    private readonly FederationOutboundStub _stub;

    public FederationOutboundScope(
        FederationOutboundStub stub,
        Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> responder)
    {
        _stub = stub;
        _stub.Responder = responder;
    }

    public void Dispose() => _stub.Clear();
}
