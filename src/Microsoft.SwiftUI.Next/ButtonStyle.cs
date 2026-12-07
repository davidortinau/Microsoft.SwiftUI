namespace Microsoft.SwiftUI.Next.Elements;

/// <summary>
/// SwiftUI <c>ButtonStyle</c>: a style that draws a button from its configuration. Override
/// <see cref="MakeBody"/> as Swift code implements <c>makeBody(configuration:)</c>, and apply the style
/// with <c>.ButtonStyle(style)</c>. The style draws every button inside the view, as in SwiftUI.
/// </summary>
/// <remarks>
/// <para>Generic C# adapter. SwiftUI calls <c>makeBody</c> during its view update, where C# code cannot
/// run. So the adapter calls <see cref="MakeBody"/> once for each state (pressed or not, enabled or not)
/// when the modifier is applied, and the native style shows the body for the current state. A press
/// changes no C# state and runs no C# code.</para>
/// <para>Write <see cref="MakeBody"/> as a pure function of the configuration: use the same element types,
/// keys, and modifiers in each state, and change only values (for example the opacity). Then a press keeps
/// the view identity, as a Swift body that reads <c>configuration.isPressed</c> does.</para>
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
/// <param name="Role">SwiftUI <c>configuration.role</c>: "destructive", "cancel", or empty. The adapter knows
/// the role only when the style is applied to the <see cref="Button"/> itself; on a container it is empty.</param>
public sealed record ButtonStyleConfiguration(Element Label, bool IsPressed, bool IsEnabled, string Role);

/// <summary>The <c>.ButtonStyle(ButtonStyle)</c> modifier.</summary>
public static class ButtonStyleModifiers
{
    private static readonly (bool Pressed, bool Enabled)[] States = [(false, true), (true, true), (false, false), (true, false)];

    /// <summary>
    /// SwiftUI <c>buttonStyle(_:)</c> with a custom <see cref="ButtonStyle"/>: the buttons in the view use
    /// the style. It replaces a built-in style set earlier in the chain, as in SwiftUI.
    /// </summary>
    public static T ButtonStyle<T>(this T element, ButtonStyle style) where T : Element
    {
        ArgumentNullException.ThrowIfNull(style);
        var role = (element as Button)?.Role ?? "";
        var bodies = States.Select((state, index) => (Element)new Group($"buttonStyle.{index}")
        {
            Children = [style.MakeBody(new ButtonStyleConfiguration(new ButtonStyleLabel("buttonStyle.label"), state.Pressed, state.Enabled, role))],
        }).ToArray();
        return (T)element.WithModifier(new ButtonStyleBodiesModifier(bodies));
    }
}
