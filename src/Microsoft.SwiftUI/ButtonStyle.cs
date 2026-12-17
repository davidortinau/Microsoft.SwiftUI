namespace Microsoft.SwiftUI.Elements;

/// <summary>
/// SwiftUI <c>ButtonStyle</c>: a style that draws a button from its configuration. Override
/// <see cref="MakeBody"/> as Swift code implements <c>makeBody(configuration:)</c>, and apply the style
/// with <c>.ButtonStyle(style)</c>. The style draws every button inside the view, as in SwiftUI.
/// </summary>
/// <remarks>
/// <para>Generic C# adapter. SwiftUI calls <c>makeBody</c> during its view update, where C# code cannot
/// run. So the adapter calls <see cref="MakeBody"/> once for each state (pressed or not, enabled or not,
/// and each role: none, destructive, cancel, close, confirm) when the modifier is applied, and the native style shows the
/// body for the configuration of each button. A press changes no C# state and runs no C# code.</para>
/// <para>Write <see cref="MakeBody"/> as a pure function of the configuration: use the same element types,
/// keys, and modifiers in each state, and change only values (for example the opacity). Then a press keeps
/// the view identity, as a Swift body that reads <c>configuration.isPressed</c> does.</para>
/// <para>All the buttons that use the style show the same body nodes. So a body must not contain a
/// <see cref="Component"/> (a <see cref="ComponentHost"/>): its C# state would be shared by all the buttons,
/// which a Swift view does not do. <c>.ButtonStyle</c> throws <see cref="ArgumentException"/> for it. Put
/// the state in the component that contains the buttons.</para>
/// </remarks>
/// <example>
/// <code>
/// sealed class PressStyle : ButtonStyle
/// {
///     public override Element MakeBody(ButtonStyleConfiguration configuration) =&gt;
///         configuration.Label
///             .Padding(12)
///             .Background(Color.Blue)
///             .Opacity(configuration.IsPressed ? 0.5 : 1);
/// }
/// // Swift: configuration.label.padding(12).background(.blue).opacity(configuration.isPressed ? 0.5 : 1)
/// </code>
/// </example>
public abstract class ButtonStyle
{
    /// <summary>SwiftUI <c>makeBody(configuration:)</c>: the view of a button in the given state.</summary>
    public abstract Element MakeBody(ButtonStyleConfiguration configuration);
}

/// <summary>SwiftUI <c>ButtonStyleConfiguration</c>: the button that a <see cref="ButtonStyle"/> draws.</summary>
/// <param name="Label">SwiftUI <c>configuration.label</c>: the label of the button (its title or its child
/// views). Put it in the body once.</param>
/// <param name="IsPressed">SwiftUI <c>configuration.isPressed</c>.</param>
/// <param name="IsEnabled">The value of SwiftUI <c>@Environment(\.isEnabled)</c> in the style's body. Swift
/// reads it in a view inside the body; the adapter gives it here because the bodies are built before the render.</param>
/// <param name="Role">SwiftUI <c>configuration.role</c>: "destructive", "cancel", "close", "confirm", or empty (no role, or a
/// role that Microsoft.SwiftUI does not have).</param>
public sealed record ButtonStyleConfiguration(Element Label, bool IsPressed, bool IsEnabled, string Role);

/// <summary>The <c>.ButtonStyle(ButtonStyle)</c> modifier.</summary>
public static class ButtonStyleModifiers
{
    // The native style picks the body at (role index * 4) + state index. Keep this order in
    // SwiftUIButtonStyleBody (Runtime.swift).
    private static readonly string[] Roles = ["", "destructive", "cancel", "close", "confirm"];
    private static readonly (bool Pressed, bool Enabled)[] States = [(false, true), (true, true), (false, false), (true, false)];

    /// <summary>
    /// SwiftUI <c>buttonStyle(_:)</c> with a custom <see cref="ButtonStyle"/>: the buttons in the view use
    /// the style. It replaces a built-in style set earlier in the chain, as in SwiftUI.
    /// </summary>
    public static T ButtonStyle<T>(this T element, ButtonStyle style) where T : Element
    {
        ArgumentNullException.ThrowIfNull(style);
        var bodies = Roles.SelectMany(role => States.Select(state => (role, state))).Select((body, index) =>
        {
            var content = style.MakeBody(new ButtonStyleConfiguration(new ButtonStyleLabel("buttonStyle.label"),
                body.state.Pressed, body.state.Enabled, body.role));
            if (ContainsComponent(content))
                throw new ArgumentException($"{style.GetType().Name}.MakeBody returned a component. All the buttons " +
                    "share the style body, so put the state in the component that contains the buttons.", nameof(style));
            return (Element)new Group($"buttonStyle.{index}") { Children = [content] };
        }).ToArray();
        return (T)element.WithModifier(new ButtonStyleBodiesModifier(bodies));
    }

    private static bool ContainsComponent(Element element) =>
        element is ComponentHost
        || element.ChildElements.Any(ContainsComponent)
        || element.Modifiers.Any(modifier => modifier.SlotElements?.Any(ContainsComponent) == true)
        || (element.DestinationElement is { } destination && ContainsComponent(destination))
        || element.PathElements?.Any(ContainsComponent) == true
        || element.LabelElements?.Any(ContainsComponent) == true;
}
