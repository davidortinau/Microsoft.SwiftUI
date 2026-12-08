using Microsoft.SwiftUI.Next;
using Microsoft.SwiftUI.Next.Elements;

namespace SwiftUINext.ApiCompileTests;

// G4: one representative SwiftUI-style screen: NavigationStack > List > Sections with ForEach-style
// rows, a Form-style toggle and picker, a toolbar, a sheet, and modifiers on containers and leaves.
// The Swift form of this screen:
//   NavigationStack { List { Section("Beans") { ForEach(beans) { Text($0).font(.headline) } }
//     Section("Options") { Toggle("Decaf", isOn: $decaf); Picker(...) } }
//     .listStyle(.insetGrouped).navigationTitle("Beans").toolbar { ... }.sheet(...) }
internal sealed class RepresentativeScreen : Component
{
    private readonly List<(string Id, string Name)> _beans = [("b1", "Kenya"), ("b2", "Ethiopia")];
    private bool _decaf;
    private string _roast = "light";
    private bool _showSheet;

    protected override Element Body() => new NavigationStack("rep.stack")
    {
        Children =
        [
            new List("rep.list")
            {
                Children =
                [
                    new Section("rep.beans")
                    {
                        Title = "Beans",
                        Children = [.. _beans.Select(bean =>
                            (Element)new Text($"rep.bean.{bean.Id}") { Value = bean.Name }
                                .Font(Font.Headline)
                                .OnTapGesture(() => _showSheet = true)
                                .SwipeActions(new Button($"rep.delete.{bean.Id}") { Title = "Delete", Role = "destructive", Action = () => _beans.RemoveAll(b => b.Id == bean.Id) }))],
                    },
                    new Section("rep.options")
                    {
                        Title = "Options",
                        Children =
                        [
                            new Toggle("rep.decaf") { Title = "Decaf", IsOn = _decaf, Changed = value => _decaf = value },
                            new Picker("rep.roast")
                            {
                                Title = "Roast",
                                Selection = _roast,
                                Options = [new PickerOption { Value = "light", Title = "Light" }, new PickerOption { Value = "dark", Title = "Dark" }],
                                Changed = value => _roast = value,
                            },
                        ],
                    },
                    new Toolbar("rep.toolbar")
                    {
                        Children = [new ToolbarItem("rep.add") { Children = [new Button("rep.add.button") { SystemImage = "plus", Action = () => _beans.Add(("b3", "Peru")) }] }],
                    },
                    new Sheet("rep.sheet")
                    {
                        Detents = "medium",
                        Destination = _showSheet ? new Text("rep.sheet.text") { Value = "Detail" }.Padding(24) : null,
                        Dismissed = _ => _showSheet = false,
                        Children = [new Text("rep.footer") { Value = $"{_beans.Count} beans" }.Font(Font.Footnote)],
                    },
                ],
            }
            .ListStyle(ListStyle.InsetGrouped)
            .NavigationTitle("Beans")
            .Tint(Color.Blue),
        ],
    };
}
