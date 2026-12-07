using System;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;

namespace PolyBucket.Api.Features.Models.GetModelThumbnail.Domain;

public interface IGetModelThumbnailService
{
    Task<GetModelThumbnailResult> GetAsync(
        Guid modelId,
        string fileName,
        ClaimsPrincipal user,
        CancellationToken cancellationToken = default);
}
