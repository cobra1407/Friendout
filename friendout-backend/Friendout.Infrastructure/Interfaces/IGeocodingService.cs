using System.Threading;
using System.Threading.Tasks;

namespace Friendout.Infrastructure.Interfaces;

/// <summary>
/// Converts geographic coordinates into human-readable place names.
/// </summary>
public interface IGeocodingService
{
    /// <summary>
    /// Attempts to resolve a human-readable place name (city/town) from coordinates.
    /// Returns null on failure — callers must fall back to a generic label, never
    /// let a geocoding failure block the calling operation.
    /// </summary>
    /// <param name="latitude">The latitude in decimal degrees.</param>
    /// <param name="longitude">The longitude in decimal degrees.</param>
    /// <param name="cancellationToken">A token to cancel the lookup.</param>
    /// <returns>The place name, or <c>null</c> if it could not be resolved.</returns>
    Task<string?> ReverseGeocodeAsync(double latitude, double longitude, CancellationToken cancellationToken = default);
}
