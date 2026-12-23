using Microsoft.Extensions.Logging;
using PolyBucket.Api.Features.Authentication.RefreshToken.Repository;
using PolyBucket.Api.Features.Authentication.Services;
using PolyBucket.Api.Features.SystemSettings.Services;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace PolyBucket.Api.Features.Authentication.RefreshToken.Domain
{
    public class RefreshTokenCommandHandler(
        IRefreshTokenRepository refreshTokenRepository,
        ITokenService tokenService,
        ITokenSettingsService tokenSettingsService,
        ILogger<RefreshTokenCommandHandler> logger)
    {
        private readonly IRefreshTokenRepository _refreshTokenRepository = refreshTokenRepository;
        private readonly ITokenService _tokenService = tokenService;
        private readonly ITokenSettingsService _tokenSettingsService = tokenSettingsService;
        private readonly ILogger<RefreshTokenCommandHandler> _logger = logger;

        public async Task<RefreshTokenCommandResponse> Handle(RefreshTokenCommand command, CancellationToken cancellationToken)
        {
            if (!await _tokenSettingsService.IsRefreshTokensEnabledAsync())
            {
                throw new UnauthorizedAccessException("Refresh tokens are disabled");
            }

            var refreshToken = await _refreshTokenRepository.GetRefreshTokenAsync(command.RefreshToken);
            if (refreshToken == null)
            {
                throw new UnauthorizedAccessException(AuthenticationAccountState.InvalidCredentialsMessage);
            }

            if (refreshToken.RevokedAt != null || !string.IsNullOrEmpty(refreshToken.ReplacedByToken))
            {
                await _refreshTokenRepository.RevokeAllRefreshTokensForUserAsync(
                    refreshToken.UserId,
                    "Refresh token reuse detected",
                    command.Client.IpAddress);
                _logger.LogWarning("Refresh token reuse detected for user {UserId}", refreshToken.UserId);
                throw new UnauthorizedAccessException(AuthenticationAccountState.InvalidCredentialsMessage);
            }

            if (!refreshToken.IsActive)
            {
                throw new UnauthorizedAccessException(AuthenticationAccountState.InvalidCredentialsMessage);
            }

            var user = await _refreshTokenRepository.GetUserByIdAsync(refreshToken.UserId, cancellationToken);
            if (user == null)
            {
                throw new UnauthorizedAccessException(AuthenticationAccountState.InvalidCredentialsMessage);
            }

            AuthenticationAccountState.EnsureCanAuthenticate(user);

            var authResponse = _tokenService.GenerateAuthenticationResponse(user);
            var newRawRefresh = authResponse.RefreshToken;
            var newRefreshHash = string.IsNullOrEmpty(newRawRefresh)
                ? null
                : TokenHasher.Hash(newRawRefresh);

            await _refreshTokenRepository.RevokeRefreshTokenAsync(
                command.RefreshToken,
                "Replaced by new token",
                command.Client.IpAddress,
                newRefreshHash);

            if (!string.IsNullOrEmpty(newRawRefresh) && newRefreshHash != null)
            {
                var newRefreshToken = new PolyBucket.Database.Entities.Authentication.RefreshToken
                {
                    Id = Guid.NewGuid(),
                    Token = newRefreshHash,
                    UserId = user.Id,
                    ExpiresAt = authResponse.RefreshTokenExpiresAt,
                    CreatedAt = DateTime.UtcNow,
                    CreatedByIp = command.Client.IpAddress
                };

                await _refreshTokenRepository.CreateRefreshTokenAsync(newRefreshToken);
            }

            _logger.LogInformation("Token refreshed successfully for user {UserId}", user.Id);

            return new RefreshTokenCommandResponse
            {
                Authentication = RefreshTokenAuthenticationMapper.From(authResponse)
            };
        }
    }
}