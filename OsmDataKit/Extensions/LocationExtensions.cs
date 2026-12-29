namespace OsmDataKit;

using OsmDataKit.Internal;
using System;
using System.Collections.Generic;

/// <summary>
/// Extension methods for sequences of <see cref="Location"/>.
/// </summary>
public static class LocationExtensions
{
    private const long _halfCircle = 180L * Location.Scale;
    private const long _circle = 360L * Location.Scale;

    /// <summary>
    /// Returns the center of the bounding box of the locations.
    /// A box wider than 180 degrees is measured across the 180th meridian.
    /// </summary>
    /// <exception cref="ArgumentException">There are no locations.</exception>
    public static Location CenterLocation(this IEnumerable<Location> locations)
    {
        Guard.NotNull(locations);

        var minLat = int.MaxValue;
        var maxLat = int.MinValue;
        var minLng = long.MaxValue;
        var maxLng = long.MinValue;

        foreach (var location in locations)
        {
            var lat = location.ScaledLatitude;
            long lng = location.ScaledLongitude;

            if (minLat > lat)
                minLat = lat;

            if (maxLat < lat)
                maxLat = lat;

            if (minLng > lng)
                minLng = lng;

            if (maxLng < lng)
                maxLng = lng;
        }

        if (minLat == int.MaxValue)
            throw new ArgumentException("The collection cannot be empty.", nameof(locations));

        // Such a wide object most likely crosses the 180th meridian,
        // so it is measured again with western longitudes moved 360 degrees east
        if (maxLng - minLng > _halfCircle)
        {
            var minMovedLng = long.MaxValue;
            var maxMovedLng = long.MinValue;

            foreach (var location in locations)
            {
                long lng = location.ScaledLongitude;

                if (lng < 0)
                    lng += _circle;

                if (minMovedLng > lng)
                    minMovedLng = lng;

                if (maxMovedLng < lng)
                    maxMovedLng = lng;
            }

            if (maxMovedLng - minMovedLng < maxLng - minLng)
            {
                minLng = minMovedLng;
                maxLng = maxMovedLng;
            }
        }

        var centerLng = (minLng + maxLng) / 2;

        if (centerLng > _halfCircle)
            centerLng -= _circle;

        return Location.FromScaled((int)(((long)minLat + maxLat) / 2), (int)centerLng);
    }
}
