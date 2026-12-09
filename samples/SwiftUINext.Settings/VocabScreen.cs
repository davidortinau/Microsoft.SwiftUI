using Microsoft.SwiftUI.Next;
using Microsoft.SwiftUI.Next.Elements;

namespace SwiftUINext.Settings;

// SentenceStudio slice 6 (Vocabulary and Minimal Pairs): swipe actions, Searchable with tokens, a
// navigation subtitle, TextEditor, accessibility label/selected/hidden/announcement, a ko-KR speech
// language, a sideways badge row, a tile row that stacks when narrow, and a toast.
// Launch with -NextScreen vocab. Do not rely on field initializers: Hot Reload does not run them.
internal sealed class VocabScreen : Component
{
    private static readonly (string Id, string Word, string Meaning, bool Known)[] Words =
    [
        ("w1", "사과", "apple", true),
        ("w2", "바다", "sea", false),
        ("w3", "학교", "school", true),
        ("w4", "친구", "friend", false),
    ];

    private string _search;
    private string[] _tokens;
    private string[] _deleted;
    private string _last;
    private string _story;
    private string _selectedTile;
    private bool _toast;
    private string _toastMessage;
    private double _announce;
    private bool _wide;

    public VocabScreen()
    {
        _search = "";
        _tokens = [];
        _deleted = [];
        _last = "none";
        _story = "";
        _selectedTile = "";
        _toastMessage = "";
    }

    private void Log(string value)
    {
        _last = value;
        Console.WriteLine($"NEXT_VOCAB {value}");
    }

    private void Swiped((string Id, string Word, string Meaning, bool Known) w, string id)
    {
        if (id == "delete")
            _deleted = [.. _deleted, w.Id];
        Log($"swipe:{w.Id}:{id}");
        _toastMessage = id == "delete" ? $"Deleted {w.Meaning}" : $"Studying {w.Meaning}";
        _toast = true;
    }

    private static SearchToken Token(string id) =>
        new() { Identifier = id, Title = id == "known" ? "Known" : "Learning", Symbol = id == "known" ? "checkmark.seal" : "book" };

    protected override Element Body() => new SampleToast("native.vocab.toast")
    {
        Message = _toastMessage,
        Symbol = "checkmark.circle.fill",
        IsPresented = _toast,
        Duration = 3,
        Dismissed = reason => SetState(() => { _toast = false; Log("toast-dismissed:" + reason); }),
        Children =
        [
            new NavigationStack("native.vocab.stack") { Children = [ListPage()] },
        ],
    };

