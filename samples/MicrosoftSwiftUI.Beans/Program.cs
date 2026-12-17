using BaristaNotes.Core.Services.DTOs;
using BaristaNotes.Core.Services.Workflows;
using CoreFoundation;
using Microsoft.SwiftUI;
using Microsoft.SwiftUI.Elements;
using System.Runtime.CompilerServices;

namespace MicrosoftSwiftUI.Beans;

public static class Program
{
    public static void Main()
    {
        Console.WriteLine($"Microsoft.SwiftUI: RuntimeFeature.IsDynamicCodeSupported={RuntimeFeature.IsDynamicCodeSupported}");
        SwiftUIApplication.Run(() =>
        {
            var screen = new BeansScreen(new BeanStore());
            // Mount first: Load can call SetState, which needs a mounted component.
            _ = screen.Root;
            screen.Load();
            return screen;
        });
    }
}

// State is in C# fields. Body() describes the list and the detail page; the reconciler keeps the
// native node of each keyed row and updates only changed properties.
// Do not rely on field initializers for state: Hot Reload does not run them on a live instance.
internal sealed class BeansScreen : Component
{
    private readonly BeanStore _store;
    private IReadOnlyList<BeanDto>? _beans;
    private string? _listError;
    private bool _addingSamples;
    private bool _descending;
    private int _detailVersion;
    private BeanDetail? _detail;
    private ShopMapScreen? _shopMap;

    public BeansScreen(BeanStore store) => _store = store;

    public void Load() => Begin(_store.LoadAsync,
        beans => SetState(() => { _beans = beans; _listError = null; }),
        error => SetState(() => _listError = error.Message));

    protected override Element Body() => new NavigationStack("beans.navigation")
    {
        Children = [new List("beans.list") { Children = ListRows() }.ListStyle(ListStyle.Plain).NavigationTitle("Beans")],
        Path = _shopMap is { } map ? [new ComponentHost("shops.host", map)] : _detail is { } detail ? [DetailPage(detail)] : [],
        PathChanged = count => { if (count == 0) CloseDestination(); },
    };

    private Element[] ListRows()
    {
        if (_listError is { } message)
            return
            [
                new VStack("beans.error")
                {
                    Alignment = HorizontalAlignment.Leading,
                    Spacing = 4,
                    Children = [new Text("beans.error.title") { Value = "ERROR" }.Font(Font.Caption).ForegroundStyle(ShapeStyle.Secondary), new Text("beans.error.message") { Value = message }],
                },
                Button("beans.retry", "Retry", () => { _listError = null; _beans = null; Load(); }),
            ];
        if (_beans is null)
            return [new Text("beans.loading") { Value = "Loading beans..." }];
        if (_addingSamples)
            return [new Text("beans.adding") { Value = "Adding sample beans..." }];

        var mapButton = Button("beans.shops", "Shop map", OpenMap);
        if (_beans.Count == 0)
            return
            [
                new VStack("beans.empty")
                {
                    Alignment = HorizontalAlignment.Leading,
                    Spacing = 4,
                    Children = [new Text("beans.empty.title") { Value = "NO BEANS" }.Font(Font.Caption).ForegroundStyle(ShapeStyle.Secondary), new Text("beans.empty.message") { Value = "Add your favorite coffee beans" }],
                },
                Button("beans.add-samples", "Add sample beans", AddSamples),
                Button("beans.add", "Add bean", OpenNew),
                mapButton,
            ];

        var ordered = _descending
            ? _beans.OrderByDescending(bean => bean.Name, StringComparer.OrdinalIgnoreCase)
            : _beans.OrderBy(bean => bean.Name, StringComparer.OrdinalIgnoreCase);
        var rows = new List<Element>
        {
            mapButton,
            Button("beans.add", "Add bean", OpenNew),
            Button("beans.sort", _descending ? "Sort: Z to A" : "Sort: A to Z", () => _descending = !_descending),
        };
        rows.AddRange(ordered.Select(BeanRow));
        return rows.ToArray();
    }

