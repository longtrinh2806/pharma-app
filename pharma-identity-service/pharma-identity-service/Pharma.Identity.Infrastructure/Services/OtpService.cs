using Pharma.Identity.Application.Common.Abstractions;

namespace Pharma.Identity.Infrastructure.Services;

public class OtpService(ICachingService cachingService) : IOtpService
{
    private const int OtpLength = 6;
    private const int OtpExpirationMinutes = 3;
    private readonly Random _random = new();

    public async Task<string> GenerateOtpAsync(string email, CancellationToken cancellationToken = default)
    {
        var otp = GenerateRandomOtp();
        var cachedKey = $"otp:{email}";

        await cachingService.SetAsync(
            key: cachedKey,
            value: otp,
            expiration: TimeSpan.FromMinutes(OtpExpirationMinutes),
            cancellationToken: cancellationToken
        );

        return otp;
    }

    public async Task<bool> VerifyOtpAsync(string email, string otp, CancellationToken cancellationToken = default)
    {
        var cachedKey = $"otp:{email}";
        var cachedOtp = await cachingService.GetAsync<string>( 
            key: cachedKey,
            cancellationToken: cancellationToken
        );

        return cachedOtp != null && cachedOtp == otp;
    }

    private string GenerateRandomOtp()
    {
        return _random.Next(100000, 999999).ToString();
    }
}