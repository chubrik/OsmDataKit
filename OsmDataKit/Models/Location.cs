namespace OsmDataKit;

using System;

/// <summary>
/// Geographic coordinates with the precision of OSM: 7 decimal places.
/// </summary>
public readonly struct Location : IEquatable<Location>
{
    // OSM stores coordinates as integers in units of 1e-7 degrees
    internal const int Scale = 10_000_000;

    internal int ScaledLatitude { get; }

    internal int ScaledLongitude { get; }

    /// <summary>
    /// The latitude in degrees, from -90 to 90.
    /// </summary>
    public double Latitude => (double)ScaledLatitude / Scale;

    /// <summary>
    /// The longitude in degrees, from -180 to 180.
    /// </summary>
    public double Longitude => (double)ScaledLongitude / Scale;

    /// <summary>
    /// Creates coordinates. The values are rounded to 7 decimal places.
    /// </summary>
    /// <param name="latitude">The latitude in degrees, from -90 to 90.</param>
    /// <param name="longitude">The longitude in degrees, from -180 to 180.</param>
    /// <exception cref="ArgumentOutOfRangeException">A value is out of its range or is not a number.</exception>
    public Location(double latitude, double longitude)
    {
        // OsmSharp returns about a third of coordinates with a binary tail ("53.904539800000006"
        // instead of "53.9045398"), so they are rounded back to the values stored in OSM

        if (latitude >= -90 && latitude <= 90)
            ScaledLatitude = (int)Math.Round(latitude * Scale);
        else
            throw new ArgumentOutOfRangeException(nameof(latitude));

        if (longitude >= -180 && longitude <= 180)
            ScaledLongitude = (int)Math.Round(longitude * Scale);
        else
            throw new ArgumentOutOfRangeException(nameof(longitude));
    }

    private Location(int scaledLatitude, int scaledLongitude)
    {
        ScaledLatitude = scaledLatitude;
        ScaledLongitude = scaledLongitude;
    }

    internal static Location FromScaled(int scaledLatitude, int scaledLongitude) =>
        new(scaledLatitude, scaledLongitude);

    #region Equals

    /// <inheritdoc/>
    public bool Equals(Location other) =>
        ScaledLatitude == other.ScaledLatitude &&
        ScaledLongitude == other.ScaledLongitude;

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is Location other && Equals(other);

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(ScaledLatitude, ScaledLongitude);

    /// <summary>
    /// Tells whether the coordinates are equal.
    /// </summary>
    public static bool operator ==(Location left, Location right) => left.Equals(right);

    /// <summary>
    /// Tells whether the coordinates are different.
    /// </summary>
    public static bool operator !=(Location left, Location right) => !left.Equals(right);

    #endregion
}
