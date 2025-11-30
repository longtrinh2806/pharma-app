using MediatR;
using Pharma.Identity.Application.Common.OperationResult;
using Pharma.Identity.Application.Features.Authentication.DTOs;

namespace Pharma.Identity.Application.Features.Authentication.Commands.Login;

public record LoginCommand(string Email, string Password) : IRequest<OperationResult<LoginResponse>>;