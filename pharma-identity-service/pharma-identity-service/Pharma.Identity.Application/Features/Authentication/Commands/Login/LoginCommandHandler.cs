using MediatR;
using Pharma.Identity.Application.Common.Abstractions;
using Pharma.Identity.Application.Common.OperationResult;
using Pharma.Identity.Application.Features.Authentication.DTOs;
using Pharma.Identity.Domain.Entities;

namespace Pharma.Identity.Application.Features.Authentication.Commands.Login;


public class LoginHandler(IGenericRepository<User> userRepository) : IRequestHandler<LoginCommand, OperationResult<LoginResponse>>
{
    public async Task<OperationResult<LoginResponse>> Handle(LoginCommand request, CancellationToken cancellationToken)
    {
        return OperationResult.Ok(new LoginResponse());
    }
}