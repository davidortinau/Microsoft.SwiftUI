using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace Microsoft.SwiftUI.Analyzers;

/// <summary>
/// SwiftUI typing rules that the generated C# types do not express. Each table below comes from the
/// SwiftUI API or from the native contract in schemas/views.json, not from app code.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class SwiftUITypingAnalyzer : DiagnosticAnalyzer
{
    private const string Category = "Microsoft.SwiftUI";
    private const string ElementsNamespace = "Microsoft.SwiftUI.Elements";

    public static readonly DiagnosticDescriptor StyleOnLeaf = new(
        "MSUI1001", "Style modifier has no effect on this element",
        "'.{0}' styles {1}; '{2}' is not one of them and cannot contain one",
        Category, DiagnosticSeverity.Error, isEnabledByDefault: true);

    // MSUI1002 (native modifier on a ComponentHost) is retired: the runtime applies the modifiers to the
    // component (Microsoft.SwiftUI 2153b22), as SwiftUI does for a custom View.

    public static readonly DiagnosticDescriptor WrongChildKind = new(
        "MSUI1003", "Child of the wrong kind",
        "'{0}' keeps only {1} children{2}; the '{3}' child is dropped",
        Category, DiagnosticSeverity.Error, isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor UnknownValue = new(
        "MSUI1004", "Unknown value",
        "'{0}' is not a value of {1}.{2}; use one of: {3}",
        Category, DiagnosticSeverity.Error, isEnabledByDefault: true);

    // SwiftUI style protocol (the modifier) -> the element kinds that use it.
    private static readonly Dictionary<string, string[]> StyleTargets = new()
    {
        ["ListStyle"] = ["List", "Form"],
        ["TextFieldStyle"] = ["TextField", "SecureField"],
        // Native views that are a SwiftUI Button: MSUIButtonView, MSUIMenuView, MSUIPhotosPickerView (its
        // msuiButtonStyle default keeps the environment style), and MSUIToggleView with toggleStyle(.button).
        ["ButtonStyle"] = ["Button", "Menu", "PhotosPicker", "Toggle"],
        // Native views that draw a SwiftUI Label: MSUIButtonView (SystemImage), MSUIMenuView, MSUIPhotosPickerView.
        // Toggle and Picker draw a Text label, so a label style has no effect on them.
        ["LabelStyle"] = ["Button", "Menu", "PhotosPicker"],
    };

    // Kinds whose content the analyzer cannot see: a component body, the label views of a custom button
    // style, and a native view. Any style can reach a view inside them.
    private static readonly HashSet<string> OpaqueKinds = ["ComponentHost", "ButtonStyleLabel", "NativeView"];

    // (style, kind) pairs with no diagnostic because an effect is not ruled out: a menu Picker presents
    // through a system button, and Map content is owned by the Map package.
    private static readonly HashSet<(string, string)> NotRuledOut = [("ButtonStyle", "Picker"), ("ButtonStyle", "Map")];

    private static readonly HashSet<string> NativeModifierClasses = ["ElementModifiers", "ButtonStyleModifiers"];

    // Container -> (child kind, leading children of any kind). Schema: Tabs keeps
    // children.compactMap { $0 as? MSUITab }; Toolbar keeps children.dropFirst().compactMap { $0 as? MSUIToolbarItem }.
    private static readonly Dictionary<string, (string Child, int Free)> ContainerChildren = new()
    {
        ["Tabs"] = ("Tab", 0),
        ["Toolbar"] = ("ToolbarItem", 1),
    };

    // (type, property) -> the values that the native switch statements know. Other values fall back
    // to the default with no diagnostic at run time.
    private static readonly Dictionary<(string, string), string[]> ClosedValues = new()
    {
        [("Tabs", "Style")] = ["automatic", "tabBarOnly", "sidebarAdaptable"],
        [("Tabs", "MinimizeBehavior")] = ["", "automatic", "onScrollDown", "onScrollUp", "never"],
        [("Tab", "Role")] = ["", "search"],
        [("SplitView", "Style")] = ["automatic", "balanced", "prominentDetail"],
        [("Gauge", "Style")] = ["ring", "circular", "circularCapacity", "linear"],
        [("Picker", "Style")] = ["menu", "segmented", "inline"],
        [("ToolbarItem", "Placement")] = ["automatic", "primaryAction", "secondaryAction", "cancellationAction",
            "confirmationAction", "destructiveAction", "principal", "status", "topBarLeading", "topBarTrailing",
            "bottomBar", "keyboard"],
        // Same set as ApiValidation.ButtonRole; close and confirm need iOS/macOS 26 (checked at run time).
        [("Button", "Role")] = ["", "destructive", "cancel", "close", "confirm"],
        [("DialogAction", "Role")] = ["", "destructive", "cancel", "close", "confirm"],
        // The native default applies no button style, which is SwiftUI's ButtonStyle.automatic.
        [("PhotosPicker", "Style")] = ["", "automatic", "bordered", "borderedProminent", "borderless", "plain"],
    };

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } =
        [StyleOnLeaf, WrongChildKind, UnknownValue];

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(start =>
        {
            var element = start.Compilation.GetTypeByMetadataName(ElementsNamespace + ".Element");
            if (element is null)
                return;
            start.RegisterOperationAction(c => AnalyzeInvocation(c, element), OperationKind.Invocation);
            start.RegisterOperationAction(c => AnalyzeAssignment(c, element), OperationKind.SimpleAssignment);
        });
    }

    private static void AnalyzeInvocation(OperationAnalysisContext context, INamedTypeSymbol element)
    {
        var invocation = (IInvocationOperation)context.Operation;
        var method = invocation.TargetMethod;
        if (!method.IsExtensionMethod || invocation.Arguments.Length == 0)
            return;
        var owner = method.ContainingType;
        if (owner.ContainingNamespace?.ToDisplayString() != ElementsNamespace || !NativeModifierClasses.Contains(owner.Name))
            return;
        if (StaticType(invocation.Arguments[0].Value) is not INamedTypeSymbol receiver || !IsSwiftUIElement(receiver, element))
            return;

        // An abstract static type (for example Element from a helper or a ternary) does not tell the kind.
        if (StyleTargets.TryGetValue(method.Name, out var targets) && !receiver.IsAbstract && !targets.Contains(receiver.Name)
            && !OpaqueKinds.Contains(receiver.Name) && !NotRuledOut.Contains((method.Name, receiver.Name))
            && !CanContainElements(receiver, element))
        {
            context.ReportDiagnostic(Diagnostic.Create(StyleOnLeaf, invocation.Syntax.GetLocation(),
                method.Name, string.Join(", ", targets), receiver.Name));
        }
    }

    private static void AnalyzeAssignment(OperationAnalysisContext context, INamedTypeSymbol element)
    {
        var assignment = (ISimpleAssignmentOperation)context.Operation;
        if (assignment.Target is not IPropertyReferenceOperation { Property: var property })
            return;
        var type = property.ContainingType;
        if (type.ContainingNamespace?.ToDisplayString() != ElementsNamespace)
            return;

        if (property.Name == "Children" && ContainerChildren.TryGetValue(type.Name, out var rule))
        {
            var index = 0;
            foreach (var item in Items(assignment.Value))
            {
                if (index++ < rule.Free || item is null)
                    continue;
                if (StaticType(item) is INamedTypeSymbol child && IsSwiftUIElement(child, element)
                    && !SymbolEqualityComparer.Default.Equals(child, element) && child.Name != rule.Child)
                {
                    var free = rule.Free == 0 ? "" : $" after the first {rule.Free} (content)";
                    context.ReportDiagnostic(Diagnostic.Create(WrongChildKind, item.Syntax.GetLocation(),
                        type.Name, rule.Child, free, child.Name));
                }
            }
            return;
        }

        if (ClosedValues.TryGetValue((type.Name, property.Name), out var values))
        {
            foreach (var (text, at) in ConstantStrings(assignment.Value))
            {
                if (!values.Contains(text))
                    context.ReportDiagnostic(Diagnostic.Create(UnknownValue, at.Syntax.GetLocation(), text,
                        type.Name, property.Name, string.Join(", ", values.Select(v => v.Length == 0 ? "\"\"" : v))));
            }
        }
    }

    // The constant strings that a value can take: the value itself, or each constant branch of a
    // conditional, a ?? or a switch expression. Other values are not known at compile time.
    private static IEnumerable<(string Text, IOperation At)> ConstantStrings(IOperation value)
    {
        value = Unwrap(value);
        if (value.ConstantValue is { HasValue: true, Value: string text })
            return [(text, value)];
        return value switch
        {
            IConditionalOperation { WhenFalse: { } whenFalse } conditional =>
                ConstantStrings(conditional.WhenTrue).Concat(ConstantStrings(whenFalse)),
            ICoalesceOperation coalesce => ConstantStrings(coalesce.Value).Concat(ConstantStrings(coalesce.WhenNull)),
            ISwitchExpressionOperation switchExpression => switchExpression.Arms.SelectMany(arm => ConstantStrings(arm.Value)),
            _ => [],
        };
    }

    // The elements of an array or collection expression; null for a spread or a non-literal value.
    private static IEnumerable<IOperation?> Items(IOperation value)
    {
        value = Unwrap(value);
        if (value is ICollectionExpressionOperation collection)
            return collection.Elements.Select(e => e is ISpreadOperation ? null : e);
        if (value is IArrayCreationOperation { Initializer: { } initializer })
            return initializer.ElementValues;
        return [];
    }

    private static IOperation Unwrap(IOperation operation)
    {
        while (operation is IConversionOperation { IsImplicit: true } conversion)
            operation = conversion.Operand;
        return operation;
    }

    private static ITypeSymbol? StaticType(IOperation operation) => Unwrap(operation).Type;

    private static bool IsSwiftUIElement(INamedTypeSymbol type, INamedTypeSymbol element)
    {
        for (var t = type; t is not null; t = t.BaseType)
            if (SymbolEqualityComparer.Default.Equals(t, element))
                return true;
        return false;
    }

    // An element that has an Element, Element[] or element-builder property can contain the styled kind.
    private static bool CanContainElements(INamedTypeSymbol type, INamedTypeSymbol element)
    {
        for (var t = type; t is not null && !SymbolEqualityComparer.Default.Equals(t, element); t = t.BaseType)
        {
            foreach (var property in t.GetMembers().OfType<IPropertySymbol>())
            {
                if (property.DeclaredAccessibility == Accessibility.Public && !property.IsStatic
                    && MentionsElement(property.Type, element))
                    return true;
            }
        }
        return false;
    }

    private static bool MentionsElement(ITypeSymbol type, INamedTypeSymbol element) => type switch
    {
        IArrayTypeSymbol array => MentionsElement(array.ElementType, element),
        INamedTypeSymbol named => IsSwiftUIElement(named, element)
            || named.TypeArguments.Any(a => MentionsElement(a, element))
            || named.DelegateInvokeMethod is { } invoke && MentionsElement(invoke.ReturnType, element),
        _ => false,
    };
}
