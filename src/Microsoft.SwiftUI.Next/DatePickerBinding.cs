namespace Microsoft.SwiftUI.Next.Elements;

/// <summary>Adapts a SwiftUI Binding&lt;Date&gt; to a C# value and change callback.</summary>
public static class DatePickerBinding
{
    /// <summary>
    /// Creates a native DatePicker with a DateTimeOffset selection and optional inclusive bounds.
    /// The callback sets the app's selection; a new descriptor sends that value back to SwiftUI.
    /// Values represent instants, not local wall-clock times. SwiftUI uses its environment calendar
    /// and time zone to display them. Subsecond precision is preserved by the bridge.
    /// </summary>
    public static DatePicker Create(string key, string title, DateTimeOffset selection,
        Action<DateTimeOffset> changed, DateTimeOffset? minimum = null, DateTimeOffset? maximum = null,
        DatePickerComponents displayedComponents = DatePickerComponents.DateAndTime)
    {
        ArgumentNullException.ThrowIfNull(changed);
        return new DatePicker(key)
        {
            Title = title,
            Selection = Seconds(selection),
            Minimum = minimum is { } lower ? Seconds(lower) : null,
            Maximum = maximum is { } upper ? Seconds(upper) : null,
            DisplayedComponents = displayedComponents,
            Changed = seconds => changed(DateTimeOffset.UnixEpoch.AddSeconds(seconds))
        };
    }

    private static double Seconds(DateTimeOffset value) => (value - DateTimeOffset.UnixEpoch).TotalSeconds;
}
