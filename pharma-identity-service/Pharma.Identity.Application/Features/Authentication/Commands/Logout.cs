using MediatR;
using Microsoft.Extensions.Logging;
using Pharma.Identity.Application.Services;
using Pharma.SharedKernel.Application.Interfaces;
using Pharma.SharedKernel.Application.OperationResult;

namespace Pharma.Identity.Application.Features.Authentication.Commands;

public static class Logout
{
    public record Command(string RefreshToken) : IRequest<OperationResult<bool>>;

    internal sealed class Handler(
        ICachingService cachingService,
        IJwtTokenService jwtTokenService,
        ILogger<Handler> logger
    ) : IRequestHandler<Command, OperationResult<bool>>
    {
        public async Task<OperationResult<bool>> Handle(Command request, CancellationToken cancellationToken)
        {
            var principal = jwtTokenService.ValidateRefreshToken(request.RefreshToken);
            if (principal is null)
                return OperationResult.Unauthorized("Invalid refresh token");

            var userIdClaim = principal.Claims.FirstOrDefault(c => c.Type == "userId");
            var jtiClaim = principal.Claims.FirstOrDefault(c => c.Type == "jti")?.Value;

            if (userIdClaim is null || !Ulid.TryParse(userIdClaim.Value, out var userId) || string.IsNullOrEmpty(jtiClaim))
                return OperationResult.Unauthorized("Invalid token claims");

            var cacheKey = Constant.CacheKeys.RefreshToken(userId, jtiClaim);

            try
            {
                await cachingService.RemoveAsync(cacheKey, cancellationToken);
                logger.LogInformation("User {UserId} logged out, refresh token invalidated", userId);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to remove refresh token for user {UserId} during logout", userId);
            }

            return OperationResult.Ok(true);
        }
    }
}
