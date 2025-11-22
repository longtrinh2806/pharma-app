using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Pharma.Identity.Application.Common.Interfaces;

namespace Pharma.Identity.Infrastructure.Services;

public class CurrentUserService(IHttpContextAccessor httpContextAccessor) : ICurrentUserService
{
    public Ulid UserId
    {
        get
        {
            var userIdClaim = httpContextAccessor.HttpContext?.User?.FindFirst("UserId")?.Value;

            if (userIdClaim != null && Ulid.TryParse(userIdClaim, out var ulid))
            {
                return ulid;
            }

            return Ulid.Empty;
        }
    }

    public string? UserEmail => httpContextAccessor.HttpContext?.User?.FindFirst(ClaimTypes.Email)?.Value ?? null;
}