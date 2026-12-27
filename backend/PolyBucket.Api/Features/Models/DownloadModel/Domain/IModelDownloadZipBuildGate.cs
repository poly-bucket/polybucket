namespace PolyBucket.Api.Features.Models.DownloadModel.Domain;

public interface IModelDownloadZipBuildGate
{
    ValueTask<bool> TryAcquireAsync(CancellationToken cancellationToken);

    void Release();
}