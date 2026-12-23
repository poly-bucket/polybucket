using Microsoft.EntityFrameworkCore;
using PolyBucket.Database.Persistence;

namespace PolyBucket.Api.Features.Federation.Domain;

public sealed record FederatedProvenance(Guid InstanceId, string Name, string BaseUrl);

public interface IFederatedProvenanceLookup
{
    Task<IReadOnlyDictionary<Guid, FederatedProvenance>> GetByInstanceIdsAsync(
        IEnumerable<Guid> instanceIds,
        CancellationToken cancellationToken = default);
}

public class FederatedProvenanceLookup(PolyBucketDbContext context) : IFederatedProvenanceLookup
{
    public async Task<IReadOnlyDictionary<Guid, FederatedProvenance>> GetByInstanceIdsAsync(
        IEnumerable<Guid> instanceIds,
        CancellationToken cancellationToken = default)
    {
        var idList = instanceIds
            .Distinct()
            .ToList();
        if (idList.Count == 0)
        {
            return new Dictionary<Guid, FederatedProvenance>();
        }

        var rows = await context.FederatedInstances
            .AsNoTracking()
            .Where(i => idList.Contains(i.Id))
            .Select(i => new { i.Id, i.Name, i.BaseUrl })
            .ToListAsync(cancellationToken);

        var map = new Dictionary<Guid, FederatedProvenance>(rows.Count);
        foreach (var row in rows)
        {
            map[row.Id] = new FederatedProvenance(row.Id, row.Name, row.BaseUrl);
        }

        return map;
    }
}

public static class FederatedProvenanceUrlBuilder
{
    public static string? BuildRemoteSourceUrl(string? baseUrl, string? remoteModelId)
    {
        if (string.IsNullOrWhiteSpace(baseUrl) || string.IsNullOrWhiteSpace(remoteModelId))
        {
            return null;
        }

        return $"{baseUrl.TrimEnd('/')}/models/{remoteModelId.Trim()}";
    }

    public static bool TryParseRemoteInstanceId(string? remoteInstanceId, out Guid instanceId)
    {
        instanceId = default;
        return !string.IsNullOrWhiteSpace(remoteInstanceId) && Guid.TryParse(remoteInstanceId, out instanceId);
    }
}

public static class FederatedProvenanceEnricher
{
    public static void ApplyToSearchResult(
        PolyBucket.Api.Features.Search.Domain.SearchResultItem item,
        IReadOnlyDictionary<Guid, FederatedProvenance> provenanceById)
    {
        if (!item.IsFederated)
        {
            return;
        }

        if (!FederatedProvenanceUrlBuilder.TryParseRemoteInstanceId(item.RemoteInstanceId, out var instanceId)
            || !provenanceById.TryGetValue(instanceId, out var provenance))
        {
            return;
        }

        item.RemoteInstanceName = provenance.Name;
        item.RemoteSourceUrl = FederatedProvenanceUrlBuilder.BuildRemoteSourceUrl(provenance.BaseUrl, item.RemoteModelId);
    }

    public static void ApplyToModelDto(
        PolyBucket.Api.Features.Models.Common.ModelDto dto,
        IReadOnlyDictionary<Guid, FederatedProvenance> provenanceById)
    {
        if (!dto.IsFederated)
        {
            return;
        }

        if (!FederatedProvenanceUrlBuilder.TryParseRemoteInstanceId(dto.RemoteInstanceId, out var instanceId)
            || !provenanceById.TryGetValue(instanceId, out var provenance))
        {
            return;
        }

        dto.RemoteInstanceName = provenance.Name;
        dto.RemoteSourceUrl = FederatedProvenanceUrlBuilder.BuildRemoteSourceUrl(provenance.BaseUrl, dto.RemoteModelId);
    }

    public static IReadOnlyList<Guid> CollectInstanceIdsFromSearchResults(
        IEnumerable<PolyBucket.Api.Features.Search.Domain.SearchResultItem> items)
    {
        var ids = new HashSet<Guid>();
        foreach (var item in items)
        {
            if (!item.IsFederated)
            {
                continue;
            }

            if (FederatedProvenanceUrlBuilder.TryParseRemoteInstanceId(item.RemoteInstanceId, out var instanceId))
            {
                ids.Add(instanceId);
            }
        }

        return ids.ToList();
    }

    public static IReadOnlyList<Guid> CollectInstanceIdsFromModelDtos(
        IEnumerable<PolyBucket.Api.Features.Models.Common.ModelDto> dtos)
    {
        var ids = new HashSet<Guid>();
        foreach (var dto in dtos)
        {
            if (!dto.IsFederated)
            {
                continue;
            }

            if (FederatedProvenanceUrlBuilder.TryParseRemoteInstanceId(dto.RemoteInstanceId, out var instanceId))
            {
                ids.Add(instanceId);
            }
        }

        return ids.ToList();
    }
}