using System.Text.Json;
using System.Text;

namespace Microsoft.SwiftUI.Next.Elements;

/// <summary>SwiftUI Gradient.Stop: a color and its location along the gradient.</summary>
public readonly record struct GradientStop(Color Color, double Location);

/// <summary>SwiftUI LinearGradient, usable as a ShapeStyle in fill, background and foregroundStyle.</summary>
public readonly record struct LinearGradient
{
    private readonly string? _spec;
    internal string Spec => _spec ?? throw new InvalidOperationException("Construct a linear gradient with colors or stops.");

    public LinearGradient(Color[] colors, UnitPoint startPoint, UnitPoint endPoint)
    {
        ArgumentNullException.ThrowIfNull(colors);
        _spec = Encode(colors, null, startPoint, endPoint);
    }

    public LinearGradient(GradientStop[] stops, UnitPoint startPoint, UnitPoint endPoint)
    {
        ArgumentNullException.ThrowIfNull(stops);
        _spec = Encode(null, stops, startPoint, endPoint);
    }

    private static string Encode(Color[]? colors, GradientStop[]? stops, UnitPoint start, UnitPoint end)
    {
        using var buffer = new MemoryStream();
        using (var writer = new Utf8JsonWriter(buffer))
        {
            writer.WriteStartObject();
            writer.WriteStartArray(colors is not null ? "colors" : "stops");
            if (colors is not null)
                foreach (var color in colors)
                    writer.WriteStringValue(color.Spec);
            if (stops is not null)
                foreach (var stop in stops)
                {
                    writer.WriteStartObject();
                    writer.WriteString("color", stop.Color.Spec);
                    writer.WriteNumber("location", stop.Location);
                    writer.WriteEndObject();
                }
            writer.WriteEndArray();
            writer.WriteStartArray("start");
            writer.WriteNumberValue(start.X);
            writer.WriteNumberValue(start.Y);
            writer.WriteEndArray();
            writer.WriteStartArray("end");
            writer.WriteNumberValue(end.X);
            writer.WriteNumberValue(end.Y);
            writer.WriteEndArray();
            writer.WriteEndObject();
        }
        return "linear:" + Encoding.UTF8.GetString(buffer.ToArray());
    }
}
