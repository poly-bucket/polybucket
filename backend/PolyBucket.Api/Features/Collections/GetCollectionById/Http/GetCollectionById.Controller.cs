using MediatR;
using Microsoft.AspNetCore.Mvc;
using PolyBucket.Api.Features.Collections.Http;
using PolyBucket.Api.Features.Collections.GetCollectionById.Domain;
using System;
using System.Threading.Tasks;

namespace PolyBucket.Api.Features.Collections.GetCollectionById.Http
{
    [ApiController]
    [Route("api/collections")]
    [ServiceFilter(typeof(RequireCollectionsReadAccessFilter))]
    public class GetCollectionByIdController(IMediator mediator) : ControllerBase
    {
        private readonly IMediator _mediator = mediator;

        /// <summary>
        /// Gets a collection by id with owner summary and model thumbnails.
        /// An unlisted collection with a password returns 401 when the caller is not the owner.
        /// </summary>
        [HttpGet("{id}")]
        [ProducesResponseType(typeof(GetCollectionByIdResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<GetCollectionByIdResponseDto>> GetCollectionById(Guid id)
        {
            var query = new GetCollectionByIdQuery { Id = id };
            var result = await _mediator.Send(query);

            if (result.RequiresPassword)
            {
                return Unauthorized();
            }

            if (result.Collection == null)
            {
                return NotFound();
            }

            return Ok(result.Collection);
        }
    }
} 