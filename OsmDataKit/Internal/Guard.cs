namespace OsmDataKit.Internal;

using System;

// ArgumentNullException.ThrowIfNull and similar methods are not available in .NET Standard 2.0
internal static class Guard
{
    public static T NotNull<T>(T? value, string paramName) where T : class =>
        value ?? throw new ArgumentNullException(paramName);

    public static string NotNullOrWhiteSpace(string? value, string paramName)
    {
        if (value == null)
            throw new ArgumentNullException(paramName);

        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException("The value cannot be an empty string or composed entirely of whitespace.", paramName);

        return value;
    }

    public static void NotEmpty(int count, string paramName)
    {
        if (count == 0)
            throw new ArgumentException("The collection cannot be empty.", paramName);
    }

    public static void Positive(int? value, string paramName)
    {
        if (value <= 0)
            throw new ArgumentOutOfRangeException(paramName, value, "The value must be positive.");
    }
}
