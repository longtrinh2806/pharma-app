using MediatR;
using Pharma.Identity.Application.Common.Abstractions;
using Pharma.Identity.Domain.Entities;
using Pharma.SharedKernel.Application.Common.Abstractions;
using Pharma.SharedKernel.Application.Common.OperationResult;

namespace Pharma.Identity.Application.Features.UserProfile.Commands;

public static class UpdateUserProfile
{
    public record Command(string FirstName, string LastName) : IRequest<OperationResult>;

    internal sealed class Handler(
        ICurrentUser currentUser,
        IGenericRepository<User> userRepository
    ) : IRequestHandler<Command, OperationResult>
    {
        public async Task<OperationResult> Handle(Command request, CancellationToken cancellationToken)
        {
            var existingUser = await userRepository.GetFirstOrDefaultAsync(
                user => user.UserId == currentUser.UserId,
                cancellationToken: cancellationToken
            );

            if (existingUser is null)
            {
                return OperationResult.NotFound("User not found.");
            }

            existingUser.FirstName = request.FirstName;
            existingUser.LastName = request.LastName;

            await userRepository.UpdateAsync(existingUser, cancellationToken);

            return OperationResult.Ok();
        }
    }
}