using MediatR;
using Pharma.Identity.Application.Common.Abstractions;
using Pharma.Identity.Application.Features.UserProfile.DTOs;
using Pharma.Identity.Domain.Entities;
using Pharma.SharedKernel.Application.Common.Abstractions;
using Pharma.SharedKernel.Application.Common.OperationResult;

namespace Pharma.Identity.Application.Features.UserProfile.Queries;

public static class GetUserProfile
{
    public record Query : IRequest<OperationResult<UserProfileDto>>;

    internal sealed class Handler(
        ICurrentUser currentUser,
        IReadOnlyRepository<User> userRepository
    ) : IRequestHandler<Query, OperationResult<UserProfileDto>>
    {
        public async Task<OperationResult<UserProfileDto>> Handle(
            Query request,
            CancellationToken cancellationToken
        )
        {
            var currentUserProfile = await userRepository.GetFirstOrDefaultAsync(
                predicate: user => user.UserId == currentUser.UserId,
                include: null,
                selector: user => new UserProfileDto
                {
                    UserId = user.UserId,
                    Email = user.Email,
                    FirstName = user.FirstName,
                    LastName = user.LastName,
                    IsTwoFactorEnabled = user.IsTwoFactorEnabled
                },
                cancellationToken
            );

            if (currentUserProfile is null)
            {
                return OperationResult.NotFound("User profile not found.");
            }

            return OperationResult.Ok(currentUserProfile);
        }
    }
}