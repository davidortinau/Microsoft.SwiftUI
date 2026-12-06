using Microsoft.SwiftUI.Next;
using Microsoft.SwiftUI.Next.Elements;

namespace SwiftUINext.Settings;

// SentenceStudio .7 controls: confirmation dialog (SkillsView.cs:86-130), alert, menu, disabled slider
// and picker, a SecureField that stays in the tree when the text shows, focus, and PhotosPicker.
// Launch with -NextScreen controls. Do not rely on field initializers: Hot Reload does not run them.
internal sealed class ControlsScreen : Component
{
    private bool _confirm;
    private bool _alert;
    private string _last;
    private bool _enabled;
    private double _volume;
    private string _speed;
    private string _password;
    private bool _revealed;
    private bool _nameFocused;
    private string _name;
    private byte[]? _photo;
    private string _photoStatus;

    public ControlsScreen()
    {
        _last = "none";
        _enabled = false;
        _volume = 0.5;
        _speed = "normal";
        _password = "";
        _name = "";
        _photoStatus = "none";
    }

    private void Log(string value)
    {
        _last = value;
        Console.WriteLine($"NEXT_CONTROLS {value}");
    }

    protected override Element Body() => new Theme("native.controls.theme")
    {
        TintLight = "#3B5BDB",
        TintDark = "#91A7FF",
        Children =
        [
            new NavigationStack("native.controls.stack")
            {
                Children =
                [
                    new Alert("native.controls.alert")
                    {
                        Title = "Reset progress?",
                        Message = "This clears today's answers.",
                        IsPresented = _alert,
                        Actions =
                        [
                            new DialogAction { Identifier = "reset", Title = "Reset", Role = "destructive" },
                            new DialogAction { Identifier = "cancel", Title = "Cancel", Role = "cancel" },
                        ],
                        Selected = id => { _alert = false; Log("alert:" + id); },
                        Dismissed = reason => { _alert = false; Log("alert-dismissed:" + reason); },
                        Children =
                        [
                            new ConfirmationDialog("native.controls.confirm")
                            {
                                Title = "Delete skill?",
                                Message = "The skill and its activity history are removed.",
                                IsPresented = _confirm,
                                Actions =
                                [
                                    new DialogAction { Identifier = "delete", Title = "Delete", Role = "destructive" },
                                    new DialogAction { Identifier = "cancel", Title = "Cancel", Role = "cancel" },
                                ],
                                Selected = id => { _confirm = false; Log("confirm:" + id); },
                                Dismissed = reason => { _confirm = false; Log("confirm-dismissed:" + reason); },
                                Children = [Content()],
                            },
                        ],
                    },
                ],
            },
        ],
    };

    private Element Content() => new Form("native.controls.form")
    {
        Title = "Controls",
        Children =
        [
            new Section("native.controls.status.section")
            {
                Children = [new Caption("native.controls.status") { Value = "last=" + _last }],
            },
            new Section("native.controls.dialogs")
            {
                Title = "Dialogs",
                Children =
                [
                    new ActionButton("native.controls.confirm.open") { Title = "Delete skill", Role = "destructive", Action = () => _confirm = true },
                    new ActionButton("native.controls.alert.open") { Title = "Reset progress", Action = () => _alert = true },
                    new Menu("native.controls.menu")
                    {
                        Title = "More",
                        Symbol = "ellipsis.circle",
                        Children =
                        [
                            new ActionButton("native.controls.menu.edit") { Title = "Edit", Symbol = "pencil", Action = () => Log("menu:edit") },
                            new ActionButton("native.controls.menu.share") { Title = "Share", Symbol = "square.and.arrow.up", Action = () => Log("menu:share") },
                            new ActionButton("native.controls.menu.delete") { Title = "Delete", Role = "destructive", Action = () => Log("menu:delete") },
                        ],
                    },
                ],
            },
            new Section("native.controls.enabled")
            {
                Title = "Enabled state",
                Children =
                [
                    new Toggle("native.controls.enabled.toggle") { Title = "Controls enabled", IsOn = _enabled, Changed = v => _enabled = v },
                    new Slider("native.controls.slider")
                    {
                        Title = "Volume",
                        Value = _volume,
                        Minimum = 0,
                        Maximum = 1,
                        IsEnabled = _enabled,
                        Changed = v => { _volume = v; Log($"slider:{v:0.00}"); },
                    },
                    new Picker("native.controls.picker")
                    {
                        Title = "Speed",
                        Selection = _speed,
                        Style = "menu",
                        IsEnabled = _enabled,
                        Options =
                        [
                            new PickerOption { Value = "slow", Title = "Slow" },
                            new PickerOption { Value = "normal", Title = "Normal" },
                            new PickerOption { Value = "fast", Title = "Fast" },
                        ],
                        Changed = v => { _speed = v; Log("picker:" + v); },
                    },
                    new Caption("native.controls.enabled.state") { Value = $"enabled={_enabled} volume={_volume:0.00} speed={_speed}" },
                ],
            },
            new Section("native.controls.text")
            {
                Title = "Text input",
                Children =
                [
                    new TextField("native.controls.name")
                    {
                        Placeholder = "Name",
                        Value = _name,
                        Focused = _nameFocused,
                        Changed = v => _name = v,
                        FocusChanged = f => { _nameFocused = f; Log("name-focus:" + f); },
                    },
                    new HStack("native.controls.focus.row")
                    {
                        Children =
                        [
                            new ActionButton("native.controls.focus.set") { Title = "Focus name", Style = "bordered", Action = () => _nameFocused = true },
                            new ActionButton("native.controls.focus.clear") { Title = "Clear focus", Style = "bordered", Action = () => _nameFocused = false },
                        ],
                    },
                    new SecureField("native.controls.password")
                    {
                        Placeholder = "Password",
                        Value = _password,
                        Revealed = _revealed,
                        ContentType = "password",
                        Changed = v => _password = v,
                    },
                    new ActionButton("native.controls.password.reveal")
                    {
                        Title = _revealed ? "Hide password" : "Show password",
                        Symbol = _revealed ? "eye.slash" : "eye",
                        Action = () => _revealed = !_revealed,
                    },
                    new Caption("native.controls.text.state") { Value = $"focus={_nameFocused} revealed={_revealed} chars={_password.Length}" },
                ],
            },
            new Section("native.controls.photo")
            {
                Title = "Photo",
                Children =
                [
                    new PhotosPicker("native.controls.photo.pick")
                    {
                        Title = "Choose photo",
                        Picked = pick =>
                        {
                            _photo = pick.Bytes;
                            _photoStatus = $"picked bytes={pick.Bytes.Length} type={pick.ContentType}";
                            Log("photo:picked");
                        },
                        Cancelled = _ => { _photoStatus = "cancelled"; Log("photo:cancelled"); },
                        Failed = error => { _photoStatus = "failed " + error; Log("photo:failed"); },
                    },
                    new Caption("native.controls.photo.state") { Value = _photoStatus },
                    new ByteImage("native.controls.photo.image") { Data = _photo ?? [], Height = 120, ContentMode = "fit" },
                ],
            },
        ],
    };
}
