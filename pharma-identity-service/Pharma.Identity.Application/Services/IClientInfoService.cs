using Pharma.Identity.Domain.Entities;

namespace Pharma.Identity.Application.Services;

public interface IClientInfoService
{
    string? GetClientIpAddress();

    DeviceInfo? GetClientUserAgent();
}