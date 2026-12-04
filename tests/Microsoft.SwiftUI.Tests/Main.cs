using AppKit;
using CoreGraphics;
using Microsoft.SwiftUI;
using Microsoft.SwiftUI.Sample.Shared;
using System.Runtime.CompilerServices;
using Views = Microsoft.SwiftUI.SwiftUI;

NSApplication.Init();

var cases = new (string Name, Action Test)[]
{
    ("native text update", () =>
    {
        var text = Views.Text("Before").WithAccessibilityIdentifier("text.id");
        Assert(text.Text == "Before" && text.AccessibilityIdentifier == "text.id");
        text.Text = "After";
        Assert(text.Text == "After");
    }),
    ("Text line limit is opt-in and leaves the full title and node intact", () =>
    {
        using var normal = Views.Text("This ordinary text still wraps freely.");
        using var title = Views.Text("An especially long learning resource title")
            .WithAccessibilityIdentifier("bridge.resource.title");
        Assert(ReferenceEquals(title.WithLineLimit(1), title));
        Assert(title.Text == "An especially long learning resource title"
            && title.AccessibilityIdentifier == "bridge.resource.title");
        title.Text = "An updated resource title with the original node";
        Assert(title.Text == "An updated resource title with the original node");
        Assert(normal.Text == "This ordinary text still wraps freely.");
        Throws<ArgumentOutOfRangeException>(() => title.WithLineLimit(0));
        Throws<ArgumentOutOfRangeException>(() => title.WithLineLimit(-1));
        using var button = Views.Button("Not text", () => { });
        using var input = Views.TextField("Not text");
        using var inline = Views.InlineText(Views.Text("One"), Views.Text("Two"));
        Throws<InvalidOperationException>(() => button.WithLineLimit(1));
        Throws<InvalidOperationException>(() => input.WithLineLimit(1));
        Throws<InvalidOperationException>(() => inline.WithLineLimit(1));
    }),
    ("inline literal text owns two styled runs and rejects non-text children", () =>
    {
        var target = Views.Text("강남 *[district]*")
            .WithTypography(17, 700, 1.29, "Manrope-Bold")
            .WithForegroundColor("#0F172A", "#F0F9FF");
        var native = Views.Text("  Gangnam (district)\nnear the river")
            .WithTypography(17, 400, 1.29, "Manrope-Regular")
            .WithForegroundColor("#475569", "#BAE6FD");
        using var inline = Views.InlineText(target, native)
            .WithFlexibleWidth()
            .WithAccessibilityIdentifier("bridge.inline.vocabulary");
        Assert(inline.Kind == "inlineText"
            && inline.Children.SequenceEqual([target, native])
            && target.Text == "강남 *[district]*"
            && native.Text == "  Gangnam (district)\nnear the river");
        target.Text = "강남";
        native.Text = "";
        target.WithTypography(21.25, 700, 1.29, "Manrope-Bold");
        native.WithForegroundColor("#475569", "#BAE6FD");
        Assert(target.Text == "강남" && native.Text == ""
            && inline.Children[0] == target && inline.Children[1] == native);
        Throws<InvalidOperationException>(() => Views.InlineText(target, Views.Text("Other")));
        Throws<ArgumentException>(() => Views.InlineText(
            Views.Text("Valid"), Views.Image("xmark")));
        Throws<ArgumentNullException>(() =>
            Views.InlineText(null!, Views.Text("Valid")));
        var repeated = Views.Text("Once");
        Throws<InvalidOperationException>(() => Views.InlineText(repeated, repeated));
        using var hosted = SwiftUIHost.CreateView(inline);
        SwiftUIHost.DetachView(inline, hosted);
        var disposed = Views.Text("No longer valid");
        disposed.Dispose();
        Throws<ObjectDisposedException>(() => Views.InlineText(
            Views.Text("Valid"), disposed));
    }),
    ("source footer divider and indeterminate progress are real distinct nodes", () =>
    {
        using var footer = Views.VStack(
            Views.Divider().WithAccessibilityIdentifier("bridge.footer.divider"),
            Views.IndeterminateProgress("Loading learning resources")
                .WithAccessibilityIdentifier("bridge.resources.spinner"),
            Views.Progress(1, 4, 3, "One of four"));
        Assert(footer.Children.Select(child => child.Kind)
            .SequenceEqual(["divider", "indeterminateProgress", "progress"]));
        Assert(footer.Children[1].AccessibilityIdentifier == "bridge.resources.spinner");
        Throws<ArgumentException>(() => Views.IndeterminateProgress(""));
        using var host = SwiftUIHost.CreateView(footer);
        SwiftUIHost.DetachView(footer, host);
    }),
    ("horizontal grid validates columns and retains row identity on removal", () =>
    {
        var changed = "";
        var removed = 0;
        SwiftView Header() => Views.HStack(
            Views.Text("Target"), Views.Text("Native"), Views.Text("Type"),
            Views.Text("Tags"), Views.Text("Remove"));
        SwiftView Row(string id) => Views.HStack(
                Views.TextField("Target", onChanged: text => changed = text)
                    .WithAccessibilityIdentifier($"bridge.grid.target.{id}"),
                Views.Text("Native"),
                Views.Picker("Type", ["Word", "Phrase", "Sentence"], 0, _ => { }),
                Views.Text("Tags"),
                Views.Button("Remove", () => removed++)
                    .WithAccessibilityIdentifier($"bridge.grid.remove.{id}"))
            .WithAccessibilityIdentifier($"bridge.grid.row.{id}");
        var header = Header().WithAccessibilityIdentifier("bridge.grid.header");
        var first = Row("first");
        var second = Row("second");
        using var grid = Views.HorizontalGrid([0, 0, 120, 0, 0], header, first, second)
            .WithAccessibilityIdentifier("bridge.grid");
        grid.Spacing = 8;
        Assert(grid.Kind == "horizontalGrid" && grid.Children.Count == 3);
        Assert(grid.Children[0] == header && grid.Children[2] == second);
        Throws<InvalidOperationException>(() => first.RemoveAt(0));
        Throws<InvalidOperationException>(() => second.Add(Views.Text("Extra")));
        Throws<InvalidOperationException>(() => header.Clear());
        Throws<InvalidOperationException>(() => grid.RemoveAt(0));
        Throws<ArgumentException>(() => grid.Add(Views.HStack(Views.Text("Short"))));

        first.Children[4].InvokeAction();
        grid.RemoveAt(1);
        first.Dispose();
        Assert(grid.Children.Count == 2 && grid.Children[1] == second && removed == 1);
        second.Children[0].Text = "Retained input";
        Assert(second.Children[0].Text == "Retained input");
        second.Children[4].InvokeAction();
        Assert(removed == 2 && changed == "");

        Throws<ArgumentNullException>(() => Views.HorizontalGrid(null!, Header()));
        Throws<ArgumentException>(() => Views.HorizontalGrid([], Header()));
        Throws<ArgumentOutOfRangeException>(() =>
            Views.HorizontalGrid([0, double.NaN, 120, 0, 0], Header()));
        Throws<ArgumentOutOfRangeException>(() =>
            Views.HorizontalGrid([0, -1, 120, 0, 0], Header()));
        Throws<ArgumentOutOfRangeException>(() =>
            Views.HorizontalGrid([0, double.PositiveInfinity, 120, 0, 0], Header()));
        Throws<ArgumentException>(() =>
            Views.HorizontalGrid([0, 120], Views.HStack(Views.Text("One"))));
        Throws<ArgumentException>(() =>
            Views.HorizontalGrid([0, 120], Views.HStack(Views.Text("A"), Views.Text("B")),
                                 Views.HStack(Views.Text("Short"))));
        using var hosted = SwiftUIHost.CreateView(grid);
        SwiftUIHost.DetachView(grid, hosted);
    }),
    ("composed native menu retains its label and exact selected action", () =>
    {
        var selectedIndex = 0;
        var selectedText = Views.Text("Video");
        SwiftView? menu = null;
        var video = Views.Button("Video", () => { }).WithAccessibilitySelected();
        SwiftView? audio = null;
        audio = Views.Button("Audio", () =>
        {
            selectedIndex = 1;
            selectedText.Text = "Audio";
            menu!.Text = "Audio";
            video.WithAccessibilitySelected(false);
            audio!.WithAccessibilitySelected();
        });
        var label = Views.HStack(selectedText.WithFlexibleWidth(),
                Views.Image("chevron.down"))
            .WithFlexibleWidth();
        using (menu = Views.Menu(label, video, audio!)
            .WithAccessibilityIdentifier("bridge.menu.media")
            .WithAccessibilityLabel("Media type"))
        {
            menu.Text = "Video";
            Assert(menu.Kind == "menu" &&
                menu.Children.SequenceEqual([label, video, audio!]) &&
                menu.AccessibilityIdentifier == "bridge.menu.media");
            audio.InvokeAction();
            Assert(selectedIndex == 1 && selectedText.Text == "Audio" &&
                menu.Text == "Audio" && menu.Children[1] == video);
            using var host = SwiftUIHost.CreateView(menu);
            SwiftUIHost.DetachView(menu, host);
        }
        using var oldMenu = Views.Menu("More", Views.Button("Existing", () => { }));
        Assert(oldMenu.Text == "More" && oldMenu.Children.Count == 1 &&
               oldMenu.Children[0].Kind == "button");
        Throws<ArgumentNullException>(() =>
            Views.Menu((SwiftView)null!, Views.Button("Option", () => { })));
        Throws<ArgumentException>(() => Views.Menu(Views.Text("No options")));
        Throws<ArgumentException>(() => Views.Menu(
            Views.Button("Invalid label", () => { }), Views.Button("Option", () => { })));
        Throws<ArgumentException>(() => Views.Menu(Views.Text("Label"), Views.Text("Not an action")));

        // Titled sections of buttons and dividers group a menu's actions.
        var slow = Views.Button("80%", () => { });
        var pause = Views.Button("1 s", () => { });
        using var grouped = Views.Menu(Views.Image("slider.horizontal.3"),
            Views.Section("Speed", Views.Button("100%", () => { }), slow),
            Views.Divider(),
            Views.Section("Pause", pause));
        Assert(grouped.Children.Count == 4 && grouped.Children[1].Kind == "section" &&
               grouped.Children[1].Text == "Speed" && grouped.Children[1].Children[1] == slow &&
               grouped.Children[2].Kind == "divider" && grouped.Children[3].Children[0] == pause);
        using (var groupedHost = SwiftUIHost.CreateView(grouped))
            SwiftUIHost.DetachView(grouped, groupedHost);
        Throws<ArgumentException>(() => Views.Menu("Only a divider", Views.Divider()));
        Throws<ArgumentException>(() => Views.Menu("Empty section", Views.Section("Nothing")));
        Throws<ArgumentException>(() => Views.Menu("Text in a section",
            Views.Section("Speed", Views.Text("Not an action"))));
    }),
    ("photo bytes decode without symbols or answer-bearing metadata", () =>
    {
        var png = Convert.FromBase64String(
            "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAIAAACQd1PeAAAADElEQVR4nGMQ7LgLAAIkAXfC8r3XAAAAAElFTkSuQmCC");
        using var thumbnail = Views.ImageFromBytes(png, "Photo hint");
        Assert(thumbnail.Kind == "photo" &&
            thumbnail.PhotoLoadState == SwiftPhotoLoadState.Loading);
        using var zoom = Views.ZoomablePhoto(png, "Photo hint");
        Assert(zoom.Kind == "zoomPhoto" &&
            zoom.PhotoLoadState == SwiftPhotoLoadState.Loading);
        var errors = new List<string>();
        using var failed = Views.ImageFromBytes([0, 1, 2], "Photo hint",
            onFailed: errors.Add);
        Assert(failed.PhotoLoadState == SwiftPhotoLoadState.Failed &&
            errors.SequenceEqual(["decodeFailed"]));
        Throws<ArgumentOutOfRangeException>(() =>
            Views.ImageFromBytes(png, "Photo hint", maxHeight: 0));
        Throws<ArgumentOutOfRangeException>(() =>
            Views.ImageFromBytes(new byte[8 * 1024 * 1024 + 1], "Photo hint"));
        Throws<ArgumentException>(() => Views.ZoomablePhoto(png, " "));
        Throws<InvalidOperationException>(() =>
        {
            _ = Views.Text("Not a photo").PhotoLoadState;
        });
    }),
    ("sheet detent and fullscreen photo retain independent presentation", () =>
    {
        var png = Convert.FromBase64String(
            "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAIAAACQd1PeAAAADElEQVR4nGMQ7LgLAAIkAXfC8r3XAAAAAElFTkSuQmCC");
        var sheet = Views.Sheet(Views.Text("Quiz"), Views.Scroll(Views.Text("Details")))
            .WithSheetDetentFraction(0.7);
        var cover = Views.FullScreenPhotoCover(sheet,
            Views.ZoomablePhoto(png, "Photo hint"),
            Views.Button("Close", () => { }).WithAccessibilityIdentifier("bridge.photo.close"),
            () => { });
        using var root = Views.VStack(cover);
        sheet.IsPresented = true;
        cover.IsPresented = true;
        Assert(sheet.IsPresented && cover.IsPresented &&
            cover.Children[0] == sheet &&
            cover.Children[1].Kind == "zoomPhoto" &&
            cover.Children[2].Kind == "button");
        sheet.IsPresented = false;
        cover.IsPresented = false;
        Throws<ArgumentOutOfRangeException>(() => sheet.WithSheetDetentFraction(0));
        Throws<ArgumentOutOfRangeException>(() => sheet.WithSheetDetentFraction(1.1));
        Throws<InvalidOperationException>(() => root.WithSheetDetentFraction(.7));
        Throws<ArgumentException>(() => Views.FullScreenPhotoCover(
            Views.Text("Quiz"), Views.Image("photo"), Views.Button("Close", () => { }),
            () => { }));
        using var host = SwiftUIHost.CreateView(root);
        SwiftUIHost.DetachView(root, host);
    }),
    ("focused input submit and scoped Quick Add keys share one text field", () =>
    {
        var input = Views.TextField("Find vocabulary")
            .WithAccessibilityIdentifier("bridge.quick.field")
            .OnSubmit(() => { })
            .OnKeyPress(key => key == SwiftTextKey.Enter);
        var form = Views.Form(Views.Section("Words", input));
        var popup = Views.QuickAddSuggestions(form, "bridge.quick.field",
            Views.VStack(Views.Button("Existing word", () => { })
                .WithAccessibilitySelected()),
            () => { });
        using var root = Views.VStack(popup);
        popup.IsPresented = true;
        Assert(popup.IsPresented && ReferenceEquals(input, form.Children[0].Children[0]));
        input.FocusRequested = true;
        Assert(input.FocusRequested);
        popup.IsPresented = false;
        Throws<InvalidOperationException>(() => Views.Text("Wrong").OnSubmit(() => { }));
        Throws<InvalidOperationException>(() => Views.Text("Wrong").OnKeyPress(_ => true));
        Throws<InvalidOperationException>(() => Views.Text("Wrong").WithAccessibilitySelected());
        Throws<ArgumentNullException>(() => input.OnKeyPress(null!));
        Throws<ArgumentNullException>(() => input.OnSubmit(null!));
        Throws<ArgumentException>(() => Views.QuickAddSuggestions(
            Views.Form(Views.Text("No input")), "missing",
            Views.Button("Suggestion", () => { })));
        using var host = SwiftUIHost.CreateView(root);
        SwiftUIHost.DetachView(root, host);
    }),
    ("busy starter and centered resource confirmation are owned by scene root", () =>
    {
        var busy = Views.StarterBlockingOverlay(Views.Text("Resources"),
                "Creating starter resource")
            .WithAccessibilityIdentifier("bridge.starter");
        var cancelled = 0;
        var deletes = 0;
        using var dialog = Views.ResourceDeleteConfirmation(busy,
                "Delete resource?", "Cannot be undone", "Close", "Cancel", "Delete",
                () => cancelled++, () => deletes++)
            .WithAccessibilityIdentifier("bridge.delete");
        busy.IsPresented = true;
        dialog.IsPresented = true;
        dialog.DeletePending = true;
        Assert(ReferenceEquals(dialog.WithTransparentDeleteBackdrop(), dialog));
        Assert(ReferenceEquals(dialog.WithTransparentDeleteBackdrop(false), dialog));
        Assert(busy.IsPresented && dialog.IsPresented && dialog.DeletePending &&
            dialog.Children.Single() == busy && cancelled == 0 && deletes == 0);
        dialog.DeletePending = false;
        dialog.IsPresented = false;
        busy.IsPresented = false;
        Throws<InvalidOperationException>(() => busy.DeletePending = true);
        Throws<InvalidOperationException>(() => busy.WithTransparentDeleteBackdrop());
        Throws<ArgumentException>(() => Views.StarterBlockingOverlay(
            Views.Text("Content"), " "));
        Throws<ArgumentNullException>(() => Views.ResourceDeleteConfirmation(
            Views.Text("Content"), "Delete", "Warning", "Close", "Cancel", "Delete",
            null!, () => { }));
        using var host = SwiftUIHost.CreateView(dialog);
        SwiftUIHost.DetachView(dialog, host);
    }),
    ("completed card opacity and text strikethrough preserve button action", () =>
    {
        var taps = 0;
        var title = Views.Text("Completed Quiz").WithStrikethrough();
        var card = Views.Button(Views.VStack(title), () => taps++)
            .WithOpacity(0.75).WithAccessibilityIdentifier("bridge.completed");
        using var root = Views.VStack(card);
        using var host = SwiftUIHost.CreateView(root);
        Assert(title.Kind == "text" && card.Kind == "button");
        card.InvokeAction();
        title.WithStrikethrough(false).WithStrikethrough();
        Assert(taps == 1 && card.AccessibilityIdentifier == "bridge.completed");
        Throws<InvalidOperationException>(() => card.WithStrikethrough());
        Throws<ArgumentOutOfRangeException>(() => card.WithOpacity(double.NaN));
        Throws<ArgumentOutOfRangeException>(() => card.WithOpacity(-0.1));
        Throws<ArgumentOutOfRangeException>(() => card.WithOpacity(1.1));
        SwiftUIHost.DetachView(root, host);
    }),
    ("source typography uses validated source metrics and optional font face", () =>
    {
        using var title = Views.Text("Source 24px").WithTypography(24, 700, 1.17);
        title.WithTypography(17, 400, 1.29, "Manrope-Regular");
        title.WithFont(SwiftFontStyle.Body).WithTypography(24, 700, 1.17);
        Throws<ArgumentOutOfRangeException>(() => title.WithTypography(0, 700, 1.17));
        Throws<ArgumentOutOfRangeException>(() => title.WithTypography(24, 650, 1.17));
        Throws<ArgumentOutOfRangeException>(() => title.WithTypography(24, 700, double.NaN));
        Throws<ArgumentException>(() => title.WithTypography(24, 700, 1.17, " "));
    }),
    ("mounted scheme and adaptive palettes reject malformed colors", () =>
    {
        using var root = Views.VStack(Views.Text("Color").WithForegroundColor("#0B0D12", "#F8FAFF"))
            .WithPreferredColorScheme(SwiftColorScheme.Dark)
            .WithBackgroundColor("#F7F8FF", "#060913")
            .WithTintColor("#1E4DFF", "#6B8CFF");
        Assert(root.PreferredColorScheme == SwiftColorScheme.Dark);
        using var host = SwiftUIHost.CreateView(root);
        root.PreferredColorScheme = SwiftColorScheme.Light;
        Assert(root.PreferredColorScheme == SwiftColorScheme.Light);
        SwiftUIHost.DetachView(root, host);
        Throws<ArgumentOutOfRangeException>(() => root.PreferredColorScheme = (SwiftColorScheme)10);
        Throws<ArgumentException>(() => root.WithBackgroundColor("#F7F8FF", "#12345Z"));
        Throws<ArgumentException>(() => root.WithTintColor("#123", "#6B8CFF"));
    }),
    ("source width padding rounded surface stroke and shadow", () =>
    {
        using var card = Views.VStack(Views.Text("Card"))
            .WithPadding(12, 16, 12, 16)
            .WithFlexibleWidth(440, SwiftHorizontalAlignment.Center)
            .WithRoundedSurface("#EEF1FF", "#121B33", 16, "#D6DAF0", "#263457", 1)
            .WithShadow("#000000", "#000000", 15, 0.15, 4);
        using var action = Views.Button("Insight", () => { })
            .WithButtonStyle(SwiftButtonStyle.Plain);
        Throws<ArgumentOutOfRangeException>(() =>
            card.WithFlexibleWidth(double.PositiveInfinity));
        Throws<ArgumentOutOfRangeException>(() =>
            card.WithFlexibleWidth(null, (SwiftHorizontalAlignment)8));
        Throws<ArgumentOutOfRangeException>(() => card.WithPadding(0, double.NaN, 0, 0));
        Throws<ArgumentException>(() =>
            card.WithRoundedSurface("#FFFFFF", "#000000", 16, "#FF00FF", null, 1));
        Throws<ArgumentException>(() =>
            card.WithRoundedSurface("#FFFFFF", "#000000", 16, borderWidth: 1));
        Throws<ArgumentOutOfRangeException>(() =>
            card.WithShadow("#000000", "#000000", 15, 1.1));
        using var plain = Views.Text("No surface");
        Throws<InvalidOperationException>(() =>
            plain.WithShadow("#000000", "#000000", 15, 0.15));
        using var host = SwiftUIHost.CreateView(card);
        SwiftUIHost.DetachView(card, host);
    }),
    ("source button shadow offsets require an appearance and retain surface ABI", () =>
    {
        var signature = typeof(SwiftView).GetMethod(nameof(SwiftView.WithShadow),
            [typeof(string), typeof(string), typeof(double), typeof(double), typeof(double)]);
        Assert(signature is not null && signature.GetParameters()[4].HasDefaultValue &&
               Equals(signature.GetParameters()[4].DefaultValue, 0d));

        var taps = 0;
        var source = Views.Button("Brite", () => taps++)
            .WithButtonAppearance("#A2E436", "#A2E436", "#000000", "#000000", 4);
        source.AccessibilityIdentifier = "bridge.button.shadow";
        Assert(ReferenceEquals(source.WithShadow("#000000", "#000000", 0, 1, 3)
            .WithButtonShadowOffsetX(3), source));
        var offsetFirst = Views.Button("Before shadow", () => { })
            .WithButtonAppearance(null, null, "#000000", "#000000", 25)
            .WithButtonShadowOffsetX(-2.5)
            .WithShadow("#000000", "#000000", 0, 1, 3);
        var oldSurface = Views.Button("Old surface", () => { })
            .WithRoundedSurface("#FFFFFF", "#212529", 4)
            .WithShadow("#000000", "#000000", 0, 1, 3);
        using var root = Views.VStack(source, offsetFirst, oldSurface);
        using var host = SwiftUIHost.CreateView(root);
        Assert(root.Children[0] == source &&
               source.AccessibilityIdentifier == "bridge.button.shadow");
        source.WithButtonShadowOffsetX(0).WithButtonShadowOffsetX(3);
        source.WithShadow("#000000", "#000000", 0, 1, 3);
        source.IsEnabled = false;
        source.InvokeAction();
        Assert(taps == 0);
        source.IsEnabled = true;
        source.InvokeAction();
        Assert(taps == 1);
        SwiftUIHost.DetachView(root, host);

        using var plain = Views.Button("No appearance", () => { });
        Throws<InvalidOperationException>(() => plain.WithButtonShadowOffsetX(3));
        Throws<InvalidOperationException>(() =>
            plain.WithShadow("#000000", "#000000", 0, 1, 3));
        Throws<InvalidOperationException>(() => oldSurface.WithButtonShadowOffsetX(3));
        Throws<InvalidOperationException>(() => Views.Text("Wrong kind")
            .WithButtonShadowOffsetX(3));
        foreach (var invalid in new[] { double.NaN, double.PositiveInfinity, double.NegativeInfinity })
            Throws<ArgumentOutOfRangeException>(() => source.WithButtonShadowOffsetX(invalid));
        root.Dispose();
        Throws<ObjectDisposedException>(() => source.WithButtonShadowOffsetX(3));
        Throws<ObjectDisposedException>(() => source.WithShadow("#000000", "#000000", 0, 1, 3));
    }),
    ("opt-in button appearance validates palette, radius and disabled opacity", () =>
    {
        var taps = 0;
        var button = Views.Button(
                Views.HStack(Views.Image("eye"), Views.Text("Show"))
                    .WithPadding(10, 14, 10, 14).WithMinimumHeight(44),
                () => taps++)
            .WithButtonStyle(SwiftButtonStyle.Plain)
            .WithButtonAppearance(null, null, "#6B7888", "#93A3C7", 6)
            .WithButtonBorderWidth(2)
            .WithMinimumHeight(44);
        using var owner = Views.VStack(button);
        Assert(owner.Children.Single() == button && button.Children.Single().Kind == "hstack");
        button.IsEnabled = false;
        button.InvokeAction();
        Assert(taps == 0);
        button.IsEnabled = true;
        button.InvokeAction();
        Assert(taps == 1);
        using var host = SwiftUIHost.CreateView(owner);
        button.WithButtonAppearance("#F8F9FA", "#121B33", "#D6DAF0", "#263457", 25)
            .WithButtonStyle(SwiftButtonStyle.Plain)
            .WithButtonAppearance(null, null, "#6B7888", "#93A3C7", 2.4, 1)
            .WithButtonBorderWidth(1)
            .WithButtonBorderWidth(2);
        using var widthFirst = Views.Button("Width first", () => { })
            .WithButtonBorderWidth(2)
            .WithButtonStyle(SwiftButtonStyle.Plain)
            .WithButtonAppearance(null, null, "#6B7888", "#93A3C7", 6);
        Assert(ReferenceEquals(widthFirst.WithButtonBorderWidth(1), widthFirst));
        SwiftUIHost.DetachView(owner, host);
        Throws<InvalidOperationException>(() => Views.Text("Not a button")
            .WithButtonAppearance(null, null, "#6B7888", "#93A3C7", 6));
        Throws<InvalidOperationException>(() =>
            Views.Text("Not a button").WithButtonBorderWidth(2));
        Throws<ArgumentOutOfRangeException>(() => button.WithButtonBorderWidth(0));
        Throws<ArgumentOutOfRangeException>(() => button.WithButtonBorderWidth(-1));
        Throws<ArgumentOutOfRangeException>(() => button.WithButtonBorderWidth(double.NaN));
        Throws<ArgumentOutOfRangeException>(() =>
            button.WithButtonBorderWidth(double.PositiveInfinity));
        Throws<ArgumentOutOfRangeException>(() =>
            button.WithButtonBorderWidth(double.NegativeInfinity));
        Throws<ArgumentException>(() => button.WithButtonAppearance(
            null, "#121B33", "#6B7888", "#93A3C7", 6));
        Throws<ArgumentException>(() => button.WithButtonAppearance(
            "#F8F9FA", "#BAD", "#6B7888", "#93A3C7", 6));
        Throws<ArgumentException>(() => button.WithButtonAppearance(
            null, null, "#BAD", "#93A3C7", 6));
        Throws<ArgumentException>(() => button.WithButtonAppearance(
            null, null, "#6B7888", "#12345Z", 6));
        Throws<ArgumentOutOfRangeException>(() => button.WithButtonAppearance(
            null, null, "#6B7888", "#93A3C7", 0));
        Throws<ArgumentOutOfRangeException>(() => button.WithButtonAppearance(
            null, null, "#6B7888", "#93A3C7", double.NaN));
        Throws<ArgumentOutOfRangeException>(() => button.WithButtonAppearance(
            null, null, "#6B7888", "#93A3C7", 6, -0.01));
        Throws<ArgumentOutOfRangeException>(() => button.WithButtonAppearance(
            null, null, "#6B7888", "#93A3C7", 6, double.PositiveInfinity));
        owner.Dispose();
        Throws<ObjectDisposedException>(() => button.WithButtonAppearance(
            null, null, "#6B7888", "#93A3C7", 6));
        Throws<ObjectDisposedException>(() => button.WithButtonBorderWidth(2));
    }),
    ("Button-only circular appearance keeps actual actions and rejects unsafe sizes", () =>
    {
        var audioTaps = 0;
        var infoTaps = 0;
        var audio = Views.Button(Views.Image("speaker.wave.2"), () => audioTaps++)
            .WithButtonAppearance(null, null, "#6B7888", "#93A3C7", 22)
            .WithButtonCircle(44)
            .WithAccessibilityLabel("Play audio")
            .WithAccessibilityIdentifier("bridge.quiz.play-prompt");
        var info = Views.Button(Views.Image("info.circle"), () => infoTaps++)
            .WithButtonAppearance(null, null, "#6B7888", "#93A3C7", 22)
            .WithButtonCircle(44)
            .WithAccessibilityLabel("Word learning details")
            .WithAccessibilityIdentifier("bridge.quiz.details");
        using var root = Views.HStack(audio, info);
        Assert(audio.Kind == "button" && info.Kind == "button"
            && audio.Children.Single().Kind == "image"
            && info.Children.Single().Kind == "image"
            && audio.AccessibilityIdentifier == "bridge.quiz.play-prompt"
            && info.AccessibilityIdentifier == "bridge.quiz.details"
            && ReferenceEquals(audio.WithButtonCircle(44), audio));
        using var host = SwiftUIHost.CreateView(root);
        audio.InvokeAction();
        info.IsEnabled = false;
        info.InvokeAction();
        Assert(audioTaps == 1 && infoTaps == 0);
        info.IsEnabled = true;
        info.InvokeAction();
        Assert(infoTaps == 1);
        foreach (var invalid in new[] {
            0d, -1d, double.NaN, double.PositiveInfinity, double.NegativeInfinity
        })
            Throws<ArgumentOutOfRangeException>(() => audio.WithButtonCircle(invalid));
        Throws<InvalidOperationException>(() => audio.WithMinimumHeight(45));
        Assert(ReferenceEquals(audio.WithMinimumHeight(44), audio));
        SwiftUIHost.DetachView(root, host);
        using var ordinary = Views.Button("Unstyled", () => { });
        Throws<InvalidOperationException>(() => ordinary.WithButtonCircle(44));
        Throws<InvalidOperationException>(() => Views.Text("Wrong kind")
            .WithButtonCircle(44));
        using var tooTall = Views.Button("Tall", () => { })
            .WithButtonAppearance(null, null, "#6B7888", "#93A3C7", 22)
            .WithMinimumHeight(45);
        Throws<InvalidOperationException>(() => tooTall.WithButtonCircle(44));
        root.Dispose();
        Throws<ObjectDisposedException>(() => audio.WithButtonCircle(44));
    }),
    ("opt-in SF Symbol size preserves button actions without scaling other text", () =>
    {
        var taps = 0;
        var icon = Views.Image("speaker.wave.2").WithFixedSymbolSize(14);
        var button = Views.Button(icon, () => taps++)
            .WithButtonAppearance(null, null, "#6B7888", "#93A3C7", 22)
            .WithButtonCircle(44)
            .WithAccessibilityLabel("Play audio");
        using var host = SwiftUIHost.CreateView(button);
        Assert(icon.Kind == "image" && ReferenceEquals(icon.WithFixedSymbolSize(21), icon));
        button.IsEnabled = false;
        button.InvokeAction();
        Assert(taps == 0);
        button.IsEnabled = true;
        button.InvokeAction();
        Assert(taps == 1);
        foreach (var invalid in new[] {
            0d, -1d, double.NaN, double.PositiveInfinity, double.NegativeInfinity
        })
            Throws<ArgumentOutOfRangeException>(() => icon.WithFixedSymbolSize(invalid));
        Throws<InvalidOperationException>(() => Views.Text("Prompt")
            .WithFixedSymbolSize(14));
        Throws<InvalidOperationException>(() => button.WithFixedSymbolSize(14));
        SwiftUIHost.DetachView(button, host);
        button.Dispose();
        Throws<ObjectDisposedException>(() => icon.WithFixedSymbolSize(14));
    }),
    ("paired clear button border keeps the original ABI and mounted action", () =>
    {
        var signature = typeof(SwiftView).GetMethod(nameof(SwiftView.WithButtonAppearance),
            [typeof(string), typeof(string), typeof(string), typeof(string),
             typeof(double), typeof(double)]);
        Assert(signature is not null && signature.GetParameters()[5].HasDefaultValue &&
               Equals(signature.GetParameters()[5].DefaultValue, 0.65d));
        var taps = 0;
        var label = Views.HStack(Views.Image("arrow.left.square"),
                Views.Text("Logout").WithUnderline(false))
            .WithPadding(6, 16, 6, 16).WithMinimumHeight(44);
        label.Spacing = 4;
        var clear = Views.Button(label, () => taps++)
            .WithButtonStyle(SwiftButtonStyle.Plain)
            .WithButtonBorderWidth(2)
            .WithButtonEllipticalCornerRadii(255, 25, 25, 225, 225, 25, 25, 255)
            .WithButtonAppearance(null, null, null, null, 25)
            .WithMinimumHeight(44)
            .WithAccessibilityIdentifier("bridge.clear.link");
        using var root = Views.VStack(clear);
        using var host = SwiftUIHost.CreateView(root);
        Assert(root.Children.Single() == clear &&
               clear.AccessibilityIdentifier == "bridge.clear.link");
        Throws<ArgumentException>(() =>
            clear.WithButtonAppearance(null, null, null, "#000000", 25));
        Throws<ArgumentException>(() =>
            clear.WithButtonAppearance(null, null, "#000000", null, 25));
        Throws<ArgumentException>(() =>
            clear.WithButtonAppearance(null, null, "", "", 25));
        Throws<ArgumentException>(() =>
            clear.WithButtonAppearance(null, null, "#123", "#000000", 25));
        clear.IsEnabled = false;
        clear.InvokeAction();
        Assert(taps == 0);
        clear.IsEnabled = true;
        clear.InvokeAction();
        Assert(taps == 1);
        Assert(ReferenceEquals(clear.WithButtonAppearance(null, null, null, null, 25),
                               clear));
        clear.WithButtonAppearance(null, null, "#000000", "#FFFFFF", 25)
            .WithButtonAppearance(null, null, null, null, 25);
        SwiftUIHost.DetachView(root, host);
        root.Dispose();
        Throws<ObjectDisposedException>(() =>
            clear.WithButtonAppearance(null, null, null, null, 25));
    }),
    ("button group limits overlap and wrap to ordered real Buttons", () =>
    {
        var taps = new List<int>();
        var first = Views.Button("First", () => taps.Add(0))
            .WithAccessibilityIdentifier("bridge.group.first");
        var second = Views.Button("Second", () => taps.Add(1))
            .WithAccessibilityIdentifier("bridge.group.second");
        var group = Views.ButtonGroup([first, second], wraps: true, selectedIndex: 0)
            .WithAccessibilityIdentifier("bridge.group");
        Assert(group.Kind == "buttonGroup" && group.SelectedIndex == 0 &&
               ReferenceEquals(group.Children[0], first) &&
               ReferenceEquals(group.Children[1], second));
        using var root = Views.VStack(group);
        using var host = SwiftUIHost.CreateView(root);
        group.SelectedIndex = 1;
        Assert(group.SelectedIndex == 1);
        group.SelectedIndex = -1;
        Assert(group.SelectedIndex == -1);
        second.IsEnabled = false;
        second.InvokeAction();
        first.InvokeAction();
        Assert(taps.SequenceEqual([0]));
        second.IsEnabled = true;
        second.InvokeAction();
        Assert(taps.SequenceEqual([0, 1]));
        Assert(ReferenceEquals(group.Children[0], first) &&
               ReferenceEquals(group.Children[1], second));
        Throws<ArgumentOutOfRangeException>(() => group.SelectedIndex = -2);
        Throws<ArgumentOutOfRangeException>(() => group.SelectedIndex = 2);
        Throws<InvalidOperationException>(() => group.Spacing = -2);
        Throws<InvalidOperationException>(() => group.Add(Views.Button("Third", () => { })));
        Throws<InvalidOperationException>(() => group.Clear());
        Throws<ArgumentException>(() => Views.ButtonGroup([]));
        Throws<ArgumentException>(() => Views.ButtonGroup([Views.Text("Not a Button")]));
        Throws<InvalidOperationException>(() => Views.ButtonGroup([first]));
        Throws<ArgumentNullException>(() => Views.ButtonGroup(null!));
        SwiftUIHost.DetachView(root, host);
        root.Dispose();
        Throws<ObjectDisposedException>(() => group.SelectedIndex = 0);
        using var oldStack = Views.HStack(Views.Text("Old spacing"));
        Throws<ArgumentOutOfRangeException>(() => oldStack.Spacing = -2);
    }),
    ("group-only layout modifier keeps legacy ABI and original Button identity", () =>
    {
        var factory = typeof(Views).GetMethod(nameof(Views.ButtonGroup),
            [typeof(SwiftView[]), typeof(bool), typeof(int?)]);
        Assert(factory is not null &&
               factory.GetParameters()[1].HasDefaultValue &&
               Equals(factory.GetParameters()[1].DefaultValue, false) &&
               factory.GetParameters()[2].HasDefaultValue &&
               factory.GetParameters()[2].DefaultValue is null);
        var modifier = typeof(SwiftView).GetMethod(nameof(SwiftView.WithButtonGroupLayout),
            [typeof(double), typeof(bool)]);
        Assert(modifier is not null && modifier.GetParameters()[1].HasDefaultValue &&
               Equals(modifier.GetParameters()[1].DefaultValue, false));

        var taps = new List<int>();
        var first = Views.Button("First", () => taps.Add(0))
            .WithAccessibilityIdentifier("bridge.group.original.first")
            .WithMinimumHeight(44);
        var second = Views.Button("Second", () => taps.Add(1))
            .WithAccessibilityIdentifier("bridge.group.original.second")
            .WithMinimumHeight(44);
        var group = Views.ButtonGroup([first, second])
            .WithAccessibilityIdentifier("bridge.group.original");
        Assert(group.SelectedIndex == -1 && group.Children.Count == 2 &&
               ReferenceEquals(group.WithButtonGroupLayout(1, fillAvailableWidth: true), group));
        using var root = Views.VStack(group);
        using var host = SwiftUIHost.CreateView(root);
        group.WithButtonGroupLayout(0).WithButtonGroupLayout(2);
        group.SelectedIndex = 0;
        group.SelectedIndex = 1;
        group.SelectedIndex = -1;
        first.InvokeAction();
        second.InvokeAction();
        Assert(taps.SequenceEqual([0, 1]) &&
               group.Children[0] == first && group.Children[1] == second &&
               first.AccessibilityIdentifier == "bridge.group.original.first" &&
               second.AccessibilityIdentifier == "bridge.group.original.second");
        foreach (var invalid in new[] {
            -1, double.NaN, double.PositiveInfinity, double.NegativeInfinity
        })
            Throws<ArgumentOutOfRangeException>(() => group.WithButtonGroupLayout(invalid));
        Throws<InvalidOperationException>(() =>
            Views.Button("Not a group", () => { }).WithButtonGroupLayout(1));
        Throws<InvalidOperationException>(() =>
            Views.HStack(Views.Text("Not a group")).WithButtonGroupLayout(1));
        Throws<InvalidOperationException>(() => group.Spacing = -1);
        using var stack = Views.HStack(Views.Text("Unchanged spacing"));
        Throws<ArgumentOutOfRangeException>(() => stack.Spacing = -1);
        SwiftUIHost.DetachView(root, host);
        root.Dispose();
        Throws<ObjectDisposedException>(() => group.WithButtonGroupLayout(1));
    }),
    ("elliptical button corners validate eight axes and preserve mounted identity", () =>
    {
        var taps = 0;
        var axes = new double[] { 255, 25, 25, 225, 225, 25, 25, 255 };
        static SwiftView Apply(SwiftView button, double[] radii) =>
            button.WithButtonEllipticalCornerRadii(
                radii[0], radii[1], radii[2], radii[3],
                radii[4], radii[5], radii[6], radii[7]);

        using var noAppearance = Apply(Views.Button("Plain", () => { }), axes)
            .WithButtonStyle(SwiftButtonStyle.Plain);
        var button = Views.Button("Sketchy", () => taps++)
            .WithButtonAppearance(null, null, "#28A745", "#28A745", 15)
            .WithButtonBorderWidth(2)
            .WithMinimumHeight(44);
        var beforeAppearance = Apply(Views.Button("Order", () => { }), axes)
            .WithButtonStyle(SwiftButtonStyle.Plain)
            .WithButtonAppearance(null, null, "#28A745", "#28A745", 15);
        using var root = Views.VStack(noAppearance, button, beforeAppearance);
        Assert(ReferenceEquals(Apply(button, axes), button));
        using var host = SwiftUIHost.CreateView(root);
        Assert(ReferenceEquals(root.Children[1], button) &&
               ReferenceEquals(root.Children[2], beforeAppearance));
        Assert(ReferenceEquals(Apply(button, new double[8]), button));
        Assert(ReferenceEquals(Apply(button, axes), button));
        button.IsEnabled = false;
        button.InvokeAction();
        Assert(taps == 0);
        button.IsEnabled = true;
        button.InvokeAction();
        Assert(taps == 1);
        foreach (var invalid in new[] { -1, double.NaN, double.PositiveInfinity, double.NegativeInfinity })
        {
            for (var axis = 0; axis < axes.Length; axis++)
            {
                var rejected = (double[])axes.Clone();
                rejected[axis] = invalid;
                Throws<ArgumentOutOfRangeException>(() => Apply(button, rejected));
            }
        }
        SwiftUIHost.DetachView(root, host);
        Throws<InvalidOperationException>(() =>
            Apply(Views.Text("Not a button"), axes));
        root.Dispose();
        Throws<ObjectDisposedException>(() => Apply(button, axes));
    }),
    ("fixed native Circle and Text-only underline keep node identity", () =>
    {
        var selected = Views.Circle(8, "#2C3E50", "#6B8CFF")
            .WithAccessibilityLabel("Step 3 of 6")
            .WithAccessibilityIdentifier("bridge.selected.step");
        var muted = Views.Circle(8, "#A0A0A0", "#5B6580");
        var dots = Views.HStack(selected, muted);
        dots.Spacing = 4;
        var text = Views.Text("Logout").WithUnderline();
        using var root = Views.VStack(dots, Views.Button(
            Views.HStack(Views.Image("arrow.left"), text).WithMinimumHeight(44), () => { }));
        Assert(selected.Kind == "circle" && muted.Kind == "circle" &&
            dots.Children[0] == selected && text.Kind == "text");
        using var host = SwiftUIHost.CreateView(root);
        text.WithUnderline(false).WithUnderline();
        selected.WithForegroundColor("#445566", "#778899");
        SwiftUIHost.DetachView(root, host);
        Throws<ArgumentOutOfRangeException>(() => Views.Circle(0, "#2C3E50", "#6B8CFF"));
        Throws<ArgumentOutOfRangeException>(() => Views.Circle(double.NaN, "#2C3E50", "#6B8CFF"));
        Throws<ArgumentException>(() => Views.Circle(8, "#BAD", "#6B8CFF"));
        Throws<ArgumentException>(() => Views.Circle(8, "#2C3E50", "#BAD"));
        Throws<InvalidOperationException>(() => selected.WithUnderline());
        root.Dispose();
        Throws<ObjectDisposedException>(() => text.WithUnderline());
    }),
    ("real progress has safe zero total and mutable fraction", () =>
    {
        using var progress = Views.Progress(1, 3, 8, "Today's progress")
            .WithTintColor("#1E4DFF", "#6B8CFF")
            .WithProgressTrackColor("#EEF1FF", "#121B33");
        Assert(progress.Kind == "progress" && progress.Value == 1 && progress.ProgressTotal == 3);
        progress.Value = 2;
        progress.ProgressTotal = 4;
        Assert(progress.Value == 2 && progress.ProgressTotal == 4);
        Throws<ArgumentOutOfRangeException>(() => progress.ProgressTotal = 1);
        Throws<ArgumentOutOfRangeException>(() => progress.Value = 5);
        Throws<ArgumentOutOfRangeException>(() => Views.Progress(1, 0, 8, "Progress"));
        Throws<ArgumentOutOfRangeException>(() => Views.Progress(0, 1, 0, "Progress"));
        using var empty = Views.Progress(0, 0, 4, "No activities");
        Assert(empty.Value == 0 && empty.ProgressTotal == 0);
        using var host = SwiftUIHost.CreateView(progress);
        SwiftUIHost.DetachView(progress, host);
    }),
    ("bottom inset and adaptive viewport preserve child ownership", () =>
    {
        var field = Views.TextField("Answer");
        var scroll = Views.Scroll(field).OnViewportChanged((_, _) => { });
        var footer = Views.HStack(Views.Text("1/3")).WithAdaptiveStack(430);
        using var inset = Views.BottomInset(scroll, footer);
        Assert(inset.Children[0] == scroll && inset.Children[1] == footer
            && scroll.Children[0] == field);
        Throws<InvalidOperationException>(() => Views.VStack(field));
        Throws<ArgumentException>(() => Views.BottomInset(Views.Text("Not scroll"), Views.Text("Footer")));
        using var grid = Views.LazyVGrid(1, Views.Text("One"));
        grid.GridColumns = 2;
        Assert(grid.GridColumns == 2);
        Throws<ArgumentOutOfRangeException>(() => grid.GridColumns = 0);
        Throws<InvalidOperationException>(() => grid.WithAdaptiveStack(430));
        Throws<ArgumentOutOfRangeException>(() => footer.WithAdaptiveStack(-1));
        using var host = SwiftUIHost.CreateView(inset);
        SwiftUIHost.DetachView(inset, host);
    }),
    ("source List and Form colors are explicit and validated", () =>
    {
        using var form = Views.Form(Views.Section("Basic", Views.TextField("Title")))
            .WithNativeListColors("#F7F8FF", "#060913", "#EEF1FF", "#121B33");
        using var list = Views.List(Views.Text("Row"))
            .WithNativeListColors("#F7F8FF", "#060913", "#EEF1FF", "#121B33");
        Assert(form.Kind == "form" && list.Kind == "list"
            && form.Children.Single().Kind == "section");
        Throws<InvalidOperationException>(() => Views.VStack().WithNativeListColors(
            "#F7F8FF", "#060913", "#EEF1FF", "#121B33"));
        Throws<ArgumentException>(() => form.WithNativeListColors(
            "#F7F8FF", "#BAD", "#EEF1FF", "#121B33"));
        using var host = SwiftUIHost.CreateView(form);
        SwiftUIHost.DetachView(form, host);
    }),
    ("inline title and short Scroll centering require their proper nodes", () =>
    {
        using var root = Views.Scroll(Views.Text("Brand")).WithCenterWhenShort();
        root.WithCenterWhenShort(false).WithCenterWhenShort();
        using var title = Views.VStack(Views.Text("Content"))
            .WithNavigationTitle("Resources").WithInlineNavigationTitle();
        title.WithNavigationTitle("Resources updated").WithInlineNavigationTitle(false)
            .WithInlineNavigationTitle();
        Throws<InvalidOperationException>(() => Views.Text("Untitled").WithInlineNavigationTitle());
        Throws<InvalidOperationException>(() => Views.Text("Not a Scroll").WithCenterWhenShort());
        using var host = SwiftUIHost.CreateView(root);
        SwiftUIHost.DetachView(root, host);
    }),
    ("inspector presents a panel beside content with guarded column widths", () =>
    {
        var dismissals = 0;
        var inspector = Views.Inspector(Views.Text("Dashboard"),
            Views.NavigationStack(Views.Text("Sam")), () => dismissals++);
        using var root = Views.VStack(inspector);
        Assert(!inspector.IsPresented && inspector.Children.Count == 2
            && inspector.Children[1].Kind == "navigationStack");
        inspector.WithInspectorColumnWidth(360).WithInspectorColumnWidth(360, 360, 360)
            .WithInspectorColumnWidth(520, min: 320).WithSheetDetentFraction(0.6);
        inspector.IsPresented = true;
        Assert(inspector.IsPresented);
        inspector.IsPresented = false;
        Assert(dismissals == 0);
        Throws<ArgumentOutOfRangeException>(() => inspector.WithInspectorColumnWidth(0));
        Throws<ArgumentOutOfRangeException>(() => inspector.WithInspectorColumnWidth(double.NaN));
        Throws<ArgumentOutOfRangeException>(() => inspector.WithInspectorColumnWidth(360, min: 400));
        Throws<ArgumentOutOfRangeException>(() => inspector.WithInspectorColumnWidth(360, min: 0));
        Throws<ArgumentOutOfRangeException>(() => inspector.WithInspectorColumnWidth(360, max: 300));
        Throws<ArgumentOutOfRangeException>(() => inspector.WithSheetDetentFraction(0));
        Throws<InvalidOperationException>(() => root.WithInspectorColumnWidth(360));
        Throws<InvalidOperationException>(() => Views.Sheet(Views.Text("A"), Views.Text("B"))
            .WithInspectorColumnWidth(360));
        using var host = SwiftUIHost.CreateView(root);
        SwiftUIHost.DetachView(root, host);
    }),
    ("split view holds fixed column slots with guarded visibility, compact column, style and widths", () =>
    {
        var visibilityChanges = new List<SwiftSplitViewVisibility>();
        var columnChanges = new List<SwiftSplitViewColumn>();
        var sidebar = Views.List(Views.Text("Vocabulary"));
        var content = Views.VStack(Views.Text("Words")).WithSplitColumnWidth(340, 280, 520);
        var detail = Views.NavigationStack(Views.Text("Choose a word"));
        var split = Views.NavigationSplitView(sidebar, content, detail,
            visibilityChanges.Add, columnChanges.Add);
        using var root = Views.VStack(split);
        Assert(split.Kind == "splitView" && split.Children.Count == 3
            && ReferenceEquals(split.Children[2], detail));
        Assert(split.SplitColumnVisibility == SwiftSplitViewVisibility.Automatic
            && split.PreferredCompactColumn == SwiftSplitViewColumn.Sidebar
            && split.SplitViewStyle == SwiftSplitViewStyle.Automatic);
        split.SplitColumnVisibility = SwiftSplitViewVisibility.DoubleColumn;
        split.PreferredCompactColumn = SwiftSplitViewColumn.Detail;
        Assert(ReferenceEquals(split.WithSplitViewStyle(SwiftSplitViewStyle.ProminentDetail), split));
        Assert(split.SplitColumnVisibility == SwiftSplitViewVisibility.DoubleColumn
            && split.PreferredCompactColumn == SwiftSplitViewColumn.Detail
            && split.SplitViewStyle == SwiftSplitViewStyle.ProminentDetail);
        // The sidebar toggle shows by default; a host can leave it out and bring it back.
        Assert(!split.SidebarToggleHidden);
        split.SidebarToggleHidden = true;
        Assert(split.SidebarToggleHidden);
        split.SidebarToggleHidden = false;
        Assert(!split.SidebarToggleHidden);
        Throws<InvalidOperationException>(() => root.SidebarToggleHidden = true);
        // A split view leaves its collapse to the system until a host gives it a width.
        Assert(split.SplitCollapsedBelowWidth == 0);
        Assert(ReferenceEquals(split.WithSplitCollapsedBelowWidth(640), split)
            && split.SplitCollapsedBelowWidth == 640);
        Throws<ArgumentOutOfRangeException>(() => split.WithSplitCollapsedBelowWidth(-1));
        Throws<ArgumentOutOfRangeException>(() => split.WithSplitCollapsedBelowWidth(double.NaN));
        Throws<InvalidOperationException>(() => root.WithSplitCollapsedBelowWidth(640));
        // A host's own change reports nothing.
        Assert(visibilityChanges.Count == 0 && columnChanges.Count == 0);
        Throws<ArgumentOutOfRangeException>(() => split.SplitColumnVisibility = (SwiftSplitViewVisibility)9);
        Throws<ArgumentOutOfRangeException>(() => split.PreferredCompactColumn = (SwiftSplitViewColumn)9);
        Throws<ArgumentOutOfRangeException>(() => split.WithSplitViewStyle((SwiftSplitViewStyle)9));
        Throws<ArgumentOutOfRangeException>(() => content.WithSplitColumnWidth(0));
        Throws<ArgumentOutOfRangeException>(() => content.WithSplitColumnWidth(340, min: 400));
        Throws<ArgumentOutOfRangeException>(() => content.WithSplitColumnWidth(340, max: 300));
        Throws<InvalidOperationException>(() => root.SplitColumnVisibility = SwiftSplitViewVisibility.All);
        Throws<InvalidOperationException>(() => root.WithSplitViewStyle(SwiftSplitViewStyle.Balanced));
        using var twoColumns = Views.NavigationSplitView(Views.Text("Sidebar"), Views.Text("Detail"));
        Assert(twoColumns.Children.Count == 2);
        using var host = SwiftUIHost.CreateView(root);
        SwiftUIHost.DetachView(root, host);
    }),
    ("a view can hide the tab bar only in a compact width", () =>
    {
        using var page = Views.VStack(Views.Text("Editor"));
        Assert(!page.TabBarHidden && !page.TabBarHiddenOnlyInCompactWidth);
        page.WithTabBarHidden();
        Assert(page.TabBarHidden && !page.TabBarHiddenOnlyInCompactWidth);
        Assert(ReferenceEquals(page.WithTabBarHiddenInCompactWidth(), page));
        Assert(page.TabBarHidden && page.TabBarHiddenOnlyInCompactWidth);
        page.WithTabBarHiddenInCompactWidth(false);
        Assert(!page.TabBarHidden && !page.TabBarHiddenOnlyInCompactWidth);
    }),
    ("a menu can hold menu-style pickers as submenus, alone or in sections", () =>
    {
        var chosen = -1;
        var type = Views.Picker("Type", ["All Types", "Video", "Podcast"], 1, index => chosen = index)
            .WithPickerStyle(SwiftPickerStyle.Menu);
        var sort = Views.Section("Sort", Views.Button("Added", () => { }),
            Views.Picker("Order", ["Newest first", "Oldest first"], 0).WithPickerStyle(SwiftPickerStyle.Menu));
        using var menu = Views.Menu(Views.Image("line.3.horizontal.decrease.circle"), sort, type,
            Views.Divider(), Views.Button("Clear All Filters", () => { }));
        Assert(menu.Children.Count == 5 && menu.Children[2].Kind == "picker");
        using var pickersOnly = Views.Menu("Filters", Views.Picker("Language", ["All", "Korean"], 0));
        Throws<ArgumentException>(() => Views.Menu("Empty", Views.Divider()));
        Throws<ArgumentException>(() => Views.Menu("Text", Views.Text("Not an item")));
        Assert(chosen == -1);
    }),
    ("a view can be left out in a compact width", () =>
    {
        using var button = Views.Button("Full screen", () => { });
        Assert(!button.HiddenInCompactWidth);
        Assert(ReferenceEquals(button.WithHiddenInCompactWidth(), button) && button.HiddenInCompactWidth);
        button.WithHiddenInCompactWidth(false);
        Assert(!button.HiddenInCompactWidth);
    }),
    ("tab view can keep the tab bar form only", () =>
    {
        using var tabs = Views.TabView(Views.Tab("Library", "books.vertical",
            Views.NavigationSplitView(Views.Text("A"), Views.Text("B"), Views.Text("C"))));
        Assert(ReferenceEquals(tabs.WithTabViewStyle(SwiftTabViewStyle.TabBarOnly), tabs)
            && tabs.TabViewStyle == SwiftTabViewStyle.TabBarOnly);
        tabs.WithTabViewStyle(SwiftTabViewStyle.Automatic);
        Assert(tabs.TabViewStyle == SwiftTabViewStyle.Automatic);
    }),
    ("speech language is opt-in on Text and Button and rejects malformed tags", () =>
    {
        using var word = Views.Text("학교");
        Assert(word.SpeechLanguage == "");
        Assert(ReferenceEquals(word.WithSpeechLanguage("ko-KR"), word) && word.SpeechLanguage == "ko-KR");
        word.WithSpeechLanguage("zh-Hant-TW").WithSpeechLanguage(null);
        Assert(word.SpeechLanguage == "");
        using var button = Views.Button("학교", () => { })
            .WithAccessibilityLabel("학교, In your vocab")
            .WithSpeechLanguage("ko");
        Assert(button.SpeechLanguage == "ko");
        Throws<ArgumentException>(() => word.WithSpeechLanguage("Korean language"));
        Throws<ArgumentException>(() => word.WithSpeechLanguage("k"));
        Throws<ArgumentException>(() => word.WithSpeechLanguage("ko--KR"));
        Throws<ArgumentException>(() => word.WithSpeechLanguage("ko_KR"));
        Throws<InvalidOperationException>(() => Views.VStack().WithSpeechLanguage("ko-KR"));
        using var root = Views.VStack(Views.Text("한국어").WithSpeechLanguage("ko-KR"));
        using var host = SwiftUIHost.CreateView(root);
        SwiftUIHost.DetachView(root, host);
    }),
    ("tap fraction reports where the tap landed, honors disabled and survives reparenting", () =>
    {
        var seeks = new List<double>();
        var buttonTaps = 0;
        var timeline = Views.HStack(Views.Button("Inside", () => buttonTaps++))
            .OnTapFraction(seeks.Add);
        using var root = Views.VStack(Views.VStack(timeline));
        timeline.InvokeTapFraction(0.25);
        timeline.InvokeTapFraction(1.5);
        timeline.InvokeTapFraction(-1);
        Assert(seeks.SequenceEqual(new[] { 0.25, 1.0, 0.0 }));
        timeline.Children[0].InvokeAction();
        Assert(buttonTaps == 1 && seeks.Count == 3);
        timeline.IsEnabled = false;
        timeline.InvokeTapFraction(0.5);
        Assert(seeks.Count == 3);
        timeline.IsEnabled = true;
        var holder = root.Children[0];
        root.RemoveAt(0);
        Throws<InvalidOperationException>(() => timeline.InvokeTapFraction(0.5));
        root.Add(holder);
        timeline.InvokeTapFraction(0.5);
        Assert(seeks.Count == 4 && seeks[3] == 0.5);
        Throws<InvalidOperationException>(() => Views.Text("No handler").InvokeTapFraction(0.5));
        Throws<ArgumentOutOfRangeException>(() => timeline.InvokeTapFraction(double.NaN));
        Throws<ArgumentNullException>(() => Views.Text("Null").OnTapFraction(null!));
        using var host = SwiftUIHost.CreateView(root);
        SwiftUIHost.DetachView(root, host);
    }),
    ("an adjustable view carries its label and value, adjusts both ways, honors disabled and survives reparenting", () =>
    {
        var steps = new List<int>();
        var timeline = Views.HStack(Views.VStack(), Views.VStack())
            .WithAccessibilityAdjustable("Playback position", "0:01.0 / 0:04.0",
                () => steps.Add(+1), () => steps.Add(-1));
        using var root = Views.VStack(Views.VStack(timeline));
        Assert(timeline.AccessibilityLabel == "Playback position");
        Assert(timeline.AccessibilityValue == "0:01.0 / 0:04.0");
        timeline.InvokeAccessibilityAdjust(increment: true);
        timeline.InvokeAccessibilityAdjust(increment: false);
        Assert(steps.SequenceEqual(new[] { +1, -1 }));
        timeline.AccessibilityValue = "0:02.0 / 0:04.0";
        Assert(timeline.AccessibilityValue == "0:02.0 / 0:04.0");
        timeline.IsEnabled = false;
        timeline.InvokeAccessibilityAdjust(increment: true);
        Assert(steps.Count == 2);
        timeline.IsEnabled = true;
        var holder = root.Children[0];
        root.RemoveAt(0);
        Throws<InvalidOperationException>(() => timeline.InvokeAccessibilityAdjust(increment: true));
        root.Add(holder);
        timeline.InvokeAccessibilityAdjust(increment: true);
        Assert(steps.Count == 3 && steps[2] == +1);
        var plain = Views.Text("Not adjustable");
        Assert(plain.AccessibilityValue == "");
        Throws<InvalidOperationException>(() => plain.InvokeAccessibilityAdjust(increment: true));
        Throws<InvalidOperationException>(() => plain.AccessibilityValue = "1");
        Throws<ArgumentException>(() => Views.Text("No name").WithAccessibilityAdjustable(" ", "1", () => { }, () => { }));
        Throws<ArgumentNullException>(() => Views.Text("Null").WithAccessibilityAdjustable("Name", "1", null!, () => { }));
        using var host = SwiftUIHost.CreateView(root);
        SwiftUIHost.DetachView(root, host);
    }),
    ("double tap keeps the single tap, honors disabled and survives reparenting", () =>
    {
        var taps = 0;
        var doubleTaps = 0;
        var button = Views.Button("Sentence", () => taps++)
            .OnDoubleTap(() => doubleTaps++, "Play from this sentence");
        using var root = Views.VStack(Views.HStack(button));
        button.InvokeDoubleTap();
        button.InvokeAction();
        Assert(taps == 1 && doubleTaps == 1);
        button.IsEnabled = false;
        button.InvokeDoubleTap();
        Assert(doubleTaps == 1);
        button.IsEnabled = true;
        var row = root.Children[0];
        root.RemoveAt(0);
        Throws<InvalidOperationException>(() => button.InvokeDoubleTap());
        root.Add(row);
        button.InvokeDoubleTap();
        Assert(doubleTaps == 2);
        Throws<InvalidOperationException>(() => Views.Text("No handler").InvokeDoubleTap());
        Throws<ArgumentException>(() => Views.Text("Blank").OnDoubleTap(() => { }, " "));
        Throws<ArgumentNullException>(() => Views.Text("Null").OnDoubleTap(null!));
        using var host = SwiftUIHost.CreateView(root);
        SwiftUIHost.DetachView(root, host);
    }),
    ("flexible height is opt-in, toggles off and rejects a disposed view", () =>
    {
        using var placeholder = Views.VStack();
        using var tile = Views.Text("Tile");
        Assert(!placeholder.FillsHeight && !tile.FillsHeight);
        Assert(ReferenceEquals(tile.WithFlexibleHeight()
            .WithFlexibleWidth(alignment: SwiftHorizontalAlignment.Center), tile));
        Assert(tile.FillsHeight);
        placeholder.WithFlexibleWidth().WithFlexibleHeight();
        using var row = Views.HStack(tile, placeholder).WithFlexibleHeight();
        using var host = SwiftUIHost.CreateView(row);
        tile.WithFlexibleHeight(false);
        Assert(!tile.FillsHeight && placeholder.FillsHeight && row.FillsHeight);
        SwiftUIHost.DetachView(row, host);
        var gone = Views.Text("Gone");
        gone.Dispose();
        Throws<ObjectDisposedException>(() => gone.WithFlexibleHeight());
    }),
    ("overlay layers a view over the content edge and accepts an empty layer", () =>
    {
        using var page = Views.VStack(Views.Text("Page"));
        using var layer = Views.VStack();
        using var overlay = Views.Overlay(page, layer).WithAccessibilityIdentifier("bridge.overlay");
        Assert(overlay.Kind == "overlay" && overlay.Children.SequenceEqual([page, layer]));
        using var host = SwiftUIHost.CreateView(overlay);
        var toast = Views.Text("Saved").WithAccessibilityAnnouncement("Saved");
        layer.Add(toast);
        Assert(layer.Children.Count == 1 && toast.AccessibilityAnnouncement == "Saved");
        layer.RemoveAt(0);
        toast.Dispose();
        Assert(layer.Children.Count == 0);
        SwiftUIHost.DetachView(overlay, host);
        using var topPage = Views.VStack();
        using var topLayer = Views.VStack();
        using var top = Views.Overlay(topPage, topLayer, SwiftOverlayEdge.Top);
        Assert(top.Kind == "overlay");
        Throws<ArgumentOutOfRangeException>(() =>
            Views.Overlay(Views.VStack(), Views.VStack(), (SwiftOverlayEdge)7));
        Throws<InvalidOperationException>(() => Views.Overlay(page, Views.VStack()));
    }),
    ("accessibility announcement is opt-in, updates and rejects null or a disposed view", () =>
    {
        using var text = Views.Text("Status");
        Assert(text.AccessibilityAnnouncement == "");
        Assert(ReferenceEquals(text.WithAccessibilityAnnouncement("Graded"), text));
        Assert(text.AccessibilityAnnouncement == "Graded");
        text.WithAccessibilityAnnouncement("");
        Assert(text.AccessibilityAnnouncement == "");
        Throws<ArgumentNullException>(() => text.WithAccessibilityAnnouncement(null!));
        var gone = Views.Text("Gone");
        gone.Dispose();
        Throws<ObjectDisposedException>(() => gone.WithAccessibilityAnnouncement("x"));
    }),
    ("horizontal drag reports changes and ends, keeps the tap, honors disabled and survives reparenting", () =>
    {
        var taps = 0;
        var changed = new List<double>();
        var ended = new List<(double Final, double Predicted)>();
        var cancelled = 0;
        var card = Views.Button("Card", () => taps++);
        Assert(card.HorizontalDragMinimumDistance == 10 && !card.IsHorizontalDragActive);
        Throws<InvalidOperationException>(() => card.InvokeHorizontalDrag([20]));
        Assert(ReferenceEquals(card.OnHorizontalDrag(changed.Add, (x, p) => ended.Add((x, p)),
            () => cancelled++, minimumDistance: 12), card));
        Assert(card.HorizontalDragMinimumDistance == 12);
        using var root = Views.VStack(Views.HStack(card));
        card.InvokeHorizontalDrag([30, 90, 130], predictedEnd: 220);
        Assert(changed.SequenceEqual([30d, 90d, 130d]) && ended.Count == 1
            && ended[0] == (130d, 220d) && !card.IsHorizontalDragActive && cancelled == 0);
        card.InvokeAction();
        Assert(taps == 1);
        card.IsEnabled = false;
        card.InvokeHorizontalDrag([-150]);
        Assert(changed.Count == 3 && ended.Count == 1); // a disabled view does not begin a drag
        card.IsEnabled = true;
        var row = root.Children[0];
        root.RemoveAt(0);
        Throws<InvalidOperationException>(() => card.InvokeHorizontalDrag([10]));
        root.Add(row);
        card.InvokeHorizontalDrag([-40]);
        Assert(ended.Count == 2 && ended[1] == (-40d, -40d));
        Throws<ArgumentNullException>(() => Views.Text("x").OnHorizontalDrag(null!, (_, _) => { }));
        Throws<ArgumentNullException>(() => Views.Text("x").OnHorizontalDrag(_ => { }, null!));
        Throws<ArgumentOutOfRangeException>(() => Views.Text("x").OnHorizontalDrag(_ => { }, (_, _) => { },
            minimumDistance: -1));
        Throws<ArgumentException>(() => card.InvokeHorizontalDrag([]));
        using var host = SwiftUIHost.CreateView(root);
        SwiftUIHost.DetachView(root, host);
    }),
    ("transform is unset by default, records offset and rotation, and animates on request", () =>
    {
        using var card = Views.VStack(Views.Text("Card"));
        Assert(card.OffsetX == 0 && card.OffsetY == 0 && card.RotationDegrees == 0 && !card.IsTransformAnimated);
        Assert(ReferenceEquals(card.WithTransform(64, rotationDegrees: 3.5), card));
        Assert(card.OffsetX == 64 && card.OffsetY == 0 && card.RotationDegrees == 3.5 && !card.IsTransformAnimated);
        card.WithTransform(0, 0, 0, animated: true);
        Assert(card.OffsetX == 0 && card.RotationDegrees == 0 && card.IsTransformAnimated);
        Throws<ArgumentOutOfRangeException>(() => card.WithTransform(double.NaN));
        Throws<ArgumentOutOfRangeException>(() => card.WithTransform(0, double.PositiveInfinity));
        Throws<ArgumentOutOfRangeException>(() => card.WithTransform(0, 0, double.NaN));
        using var root = Views.VStack(Views.Text("Hosted").WithTransform(-20, 0, -1.1));
        using var host = SwiftUIHost.CreateView(root);
        SwiftUIHost.DetachView(root, host);
    }),
    ("scroll to a target is opt-in on Scroll and List and validates its anchor", () =>
    {
        using var scroll = Views.Scroll(Views.Text("One").WithAccessibilityIdentifier("s.1"),
                                        Views.Text("Two").WithAccessibilityIdentifier("s.2"));
        Assert(scroll.ScrollTargetIdentifier == "");
        Assert(ReferenceEquals(scroll.ScrollTo("s.2"), scroll) && scroll.ScrollTargetIdentifier == "s.2");
        scroll.ScrollTo("s.1", SwiftScrollAnchor.Top, animated: false)
            .ScrollTo("s.1", SwiftScrollAnchor.Bottom);
        using var list = Views.List(Views.Text("Row").WithAccessibilityIdentifier("r.1")).ScrollTo("r.1");
        Throws<InvalidOperationException>(() => Views.VStack().ScrollTo("x"));
        Throws<ArgumentException>(() => scroll.ScrollTo(" "));
        Throws<ArgumentOutOfRangeException>(() => scroll.ScrollTo("s.1", (SwiftScrollAnchor)42));
        using var root = Views.VStack(Views.Scroll(Views.Text("Hosted").WithAccessibilityIdentifier("h"))
            .ScrollTo("h"));
        using var host = SwiftUIHost.CreateView(root);
        SwiftUIHost.DetachView(root, host);
    }),
    ("photo picker presents over content and requires a picked-photo handler", () =>
    {
        SwiftPickedPhoto? picked = null;
        using var picker = Views.PhotoPicker(Views.Button("Choose photo", () => { }),
            photo => picked = photo, () => { }, _ => { });
        Assert(picker.Kind == "photoPicker" && !picker.IsPresented && picked is null);
        picker.IsPresented = true;
        Assert(picker.IsPresented);
        picker.IsPresented = false;
        Throws<ArgumentNullException>(() => Views.PhotoPicker(Views.Text("x"), null!));
        var owned = Views.Text("Owned");
        using var parent = Views.VStack(owned);
        Throws<InvalidOperationException>(() => Views.PhotoPicker(owned, _ => { }));
        using var root = Views.VStack(Views.PhotoPicker(Views.Text("Hosted"), _ => { }));
        using var host = SwiftUIHost.CreateView(root);
        SwiftUIHost.DetachView(root, host);
    }),
    ("YouTube player accepts only an 11-character video id, never a URL", () =>
    {
        using var player = Views.YouTubePlayer("dQw4w9WgXcQ", "Lesson video")
            .WithAccessibilityIdentifier("video.player");
        Assert(player.Kind == "youTubePlayer" && player.VideoId == "dQw4w9WgXcQ");
        player.VideoId = "a-_0123456Z";
        Assert(player.VideoId == "a-_0123456Z");
        foreach (var invalid in new[] { "", "dQw4w9WgXc", "dQw4w9WgXcQQ",
                     "https://www.youtube.com/watch?v=dQw4w9WgXcQ", "dQw4w9WgX/Q", "dQw4w9WgX Q",
                     "dQw4w9WgXcé" })
        {
            Throws<ArgumentException>(() => Views.YouTubePlayer(invalid, "Video"));
            Throws<ArgumentException>(() => player.VideoId = invalid);
        }
        Assert(player.VideoId == "a-_0123456Z");
        Throws<ArgumentException>(() => Views.YouTubePlayer("dQw4w9WgXcQ", " "));
        Throws<InvalidOperationException>(() => _ = Views.Text("x").VideoId);
        using var root = Views.VStack(Views.YouTubePlayer("dQw4w9WgXcQ", "Hosted video"));
        using var host = SwiftUIHost.CreateView(root);
        SwiftUIHost.DetachView(root, host);
    }),
    ("bottom scroll anchor is opt-in and requires a Scroll", () =>
    {
        using var root = Views.Scroll(Views.Text("First"), Views.Text("Newest"))
            .WithScrollAnchoredToBottom();
        root.WithScrollAnchoredToBottom(false).WithScrollAnchoredToBottom()
            .WithCenterWhenShort();
        Throws<InvalidOperationException>(() => Views.VStack().WithScrollAnchoredToBottom());
        using var host = SwiftUIHost.CreateView(root);
        SwiftUIHost.DetachView(root, host);
    }),
    ("a toggle's label can be hidden, opt-in, and only on a Toggle", () =>
    {
        using var root = Views.Toggle("Pause monitoring", true, _ => { });
        Assert(!root.LabelsHidden);
        Assert(ReferenceEquals(root.WithLabelsHidden(), root) && root.LabelsHidden);
        Assert(root.Text == "Pause monitoring");
        root.WithLabelsHidden(false);
        Assert(!root.LabelsHidden);
        root.WithLabelsHidden();
        Throws<InvalidOperationException>(() => Views.Text("x").WithLabelsHidden());
        Throws<InvalidOperationException>(() => _ = Views.VStack().LabelsHidden);
        using var host = SwiftUIHost.CreateView(root);
        Assert(host is NSView);
        SwiftUIHost.DetachView(root, host);
    }),
    ("a Form row's background can be hidden, opt-in", () =>
    {
        // The Form owns the header once it is a row, so only the Form is disposed.
        var header = Views.Text("SentenceStudio");
        Assert(!header.ListRowBackgroundHidden);
        Assert(ReferenceEquals(header.WithListRowBackgroundHidden(), header)
            && header.ListRowBackgroundHidden);
        header.WithListRowBackgroundHidden(false);
        Assert(!header.ListRowBackgroundHidden);
        header.WithListRowBackgroundHidden();
        using var root = Views.Form(Views.Section(string.Empty, header));
        using var host = SwiftUIHost.CreateView(root);
        Assert(host is NSView);
        SwiftUIHost.DetachView(root, host);
    }),
    ("a row stacks its children when they do not fit, opt-in, only on an HStack, never with a set width", () =>
    {
        using var row = Views.HStack(Views.Button("Submit", () => { }), Views.Button("I was correct", () => { }));
        Assert(!row.StacksWhenTooWide);
        Assert(ReferenceEquals(row.WithStackingWhenTooWide(), row) && row.StacksWhenTooWide);
        row.WithStackingWhenTooWide(false);
        Assert(!row.StacksWhenTooWide);
        row.WithStackingWhenTooWide();
        // Stacking is measured, not fixed size: a child alone on its line can still wrap.
        Assert(!row.FixedHorizontalSize && !row.Children[0].FixedHorizontalSize);
        Throws<InvalidOperationException>(() => row.WithAdaptiveStack(430));
        using var adaptive = Views.HStack(Views.Text("1/3")).WithAdaptiveStack(430);
        Throws<InvalidOperationException>(() => adaptive.WithStackingWhenTooWide());
        Assert(ReferenceEquals(adaptive.WithStackingWhenTooWide(false), adaptive));
        using var column = Views.VStack(Views.Text("Not a row"));
        Throws<InvalidOperationException>(() => column.WithStackingWhenTooWide());
        using var host = SwiftUIHost.CreateView(row);
        Assert(host is NSView);
        SwiftUIHost.DetachView(row, host);
    }),
    ("a menu's custom label keeps its own width, opt-in, only on a Menu with a label view", () =>
    {
        var icon = Views.Image("slider.horizontal.3");
        using var menu = Views.Menu(icon, Views.Button("Slower", () => { }));
        Assert(!menu.MenuLabelFitsContent);
        Assert(ReferenceEquals(menu.WithMenuLabelFittingContent(), menu) && menu.MenuLabelFitsContent);
        menu.WithMenuLabelFittingContent(false);
        Assert(!menu.MenuLabelFitsContent);
        menu.WithMenuLabelFittingContent();
        // Fitting the label is not fixed size: the menu can still shrink in a narrow row.
        Assert(!menu.FixedHorizontalSize && !menu.FixedVerticalSize);
        using var titled = Views.Menu("More", Views.Button("Existing", () => { }));
        Assert(!titled.MenuLabelFitsContent);
        Throws<InvalidOperationException>(() => titled.WithMenuLabelFittingContent());
        using var text = Views.Text("Not a menu");
        Throws<InvalidOperationException>(() => text.WithMenuLabelFittingContent());
        using var row = Views.HStack(Views.Text("Listening").WithFlexibleWidth(), menu);
        using var host = SwiftUIHost.CreateView(row);
        Assert(host is NSView);
        SwiftUIHost.DetachView(row, host);
    }),
    ("a view and what is under it can be drawn at one Dynamic Type size, opt-in", () =>
    {
        using var text = Views.Text("Retry");
        Assert(text.DynamicTypeSize is null);
        Assert(ReferenceEquals(text.WithDynamicTypeSize(SwiftDynamicTypeSize.Accessibility5), text));
        Assert(text.DynamicTypeSize == SwiftDynamicTypeSize.Accessibility5);
        text.WithDynamicTypeSize(SwiftDynamicTypeSize.XSmall);
        Assert(text.DynamicTypeSize == SwiftDynamicTypeSize.XSmall);
        text.WithDynamicTypeSize(null);
        Assert(text.DynamicTypeSize is null);
        Throws<ArgumentOutOfRangeException>(() => text.WithDynamicTypeSize((SwiftDynamicTypeSize)12));
        Throws<ArgumentOutOfRangeException>(() => text.WithDynamicTypeSize((SwiftDynamicTypeSize)(-1)));
        Assert(text.DynamicTypeSize is null);

        // Drawn: a row of sized text under the override is Body's ratio as wide (53 over 17).
        static double Width(SwiftView view)
        {
            var host = SwiftUIHost.CreateView(view);
            host.LayoutSubtreeIfNeeded();
            var width = (double)host.FittingSize.Width;
            SwiftUIHost.DetachView(view, host);
            host.Dispose();
            return width;
        }
        using var plain = Views.HStack(Views.Text("Completed 11/25/2026").WithTypography(15, 400, 1.2, "Helvetica"));
        using var large = Views.HStack(Views.Text("Completed 11/25/2026").WithTypography(15, 400, 1.2, "Helvetica"))
            .WithDynamicTypeSize(SwiftDynamicTypeSize.Accessibility5);
        var ratio = Width(large) / Width(plain);
        Assert(Math.Abs(ratio - 53.0 / 17) < 0.12);
    }),
    ("a view can keep its ideal size, opt-in, never on a flexible axis", () =>
    {
        using var badge = Views.Text("Failed");
        Assert(!badge.FixedHorizontalSize && !badge.FixedVerticalSize);
        Assert(ReferenceEquals(badge.WithFixedSize(), badge));
        Assert(badge.FixedHorizontalSize && !badge.FixedVerticalSize);
        badge.WithFixedSize(horizontal: false, vertical: true);
        Assert(!badge.FixedHorizontalSize && badge.FixedVerticalSize);
        badge.WithFixedSize(false);
        Assert(!badge.FixedHorizontalSize && !badge.FixedVerticalSize);
        Throws<InvalidOperationException>(() => Views.Text("x").WithFlexibleWidth().WithFixedSize());
        Throws<InvalidOperationException>(() => Views.Text("x").WithFixedSize().WithFlexibleWidth());
        Throws<InvalidOperationException>(() =>
            Views.Text("x").WithFlexibleHeight().WithFixedSize(false, vertical: true));
        Throws<InvalidOperationException>(() =>
            Views.Text("x").WithFixedSize(false, vertical: true).WithFlexibleHeight());
        // A flexible width with a fixed height (and the reverse) is allowed.
        using var mixed = Views.Text("x").WithFlexibleWidth().WithFixedSize(false, vertical: true);
        Assert(mixed.FixedVerticalSize && !mixed.FixedHorizontalSize);
        using var row = Views.HStack(Views.Text("A long title").WithFlexibleWidth(),
            Views.Text("Failed").WithFixedSize());
        using var host = SwiftUIHost.CreateView(row);
        Assert(host is NSView);
        SwiftUIHost.DetachView(row, host);
    }),
    ("a view says whether it fills the width and which maximum width, minimum height and padding it sets", () =>
    {
        using var plain = Views.Text("Plain");
        Assert(!plain.FillsWidth && plain.MaximumWidth is null && plain.MinimumHeight is null);
        Assert(plain.PaddingTop == 0 && plain.PaddingRight == 0 && plain.PaddingBottom == 0 && plain.PaddingLeft == 0);

        using var title = Views.Text("Title").WithFlexibleWidth();
        Assert(title.FillsWidth && title.MaximumWidth is null);
        using var card = Views.VStack(Views.Text("Card")).WithFlexibleWidth(440, SwiftHorizontalAlignment.Center);
        Assert(card.FillsWidth && card.MaximumWidth == 440);
        // A later call without a limit takes the limit away.
        card.WithFlexibleWidth();
        Assert(card.FillsWidth && card.MaximumWidth is null);
        // A fixed width and an ideal width are not a filled one.
        using var column = Views.VStack(Views.Text("Filters")).WithFixedWidth(280);
        using var badge = Views.Text("Failed").WithFixedSize();
        Assert(!column.FillsWidth && column.MaximumWidth is null && !badge.FillsWidth);

        using var row = Views.HStack(Views.Text("Row"));
        Assert(ReferenceEquals(row.WithMinimumHeight(44), row) && row.MinimumHeight == 44);
        row.WithMinimumHeight(0);
        Assert(row.MinimumHeight is null);

        // One value pads every edge; four values pad each edge by its own, and the later call wins.
        row.WithPadding(12);
        Assert(row.PaddingTop == 12 && row.PaddingRight == 12 && row.PaddingBottom == 12 && row.PaddingLeft == 12);
        row.WithPadding(1, 2, 3, 4);
        Assert(row.PaddingTop == 1 && row.PaddingRight == 2 && row.PaddingBottom == 3 && row.PaddingLeft == 4);
        row.WithPadding(8);
        Assert(row.PaddingTop == 8 && row.PaddingRight == 8 && row.PaddingBottom == 8 && row.PaddingLeft == 8);
    }),
    ("a view can have a fixed width, opt-in, never with a flexible or ideal width", () =>
    {
        using var column = Views.VStack(Views.Text("Filters"));
        Assert(column.FixedWidth is null);
        Assert(ReferenceEquals(column.WithFixedWidth(280), column));
        Assert(column.FixedWidth == 280);
        column.WithFixedWidth(null);
        Assert(column.FixedWidth is null);
        Throws<ArgumentOutOfRangeException>(() => Views.Text("x").WithFixedWidth(0));
        Throws<ArgumentOutOfRangeException>(() => Views.Text("x").WithFixedWidth(-1));
        Throws<ArgumentOutOfRangeException>(() => Views.Text("x").WithFixedWidth(double.NaN));
        Throws<InvalidOperationException>(() => Views.Text("x").WithFlexibleWidth().WithFixedWidth(100));
        Throws<InvalidOperationException>(() => Views.Text("x").WithFixedWidth(100).WithFlexibleWidth());
        Throws<InvalidOperationException>(() => Views.Text("x").WithFixedSize().WithFixedWidth(100));
        Throws<InvalidOperationException>(() => Views.Text("x").WithFixedWidth(100).WithFixedSize());
        // A fixed width with a flexible height (a full-height sidebar column) is allowed.
        using var sidebar = Views.Scroll(Views.Text("Sort")).WithFixedWidth(300).WithFlexibleHeight();
        Assert(sidebar.FixedWidth == 300 && sidebar.FillsHeight);
        using var row = Views.HStack(
            Views.Scroll(Views.Text("Sort")).WithFixedWidth(300).WithFlexibleHeight(),
            Views.Text("Results").WithFlexibleWidth());
        using var host = SwiftUIHost.CreateView(row);
        Assert(host is NSView);
        SwiftUIHost.DetachView(row, host);
    }),
    ("a toolbar button's symbol, label and selected state read back and change in place", () =>
    {
        using var icon = Views.Image("line.3.horizontal.decrease.circle");
        Assert(icon.SystemImageName == "line.3.horizontal.decrease.circle");
        icon.SystemImageName = "line.3.horizontal.decrease.circle.fill";
        Assert(icon.SystemImageName == "line.3.horizontal.decrease.circle.fill");
        Throws<ArgumentException>(() => icon.SystemImageName = " ");
        Throws<InvalidOperationException>(() => _ = Views.Text("x").SystemImageName);
        using var button = Views.Button(Views.Image("list.bullet"), () => { });
        Assert(button.AccessibilityLabel == "" && !button.AccessibilitySelected);
        button.WithAccessibilityLabel("List view").WithAccessibilitySelected();
        Assert(button.AccessibilityLabel == "List view" && button.AccessibilitySelected);
        button.WithAccessibilitySelected(false);
        Assert(!button.AccessibilitySelected);
        Throws<InvalidOperationException>(() => _ = Views.Text("x").AccessibilitySelected);
        // Any view reads its label back; the slider-only setter keeps its rule.
        using var text = Views.Text("Known").WithAccessibilityLabel("Known words");
        Assert(text.AccessibilityLabel == "Known words");
        Throws<InvalidOperationException>(() => text.AccessibilityLabel = "Other");
        using var toolbar = Views.Toolbar(Views.Text("Page"), button);
        using var host = SwiftUIHost.CreateView(toolbar);
        Assert(host is NSView);
        button.Children[0].SystemImageName = "square.grid.3x3";
        Assert(button.Children[0].SystemImageName == "square.grid.3x3");
        SwiftUIHost.DetachView(toolbar, host);
    }),
    ("keyboard dismissal by dragging is opt-in and requires a Scroll", () =>
    {
        using var root = Views.Scroll(Views.TextEditor("Draft"), Views.Text("Below"));
        Assert(root.ScrollDismissesKeyboard == SwiftScrollDismissesKeyboard.Automatic);
        Assert(ReferenceEquals(
                root.WithScrollDismissesKeyboard(SwiftScrollDismissesKeyboard.Immediately), root)
            && root.ScrollDismissesKeyboard == SwiftScrollDismissesKeyboard.Immediately);
        root.WithScrollDismissesKeyboard(SwiftScrollDismissesKeyboard.Never);
        Assert(root.ScrollDismissesKeyboard == SwiftScrollDismissesKeyboard.Never);
        root.WithScrollDismissesKeyboard(SwiftScrollDismissesKeyboard.Automatic);
        Assert(root.ScrollDismissesKeyboard == SwiftScrollDismissesKeyboard.Automatic);
        root.WithScrollDismissesKeyboard(SwiftScrollDismissesKeyboard.Interactively);
        Assert(root.ScrollDismissesKeyboard == SwiftScrollDismissesKeyboard.Interactively);
        Throws<ArgumentOutOfRangeException>(() =>
            root.WithScrollDismissesKeyboard((SwiftScrollDismissesKeyboard)9));
        Throws<InvalidOperationException>(() =>
            Views.VStack().WithScrollDismissesKeyboard(SwiftScrollDismissesKeyboard.Interactively));
        Throws<InvalidOperationException>(() => _ = Views.VStack().ScrollDismissesKeyboard);
        using var host = SwiftUIHost.CreateView(root);
        Assert(host is NSView);
        SwiftUIHost.DetachView(root, host);
    }),
    ("a mounted text field takes another placeholder in place", () =>
    {
        using var field = Views.TextField("Type your answer", "four");
        using var secure = Views.SecureField("Password");
        Assert(field.Placeholder == "Type your answer" && secure.Placeholder == "Password");
        using var root = Views.VStack(field);
        using var host = SwiftUIHost.CreateView(root);
        field.FocusRequested = true;
        field.Placeholder = "Type the correct answer";
        field.Text = "";
        // The same node, still asking for focus: nothing was rebuilt for the new placeholder.
        Assert(field.Placeholder == "Type the correct answer" && field.Text == ""
            && field.FocusRequested && ReferenceEquals(root.Children[0], field));
        secure.Placeholder = "New password";
        Assert(secure.Placeholder == "New password");
        Throws<ArgumentNullException>(() => field.Placeholder = null!);
        using var editor = Views.TextEditor();
        Throws<InvalidOperationException>(() => editor.Placeholder = "Not a field");
        Throws<InvalidOperationException>(() => _ = root.Placeholder);
        SwiftUIHost.DetachView(root, host);
    }),
    ("real secure text and editor fields accept paired prompt colors", () =>
    {
        using var secure = Views.SecureField("Password")
            .WithPlaceholderColor("#7A8699", "#93A3C7");
        using var textField = Views.TextField("Email")
            .WithPlaceholderColor("#7A8699", "#93A3C7");
        using var editor = Views.TextEditor()
            .WithTextEditorPlaceholder("Write a sentence")
            .WithPlaceholderColor("#7A8699", "#93A3C7");
        Assert(secure.Kind == "secureField" && textField.Kind == "textField"
            && editor.Kind == "textEditor" && editor.Text == "");
        Assert(ReferenceEquals(editor.WithTextEditorScrollBackgroundHidden(), editor));
        Assert(ReferenceEquals(editor.WithTextEditorScrollBackgroundHidden(false), editor));
        editor.Text = "A target-language sentence.";
        editor.Text = "";
        editor.WithTextEditorPlaceholder("");
        Throws<ArgumentNullException>(() => editor.WithTextEditorPlaceholder(null!));
        Throws<InvalidOperationException>(() =>
            textField.WithTextEditorPlaceholder("Not an editor"));
        Throws<InvalidOperationException>(() =>
            textField.WithTextEditorScrollBackgroundHidden());
        Throws<InvalidOperationException>(() =>
            secure.WithTextEditorScrollBackgroundHidden());
        using var notInput = Views.Text("Not an input");
        Throws<InvalidOperationException>(() =>
            notInput.WithPlaceholderColor("#7A8699", "#93A3C7"));
        Throws<ArgumentException>(() => secure.WithPlaceholderColor("#7A8699", "#BAD"));
        using var host = SwiftUIHost.CreateView(secure);
        SwiftUIHost.DetachView(secure, host);
    }),
    ("button and text input", () =>
    {
        var taps = 0;
        using var button = Views.Button("Tap", () => taps++);
        using var input = Views.TextField("Name", "Ada").OnFocusChanged(_ => { });
        Assert(button.Text == "Tap" && input.Text == "Ada");
        GC.Collect();
        button.InvokeAction();
        Assert(taps == 1);
        input.FocusRequested = true;
        Assert(input.FocusRequested);
        Assert(Views.TextEditor("Notes").Text == "Notes");
    }),
    ("observable child tree", () =>
    {
        var child = Views.Text("Row");
        var first = Views.VStack(child);
        Assert(first.Children.Count == 1);
        Throws<InvalidOperationException>(() => Views.HStack(child));
        first.RemoveAt(0);
        var second = Views.List(child);
        Assert(second.Children.Count == 1 && first.Children.Count == 0);
        second.Clear();
        Assert(second.Children.Count == 0);
        first.Add(child);
        Assert(first.Children.Count == 1);
        Throws<InvalidOperationException>(() => first.Add(first));
    }),
    ("detached callbacks suspend and restore on reparent", () =>
    {
        var taps = 0;
        var button = Views.Button("Tap", () => taps++);
        var branch = Views.HStack(button);
        using var original = Views.VStack(branch);
        original.RemoveAt(0);
        Throws<InvalidOperationException>(() => button.InvokeAction());
        using var second = Views.Scroll(branch);
        button.InvokeAction();
        Assert(taps == 1);
        second.Clear();
        Throws<InvalidOperationException>(() => button.InvokeAction());
        using var third = Views.VStack(branch);
        button.InvokeAction();
        Assert(taps == 2);
    }),
    ("detached container keeps new and reparented callbacks suspended", () =>
    {
        var oldTaps = 0;
        var newTaps = 0;
        var oldButton = Views.Button("Old", () => oldTaps++);
        using var original = Views.VStack(oldButton);
        original.RemoveAt(0);

        var container = Views.HStack();
        using var owner = Views.VStack(container);
        owner.RemoveAt(0);
        container.Add(oldButton);
        var newButton = Views.Button("New", () => newTaps++);
        container.Add(newButton);
        Throws<InvalidOperationException>(() => oldButton.InvokeAction());
        Throws<InvalidOperationException>(() => newButton.InvokeAction());

        using var reparented = Views.Scroll(container);
        oldButton.InvokeAction();
        newButton.InvokeAction();
        Assert(oldTaps == 1 && newTaps == 1);
    }),
    ("hosting detached root restores callbacks", () =>
    {
        var taps = 0;
        var button = Views.Button("Rehost", () => taps++);
        using var original = Views.VStack(button);
        original.RemoveAt(0);
        Throws<InvalidOperationException>(() => button.InvokeAction());
        using (var host = SwiftUIHost.CreateView(button))
        {
            Assert(host is NSView);
            button.InvokeAction();
            Assert(taps == 1);
            SwiftUIHost.DetachView(button, host);
        }
        button.Dispose();

        var attached = Views.Text("Nested");
        using var parent = Views.VStack(attached);
        Throws<InvalidOperationException>(() => SwiftUIHost.CreateView(attached));
    }),
    ("detached native callback cycle is collectable", () =>
    {
        var owner = CreateDetachedCallbackCycle();
        GC.Collect(2, GCCollectionMode.Forced, blocking: true, compacting: true);
        GC.WaitForPendingFinalizers();
        GC.Collect(2, GCCollectionMode.Forced, blocking: true, compacting: true);
        Assert(!owner.IsAlive);
    }),
    ("stack validates all children before attaching", () =>
    {
        var duplicate = Views.Text("Reusable");
        Throws<InvalidOperationException>(() => Views.VStack(duplicate, duplicate));
        using var duplicatedChild = Views.VStack(duplicate);

        var attached = Views.Text("Attached");
        using var existing = Views.HStack(attached);
        var free = Views.Text("Free");
        Throws<InvalidOperationException>(() => Views.VStack(free, attached));
        using var afterFailure = Views.VStack(free);

        var freeWithNull = Views.Text("Still free");
        Throws<ArgumentNullException>(() => Views.VStack(freeWithNull, null!));
        using var afterNull = Views.VStack(freeWithNull);

        var disposed = Views.Text("Disposed");
        disposed.Dispose();
        var freeWithDisposed = Views.Text("Free after disposed");
        Throws<ObjectDisposedException>(() => Views.VStack(freeWithDisposed, disposed));
        using var afterDisposed = Views.VStack(freeWithDisposed);
    }),
    ("sheet validates identity and parentability before attaching", () =>
    {
        var same = Views.Text("Same");
        Throws<InvalidOperationException>(() => Views.Sheet(same, same));
        using var afterDuplicate = Views.VStack(same);

        var attached = Views.Text("Attached modal");
        using var existing = Views.VStack(attached);
        var content = Views.Text("Reusable content");
        Throws<InvalidOperationException>(() => Views.Sheet(content, attached));
        using var afterFailure = Views.VStack(content);
    }),
    ("navigation, scroll, sheet", () =>
    {
        var navigation = Views.Navigation("Title", Views.Scroll(
            Views.NavigationLink("Detail", Views.Text("Destination"))));
        var sheet = Views.Sheet(navigation, Views.Text("Modal"));
        Assert(sheet.Children.Count == 2 && navigation.Children.Count == 1);
        sheet.IsPresented = true;
        Assert(sheet.IsPresented);
        sheet.IsPresented = false;
        Assert(!sheet.IsPresented);
    }),
    ("toggle and slider state", () =>
    {
        var toggle = Views.Toggle("Enabled");
        toggle.IsOn = true;
        var slider = Views.Slider("Practice level", 0, 10, 5);
        slider.Value = 7.5;
        Assert(toggle.IsOn && slider.Value == 7.5 && slider.AccessibilityLabel == "Practice level");
        slider.AccessibilityLabel = "New level";
        Assert(slider.AccessibilityLabel == "New level");
        Throws<ArgumentOutOfRangeException>(() => slider.Value = 11);
        Throws<ArgumentOutOfRangeException>(() => Views.Slider("Practice level", 1, 1, 1));
        Throws<ArgumentException>(() => Views.Slider(" ", 0, 1, 0.5));
        Throws<ArgumentException>(() => slider.AccessibilityLabel = "");
    }),
    ("picker and image state", () =>
    {
        var picker = Views.Picker("Choice", ["One", "Two"], 1);
        picker.SelectedIndex = 0;
        Assert(picker.SelectedIndex == 0 && picker.Children.Count == 2);
        Assert(Views.Image("star.fill").Kind == "image");
        Throws<ArgumentOutOfRangeException>(() => picker.SelectedIndex = 2);
        Throws<ArgumentException>(() => Views.Picker("Empty", Array.Empty<string>()));
        Throws<ArgumentException>(() => Views.Image(" "));
    }),
    ("SwiftUI forms with secure input and valued pickers", () =>
    {
        var password = Views.SecureField("Password", "secret", _ => { })
            .WithAccessibilityIdentifier("bridge.password");
        var language = Views.Picker("Target language",
            [new SwiftPickerOption("en", "English"), new SwiftPickerOption("ko", "Korean")],
            "en", _ => { }).WithPickerStyle(SwiftPickerStyle.Menu);
        using var form = Views.Form(Views.Section("Sign in", password, language))
            .WithNavigationTitle("Account");
        Assert(password.Text == "secret" && language.SelectedValue == "en");
        language.SelectedValue = "ko";
        Assert(language.SelectedValue == "ko" && form.Children.Count == 1);
        password.Text = "updated";
        Assert(password.Text == "updated");
        Throws<ArgumentOutOfRangeException>(() => language.SelectedValue = "fr");
        using var host = SwiftUIHost.CreateView(form);
        Assert(host is NSView);
        SwiftUIHost.DetachView(form, host);
    }),
    ("independent SwiftUI tabs and programmatic path", () =>
    {
        var dashboard = Views.NavigationStack(Views.Form(Views.Text("Dashboard")));
        var resources = Views.NavigationStack(Views.List(Views.Text("Resources")));
        using var tabs = Views.TabView(1, _ => { },
            Views.Tab("Home", "house", dashboard),
            Views.Tab("Resources", "books.vertical", resources));
        Assert(tabs.SelectedIndex == 1);
        tabs.SelectedIndex = 0;
        dashboard.Push("quiz", Views.Form(Views.SecureField("Answer")));
        resources.Push("edit", Views.Form(Views.TextField("Title")));
        Assert(dashboard.NavigationPath.SequenceEqual(["quiz"]));
        Assert(resources.NavigationPath.SequenceEqual(["edit"]));
        Throws<ArgumentException>(() => dashboard.Push("quiz", Views.Text("Duplicate")));
        dashboard.Pop();
        Assert(dashboard.NavigationPath.Count == 0 && resources.NavigationPath.Count == 1);
        Throws<InvalidOperationException>(() => dashboard.Pop());
        using var host = SwiftUIHost.CreateView(tabs);
        Assert(host is NSView);
        SwiftUIHost.DetachView(tabs, host);
    }),
    ("SwiftUI menus, dialogs, grid, importer and modifiers", () =>
    {
        var called = 0;
        var list = Views.Searchable(Views.List(Views.Text("Result")), "Find", onChanged: _ => { });
        // A confirmation dialog can report its dismissal.
        using var dismissible = Views.ConfirmationDialog(Views.Text("Page"), "Delete?",
            () => called++, Views.Button("Delete", () => { }).WithButtonRole(SwiftButtonRole.Destructive));
        dismissible.IsPresented = true;
        Assert(dismissible.IsPresented && dismissible.Kind == "confirmationDialog");
        // Swipe rows: the row, trailing then leading Buttons; roles and labels.
        var delete = Views.Button(Views.Label("Delete", "trash"), () => called++)
            .WithButtonRole(SwiftButtonRole.Destructive);
        var study = Views.Button(Views.Label("Study", "graduationcap"), () => called++);
        using var swipeList = Views.List(Views.SwipeRow(Views.Text("Row"), [delete], [study]));
        var swipe = swipeList.Children[0];
        Assert(swipe.Kind == "swipeRow" && swipe.Children.Count == 3
            && ReferenceEquals(swipe.Children[1], delete) && ReferenceEquals(swipe.Children[2], study));
        Assert(delete.ButtonRole == SwiftButtonRole.Destructive && study.ButtonRole == SwiftButtonRole.None);
        Assert(delete.Children[0].Kind == "label" && delete.Children[0].Text == "Delete");
        Throws<ArgumentException>(() => Views.SwipeRow(Views.Text("Row"), [Views.Text("Not a button")]));
        Throws<ArgumentOutOfRangeException>(() => study.WithButtonRole((SwiftButtonRole)9));
        // Labeled content: a Form row's title beside its one content view.
        var titleField = Views.TextField("Required", "Int1.2", _ => { });
        using var labeledForm = Views.Form(Views.LabeledContent("Title", titleField));
        var labeled = labeledForm.Children[0];
        Assert(labeled.Kind == "labeledContent" && labeled.Text == "Title"
            && labeled.Children.Count == 1 && ReferenceEquals(labeled.Children[0], titleField));
        Throws<ArgumentNullException>(() => Views.LabeledContent(null!, Views.Text("Value")));
        // A Searchable takes a submit action (Return in its field); other kinds still refuse.
        using var submitSearch = Views.Searchable(Views.List(Views.Text("Row")), "Find");
        submitSearch.OnSubmit(() => called++);
        Throws<InvalidOperationException>(() => Views.Text("No").OnSubmit(() => { }));
        // Insert: a row placed before the last one, in order; out-of-range indexes throw.
        var first = Views.Text("A");
        var last = Views.Text("Load More");
        using var insertList = Views.List(first, last);
        var middle = Views.Text("B");
        insertList.Insert(1, middle);
        Assert(insertList.Children.Count == 3 && ReferenceEquals(insertList.Children[1], middle)
            && ReferenceEquals(insertList.Children[2], last));
        Throws<ArgumentOutOfRangeException>(() => insertList.Insert(9, Views.Text("C")));
        // Search tokens: shown in the field in order, replaced in place, validated; focus works
        // as on a text field.
        var tokenSearch = Views.Searchable(Views.List(Views.Text("Words")), "Search", "pizza",
            _ => { }, [new SwiftSearchToken("language", "Korean")], _ => { });
        Assert(tokenSearch.SearchTokens.Single() == new SwiftSearchToken("language", "Korean"));
        tokenSearch.SearchTokens = [new SwiftSearchToken("type", "Video"),
            new SwiftSearchToken("language", "Korean")];
        Assert(tokenSearch.SearchTokens.Select(token => token.Id).SequenceEqual(["type", "language"]));
        tokenSearch.SearchTokens = [];
        Assert(tokenSearch.SearchTokens.Count == 0);
        Throws<ArgumentException>(() => tokenSearch.SearchTokens =
            [new SwiftSearchToken("a", "A"), new SwiftSearchToken("a", "B")]);
        Throws<ArgumentException>(() => tokenSearch.SearchTokens = [new SwiftSearchToken("", "A")]);
        Throws<InvalidOperationException>(() => list.Children[0].SearchTokens = []);
        Assert(ReferenceEquals(tokenSearch.WithSearchPlacement(SwiftSearchPlacement.BottomBar), tokenSearch));
        Assert(ReferenceEquals(tokenSearch.WithSearchKeepingToolbar(), tokenSearch));
        var archiveLabel = Views.Label("Archive", "archivebox");
        archiveLabel.SystemImageName = "arrow.uturn.backward";
        Assert(archiveLabel.SystemImageName == "arrow.uturn.backward");
        Throws<InvalidOperationException>(() => Views.Text("x").SystemImageName = "star");
        Throws<InvalidOperationException>(() => list.Children[0].WithSearchKeepingToolbar());
        Throws<ArgumentOutOfRangeException>(() => tokenSearch.WithSearchPlacement((SwiftSearchPlacement)9));
        Throws<InvalidOperationException>(() => list.Children[0].WithSearchPlacement(SwiftSearchPlacement.BottomBar));
        var titled = Views.VStack().WithNavigationTitle("Resources").WithNavigationSubtitle("92 resources");
        Assert(titled.NavigationSubtitle == "92 resources");
        titled.Dispose();
        tokenSearch.FocusRequested = true;
        Assert(tokenSearch.FocusRequested);
        tokenSearch.Dispose();
        var grid = Views.LazyVGrid(2, Views.Text("One"), Views.Text("Two"));
        var menu = Views.Menu("More", Views.Button("Action", () => called++));
        var toolbar = Views.Toolbar(Views.VStack(list, grid), menu);
        var alert = Views.Alert(toolbar, "Delete?", "Cannot be undone",
            Views.Button("Cancel", () => called++));
        var importer = Views.FileImporter(alert, _ => { }, _ => { });
        using var dialog = Views.ConfirmationDialog(importer, "Choose",
            Views.Button("Confirm", () => called++));
        dialog.IsPresented = true;
        importer.IsPresented = true;
        alert.IsPresented = true;
        Assert(dialog.IsPresented && importer.IsPresented && alert.IsPresented);
        var button = menu.Children[0];
        button.InvokeAction();
        Assert(called == 1);
        button.WithButtonStyle(SwiftButtonStyle.Bordered);
        grid.WithPadding(16).WithMinimumHeight(44).WithForegroundColor("#234567")
            .WithBackgroundColor("#ABCDEF").OnEscape(() => { });
        Throws<ArgumentException>(() => grid.WithForegroundColor("red"));
        using var host = SwiftUIHost.CreateView(dialog);
        Assert(host is NSView);
        SwiftUIHost.DetachView(dialog, host);
    }),
    ("disabled actions and composite SwiftUI buttons", () =>
    {
        var taps = 0;
        var label = Views.VStack(
            Views.Image("book"),
            Views.Text("Resource"),
            Views.Text("Updated today")).WithPadding(12);
        var button = Views.Button(label, () => taps++)
            .WithAccessibilityLabel("Open resource");
        using var root = Views.List(button);
        Assert(button.Children.Single() == label && button.IsEnabled);
        button.IsEnabled = false;
        button.InvokeAction();
        Assert(taps == 0);
        button.IsEnabled = true;
        button.InvokeAction();
        Assert(taps == 1);
        Throws<InvalidOperationException>(() => Views.Button(label, () => { }));
        using var host = SwiftUIHost.CreateView(root);
        SwiftUIHost.DetachView(root, host);
    }),
    ("tab roles, hidden tabs and the sidebar-adaptable style are opt-in", () =>
    {
        var study = Views.Tab("Study", "graduationcap", Views.NavigationStack(Views.Text("Study")))
            .WithAccessibilityIdentifier("bridge.tab.study");
        var sam = Views.Tab("Sam", "bubble.left.and.bubble.right.fill",
            Views.NavigationStack(Views.Text("Sam")));
        Assert(study.TabRole == SwiftTabRole.None && !study.IsTabHidden);
        Assert(ReferenceEquals(sam.WithTabRole(SwiftTabRole.Search), sam)
            && sam.TabRole == SwiftTabRole.Search);
        Assert(ReferenceEquals(sam.WithTabHidden(), sam) && sam.IsTabHidden);
        sam.WithTabHidden(false);
        Assert(!sam.IsTabHidden);
        sam.WithTabRole(SwiftTabRole.None);
        Assert(sam.TabRole == SwiftTabRole.None);
        sam.WithTabRole(SwiftTabRole.Search);
        Throws<ArgumentOutOfRangeException>(() => sam.WithTabRole((SwiftTabRole)7));
        using var tabs = Views.TabView(0, _ => { }, study, sam);
        Assert(tabs.TabViewStyle == SwiftTabViewStyle.Automatic);
        Assert(ReferenceEquals(tabs.WithTabViewStyle(SwiftTabViewStyle.SidebarAdaptable), tabs)
            && tabs.TabViewStyle == SwiftTabViewStyle.SidebarAdaptable);
        Throws<ArgumentOutOfRangeException>(() => tabs.WithTabViewStyle((SwiftTabViewStyle)9));
        Throws<InvalidOperationException>(() => tabs.WithTabRole(SwiftTabRole.Search));
        Throws<InvalidOperationException>(() => tabs.WithTabHidden());
        Throws<InvalidOperationException>(() => study.WithTabViewStyle(SwiftTabViewStyle.Automatic));
        Throws<InvalidOperationException>(() => Views.Text("Plain").WithTabRole(SwiftTabRole.Search));
        Assert(study.AccessibilityIdentifier == "bridge.tab.study");
        using var host = SwiftUIHost.CreateView(tabs);
        Assert(host is NSView);
        sam.WithTabHidden();
        tabs.SelectedIndex = 1;
        Assert(tabs.SelectedIndex == 1 && sam.IsTabHidden);
        SwiftUIHost.DetachView(tabs, host);
    }),
    ("a count badge on a tab and on a toolbar button", () =>
    {
        var study = Views.Tab("Study", "graduationcap", Views.NavigationStack(Views.Text("Study")));
        var sam = Views.Tab("Sam", "bubble.left.and.bubble.right.fill",
            Views.NavigationStack(Views.Text("Sam"))).WithTabRole(SwiftTabRole.Search);
        Assert(study.BadgeCount == 0 && sam.BadgeCount == 0);
        Assert(ReferenceEquals(sam.WithBadge(2), sam) && sam.BadgeCount == 2);
        Assert(study.WithBadge(1).BadgeCount == 1);
        var bell = Views.Button(Views.Label("Notifications", "bell"), () => { });
        Assert(bell.BadgeCount == 0 && bell.WithBadge(3).BadgeCount == 3);
        Throws<ArgumentOutOfRangeException>(() => sam.WithBadge(-1));
        Throws<InvalidOperationException>(() => Views.Text("Plain").WithBadge(1));
        Throws<InvalidOperationException>(() => _ = Views.Text("Plain").BadgeCount);
        using var tabs = Views.TabView(0, _ => { }, study, sam);
        Throws<InvalidOperationException>(() => tabs.WithBadge(1));
        using var host = SwiftUIHost.CreateView(tabs);
        // Changes in place while shown, and 0 removes it.
        sam.WithBadge(5);
        study.WithBadge(0);
        Assert(sam.BadgeCount == 5 && study.BadgeCount == 0);
        SwiftUIHost.DetachView(tabs, host);
        using var bar = Views.Toolbar(Views.VStack(Views.Text("Page")), bell);
        using var barHost = SwiftUIHost.CreateView(bar);
        bell.WithBadge(0);
        Assert(bell.BadgeCount == 0);
        SwiftUIHost.DetachView(bar, barHost);
    }),
    ("tab bar minimize behavior, the busy overlay action and asset images", () =>
    {
        var study = Views.Tab("Study", "graduationcap", Views.NavigationStack(Views.Text("Study")));
        using var tabs = Views.TabView(0, _ => { }, study);
        Assert(tabs.TabBarMinimizeBehavior == SwiftTabBarMinimizeBehavior.Automatic);
        Assert(ReferenceEquals(tabs.WithTabBarMinimizeBehavior(SwiftTabBarMinimizeBehavior.OnScrollDown), tabs)
            && tabs.TabBarMinimizeBehavior == SwiftTabBarMinimizeBehavior.OnScrollDown);
        tabs.WithTabBarMinimizeBehavior(SwiftTabBarMinimizeBehavior.Never);
        Assert(tabs.TabBarMinimizeBehavior == SwiftTabBarMinimizeBehavior.Never);
        tabs.WithTabBarMinimizeBehavior(SwiftTabBarMinimizeBehavior.OnScrollDown);
        Throws<ArgumentOutOfRangeException>(() =>
            tabs.WithTabBarMinimizeBehavior((SwiftTabBarMinimizeBehavior)9));
        Throws<InvalidOperationException>(() =>
            study.WithTabBarMinimizeBehavior(SwiftTabBarMinimizeBehavior.OnScrollDown));
        using var host = SwiftUIHost.CreateView(tabs);
        Assert(host is NSView);
        SwiftUIHost.DetachView(tabs, host);

        var cancel = Views.Button("Cancel", () => { }).WithHidden(true);
        using var overlay = Views.StarterBlockingOverlay(Views.Text("Content"), "Checking", cancel);
        Assert(overlay.Children.Count == 2 && ReferenceEquals(overlay.Children[1], cancel));
        Throws<ArgumentException>(() =>
            Views.StarterBlockingOverlay(Views.Text("Content"), "Checking", Views.Text("Not a button")));
        overlay.IsPresented = true;
        using var overlayHost = SwiftUIHost.CreateView(overlay);
        Assert(overlayHost is NSView);
        cancel.WithHidden(false);
        SwiftUIHost.DetachView(overlay, overlayHost);

        using var logo = Views.AssetImage("LaunchLogo");
        Assert(logo.Kind == "assetImage" && logo.Text == "");
        Assert(!logo.IgnoresSafeArea && ReferenceEquals(logo.WithIgnoresSafeArea(), logo)
            && logo.IgnoresSafeArea);
        logo.WithIgnoresSafeArea(false);
        Assert(!logo.IgnoresSafeArea);
        Throws<ArgumentException>(() => Views.AssetImage(" "));
        using var logoHost = SwiftUIHost.CreateView(Views.VStack(Views.AssetImage("Missing", "Logo")));
        Assert(logoHost is NSView);
    }),
    ("navigation locks Back and updates destination title", () =>
    {
        using var stack = Views.NavigationStack(Views.Text("Root"));
        var detail = Views.List(Views.Text("Destination"))
            .WithNavigationTitle("Before").WithTabBarHidden();
        stack.Push("detail", detail);
        Assert(stack.CanNavigateBack);
        stack.CanNavigateBack = false;
        Throws<InvalidOperationException>(() => stack.Pop());
        Assert(stack.NavigationPath.SequenceEqual(["detail"]));
        detail.WithNavigationTitle("After");
        Assert(stack.NavigationPath.SequenceEqual(["detail"]));
        stack.CanNavigateBack = true;
        stack.Pop();
        Assert(stack.NavigationPath.Count == 0);
    }),
    ("container bounds", () =>
    {
        var stack = Views.VStack(Views.Text("One"));
        stack.Spacing = 12;
        Assert(stack.Spacing == 12);
        Throws<ArgumentOutOfRangeException>(() => stack.Spacing = -1);
        Throws<ArgumentOutOfRangeException>(() => stack.RemoveAt(1));
        Throws<InvalidOperationException>(() => Views.Text("Leaf").Add(Views.Text("Other")));
    }),
    ("main-thread isolation", () =>
    {
        Task.Run(() => Throws<InvalidOperationException>(() => Views.Text("Off-thread")))
            .GetAwaiter().GetResult();
    }),
    ("AppKit hosting", () =>
    {
        using var text = Views.Text("Host");
        using (var view = SwiftUIHost.CreateView(text))
        {
            Assert(view is NSView);
            SwiftUIHost.DetachView(text, view);
        }
        using (var controller = SwiftUIHost.CreateController(text))
        {
            Assert(controller is NSViewController);
            SwiftUIHost.DetachController(text, controller);
        }
    }),
    ("hosted root cannot be moved or disposed while displayed", () =>
    {
        var taps = 0;
        var button = Views.Button("Tap", () => taps++);
        using var root = Views.VStack(button);
        using var host = SwiftUIHost.CreateView(root);
        using var window = new NSWindow(new CGRect(0, 0, 400, 200),
            NSWindowStyle.Titled, NSBackingStore.Buffered, false) { ContentView = host };
        Assert(host.Window == window);
        Throws<InvalidOperationException>(() => Views.HStack(root));
        Throws<InvalidOperationException>(() => root.Dispose());
        Throws<InvalidOperationException>(() => SwiftUIHost.CreateView(root));
        Throws<InvalidOperationException>(() => SwiftUIHost.DetachView(root, host));
        button.InvokeAction();
        Assert(taps == 1);

        root.RemoveAt(0);
        Throws<InvalidOperationException>(() => button.InvokeAction());
        root.Add(button);
        button.InvokeAction();
        Assert(taps == 2);

        window.ContentView = new NSView();
        Assert(host.Window is null);
        SwiftUIHost.DetachView(root, host);
        Throws<InvalidOperationException>(() => button.InvokeAction());
        using var newParent = Views.HStack(root);
        button.InvokeAction();
        Assert(taps == 3);
    }),
    ("host identity and controller attachment", () =>
    {
        var taps = 0;
        var root = Views.Button("Tap", () => taps++);
        var otherRoot = Views.Text("Other");
        using var host = SwiftUIHost.CreateView(root);
        using var otherHost = SwiftUIHost.CreateView(otherRoot);
        Throws<InvalidOperationException>(() => SwiftUIHost.DetachView(root, otherHost));
        Throws<InvalidOperationException>(() => SwiftUIHost.CreateController(root));
        root.InvokeAction();
        Assert(taps == 1);
        SwiftUIHost.DetachView(root, host);
        SwiftUIHost.DetachView(otherRoot, otherHost);

        using var controller = SwiftUIHost.CreateController(root);
        using var window = new NSWindow(new CGRect(0, 0, 400, 200),
            NSWindowStyle.Titled, NSBackingStore.Buffered, false) { ContentView = controller.View };
        Assert(controller.View.Window == window);
        Throws<InvalidOperationException>(() => SwiftUIHost.DetachController(root, controller));
        Throws<InvalidOperationException>(() => root.Dispose());
        window.ContentView = new NSView();
        SwiftUIHost.DetachController(root, controller);
        Throws<InvalidOperationException>(() => root.InvokeAction());
        root.Dispose();
        otherRoot.Dispose();
    }),
    ("hosted children are rejected before stack or sheet attachment", () =>
    {
        using var hosted = Views.Text("Hosted");
        using var host = SwiftUIHost.CreateView(hosted);
        var freeStackChild = Views.Text("Free stack child");
        Throws<InvalidOperationException>(() => Views.VStack(freeStackChild, hosted));
        using var stack = Views.HStack(freeStackChild);
        var freeSheetContent = Views.Text("Free sheet content");
        Throws<InvalidOperationException>(() => Views.Sheet(freeSheetContent, hosted));
        using var sheetContentOwner = Views.VStack(freeSheetContent);
        SwiftUIHost.DetachView(hosted, host);
    }),
    ("shared feature screen", () =>
    {
        using var feature = new FeatureScreen();
        Assert(feature.Root.Kind == "navigation");
        Assert(Find(feature.Root, "sample.add")?.Kind == "button");
        Assert(Find(feature.Root, "sample.picker")?.Kind == "picker");
        Assert(Find(feature.Root, "sample.slider")?.AccessibilityLabel == "Practice level");
        Assert(Find(feature.Root, "sample.list-link")?.Kind == "navigationLink");
        Assert(Find(feature.Root, "sample.sheet-content")?.Text == "A native SwiftUI sheet");
        using var host = SwiftUIHost.CreateView(feature.Root);
        Assert(host is NSView);
        SwiftUIHost.DetachView(feature.Root, host);
    }),
    ("hide in place is opt-in, keeps its transition and validates its duration", () =>
    {
        using var row = Views.HStack(Views.Text("Ask")).WithAccessibilityIdentifier("bridge.hide.row");
        Assert(!row.IsHidden && row.HideTransition == SwiftHideTransition.Fade);
        Assert(ReferenceEquals(row.WithHidden(true, SwiftHideTransition.SlideDown), row));
        Assert(row.IsHidden && row.HideTransition == SwiftHideTransition.SlideDown);
        row.WithHidden(false, SwiftHideTransition.SlideDown, 0.3);
        Assert(!row.IsHidden && row.HideTransition == SwiftHideTransition.SlideDown);
        row.WithHidden(true);
        Assert(row.IsHidden && row.HideTransition == SwiftHideTransition.Fade);
        Throws<ArgumentOutOfRangeException>(() => row.WithHidden(true, durationSeconds: -1));
        Throws<ArgumentOutOfRangeException>(() => row.WithHidden(true, durationSeconds: double.NaN));
        Throws<ArgumentOutOfRangeException>(() => row.WithHidden(true, durationSeconds: 11));
        Throws<ArgumentOutOfRangeException>(() => row.WithHidden(true, (SwiftHideTransition)7));
        Assert(row.IsHidden && row.HideTransition == SwiftHideTransition.Fade);
        using var hosted = SwiftUIHost.CreateView(row);
        SwiftUIHost.DetachView(row, hosted);
    }),
    ("scroll geometry reports a scroll's ends and changes of a point or more", () =>
    {
        var reports = new List<SwiftScrollGeometry>();
        var scroll = Views.Scroll(Views.Text("Row"));
        Throws<InvalidOperationException>(() => scroll.InvokeScrollGeometryChanged(default));
        Throws<InvalidOperationException>(() => Views.VStack().OnScrollGeometryChanged(_ => { }));
        Throws<ArgumentNullException>(() => scroll.OnScrollGeometryChanged(null!));
        Assert(ReferenceEquals(scroll.OnScrollGeometryChanged(reports.Add), scroll));
        using var root = Views.VStack(scroll);
        // 900 points of content in a 780-point frame: 600 inside a 100-point top and an
        // 80-point bottom inset (SwiftUI containerSize excludes both), so the end is 200.
        scroll.InvokeScrollGeometryChanged(new(-100, 900, 600, 100, 80));
        scroll.InvokeScrollGeometryChanged(new(-99.5, 900, 600, 100, 80));
        scroll.InvokeScrollGeometryChanged(new(120, 900, 600, 100, 80));
        scroll.InvokeScrollGeometryChanged(new(200, 900, 600, 100, 80));
        Assert(reports.Count == 3);
        Assert(reports[0].IsAtTop && !reports[0].IsAtBottom && reports[0].CanScroll);
        Assert(!reports[1].IsAtTop && !reports[1].IsAtBottom);
        Assert(reports[2].MaximumOffsetY == 200 && reports[2].IsAtBottom && !reports[2].IsAtTop);
        Assert(!new SwiftScrollGeometry(198, 900, 600, 100, 80).IsAtBottom);
        Assert(new SwiftScrollGeometry(199.5, 900, 600, 100, 80).IsAtBottom);
        var fits = new SwiftScrollGeometry(-100, 300, 600, 100, 80);
        Assert(!fits.CanScroll && fits.IsAtTop && fits.IsAtBottom && fits.MaximumOffsetY == -100);
        Assert(new SwiftScrollGeometry(-140, 900, 600, 100, 80).IsAtTop);
        Assert(new SwiftScrollGeometry(240, 900, 600, 100, 80).IsAtBottom);
        // A detached scroll keeps its handler and reports again once reparented.
        root.RemoveAt(0);
        Throws<InvalidOperationException>(() => scroll.InvokeScrollGeometryChanged(new(0, 900, 600, 100, 80)));
        root.Add(scroll);
        scroll.InvokeScrollGeometryChanged(new(0, 900, 600, 100, 80));
        Assert(reports.Count == 4 && reports[3].ContentOffsetY == 0);
    }),
    ("keyboard overlap and accessibility settings report each change once", () =>
    {
        var overlaps = new List<double>();
        var settings = new List<SwiftAccessibilitySettings>();
        using var page = Views.VStack(Views.Text("Page"));
        Throws<InvalidOperationException>(() => page.InvokeKeyboardOverlapChanged(10));
        Throws<InvalidOperationException>(() =>
            page.InvokeAccessibilitySettingsChanged(SwiftAccessibilitySettings.VoiceOver));
        page.OnKeyboardOverlapChanged(overlaps.Add).OnAccessibilitySettingsChanged(settings.Add);
        page.InvokeKeyboardOverlapChanged(0);
        page.InvokeKeyboardOverlapChanged(0.5);
        page.InvokeKeyboardOverlapChanged(291);
        page.InvokeKeyboardOverlapChanged(291.4);
        page.InvokeKeyboardOverlapChanged(0);
        Assert(overlaps.SequenceEqual([0, 291, 0]));
        page.InvokeAccessibilitySettingsChanged(SwiftAccessibilitySettings.None);
        page.InvokeAccessibilitySettingsChanged(SwiftAccessibilitySettings.None);
        page.InvokeAccessibilitySettingsChanged(SwiftAccessibilitySettings.VoiceOver);
        page.InvokeAccessibilitySettingsChanged(
            SwiftAccessibilitySettings.VoiceOver | SwiftAccessibilitySettings.ReduceMotion);
        Assert(settings.SequenceEqual([SwiftAccessibilitySettings.None, SwiftAccessibilitySettings.VoiceOver,
            SwiftAccessibilitySettings.VoiceOver | SwiftAccessibilitySettings.ReduceMotion]));
        var disposed = Views.VStack().OnKeyboardOverlapChanged(_ => { });
        disposed.Dispose();
        Throws<ObjectDisposedException>(() => disposed.InvokeKeyboardOverlapChanged(10));
    }),
    // SentenceStudio issue 260. Every node used to sit in a `frame(minHeight: nil)`. Such a frame
    // takes its child's width and offers the child exactly that when placing it, and an HStack
    // placed in its own width gives its least flexible child an equal share first: beside
    // "I was correct", "Submit" got less than it measured and wrapped, with room left over.
    ("a row keeps each child's own width when it has room, with and without a flexible width", () =>
    {
        const double hostWidth = 400, gap = 8;
        SwiftView Block(string title, double side) =>
            Views.Text(title).WithPadding(0, side, 0, side).WithBackgroundColor("#3366CC");
        using var wide = Block("Submit", 48);
        using var narrow = Block("I was correct", 16);
        var apart = Painted(wide, hostWidth, 200).Width + gap + Painted(narrow, hostWidth, 200).Width;
        Assert(apart < hostWidth - 40);
        foreach (var flexible in new[] { false, true })
        {
            using var row = Views.HStack(Block("Submit", 48), Block("I was correct", 16));
            row.Spacing = gap;
            if (flexible)
                row.WithFlexibleWidth(alignment: SwiftHorizontalAlignment.Center);
            var together = Painted(row, hostWidth, 200).Width;
            if (Math.Abs(together - apart) > 1)
                throw new Exception($"The row (flexible width: {flexible}) is painted {together:0.#} points wide; its two children at their own widths, with the gap, take {apart:0.#}.");
        }
        // The frames that are now applied only when set still do what they did.
        using var tall = Block("Tall", 8).WithMinimumHeight(60);
        Assert(Math.Abs(Painted(tall, hostWidth, 200).Height - 60) <= 1);
        using var filling = Block("Wide", 8).WithFlexibleWidth();
        Assert(Math.Abs(Painted(filling, hostWidth, 200).Width - hostWidth) <= 1);
        using var capped = Block("Capped", 8).WithFlexibleWidth(120, SwiftHorizontalAlignment.Center);
        Assert(Math.Abs(Painted(capped, hostWidth, 200).Width - 120) <= 1);
    }),
    // SentenceStudio issue 334. A minimum height used to be SwiftUI's `frame(minHeight:)`, which
    // sets nothing in width and so places its child in the child's own measured width: a row
    // with a minimum height was squeezed as every row was before 0.1.0-preview.67. It is now a
    // layout that places the child in the width it was itself offered.
    ("a row of two buttons is painted as wide with a minimum height as without", () =>
    {
        const double hostWidth = 400, gap = 8;
        SwiftView Button(string title, double side) =>
            Views.Button(Views.Text(title).WithPadding(0, side, 0, side), () => { })
                .WithButtonStyle(SwiftButtonStyle.Plain).WithBackgroundColor("#3366CC");
        SwiftView Row(double minimumHeight, bool flexible)
        {
            var row = Views.HStack(Button("Submit", 48), Button("I was correct", 16));
            row.Spacing = gap;
            if (minimumHeight > 0)
                row.WithMinimumHeight(minimumHeight);
            if (flexible)
                row.WithFlexibleWidth(alignment: SwiftHorizontalAlignment.Center);
            return row;
        }
        using var wide = Button("Submit", 48);
        using var narrow = Button("I was correct", 16);
        var apart = Painted(wide, hostWidth, 200).Width + gap + Painted(narrow, hostWidth, 200).Width;
        Assert(apart < hostWidth - 40);
        foreach (var flexible in new[] { false, true })
        {
            using var free = Row(0, flexible);
            using var raised = Row(60, flexible);
            var (without, with) = (Painted(free, hostWidth, 200).Width, Painted(raised, hostWidth, 200).Width);
            if (Math.Abs(without - apart) > 1 || Math.Abs(with - without) > 1)
                throw new Exception($"The two buttons (flexible width: {flexible}) are painted {with:0.#} points wide with a minimum height on their row and {without:0.#} without; each at its own width, with the gap, they take {apart:0.#}.");
        }
        // In height it is what the frame was: a painted child is raised to the minimum, an
        // empty stack with a minimum height (a spacer, a bar of a chart) is that high, and a
        // minimum lower than the child changes nothing.
        using var bar = Views.VStack().WithMinimumHeight(60).WithFlexibleWidth().WithBackgroundColor("#3366CC");
        var painted = Painted(bar, hostWidth, 200);
        Assert(Math.Abs(painted.Height - 60) <= 1 && Math.Abs(painted.Width - hostWidth) <= 1);
        using var low = Button("Submit", 48).WithMinimumHeight(4);
        Assert(Math.Abs(Painted(low, hostWidth, 200).Height - Painted(wide, hostWidth, 200).Height) <= 1);
        using var tall = Button("Submit", 48).WithMinimumHeight(60);
        Assert(Math.Abs(Painted(tall, hostWidth, 200).Height - 60) <= 1);
        Assert(Math.Abs(Painted(tall, hostWidth, 200).Width - Painted(wide, hostWidth, 200).Width) <= 1);
    }),
    // SentenceStudio issue 389. Filling the height without the width used to be SwiftUI's
    // `frame(maxHeight: .infinity)`, which sets nothing in width and so squeezed a row as the
    // minimum height's frame did. It is now a layout that places the child in the width it was
    // itself offered.
    ("a row of two buttons is painted as wide filling the height as without", () =>
    {
        const double hostWidth = 400, hostHeight = 200, gap = 8;
        SwiftView Button(string title, double side) =>
            Views.Button(Views.Text(title).WithPadding(0, side, 0, side), () => { })
                .WithButtonStyle(SwiftButtonStyle.Plain).WithBackgroundColor("#3366CC");
        SwiftView Row(bool fillsHeight)
        {
            var row = Views.HStack(Button("Submit", 48), Button("I was correct", 16));
            row.Spacing = gap;
            if (fillsHeight)
                row.WithFlexibleHeight();
            return row;
        }
        using var wide = Button("Submit", 48);
        using var narrow = Button("I was correct", 16);
        var apart = Painted(wide, hostWidth, hostHeight).Width + gap + Painted(narrow, hostWidth, hostHeight).Width;
        Assert(apart < hostWidth - 40);
        using var free = Row(false);
        using var filling = Row(true);
        var (without, with) = (Painted(free, hostWidth, hostHeight), Painted(filling, hostWidth, hostHeight));
        if (Math.Abs(without.Width - apart) > 1 || Math.Abs(with.Width - without.Width) > 1)
            throw new Exception($"The two buttons are painted {with.Width:0.#} points wide in a row that fills the height and {without.Width:0.#} in one that does not; each at its own width, with the gap, they take {apart:0.#}.");
        // The buttons themselves do not fill the height: they keep their own.
        Assert(Math.Abs(with.Height - without.Height) <= 1);
        // In height it is what the frame was: a painted view that fills the height is as high
        // as its host and as wide as it was.
        using var tall = Button("Submit", 48).WithFlexibleHeight();
        var painted = Painted(tall, hostWidth, hostHeight);
        Assert(Math.Abs(painted.Height - hostHeight) <= 1);
        Assert(Math.Abs(painted.Width - Painted(wide, hostWidth, hostHeight).Width) <= 1);
    }),
    ("explicit host teardown", () =>
    {
        var taps = 0;
        var button = Views.Button("Tap", () => taps++);
        var root = Views.VStack(button);
        Throws<InvalidOperationException>(() => button.Dispose());
        button.InvokeAction();
        Assert(taps == 1);
        root.Dispose();
        Throws<ObjectDisposedException>(() => button.InvokeAction());
        Throws<ObjectDisposedException>(() => root.Text = "Disposed");
        root.Dispose();
    })
};