    private Element BeanRow(BeanDto bean)
    {
        var subtitle = !string.IsNullOrWhiteSpace(bean.Roaster) ? bean.Roaster.ToUpperInvariant()
            : !string.IsNullOrWhiteSpace(bean.Origin) ? bean.Origin.ToUpperInvariant() : "BEAN";
        var id = bean.Id;
        return new Button($"beans.item.{id}")
        {
            // The SwiftUI default (automatic) style: the whole List row takes the tap. A .plain button
            // takes taps only on its drawn label, not over the Spacer (plain SwiftUI probe: 0).
            Action = () => OpenBean(id),
            Children =
            [
                new HStack($"bean.{id}.label")
                {
                    Children =
                    [
                        new VStack($"bean.{id}.text")
                        {
                            Alignment = HorizontalAlignment.Leading,
                            Spacing = 4,
                            Children = [new Text($"bean.{id}.name") { Value = bean.Name }, new Text($"bean.{id}.subtitle") { Value = subtitle }.Font(Font.Caption).ForegroundStyle(ShapeStyle.Secondary)],
                        },
                        new Spacer($"bean.{id}.spacer"),
                        new Symbol($"bean.{id}.chevron") { Name = "chevron.right" },
                    ],
                },
            ],
        };
    }

    private Element DetailPage(BeanDetail detail)
    {
        var key = $"bean.detail.{detail.Key}";
        if (detail.Message is { } message && detail.Draft is null)
            return new List(key) { Children = [new Text("bean.error") { Value = message }] }.NavigationTitle("Bean");
        if (detail.Draft is not { } draft)
            return new List(key) { Children = [new Text("bean.loading") { Value = "Loading bean..." }] }.NavigationTitle("Bean");

        var children = new List<Element>
        {
            Field("name", "NAME", "Bean name", draft.Name, value => draft.Name = value),
            Field("roaster", "ROASTER", "Roaster", draft.Roaster, value => draft.Roaster = value),
            Field("origin", "ORIGIN", "Origin", draft.Origin, value => draft.Origin = value),
            Field("url", "ROASTER URL", "Roaster URL", draft.RoasterUrl, value => draft.RoasterUrl = value),
            Field("notes", "NOTES", "Notes", draft.Notes, value => draft.Notes = value),
            new Text("bean.save.status") { Value = detail.Message ?? "" },
            Button("bean.save", "Save", () => Save(detail)),
        };
        if (draft.IsEditing)
            children.Add(Button("bean.delete", "Delete bean", () => Delete(detail)));
        return new List(key) { Children = children.ToArray() }.NavigationTitle(draft.IsEditing ? "Edit Bean" : "New Bean");
    }

    private static VStack Field(string key, string label, string placeholder, string value, Action<string> changed) =>
        new($"bean.{key}.field")
        {
            Children =
            [
                new Text($"bean.{key}.label") { Value = label }.Font(Font.Caption).ForegroundStyle(ShapeStyle.Secondary),
                new TextField($"bean.{key}.input") { Placeholder = placeholder, Value = value, Changed = changed },
            ],
        };

    private static Button Button(string key, string label, Action action) =>
        new(key) { Action = action, Children = [new Text(key + ".label") { Value = label }] };

    private void OpenMap()
    {
        ++_detailVersion;
        _detail = null;
        _shopMap = new ShopMapScreen();
    }

    private void OpenNew()
    {
        ++_detailVersion;
        _shopMap = null;
        _detail = new BeanDetail { Key = "new", Draft = new BeanDraft() };
    }

