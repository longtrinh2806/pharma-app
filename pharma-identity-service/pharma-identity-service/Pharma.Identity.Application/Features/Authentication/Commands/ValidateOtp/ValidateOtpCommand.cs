using MediatR;
using Pharma.Identity.Application.Common.OperationResult;

namespace Pharma.Identity.Application.Features.Authentication.Commands.ValidateOtp;

public record ValidateOtpCommand(string Email, string Otp) : IRequest<OperationResult>;