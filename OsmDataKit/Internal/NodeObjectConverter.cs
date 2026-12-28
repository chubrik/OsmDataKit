namespace OsmDataKit.Internal;

using System;
using System.Collections.Generic;
using System.Text.Json;

internal sealed class NodeObjectConverter : GeoObjectConverter<NodeObject>
{
    private const string _locationPropName = "l";

    public override NodeObject Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.StartObject)
            throw new InvalidOperationException();

        long id = 0;
        Dictionary<string, string>? tags = null;
        Location? location = null;
        double latitude, longitude;

        for (; ; )
        {
            reader.Read();

            if (reader.TokenType == JsonTokenType.EndObject)
                return new NodeObject(id, location!.Value, tags);

            if (reader.TokenType != JsonTokenType.PropertyName)
                throw new InvalidOperationException();

            switch (reader.GetString())
            {
                case IdPropName:
                    reader.Read();
                    id = reader.GetInt64();
                    break;

                case TagsPropName:
                    tags = ReadTagsJson(ref reader);
                    break;

                case _locationPropName:
                    reader.Read();

                    if (reader.TokenType != JsonTokenType.StartArray)
                        throw new InvalidOperationException();

                    reader.Read();
                    latitude = reader.GetDouble();
                    reader.Read();
                    longitude = reader.GetDouble();
                    location = new Location(latitude, longitude);
                    reader.Read();

                    if (reader.TokenType != JsonTokenType.EndArray)
                        throw new InvalidOperationException();

                    break;

                default:
                    throw new InvalidOperationException();
            }
        }
    }

    public override void Write(Utf8JsonWriter writer, NodeObject value, JsonSerializerOptions options)
    {
        writer.WriteStartObject();
        writer.WriteNumber(IdPropName, value.Id);
        WriteTagsJson(writer, value);
        writer.WritePropertyName(_locationPropName);
        writer.WriteStartArray();
        WriteCoordinate(writer, value.Location.ScaledLatitude);
        WriteCoordinate(writer, value.Location.ScaledLongitude);
        writer.WriteEndArray();
        writer.WriteEndObject();
    }

    // Writes digits of the scaled integer itself instead of calling WriteNumberValue(double).
    // On .NET Framework the standard formatting gives 17 significant digits ("-58.880675599999996"),
    // which pollutes the cache and makes it 1.5 times larger. On modern .NET the digits are the same,
    // but this is 4 times faster (8 times on .NET Framework).
    private static void WriteCoordinate(Utf8JsonWriter writer, int scaled)
    {
        Span<byte> buffer = stackalloc byte[12];
        var position = buffer.Length;
        var abs = (uint)Math.Abs(scaled);
        var whole = abs / Location.Scale;
        var fraction = abs % Location.Scale;

        if (fraction != 0)
        {
            var digits = 7;

            for (; fraction % 10 == 0; digits--)
                fraction /= 10;

            for (; digits > 0; digits--)
            {
                buffer[--position] = (byte)('0' + fraction % 10);
                fraction /= 10;
            }

            buffer[--position] = (byte)'.';
        }

        do
        {
            buffer[--position] = (byte)('0' + whole % 10);
            whole /= 10;
        }
        while (whole != 0);

        if (scaled < 0)
            buffer[--position] = (byte)'-';

        writer.WriteRawValue(buffer.Slice(position), skipInputValidation: true);
    }
}
