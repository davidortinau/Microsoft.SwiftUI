using CoreFoundation;
using Microsoft.SwiftUI;
using Microsoft.SwiftUI.Elements;

namespace MicrosoftSwiftUI.Settings;

// SentenceStudio VideoWatchingScreen.cs:103 on the SwiftUI WebKit WebView: a YouTube embed with a
// transcript that follows the player time and seeks when a line is tapped. The transcript re-renders
// every second; the page must not reload. Launch with -SwiftUIScreen web.
internal sealed class WebScreen : Component
{
    private const string VideoId = "aqz-KE-bpKQ";
    private static readonly (double Start, string Line)[] Transcript =
    [
        (0, "Opening"),
        (10, "The meadow"),
        (30, "The rabbit wakes up"),
        (60, "Butterflies"),
        (90, "Trouble arrives"),
    ];

    // The embed page's own player object (the IFrame API surface): seekTo, playVideo, getCurrentTime.
    private const string ReadTime = "var p = document.getElementById('movie_player'); return p && p.getCurrentTime ? p.getCurrentTime() : -1;";

    private int _loads;
    private string _status;
    private double _time;
    private string _script;
    private double _request;
    private bool _polling;

    public WebScreen()
    {
        _status = "loading";
        _script = "";
    }

    private void Run(string script)
    {
        _script = script;
        _request++;
    }

    private void Seek(double seconds) =>
        Run($"var p = document.getElementById('movie_player'); if (!p || !p.seekTo) return -1; p.mute(); p.seekTo({seconds}, true); p.playVideo(); return {seconds};");

    private void Poll()
    {
        if (!_polling) return;
        Run(ReadTime);
        SetState(() => { });
        DispatchQueue.MainQueue.DispatchAfter(new DispatchTime(DispatchTime.Now, TimeSpan.FromSeconds(1)), Poll);
    }

    protected override Element Body() => new NavigationStack("native.web.stack")
    {
        Children =
        [
            new VStack("native.web.column")
            {
                Alignment = HorizontalAlignment.Leading,
                Spacing = 4,
                Children =
                [
                    new WebView("native.web.player")
                    {
                        Url = $"https://www.youtube-nocookie.com/embed/{VideoId}?playsinline=1&rel=0",
                        Referer = "https://com.microsoft.microsoftswiftui.settings",
                        AllowedHosts = "youtube-nocookie.com;youtube.com;google.com;googlevideo.com;ytimg.com;gstatic.com;doubleclick.net",
                        Script = _script,
                        ScriptRequest = _request,
                        Loaded = url =>
                        {
                            _loads++;
                            _status = "loaded";
                            Console.WriteLine($"MSUI_WEB loaded count={_loads} url={url}");
                        },
                        Failed = error => { _status = "failed"; Console.WriteLine($"MSUI_WEB failed {error}"); },
                        ScriptResult = result =>
                        {
                            if (result.Error.Length > 0)
                            {
                                Console.WriteLine($"MSUI_WEB script error {result.Error}");
                                return;
                            }
                            if (double.TryParse(result.Value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var time) && time >= 0)
                                _time = time;
                            Console.WriteLine($"MSUI_WEB script #{result.Request} value={result.Value}");
                        },
                        Height = 220,
                    },
                    new Text("native.web.status") { Value = $"status={_status} loads={_loads} time={_time:0}" }.Font(Font.Caption).ForegroundStyle(ShapeStyle.Secondary),
                    new HStack("native.web.buttons")
                    {
                        Children =
                        [
                            new Button("native.web.seek") { Title = "Seek 30", Action = () => Seek(30) }.ButtonStyle(PrimitiveButtonStyle.Bordered),
                            new Button("native.web.read") { Title = "Read time", Action = () => Run(ReadTime) }.ButtonStyle(PrimitiveButtonStyle.Bordered),
                            new Button("native.web.follow")
                            {
                                Title = _polling ? "Stop" : "Follow",
                                Action = () => { _polling = !_polling; Poll(); },
                            }.ButtonStyle(PrimitiveButtonStyle.Bordered),
                        ],
                    },
                    new List("native.web.transcript")
                    {
                        Children = [.. Transcript.Select((entry, index) => (Element)new Button($"native.web.line.{index}")
                        {
                            Title = (IsActive(index) ? "▶ " : "") + $"{entry.Start:0}s {entry.Line}",
                            Action = () => Seek(entry.Start),
                        }.ButtonStyle(PrimitiveButtonStyle.Plain))],
                    }.ListStyle(ListStyle.Plain),
                ],
            },
        ],
    };

    private bool IsActive(int index) =>
        _time >= Transcript[index].Start && (index == Transcript.Length - 1 || _time < Transcript[index + 1].Start);
}
