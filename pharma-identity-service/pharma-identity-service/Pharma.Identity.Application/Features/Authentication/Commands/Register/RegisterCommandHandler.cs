using MediatR;
using Pharma.Identity.Application.Common.Abstractions;
using Pharma.Identity.Application.Common.OperationResult;
using Pharma.Identity.Application.Features.Authentication.DomainEvents;
using Pharma.Identity.Domain.Entities;

namespace Pharma.Identity.Application.Features.Authentication.Commands.Register;

public class RegisterCommandHandler(
    IMediator mediator,
    IPasswordHasher passwordHasher,
    ICachingService cachingService,
    IGenericRepository<User> userRepository
) : IRequestHandler<RegisterCommand, OperationResult>
{
    public async Task<OperationResult> Handle(RegisterCommand request, CancellationToken cancellationToken)
    {
        User? existingUser;
        
        var cachedUserKey = Constant.CacheKeys.PendingUser(request.Email);
        var cachedUser = await cachingService.GetAsync<User>(cachedUserKey, cancellationToken);
        if (cachedUser is not null)
        {
            existingUser = cachedUser;
        }
        else
        {
            existingUser = await userRepository.GetFirstOrDefaultAsync(
                user => user.Email == request.Email,
                cancellationToken: cancellationToken
            );
        }

        if (existingUser is not null)
        {
            return OperationResult.BadRequest("User with the given email already exists.");
        }

        var newUser = new User
        {
            UserId = Ulid.NewUlid(),
            Email = request.Email,
            Password = passwordHasher.HashPassword(request.Password)
        };

        await mediator.Publish(new UserRegisteredEvent(newUser), cancellationToken);

        return OperationResult.Ok();
    }
}