using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace PolyBucket.Api.Features.ModelModeration.Repository;

public interface IModelQueueNotificationRecipientRepository
{
    Task<IReadOnlyList<Guid>> GetUserIdsWithQueuePermissionAsync(Guid excludeUserId, CancellationToken cancellationToken = default);
}
