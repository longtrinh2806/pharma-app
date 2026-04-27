using MaxMind.GeoIP2;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Pharma.Identity.Application.Services;

namespace Pharma.Identity.Infrastructure.Services;

public class GeoLocationService : IGeoLocationService, IDisposable
{
    private readonly DatabaseReader? _reader;
    private readonly ILogger<GeoLocationService> _logger;

    public GeoLocationService(IConfiguration configuration, ILogger<GeoLocationService> logger)
    {
        _logger = logger;
        var dbPath = configuration["GeoLite2:DatabasePath"];

        if (string.IsNullOrEmpty(dbPath) || !File.Exists(dbPath))
        {
            _logger.LogWarning("GeoLite2 database not found at '{Path}'. Location lookup disabled.", dbPath);
            return;
        }

        _reader = new DatabaseReader(dbPath);
    }

    public string? GetLocation(string? ipAddress)
    {
        if (_reader is null || string.IsNullOrEmpty(ipAddress))
            return null;

        // Skip private/loopback addresses
        if (ipAddress is "127.0.0.1" or "::1" || ipAddress.StartsWith("192.168.") || ipAddress.StartsWith("10."))
            return null;

        try
        {
            var city = _reader.City(ipAddress);

            var parts = new List<string>();
            if (!string.IsNullOrEmpty(city.City.Name))
                parts.Add(city.City.Name);
            if (!string.IsNullOrEmpty(city.Country.IsoCode))
                parts.Add(city.Country.IsoCode);

            return parts.Count > 0 ? string.Join(", ", parts) : null;
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "Could not resolve location for IP {IpAddress}", ipAddress);
            return null;
        }
    }

    public void Dispose() => _reader?.Dispose();
}
