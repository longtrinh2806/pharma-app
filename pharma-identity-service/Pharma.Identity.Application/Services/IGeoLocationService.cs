namespace Pharma.Identity.Application.Services;

public interface IGeoLocationService
{
    string? GetLocation(string? ipAddress);
}
