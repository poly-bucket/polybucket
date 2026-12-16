using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Threading;
using System.Threading.Tasks;
using PolyBucket.Api.Features.Reports.Domain;
using PolyBucket.Api.Features.Reports.GetReportsForTarget.Domain;
using PolyBucket.Api.Features.ACL.Authorization;
using PolyBucket.Api.Features.ACL.Domain;

namespace PolyBucket.Api.Features.Reports.GetReportsForTarget.Http
{
    [ApiController]
    [Route("api/reports")]
    [Authorize]
    [RequirePermission(PermissionConstants.MODERATION_VIEW_REPORTS)]
    public class GetReportsForTargetController(IGetReportsForTargetService getReportsForTargetService) : ControllerBase
    {
        private readonly IGetReportsForTargetService _getReportsForTargetService = getReportsForTargetService;

        /// <summary>
        /// Lists reports for one target. The report type query value is required.
        /// </summary>
        /// <response code="200">Reports for the target and type.</response>
        /// <response code="400">The report type is missing or unknown.</response>
        [HttpGet("target/{targetId}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> GetReportsForTarget(Guid targetId, [FromQuery] ReportType? type, CancellationToken cancellationToken = default)
        {
            if (type is null)
            {
                return BadRequest(new { message = "Report type is required" });
            }

            var reports = await _getReportsForTargetService.GetReportsForTargetAsync(type.Value, targetId, cancellationToken);
            return Ok(reports);
        }
    }
}
