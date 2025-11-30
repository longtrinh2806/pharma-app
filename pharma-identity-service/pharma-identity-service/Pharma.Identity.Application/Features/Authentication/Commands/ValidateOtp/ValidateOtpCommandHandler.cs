using MediatR;
using Pharma.Identity.Application.Common.Abstractions;
using Pharma.Identity.Application.Common.OperationResult;
using Pharma.Identity.Domain.Entities;

namespace Pharma.Identity.Application.Features.Authentication.Commands.ValidateOtp;

public class ValidateOtpCommandHandler(
    IOtpService otpService,
    ICachingService cachingService,
    IGenericRepository<User> userRepository
) : IRequestHandler<ValidateOtpCommand, OperationResult>
{
    public async Task<OperationResult> Handle(ValidateOtpCommand request, CancellationToken cancellationToken)
    {
        var isValidOtp = await otpService.VerifyOtpAsync(email: request.Email, otp: request.Otp, cancellationToken);

        if (!isValidOtp)
        {
            return OperationResult.BadRequest("Invalid or expired OTP.");
        }

        var pendingUserCacheKey = Constant.CacheKeys.PendingUser(request.Email);

        var pendingUser = await cachingService.GetAsync<User>(pendingUserCacheKey, cancellationToken);

        if (pendingUser is null)
        {
            return OperationResult.BadRequest("No pending registration found for the provided email.");
        }

        await userRepository.AddAsync(pendingUser, cancellationToken);
        await cachingService.RemoveAsync(pendingUserCacheKey, cancellationToken);

        return OperationResult.Ok();
    }
}