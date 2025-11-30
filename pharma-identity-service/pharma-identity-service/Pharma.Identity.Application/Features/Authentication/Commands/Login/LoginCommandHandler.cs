using MediatR;
using Microsoft.Extensions.Logging;
using Pharma.Identity.Application.Common.Abstractions;
using Pharma.Identity.Application.Common.OperationResult;
using Pharma.Identity.Application.Features.Authentication.DTOs;
using Pharma.Identity.Domain.Entities;

namespace Pharma.Identity.Application.Features.Authentication.Commands.Login;

public class LoginHandler(
    ILogger <LoginHandler> logger,
    ICachingService cachingService,
    IPasswordHasher passwordHasher,
    IJwtTokenService jwtTokenService,
    IReadOnlyRepository<User> userRepository,
    IJwtTokenConfiguration jwtTokenConfiguration
) : IRequestHandler<LoginCommand, OperationResult<LoginResponse>>
{
    public async Task<OperationResult<LoginResponse>> Handle(LoginCommand request, CancellationToken cancellationToken)
    {
        var user = await userRepository.GetFirstOrDefaultAsync(
            user => user.Email == request.Email,
            cancellationToken: cancellationToken
        );

        if (user is null)
        {
            return OperationResult.BadRequest("Invalid email or password");
        }

        var isValidPassword = passwordHasher.VerifyPassword(request.Password, user.Password);

        if (!isValidPassword)
        {
            return OperationResult.BadRequest("Invalid email or password");
        }

        var refreshToken = jwtTokenService.GenerateRefreshToken();
        var accessToken = jwtTokenService.GenerateAccessToken(user.UserId, user.Email);

        var refreshTokenCacheKey = Constant.CacheKeys.RefreshToken(user.UserId);

        try
        {
            await cachingService.SetAsync(
                key: refreshTokenCacheKey,
                value: refreshToken,
                expiration: TimeSpan.FromDays(jwtTokenConfiguration.RefreshTokenExpirationDays),
                cancellationToken: cancellationToken
            );
        }
        catch (Exception ex)
        {
            logger.LogError(ex.Message);
        }

        return OperationResult.Ok(new LoginResponse
        {
            AccessToken = accessToken,
            RefreshToken = refreshToken
        });
    }
}