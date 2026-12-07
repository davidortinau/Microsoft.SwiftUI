using Microsoft.SwiftUI.Next;
using Microsoft.SwiftUI.Next.Elements;

namespace SwiftUINext.Settings;

// The .13 SentenceStudio items, from the YouTube import rows (YouTubeImportView.cs:137,155,392 and
// YouTubeChannelView.cs:255,262): a one-line title that truncates at the tail, and a switch whose
// label is hidden but stays its accessibility label. The two switches at the bottom turn each item
// off, so one screen gives the before and after.
// Launch with -NextScreen p13. Do not rely on field initializers: Hot Reload does not run them.
internal sealed class Parity13Screen : Component
{
    private const string ChannelTitle = "한국어 듣기 연습 — Everyday Korean Listening Practice with Native Speakers";
    private const string VideoTitle = "Episode 42: Ordering coffee, asking for directions, and small talk at the market";

    private bool _limit;
    private bool _hidden;
    private bool _active;
    private bool _selected;
    private string _last;

    public Parity13Screen()
    {
        _limit = true;
        _hidden = true;
        _active = true;
        _last = "none";
    }

    private void Log(string value)
    {
        _last = value;
        Console.WriteLine($"NEXT_P13 {value}");
    }

    private int? Lines => _limit ? 1 : null;

    protected override Element Body() => new NavigationStack("native.p13.stack")
    {
        Children = [Page()],
    };

    private Element Page() => new Form("native.p13.form")
    {
        Title = "YouTube",
        TitleDisplayMode = "inline",
        Children =
        [
            new Section("native.p13.rows")
            {
                Children =
                [
                    new Text("native.p13.status")
                    {
                        Value = $"limit={(_limit ? 1 : 0)} hidden={(_hidden ? 1 : 0)} active={(_active ? 1 : 0)} selected={(_selected ? 1 : 0)} last={_last}",
                    }.Font(Font.Caption).ForegroundStyle(ShapeStyle.Secondary),
                    // Channel row: icon, a one-line title with a caption, and a bare monitoring switch.
                    new HStack("native.p13.channel")
                    {
                        Children =
                        [
                            new Symbol("native.p13.channel.icon") { Name = "play.rectangle.fill", ColorLight = "#FF0000", ColorDark = "#FF0000", Size = 24 },
                            new VStack("native.p13.channel.column")
                            {
                                Alignment = HorizontalAlignment.Leading,
                                Spacing = 4,
                                Children =
                                [
                                    new Text("native.p13.channel.title") { Value = ChannelTitle }.LineLimit(Lines).Font(Font.System(17).Weight(FontWeight.Semibold)),
                                    new Text("native.p13.channel.details") { Value = "ko • Last checked 12/4/2026 9:41 PM" }.Font(Font.Caption).ForegroundStyle(ShapeStyle.Secondary),
                                ],
                            },
                            new Toggle("native.p13.channel.active")
                            {
                                Title = _active ? "Pause monitoring" : "Resume monitoring",
                                IsOn = _active,
                                LabelsHidden = _hidden,
                                Changed = v => SetState(() => { _active = v; Log("active:" + v); }),
                            },
                        ],
                    },
                    // Video row: a bare select switch, then the one-line title.
                    new HStack("native.p13.video")
                    {
                        Children =
                        [
                            new Toggle("native.p13.video.select")
                            {
                                Title = VideoTitle,
                                IsOn = _selected,
                                LabelsHidden = _hidden,
                                Changed = v => SetState(() => { _selected = v; Log("selected:" + v); }),
                            },
                            new Text("native.p13.video.title") { Value = VideoTitle }.LineLimit(Lines).Font(Font.System(15)),
                        ],
                    },
                    new Text("native.p13.plain") { Value = VideoTitle }.LineLimit(Lines),
                ],
            },
            new Section("native.p13.controls")
            {
                Children =
                [
                    new Toggle("native.p13.limit")
                    {
                        Title = "Limit titles to one line",
                        IsOn = _limit,
                        Changed = v => SetState(() => { _limit = v; Log("limit:" + v); }),
                    },
                    new Toggle("native.p13.hidden")
                    {
                        Title = "Hide switch labels",
                        IsOn = _hidden,
                        Changed = v => SetState(() => { _hidden = v; Log("hidden:" + v); }),
                    },
                ],
            },
        ],
    };
}
