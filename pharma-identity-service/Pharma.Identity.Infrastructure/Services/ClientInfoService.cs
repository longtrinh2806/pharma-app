using Microsoft.AspNetCore.Http;
using Pharma.Identity.Application.Services;
using Pharma.Identity.Domain.Entities;
using UAParser;

namespace Pharma.Identity.Infrastructure.Services;

public class ClientInfoService(IHttpContextAccessor httpContextAccessor) : IClientInfoService
{
    public string? GetClientIpAddress()
    {
        var context = httpContextAccessor.HttpContext;

        if (context is null)
        {
            return null;
        }

        var ip = context.Connection.RemoteIpAddress?.ToString();

        if (string.IsNullOrEmpty(ip))
        {
            ip = context.Request.Headers["X-Forwarded-For"].FirstOrDefault()?.Split(',').First().Trim();
        }

        return ip ?? null;
    }

    public DeviceInfo? GetClientUserAgent()
    {
        var userAgentString = httpContextAccessor.HttpContext?.Request.Headers.UserAgent.ToString();

        if (string.IsNullOrEmpty(userAgentString))
        {
            return null;
        }
        
        var parser = Parser.GetDefault();
        var userAgent = parser.Parse(userAgentString);

        return new DeviceInfo
        {
            Browser = userAgent.UA.Family,
            BrowserVersion = userAgent.UA.Family,
            Os = userAgent.OS.Family,
            OsVersion = $"{userAgent.OS.Major}.{userAgent.OS.Minor}",
            DeviceFamily = userAgent.Device.Family,
            DeviceBrand = userAgent.Device.Brand,
            DeviceModel = userAgent.Device.Model,
            IsMobile = userAgent.Device.Family is not ("Other" or "Spider"),
            Raw = userAgentString
        };
    }
}