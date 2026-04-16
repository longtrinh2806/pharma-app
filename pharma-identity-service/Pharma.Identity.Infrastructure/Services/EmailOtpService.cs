using System.Security.Cryptography;
using Pharma.Identity.Application.Interfaces;
using Pharma.SharedKernel.Application.Interfaces;

namespace Pharma.Identity.Infrastructure.Services;

public class EmailOtpService(ICachingService cachingService) : IEmailOtpService
{
    private const int DefaultOtpExpirationMinutes = 1;

    public async Task<string> GenerateEmailOtpAsync(string email, TimeSpan? expiration = null,
        CancellationToken cancellationToken = default)
    {
        var otp = GenerateRandomOtp();
        var cachedKey = $"otp:{email}";

        await cachingService.SetAsync(
            key: cachedKey,
            value: otp,
            expiration: expiration ?? TimeSpan.FromMinutes(DefaultOtpExpirationMinutes),
            cancellationToken: cancellationToken
        );

        return otp;
    }

    public async Task<bool> VerifyEmailOtpAsync(string email, string otp, CancellationToken cancellationToken = default)
    {
        var cachedKey = $"otp:{email}";
        var cachedOtp = await cachingService.GetAsync<string>(
            key: cachedKey,
            cancellationToken: cancellationToken
        );

        if (cachedOtp == null || cachedOtp != otp)
        {
            return false;
        }

        // IMPORTANT: Remove OTP after successful consumption to prevent Replay Attacks
        await cachingService.RemoveAsync(cachedKey, cancellationToken);
        return true;
    }

    private static string GenerateRandomOtp()
    {
        return RandomNumberGenerator.GetInt32(100000, 1000000).ToString();
    }
}