using Foundation;

namespace MicrosoftSwiftUI.Settings;

internal sealed record QuizSettings(
    string VoiceLanguage, string VoiceId, string Direction,
    bool AutoplayAudio, bool ShowMnemonics,
    bool TextPrompt, bool AudioPrompt, bool PhotoPrompt,
    double AutoAdvanceSeconds)
{
    public static readonly string[] Languages = ["Korean", "English", "French", "German", "Spanish"];

    public static QuizSettings Defaults { get; } =
        new("Korean", "", "TargetToNative", true, true, true, false, false, 3);

    // Same rules as SentenceStudio QuizSettingsDraft.
    public QuizSettings WithValidModalities() =>
        TextPrompt || AudioPrompt || PhotoPrompt ? this : this with { TextPrompt = true };

    public static double SnapDuration(double seconds) =>
        Math.Clamp(Math.Round(seconds * 2, MidpointRounding.AwayFromZero) / 2, 1, 10);
}

// Preferences-backed store, like SentenceStudio's NativeQuizSettings (NSUserDefaults on iOS and macOS).
internal sealed class QuizSettingsStore
{
    private const string Prefix = "microsoftswiftui.quiz.";
    private readonly NSUserDefaults _defaults = NSUserDefaults.StandardUserDefaults;

    public QuizSettings Read()
    {
        var d = QuizSettings.Defaults;
        var language = String("voiceLanguage", d.VoiceLanguage);
        return new(
            QuizSettings.Languages.Contains(language) ? language : d.VoiceLanguage,
            String("voiceId", d.VoiceId),
            String("direction", d.Direction),
            Bool("autoplay", d.AutoplayAudio), Bool("mnemonics", d.ShowMnemonics),
            Bool("text", d.TextPrompt), Bool("audio", d.AudioPrompt), Bool("photo", d.PhotoPrompt),
            QuizSettings.SnapDuration(_defaults[Prefix + "duration"] is null ? d.AutoAdvanceSeconds : _defaults.DoubleForKey(Prefix + "duration")));
    }

    public QuizSettings Save(QuizSettings settings)
    {
        settings = settings.WithValidModalities();
        _defaults.SetString(settings.VoiceLanguage, Prefix + "voiceLanguage");
        _defaults.SetString(settings.VoiceId, Prefix + "voiceId");
        _defaults.SetString(settings.Direction, Prefix + "direction");
        _defaults.SetBool(settings.AutoplayAudio, Prefix + "autoplay");
        _defaults.SetBool(settings.ShowMnemonics, Prefix + "mnemonics");
        _defaults.SetBool(settings.TextPrompt, Prefix + "text");
        _defaults.SetBool(settings.AudioPrompt, Prefix + "audio");
        _defaults.SetBool(settings.PhotoPrompt, Prefix + "photo");
        _defaults.SetDouble(settings.AutoAdvanceSeconds, Prefix + "duration");
        _defaults.Synchronize();
        return settings;
    }

    // Stand-in for SentenceStudio's network voice discovery: a fixed list after a short delay.
    public async Task<(string Id, string Name)[]> LoadVoicesAsync(string language)
    {
        await Task.Delay(4000).ConfigureAwait(false);
        return [($"{language.ToLowerInvariant()}-1", $"{language} Voice 1"), ($"{language.ToLowerInvariant()}-2", $"{language} Voice 2")];
    }

    private string String(string key, string fallback) => _defaults.StringForKey(Prefix + key) ?? fallback;
    private bool Bool(string key, bool fallback) => _defaults[Prefix + key] is null ? fallback : _defaults.BoolForKey(Prefix + key);
}
