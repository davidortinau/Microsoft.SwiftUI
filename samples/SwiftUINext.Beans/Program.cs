using BaristaNotes.Core.Services.DTOs;
using BaristaNotes.Core.Services.Workflows;
using CoreFoundation;
using Microsoft.SwiftUI.Next;
using Microsoft.SwiftUI.Next.Native;
using System.Runtime.CompilerServices;

namespace SwiftUINext.Beans;

public static class Program
{
    public static void Main()
    {
        Console.WriteLine($"SwiftUI Next: RuntimeFeature.IsDynamicCodeSupported={RuntimeFeature.IsDynamicCodeSupported}");
        var screen = new BeansScreen(new BeanStore());
        screen.Load();
        NextApplication.Run(screen.Root);
        GC.KeepAlive(screen);
    }
}

internal sealed class BeansScreen
{
    private readonly BeanStore _store;
    private readonly NXTList _list;
    private readonly NXTNavigation _navigation;
    private bool _addingSamples;
    private bool _savingBean;
    private int _detailVersion;
    private ShopMapScreen? _shopMap;

    public BeansScreen(BeanStore store)
    {
        _store = store;
        _list = NextUI.List("beans.list", NextUI.Text("beans.loading", "Loading beans..."));
        _navigation = NextUI.Navigation("beans.navigation", "Beans", _list);
    }

    public NXTNode Root => _navigation;

    public void Load() => Begin(_store.LoadAsync, ShowBeans, ShowListError);

    private void ShowBeans(IReadOnlyList<BeanDto> beans)
    {
        var mapButton = NextUI.Button("beans.shops", NextUI.Text("beans.shops.label", "Shop map"));
        mapButton.SetAction(() =>
        {
            ++_detailVersion;
            _shopMap = new ShopMapScreen();
            _navigation.Destination = _shopMap.Root;
        });
        if (beans.Count == 0)
        {
            var sampleButton = NextUI.Button("beans.add-samples",
                NextUI.Text("beans.add-samples.label", "Add sample beans"));
            sampleButton.SetAction(AddSamples);
            ReplaceRows(
                NextUI.VStack("beans.empty",
                    NextUI.Caption("beans.empty.title", "NO BEANS"),
                    NextUI.Text("beans.empty.message", "Add your favorite coffee beans")),
                sampleButton, mapButton);
            return;
        }

        var rows = new List<NXTNode> { mapButton };
        foreach (var bean in beans)
        {
            var subtitle = !string.IsNullOrWhiteSpace(bean.Roaster) ? bean.Roaster.ToUpperInvariant()
                : !string.IsNullOrWhiteSpace(bean.Origin) ? bean.Origin.ToUpperInvariant() : "BEAN";
            var label = NextUI.HStack($"bean.{bean.Id}.label",
                NextUI.VStack($"bean.{bean.Id}.text",
                    NextUI.Text($"bean.{bean.Id}.name", bean.Name),
                    NextUI.Caption($"bean.{bean.Id}.subtitle", subtitle)),
                NextUI.Spacer($"bean.{bean.Id}.spacer"),
                NextUI.Symbol($"bean.{bean.Id}.chevron", "chevron.right"));
            var row = NextUI.Button($"beans.item.{bean.Id}", label);
            var beanId = bean.Id;
            row.SetAction(() => OpenBean(beanId));
            rows.Add(row);
        }
        ReplaceRows(rows.ToArray());
    }

    private void AddSamples()
    {
        if (_addingSamples)
            return;
        _addingSamples = true;
        ReplaceRows(NextUI.Text("beans.adding", "Adding sample beans..."));
        Begin(_store.AddSamplesAsync, beans =>
        {
            _addingSamples = false;
            ShowBeans(beans);
        }, error =>
        {
            _addingSamples = false;
            ShowListError(error);
        });
    }

    private void OpenBean(int id)
    {
        var version = ++_detailVersion;
        _navigation.Destination = NextUI.Page("bean.detail", "Bean",
            NextUI.Text("bean.loading", "Loading bean..."));
        Begin(() => _store.GetBeanAsync(id), bean =>
        {
            if (version != _detailVersion || _navigation.Destination is null)
                return;
            _navigation.Destination = bean is null
                ? NextUI.Page("bean.detail", "Bean", NextUI.Text("bean.error", "Bean not found"))
                : BuildDetail(bean, version);
        }, error =>
        {
            if (version != _detailVersion || _navigation.Destination is null)
                return;
            _navigation.Destination = NextUI.Page("bean.detail", "Bean",
                NextUI.Text("bean.error", $"Failed to load bean: {error.Message}"));
        });
    }

    private NXTPage BuildDetail(BeanDto bean, int version)
    {
        var name = NextUI.TextField("bean.name.input", "Bean name", bean.Name);
        var roaster = NextUI.TextField("bean.roaster.input", "Roaster", bean.Roaster ?? "");
        var origin = NextUI.TextField("bean.origin.input", "Origin", bean.Origin ?? "");
        var url = NextUI.TextField("bean.url.input", "Roaster URL", bean.RoasterUrl ?? "");
        var notes = NextUI.TextField("bean.notes.input", "Notes", bean.Notes ?? "");
        var status = NextUI.Text("bean.save.status", "");
        var save = NextUI.Button("bean.save", NextUI.Text("bean.save.label", "Save"));
        save.SetAction(() =>
        {
            if (_savingBean)
                return;
            var draft = new BeanDraft
            {
                BeanId = bean.Id,
                Name = name.Value,
                Roaster = roaster.Value,
                Origin = origin.Value,
                RoasterUrl = url.Value,
                Notes = notes.Value
            };
            if (draft.ValidationError is { } error)
            {
                status.Value = error;
                return;
            }
            _savingBean = true;
            status.Value = "Saving...";
            Begin(() => _store.UpdateAsync(draft), _ =>
            {
                _savingBean = false;
                if (version == _detailVersion && _navigation.Destination is not null)
                    _navigation.Destination = null;
                Load();
            }, error =>
            {
                _savingBean = false;
                if (version == _detailVersion && _navigation.Destination is not null)
                    status.Value = $"Could not save bean: {error.Message}";
                else
                    ShowListError(error);
            });
        });
        return NextUI.Page("bean.detail", "Edit Bean",
            Field("name", "NAME", name),
            Field("roaster", "ROASTER", roaster),
            Field("origin", "ORIGIN", origin),
            Field("url", "ROASTER URL", url),
            Field("notes", "NOTES", notes),
            status,
            save);
    }

    private static NXTVStack Field(string key, string label, NXTTextField input) =>
        NextUI.VStack($"bean.{key}.field",
            NextUI.Caption($"bean.{key}.label", label),
            input);

    private void ShowListError(Exception error)
    {
        var retry = NextUI.Button("beans.retry", NextUI.Text("beans.retry.label", "Retry"));
        retry.SetAction(Load);
        ReplaceRows(
            NextUI.VStack("beans.error",
                NextUI.Caption("beans.error.title", "ERROR"),
                NextUI.Text("beans.error.message", error.Message)),
            retry);
    }

    private void ReplaceRows(params NXTNode[] rows)
    {
        if (!_list.ClearChildren())
            throw new InvalidOperationException("Could not clear the beans list.");
        foreach (var row in rows)
            if (!_list.AddChild(row))
                throw new InvalidOperationException($"Could not add {row.Key} to the beans list.");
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
}