    private void OpenBean(int id)
    {
        var version = ++_detailVersion;
        _shopMap = null;
        _detail = new BeanDetail { Key = id.ToString() };
        Begin(() => _store.GetBeanAsync(id), bean =>
        {
            if (version != _detailVersion || _detail is null)
                return;
            SetState(() =>
            {
                if (bean is null)
                {
                    _detail.Message = "Bean not found";
                    return;
                }
                var draft = new BeanDraft();
                draft.ApplyLoadedData(bean);
                _detail.Draft = draft;
            });
        }, error =>
        {
            if (version == _detailVersion && _detail is not null)
                SetState(() => _detail.Message = $"Failed to load bean: {error.Message}");
        });
    }

    private void Save(BeanDetail detail)
    {
        if (detail.Busy || detail.Draft is not { } draft)
            return;
        if (draft.ValidationError is { } invalid)
        {
            detail.Message = invalid;
            return;
        }
        detail.Busy = true;
        detail.Message = "Saving...";
        var version = _detailVersion;
        // The text fields can still change the draft on the main thread; save a copy.
        var copy = new BeanDraft
        {
            BeanId = draft.BeanId, Name = draft.Name, Roaster = draft.Roaster,
            Origin = draft.Origin, Notes = draft.Notes, RoasterUrl = draft.RoasterUrl,
        };
        Begin(() => copy.IsEditing ? _store.UpdateAsync(copy) : _store.CreateAsync(copy),
            saved => Finish(detail, version, $"saved id={saved.Id}"),
            error => Fail(detail, version, $"Could not save bean: {error.Message}"));
    }

    private void Delete(BeanDetail detail)
    {
        if (detail.Busy || detail.Draft?.BeanId is not { } id)
            return;
        detail.Busy = true;
        detail.Message = "Deleting...";
        var version = _detailVersion;
        Begin(() => _store.DeleteAsync(id),
            _ => Finish(detail, version, $"deleted id={id}"),
            error => Fail(detail, version, $"Could not delete bean: {error.Message}"));
    }

    private void Finish(BeanDetail detail, int version, string result)
    {
        Console.WriteLine($"BEAN_WRITE {result}");
        // Reload the list before the pop so the saved row is already in place when the list appears.
        Begin(_store.LoadAsync,
            beans =>
            {
                SetState(() => { _beans = beans; _listError = null; });
                Close(detail, version);
            },
            error =>
            {
                SetState(() => _listError = error.Message);
                Close(detail, version);
            });
    }

    private void Close(BeanDetail detail, int version) => SetState(() =>
    {
        detail.Busy = false;
        if (version == _detailVersion && ReferenceEquals(_detail, detail))
            _detail = null;
    });

    private void Fail(BeanDetail detail, int version, string message) => SetState(() =>
    {
        detail.Busy = false;
        if (version == _detailVersion && ReferenceEquals(_detail, detail))
            detail.Message = message;
        else
            _listError = message;
    });

    private void CloseDestination()
    {
        ++_detailVersion;
        _detail = null;
        _shopMap = null;
    }

    private void AddSamples()
    {
        if (_addingSamples)
            return;
        _addingSamples = true;
        Begin(_store.AddSamplesAsync,
            beans => SetState(() => { _addingSamples = false; _beans = beans; }),
            error => SetState(() => { _addingSamples = false; _listError = error.Message; }));
    }

    private static void Begin<T>(Func<Task<T>> work, Action<T> success, Action<Exception> failure)
    {
        _ = ExecuteAsync();
        async Task ExecuteAsync()
        {
            try
            {
                var result = await Task.Run(work).ConfigureAwait(false);
                DispatchQueue.MainQueue.DispatchAsync(() =>
                {
                    try
                    {
                        success(result);
                    }
                    catch (Exception error)
                    {
                        Console.Error.WriteLine(error);
                        failure(error);
                    }
                });
            }
            catch (Exception error)
            {
                Console.Error.WriteLine(error);
                DispatchQueue.MainQueue.DispatchAsync(() => failure(error));
            }
        }
    }

    private sealed class BeanDetail
    {
        public required string Key { get; init; }
        public BeanDraft? Draft { get; set; }
        public string? Message { get; set; }
        public bool Busy { get; set; }
    }
}