var failed = 0;
foreach (var (name, test) in cases)
{
    try
    {
        test();
        Console.WriteLine($"PASS {name}");
    }
    catch (Exception error)
    {
        failed++;
        Console.Error.WriteLine($"FAIL {name}: {error}");
    }
}
Console.WriteLine($"Managed tests: {cases.Length - failed}/{cases.Length} passed");
return failed == 0 ? 0 : 1;

// The bounding box, in points, of what a view paints in a host of the given size.
static (double Width, double Height) Painted(SwiftView root, double width, double height)
{
    var host = SwiftUIHost.CreateView(root);
    try
    {
        host.Frame = new CGRect(0, 0, width, height);
        host.LayoutSubtreeIfNeeded();
        var bitmap = host.BitmapImageRepForCachingDisplayInRect(host.Bounds)
            ?? throw new Exception("The host has no bitmap to draw in.");
        host.CacheDisplay(host.Bounds, bitmap);
        if (!bitmap.HasAlpha || bitmap.IsPlanar || bitmap.BitsPerSample != 8)
            throw new Exception("The host's bitmap is not 8-bit meshed pixels with alpha.");
        var scale = bitmap.PixelsWide / width;
        var samples = (int)bitmap.BitsPerPixel / 8;
        var alpha = bitmap.BitmapFormat.HasFlag(NSBitmapFormat.AlphaFirst)
            ? 0 : (int)bitmap.SamplesPerPixel - 1;
        int left = int.MaxValue, right = -1, top = int.MaxValue, bottom = -1;
        for (var y = 0; y < bitmap.PixelsHigh; y++)
            for (var x = 0; x < bitmap.PixelsWide; x++)
                if (System.Runtime.InteropServices.Marshal.ReadByte(bitmap.BitmapData,
                        y * (int)bitmap.BytesPerRow + x * samples + alpha) != 0)
                {
                    left = Math.Min(left, x); right = Math.Max(right, x);
                    top = Math.Min(top, y); bottom = Math.Max(bottom, y);
                }
        if (right < 0)
            throw new Exception("The host painted nothing.");
        return ((right - left + 1) / scale, (bottom - top + 1) / scale);
    }
    finally
    {
        SwiftUIHost.DetachView(root, host);
    }
}

static SwiftView? Find(SwiftView view, string identifier)
{
    if (view.AccessibilityIdentifier == identifier)
        return view;
    foreach (var child in view.Children)
    {
        var match = Find(child, identifier);
        if (match is not null)
            return match;
    }
    return null;
}

static void Assert(bool condition)
{
    if (!condition)
        throw new Exception("Assertion failed.");
}

static void Throws<T>(Action action) where T : Exception
{
    try
    {
        action();
    }
    catch (T)
    {
        return;
    }
    throw new Exception($"Expected {typeof(T).Name}.");
}

[MethodImpl(MethodImplOptions.NoInlining)]
static WeakReference CreateDetachedCallbackCycle()
{
    var owner = new CallbackOwner();
    var button = Views.Button("Tap", owner.Tap);
    owner.Child = button;
    var root = Views.VStack(Views.HStack(button));
    root.RemoveAt(0);
    return new WeakReference(owner);
}

file sealed class CallbackOwner
{
    public SwiftView? Child { get; set; }
    public void Tap() { }
}
