using MediatR;
using Pharma.Identity.Application.Common.OperationResult;

namespace Pharma.Identity.Application.Features.Authentication.Commands.Register;

public record RegisterCommand(string Email, string Password, string ConfirmPassword) : IRequest<OperationResult>;