    private Element ListPage()
    {
        var visible = Words.Where(w => !_deleted.Contains(w.Id))
            .Where(w => _search.Length == 0 || w.Word.Contains(_search) || w.Meaning.Contains(_search, StringComparison.OrdinalIgnoreCase))
            .Where(w => _tokens.Length == 0 || _tokens.Any(t => (t == "known") == w.Known))
            .ToArray();
        return new List("native.vocab.page")
        {
            NavigationSubtitle = $"{visible.Length} word(s)",
            SearchEnabled = true,
            SearchText = _search,
            SearchPrompt = "Search words",
            SearchTokens = [.. _tokens.Select(Token)],
            SearchSuggestedTokens = [.. new[] { "known", "learning" }.Where(t => !_tokens.Contains(t)).Select(Token)],
            SearchChanged = v => { _search = v; Log("search:" + v); },
            SearchTokensChanged = ids => { _tokens = ids.Length == 0 ? [] : ids.Split(';'); Log("tokens:" + ids); },
            Children =
            [
                new Text("native.vocab.status") { Value = $"last={_last} count={visible.Length}" }.Font(Font.Caption).ForegroundStyle(ShapeStyle.Secondary),
                .. visible.Select(w => (Element)new HStack("native.vocab.row." + w.Id)
                {
                    AccessibilityText = $"{w.Word}, {w.Meaning}, {(w.Known ? "known" : "learning")}",
                    SpeechLanguage = "ko-KR",
                    Children =
                    [
                        new Text("native.vocab.word." + w.Id) { Value = w.Word },
                        new Spacer("native.vocab.spacer." + w.Id),
                        new Text("native.vocab.meaning." + w.Id) { Value = w.Meaning }.Font(Font.Caption).ForegroundStyle(ShapeStyle.Secondary),
                    ],
                }
                .SwipeActions(HorizontalEdge.Leading, true,
                    new Button("native.vocab.row." + w.Id + ".swipe.study")
                    {
                        Title = "Study",
                        SystemImage = "graduationcap",
                        Action = () => Swiped(w, "study"),
                    }.Tint(Color.FromHex("#2F9E44")))
                .SwipeActions(
                    new Button("native.vocab.row." + w.Id + ".swipe.delete")
                    {
                        Title = "Delete",
                        SystemImage = "trash",
                        Role = "destructive",
                        Action = () => Swiped(w, "delete"),
                    })),
                new Text("native.vocab.badges.title") { Value = "Badges" },
                new HScroll("native.vocab.badges")
                {
                    Spacing = 6,
                    Children =
                    [
                        .. new[] { "Core", "Textbook", "Formal", "Level 3", "Flagged", "Unknown 12", "Learning 8", "Known 30" }
                            .Select((b, i) => (Element)new VStack("native.vocab.badge." + i)
                            {
                                Alignment = HorizontalAlignment.Leading,
                                Spacing = 0,
                                Children = [new Text("native.vocab.badge.text." + i) { Value = b }.Font(Font.Caption).ForegroundStyle(ShapeStyle.Secondary)],
                            }
                            .Padding(new EdgeInsets(4, 10, 4, 10))
                            .Background(Shape.RoundedRectangle(10).Fill(Color.Dynamic(Color.FromHex("#E7F5FF"), Color.FromHex("#1C3A5A"))))
                            .AccessibilityElement(children: AccessibilityChildBehavior.Contain)
                            .AccessibilityIdentifier("native.vocab.badge." + i)),
                    ],
                },
                new Toggle("native.vocab.wide") { Title = "Long tile text", IsOn = _wide, Changed = v => _wide = v },
                new SampleFitStack("native.vocab.tiles")
                {
                    Spacing = 12,
                    Children = [Tile("a", _wide ? "달 (moon, the bright one in the night sky)" : "달"), Tile("b", _wide ? "딸 (daughter, the child in the family photo)" : "딸")],
                },
                new TextEditor("native.vocab.story")
                {
                    Placeholder = "Mnemonic story",
                    Value = _story,
                    MinHeight = 100,
                    Changed = v => _story = v,
                },
                new Text("native.vocab.story.state") { Value = $"story chars={_story.Length} lines={_story.Split('\n').Length}" }.Font(Font.Caption).ForegroundStyle(ShapeStyle.Secondary),
                new Button("native.vocab.announce")
                {
                    Title = "Announce",
                    Announcement = "Three words due today",
                    AnnouncementRequest = _announce,
                    Action = () => { _announce++; Log("announce:" + _announce); },
                },
            ],
        }.NavigationTitle("Vocabulary");
    }

    private Element Tile(string id, string term) => new Button("native.vocab.tile." + id)
    {
        AccessibilityText = term + (_selectedTile == id ? ", selected" : ""),
        AccessibilitySelected = _selectedTile == id,
        SpeechLanguage = "ko-KR",
        Action = () => { _selectedTile = id; Log("tile:" + id); },
        Children =
        [
            new HStack("native.vocab.tile.row." + id)
            {
                Children =
                [
                    new Text("native.vocab.tile.term." + id) { Value = term },
                    new Symbol("native.vocab.tile.check." + id) { Name = "checkmark.circle.fill", AccessibilityHidden = true },
                ],
            },
        ],
    }.ButtonStyle(PrimitiveButtonStyle.Bordered);
}
