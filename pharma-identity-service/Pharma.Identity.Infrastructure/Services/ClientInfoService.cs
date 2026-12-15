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

        var ip = context.Request.Headers["X-Forwarded-For"].FirstOrDefault()?.Split(',').First().Trim();

        if (string.IsNullOrEmpty(ip))
        {
            ip = context.Request.Headers["X-Real-IP"].FirstOrDefault()?.Trim();
        }

        if (string.IsNullOrEmpty(ip))
        {
            var remoteIp = context.Connection.RemoteIpAddress;
            if (remoteIp is not null)
            {
                // Strip IPv4-mapped IPv6 prefix (::ffff:x.x.x.x → x.x.x.x)
                ip = remoteIp.IsIPv4MappedToIPv6
                    ? remoteIp.MapToIPv4().ToString()
                    : remoteIp.ToString();
            }
        }

        return ip;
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
            BrowserVersion = new[] { userAgent.UA.Major, userAgent.UA.Minor, userAgent.UA.Patch }
                .Where(v => !string.IsNullOrEmpty(v))
                .Aggregate((a, b) => $"{a}.{b}"),
            Os = userAgent.OS.Family,
            OsVersion = new[] { userAgent.OS.Major, userAgent.OS.Minor }
                .Where(v => !string.IsNullOrEmpty(v))
                .Aggregate((a, b) => $"{a}.{b}"),
            DeviceFamily = userAgent.Device.Family,
            DeviceBrand = userAgent.Device.Brand,
            DeviceModel = userAgent.Device.Model,
            IsMobile = userAgent.Device.Family is not ("Other" or "Spider"),
            Raw = userAgentString
        };
    }
}