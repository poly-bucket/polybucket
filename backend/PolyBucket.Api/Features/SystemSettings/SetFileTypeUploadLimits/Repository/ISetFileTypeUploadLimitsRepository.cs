namespace PolyBucket.Api.Features.SystemSettings.SetFileTypeUploadLimits.Repository;

public interface ISetFileTypeUploadLimitsRepository
{
    Task SaveChangesAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<PolyBucket.Database.Entities.SystemSettings.FileTypeSettings>> GetFileTypesByIdsAsync(
        IEnumerable<Guid> ids,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<PolyBucket.Database.Entities.SystemSettings.FileTypeSettings>> GetAllFileTypesAsync(
        CancellationToken cancellationToken);
}
