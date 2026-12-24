using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PolyBucket.Api.Features.Collections.Http;
using PolyBucket.Api.Features.Authentication.Authorization;
using PolyBucket.Api.Features.Collections.AddModelToCollection.Domain;
using System;
using System.Threading.Tasks;

namespace PolyBucket.Api.Features.Collections.AddModelToCollection.Http
{
    [ApiController]
    [Route("api/collections")]
    [Authorize]
    [ServiceFilter(typeof(RequireCollectionsWriteAccessFilter))]
    public class AddModelToCollectionController(IMediator mediator) : ControllerBase
    {
        private readonly IMediator _mediator = mediator;

        /// <summary>
        /// Adds a model to one of the caller's collections.
        /// Soft-deleted models and another user's private models are rejected with 404 unless the caller has model.view.private.
        /// </summary>
        /// <response code="204">The model was added.</response>
        /// <response code="400">The model is already in the collection.</response>
        /// <response code="401">The caller is not authenticated.</response>
        /// <response code="403">The caller cannot modify the collection or email is not verified.</response>
        /// <response code="404">The collection or model was not found.</response>
        [HttpPost("{collectionId}/models/{modelId}")]
        [RequireVerifiedEmail]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> AddModelToCollection(Guid collectionId, Guid modelId)
        {
            var command = new AddModelToCollectionCommand
            {
                CollectionId = collectionId,
                ModelId = modelId
            };

            await _mediator.Send(command);
            return NoContent();
        }
    }
}