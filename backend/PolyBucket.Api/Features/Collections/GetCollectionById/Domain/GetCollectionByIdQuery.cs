using MediatR;
using System;

namespace PolyBucket.Api.Features.Collections.GetCollectionById.Domain
{
    public class GetCollectionByIdQuery : IRequest<GetCollectionByIdResult>
    {
        public Guid Id { get; set; }
    }
} 