using System.Reflection;
using CoreFoundation;
using AppKit;
using Microsoft.SwiftUI.Next;

namespace SwiftUINext.Settings;

// G1 Instruments review on macOS: SWIFTUINEXT_G1=list|form|stack shows the G1 leaf-change scene
// (ScopeIdentity1Screen) and makes 10 leaf changes, for an xctrace SwiftUI recording
// (xctrace record --env SWIFTUINEXT_G1=list --launch -- <app executable>).
// Each change does what the Bump button does (Elements.g.cs Button action -> Mounted.Invoke): the
// action (_count++) and then Render("event"). No accessibility is used, so no D15 dependency.
// NEXT_G1 lines give the runtime body counters for the same changes as a cross-check.
internal static class G1MacDriver
{
    private static readonly string[] Keys =
        ["g.root", "g.list", "g.form", "g.section", "g.nav", "g.navbody", "g.row.a", "g.row.b", "g.row.c", "g.row.d", "g.bump", "g.read", "g.readout"];

    internal static bool TryRun()
    {
        if (Environment.GetEnvironmentVariable("SWIFTUINEXT_G1") is not { Length: > 0 } variant)
            return false;
        NextApplication.Run(() =>
        {
            var screen = new ScopeIdentity1Screen(variant);
            var count = typeof(ScopeIdentity1Screen).GetField("_count", BindingFlags.Instance | BindingFlags.NonPublic)!;
            var start = 5.0;
            After(start, () =>
            {
                Console.WriteLine($"NEXT_G1 {variant} begin {DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()} totals {Totals()}");
            });
            for (var i = 1; i <= 10; i++)
            {
                var n = i;
                After(start + 0.1 + n * 0.7, () =>
                {
                    count.SetValue(screen, (int)count.GetValue(screen)! + 1);
                    screen.Render("event");
                    Console.WriteLine($"NEXT_G1 {variant} change {n} t={DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}");
                });
            }
            After(start + 8.5, () =>
            {
                Console.WriteLine($"NEXT_G1 {variant} end {DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()} totals {Totals()} allBodies={NextDiagnostics.TotalBodyEvaluations}");
            });
            After(start + 11, () => NSApplication.SharedApplication.Terminate(null));
            NextDiagnostics.CountersEnabled = true;
            return screen;
        });
        return true;
    }

    private static string Totals() =>
        string.Join(" ", Keys.Select(k => $"{k}={NextDiagnostics.BodyEvaluations(k)}/{NextDiagnostics.BodyEvaluations("common:" + k)}/{NextDiagnostics.BodyEvaluations("chain:" + k)}"));

    private static void After(double seconds, Action action) =>
        DispatchQueue.MainQueue.DispatchAfter(new DispatchTime(DispatchTime.Now, TimeSpan.FromSeconds(seconds)), action);
}
