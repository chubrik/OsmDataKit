namespace OsmDataKit;

using OsmDataKit.Internal;
using System;
using System.Collections.Generic;

public static class LocationExtensions
{
    public static Location CenterLocation(this IEnumerable<Location> locations)
    {
        Guard.NotNull(locations, nameof(locations));

        var minLat = double.NaN;
        var maxLat = double.NaN;
        var minLng = double.NaN;
        var maxLng = double.NaN;

        foreach (var location in locations)
        {
            if (double.IsNaN(minLat))
            {
                minLat = maxLat = location.Latitude;
                minLng = maxLng = location.Longitude;
                continue;
            }

            if (minLat > location.Latitude)
                minLat = location.Latitude;
            else
            if (maxLat < location.Latitude)
                maxLat = location.Latitude;

            if (minLng > location.Longitude)
                minLng = location.Longitude;
            else
            if (maxLng < location.Longitude)
                maxLng = location.Longitude;
        }

        if (double.IsNaN(minLat))
            throw new ArgumentException("The collection cannot be empty.", nameof(locations));

        return new Location((minLat + maxLat) / 2, (minLng + maxLng) / 2);
    }
}
