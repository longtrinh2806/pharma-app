using MassTransit;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using FluentEmail.MailKitSmtp;
using MailKit.Security;
using Pharma.Notification.Application.Features.Authentication.Consumers;
using Pharma.Notification.Application.Features.Authentication.Messages;
using Pharma.Notification.Application.Interfaces;
using Pharma.Notification.Infrastructure.Services;
using Pharma.SharedKernel.Infrastructure.Authentication;
using Serilog;

namespace Pharma.Notification.Infrastructure;

public static class DependencyInjection
{
    public static void AddInfrastructureServices(this IServiceCollection services, IConfiguration configuration)
    {
        #region Serilog Configuration

        Log.Logger = new LoggerConfiguration()
            .ReadFrom.Configuration(configuration)
            .Enrich.FromLogContext()
            .Enrich.WithMachineName()
            .Enrich.WithEnvironmentName()
            .WriteTo.Console(outputTemplate:
                "[{Timestamp:yyyy-MM-dd HH:mm:ss} {Level:u3}] {Message:lj} {Properties:j}{NewLine}{Exception}")
            .CreateLogger();

        #endregion

        #region MassTransit Configuration

        var rabbitMqConnectionString = Environment.GetEnvironmentVariable("RABBITMQ_CONNECTION_STRING");

        services.AddMassTransit(x =>
        {
            x.AddConsumer<IdentityUserRegisteredConsumer>();

            x.UsingRabbitMq((context, config) =>
            {
                if (!string.IsNullOrEmpty(rabbitMqConnectionString))
                {
                    config.Host(rabbitMqConnectionString);
                }

                config.Message<IdentityUserRegisteredEvent>(configurator =>
                {
                    configurator.SetEntityName("identity.user-registered");
                });

                config.ConfigureEndpoints(context);
            });
        });

        #endregion

        #region JWT Configuration

        services.AddPharmaJwtAuthentication();

        #endregion

        #region FluentEmail Configuration

        var smtpHost = Environment.GetEnvironmentVariable("BREVO_SMTP_HOST") ?? "smtp-relay.brevo.com";
        var smtpPortString = Environment.GetEnvironmentVariable("BREVO_SMTP_PORT");
        var smtpPort = int.TryParse(smtpPortString, out var port) ? port : 587;
        var smtpUser = Environment.GetEnvironmentVariable("BREVO_SMTP_USER") ?? string.Empty;
        var smtpPass = Environment.GetEnvironmentVariable("BREVO_SMTP_PASS") ?? string.Empty;
        var fromEmail = Environment.GetEnvironmentVariable("MAIL_FROM_EMAIL") ?? "noreply@pharma.com";
        var fromName = Environment.GetEnvironmentVariable("MAIL_FROM_NAME") ?? "Pharma System";

        services.AddFluentEmail(fromEmail, fromName)
            .AddMailKitSender(new SmtpClientOptions
            {
                Server = smtpHost,
                Port = smtpPort,
                User = smtpUser,
                Password = smtpPass,
                RequiresAuthentication = !string.IsNullOrEmpty(smtpUser),
                SocketOptions = SecureSocketOptions.StartTls // Brevo requires StartTLS on port 587
            });

        #endregion

        services.AddScoped<IEmailService, EmailService>();
    }
}