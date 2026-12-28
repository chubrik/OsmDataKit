namespace OsmDataKit;

using System;

public readonly struct Location : IEquatable<Location>
{
    // OSM stores coordinates as integers in units of 1e-7 degrees
    internal const int Scale = 10_000_000;

    internal int ScaledLatitude { get; }

    internal int ScaledLongitude { get; }

    public double Latitude => (double)ScaledLatitude / Scale;

    public double Longitude => (double)ScaledLongitude / Scale;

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

    public bool Equals(Location other) =>
        ScaledLatitude == other.ScaledLatitude &&
        ScaledLongitude == other.ScaledLongitude;

    public override bool Equals(object? obj) => obj is Location other && Equals(other);

    public override int GetHashCode() => HashCode.Combine(ScaledLatitude, ScaledLongitude);

    public static bool operator ==(Location left, Location right) => left.Equals(right);

    public static bool operator !=(Location left, Location right) => !left.Equals(right);

    #endregion
}
