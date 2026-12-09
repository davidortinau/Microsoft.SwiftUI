using Microsoft.SwiftUI.Next.Elements;

sealed class DatePickerProbe : Component
{
    private DateTimeOffset _date = new(2026, 12, 8, 12, 0, 0, TimeSpan.Zero);
    private bool _reject;
    private int _calls;

    protected override Element Body() => new VStack("date-root")
    {
        Spacing = 8,
        Children = [
            DatePickerBinding.Create("date-picker", "Choose date", _date, value =>
            {
                if (System.Environment.GetEnvironmentVariable("GAP_SILENT") != "1") _calls++;
                if (!_reject) _date = value;
            }, new(2026, 12, 7, 0, 0, 0, TimeSpan.Zero), new(2026, 12, 20, 23, 59, 0, TimeSpan.Zero),
            DatePickerComponents.Date).DatePickerStyle(DatePickerStyle.Graphical),
            new Text("date-value") { Value = _date.ToString("yyyy-MM-dd") },
            new Text("date-calls") { Value = $"calls={_calls}" },
            new Button("set-date") { Title = "Set December 12", Action = () => _date = new(2026, 12, 12, 12, 0, 0, TimeSpan.Zero) },
            new Button("reject-date") { Title = "Reject changes", Action = () => _reject = true }
        ]
    }.Padding(20).Environment(EnvironmentValues.Locale, "en_US");
}

sealed class DatePickerChecks : Component
{
    protected override Element Body()
    {
        var date = new DateTimeOffset(2026, 12, 8, 12, 0, 0, TimeSpan.Zero);
        DateTimeOffset callback = default;
        var picker = DatePickerBinding.Create("check", "", date, value => callback = value);
        picker.Changed!((date.AddDays(1).AddHours(11) - DateTimeOffset.UnixEpoch).TotalSeconds);
        bool Throws(Action action)
        {
            try { action(); return false; }
            catch (ArgumentException) { return true; }
        }
        return new VStack("checks")
        {
            Children = [
                new Text("range") { Value = $"rangeRejected={Throws(() => DatePickerBinding.Create("bad", "", date, _ => { }, date.AddDays(1), date))}" },
                new Text("raw-range") { Value = $"rawRangeRejected={Throws(() => _ = new DatePicker("bad") { Minimum = 20, Maximum = 10 })}" },
                new Text("reverse-range") { Value = $"reverseRangeRejected={Throws(() => _ = new DatePicker("bad") { Maximum = 10, Minimum = 20 })}" },
                new Text("nan") { Value = $"nanRejected={Throws(() => _ = new DatePicker("nan") { Selection = double.NaN })}" },
                new Text("infinity") { Value = $"infinityRejected={Throws(() => _ = new DatePicker("infinity") { Minimum = double.PositiveInfinity })}" },
                new Text("offset") { Value = $"day={callback.Day} offset={callback.Offset.TotalHours}" }
            ]
        };
    }
}
