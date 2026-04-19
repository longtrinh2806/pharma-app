using FluentEmail.Core;
using Microsoft.Extensions.Logging;
using Pharma.Notification.Application.Interfaces;

namespace Pharma.Notification.Infrastructure.Services;

public class EmailService(IFluentEmail fluentEmail, ILogger<EmailService> logger) : IEmailService
{
    public async Task<bool> SendOtpEmailAsync(string toEmail, string otp)
    {
        try
        {
            var response = await fluentEmail
                .To(toEmail)
                .Subject("Your OTP Code from Pharma App")
                .Body($"Welcome to Pharma App! \n\nYour One-Time Password (OTP) for registration is: {otp}.\n\nPlease do not share this OTP with anyone.")
                .SendAsync();

            if (!response.Successful)
            {
                logger.LogError("Failed to send OTP email to {Email}. Errors: {Errors}", toEmail, string.Join(", ", response.ErrorMessages));
                return false;
            }

            logger.LogInformation("Successfully sent OTP email to {Email}", toEmail);
            return true;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Exception occurred while sending OTP email to {Email}", toEmail);
            return false;
        }
    }
}

