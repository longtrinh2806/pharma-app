namespace Pharma.Identity.Domain.Entities;

public record DeviceInfo
{
    public string? Browser { get; init; }

    public string? BrowserVersion { get; init; }

    public string? Os { get; init; }

    public string? OsVersion { get; init; }

    public string? DeviceFamily { get; init; }

    public string? DeviceBrand { get; init; }

    public string? DeviceModel { get; init; }

    public bool IsMobile { get; init; }

    public string? Raw { get; init; }
}