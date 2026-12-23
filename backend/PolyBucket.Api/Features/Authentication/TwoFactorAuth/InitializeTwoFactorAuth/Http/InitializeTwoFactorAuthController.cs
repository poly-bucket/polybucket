using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using PolyBucket.Api.Common;
using PolyBucket.Api.Features.Authentication.TwoFactorAuth.InitializeTwoFactorAuth.Domain;
using System;
using System.Threading;
using System.Threading.Tasks;
using System.Linq;

namespace PolyBucket.Api.Features.Authentication.TwoFactorAuth.InitializeTwoFactorAuth.Http
{
    [ApiController]
    [Route("api/auth/2fa")]
    [Authorize]
    public class InitializeTwoFactorAuthController : ControllerBase
    {
        private readonly InitializeTwoFactorAuthCommandHandler _handler;
        private readonly ILogger<InitializeTwoFactorAuthController> _logger;

        public InitializeTwoFactorAuthController(
            InitializeTwoFactorAuthCommandHandler handler,
            ILogger<InitializeTwoFactorAuthController> logger)
        {
            _handler = handler;
            _logger = logger;
        }

        /// <summary>
        /// Starts two-factor setup for the signed-in user and returns a one-time secret and QR URL.
        /// </summary>
        /// <remarks>The TOTP secret is stored in protected form; the response includes the plaintext secret only for authenticator enrollment.</remarks>
        /// <response code="200">Setup started; scan the QR code or enter the secret in an authenticator app.</response>
        /// <response code="400">Two-factor authentication is already enabled.</response>
        /// <response code="401">The user is not signed in.</response>
        [HttpPost("initialize")]
        [ProducesResponseType(200, Type = typeof(InitializeTwoFactorAuthResponse))]
        [ProducesResponseType(400)]
        [ProducesResponseType(401)]
        [ProducesResponseType(500)]
        public async Task<IActionResult> Initialize([FromBody] InitializeTwoFactorAuthCommand command, CancellationToken cancellationToken)
        {
            try
            {
                var userIdClaim = User.FindUserIdClaim();

                _logger.LogInformation("InitializeTwoFactorAuthController.Initialize: User ID: {UserId}", userIdClaim);
                                 
                if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var authenticatedUserId))
                {
                    _logger.LogWarning("InitializeTwoFactorAuthController.Initialize: No user ID found in token. Available claims: {Claims}", 
                        string.Join(", ", User.Claims.Select(c => $"{c.Type}={c.Value}")));
                    return Unauthorized(new { message = "Invalid user authentication" });
                }

                if (command.UserId != Guid.Empty && command.UserId != authenticatedUserId)
                {
                    return Unauthorized(new { message = "Invalid user authentication" });
                }

                command.UserId = authenticatedUserId;

                var response = await _handler.Handle(command, cancellationToken);
                return Ok(response);
            }
            catch (ArgumentException ex)
            {
                _logger.LogWarning(ex, "Invalid request for 2FA initialization");
                return BadRequest(new { message = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(ex, "Invalid operation for 2FA initialization");
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during 2FA initialization");
                return StatusCode(500, new { message = "An unexpected error occurred" });
            }
        }

    }
} 