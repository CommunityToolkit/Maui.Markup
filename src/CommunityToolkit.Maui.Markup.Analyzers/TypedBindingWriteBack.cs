using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CommunityToolkit.Maui.Markup.Analyzers;

enum BindingRule
{
	ItemItselfWithSetter,
	UnnamedSourceProperty,
	CommandDefaultProperty,
	NoDefaultProperty,
	TwoWayByDefaultWithoutSetter,
	TwoWayWithoutSetter,
	OneWayToSourceWithoutSetter,
	MissingConvertBack,
	UnwritableSource,
	ControlTheUserCannotChange,
	ReadOnlyControlProperty,
	OneWayToSourceByDefaultWithoutSetter,
	UnchangeableDefaultProperty,
	ControlValueType,
	ConvertBackType,
	UnreachableConvertBack,
	UnseenSetter
}

[Flags]
enum BindingFixes
{
	None = 0,
	UseBindTwoWay = 1,
	PassSetter = 2,
	RemoveSetter = 4,
	UseOneWay = 8,
	UseBindToOnlyRead = 16,
	UseBind = 32,
	UseBindWithSetter = 64,
	MakeSetterAccessible = 128,
	RemoveCast = 256,
	UseSelectedItem = 512
}

/// <summary>A binding that throws, or that runs and can't do what it says.</summary>
/// <param name="WritesBack">Whether removing the setter leaves a binding that is asked to write back.</param>
/// <param name="PassSetterLambda">The setter that the calling code could pass, when it can write what the getter reads.</param>
/// <param name="UnwritableProperty">The property whose setter is too restricted for BindTwoWay.</param>
/// <param name="NeedsTwoWayMode">Whether Bind has to name BindingMode.TwoWay to do what BindTwoWay did.</param>
/// <param name="NeedsOneWayMode">Whether a Bind that only reads has to name BindingMode.OneWay, because the property's default mode may not follow the source.</param>
sealed record BindingProblem(
	BindingRule Rule,
	string GetterParameterName,
	ArgumentSyntax Getter,
	params string[] MessageArguments)
{
	public BindingFixes Fixes { get; init; }
	public string SetterParameterName { get; init; } = "setter";
	public string ModeParameterName { get; init; } = "mode";
	public bool WritesBack { get; init; }
	public string? PassSetterLambda { get; init; }
	public IPropertySymbol? UnwritableProperty { get; init; }
	public bool NeedsTwoWayMode { get; init; }
	public bool NeedsOneWayMode { get; init; }
}

/// <summary>Finds what is wrong with the writing back of a typed Bind, BindTwoWay, BindCommand or gesture call, as Markup decides it at run time.</summary>
static class TypedBindingWriteBack
{
	const int defaultMode = 0;
	const int twoWayMode = 1;
	const int oneWayToSourceMode = 3;

	public static IReadOnlyList<BindingProblem> Find(InvocationExpressionSyntax invocation, SemanticModel semanticModel, MarkupSymbols symbols, AppDefaultPropertyRegistrations registrations, CancellationToken cancellationToken)
	{
		if (invocation.Expression is not (MemberAccessExpressionSyntax or SimpleNameSyntax or MemberBindingExpressionSyntax)
			|| semanticModel.GetSymbolInfo(invocation, cancellationToken).Symbol is not IMethodSymbol method
			|| !TypedBindingCall.IsTypedBindingMethod(method, symbols))
		{
			return [];
		}

		var call = new TypedBindingArguments(invocation, method, semanticModel, symbols, registrations, cancellationToken);
		var found = new List<BindingProblem>();

		switch (method.Name)
		{
			case "BindTwoWay":
				Add(found, TwoWayBindingRules.Check(call, "sourceProperty"));
				break;
			case "Bind":
				// Bind looks for the default property before anything else can throw.
				Add(found, CheckDefaultProperty(call) ?? CheckItemItselfWithSetter(call, "getter", "setter", "mode", isGestureCommand: false) ?? CheckBind(call));
				break;
			default:
				var commandModeName = method.Parameters.Any(static parameter => parameter.Name is "commandBindingMode") ? "commandBindingMode" : "mode";
				Add(found, CheckItemItselfWithSetter(call, "getter", "setter", commandModeName, method.Name is "BindTapGesture" or "BindSwipeGesture"));
				Add(found, CheckItemItselfWithSetter(call, "parameterGetter", "parameterSetter", "parameterBindingMode", isGestureCommand: false));
				break;
		}

		return found;

		static void Add(List<BindingProblem> problems, BindingProblem? problem)
		{
			if (problem is not null)
			{
				problems.Add(problem);
			}
		}
	}

	static BindingProblem? CheckDefaultProperty(in TypedBindingArguments call)
		=> !call.Registrations.MayRegisterElsewhere && call.FindArgument("getter") is ArgumentSyntax getter
			? TwoWayBindingRules.CheckDefaultProperty(call, "getter", getter)
			: null;

	static BindingProblem? CheckItemItselfWithSetter(in TypedBindingArguments call, string getterName, string setterName, string modeName, bool isGestureCommand)
	{
		// The handlers overloads take a Func getter, for which Markup accepts a setter with any getter.
		if (isGestureCommand
			|| !call.HasExpressionParameter(getterName)
			|| call.FindArgument(getterName) is not { Expression: LambdaExpressionSyntax lambda } getter
			|| !call.HasArgument(setterName)
			|| GetterPath.Create(lambda, call.SemanticModel, call.CancellationToken) is not { IsItemItself: true })
		{
			return null;
		}

		var mode = call.GetMode(modeName);
		var writesBack = mode is twoWayMode or oneWayToSourceMode
			|| (mode is defaultMode && modeName is "mode" && call.Method.Name is "Bind" && call.GetTargetProperty() is { IsWritingByDefault: true });

		return new(BindingRule.ItemItselfWithSetter, getterName, getter, $"{call.Method.Name} {getterName}", setterName)
		{
			Fixes = BindingFixes.RemoveSetter,
			SetterParameterName = setterName,
			ModeParameterName = modeName,
			WritesBack = writesBack
		};
	}

	static BindingProblem? CheckBind(in TypedBindingArguments call)
	{
		if (call.FindArgument("getter") is not ArgumentSyntax getter
			|| TypedBindingCall.IsNullOrDefaultLiteral(getter.Expression)
			|| call.GetMode("mode") is not int mode)
		{
			return null;
		}

		var lambda = getter.Expression as LambdaExpressionSyntax;
		var path = lambda is null ? null : GetterPath.Create(lambda, call.SemanticModel, call.CancellationToken);

		// Markup throws for an expression getter with any other logic, so there is no binding to write back.
		if (lambda is not null && path is null && call.HasExpressionParameter("getter"))
		{
			return null;
		}

		var target = call.GetTargetProperty();
		var isTwoWay = mode is twoWayMode || (mode is defaultMode && target is { DefaultMode: ControlPropertyMode.TwoWay });
		var isOneWayToSource = mode is oneWayToSourceMode || (mode is defaultMode && target is { DefaultMode: ControlPropertyMode.OneWayToSource });
		if (!isTwoWay && !isOneWayToSource)
		{
			return null;
		}

		var canUseOneWay = target?.IsReadOnly is not true;
		var oneWay = canUseOneWay ? BindingFixes.UseOneWay : BindingFixes.None;

		var unreachableConvertBack = TwoWayBindingRules.FindUnreachableConvertBack(call, takesAnyNumber: false);

		if (call.HasArgument("setter"))
		{
			if (call.HasArgument("convertBack") && unreachableConvertBack is (ITypeSymbol taken, ITypeSymbol given, ControlProperty property))
			{
				return new(BindingRule.UnreachableConvertBack, "getter", getter, call.Method.Name, MarkupSymbols.GetDisplayName(taken), property.DisplayName, MarkupSymbols.GetDisplayName(given), DescribeReached(path), Format(canUseOneWay ? Resources.ConvertersOfTypeOrOneWayAdvice : Resources.ConvertersOfTypeAdvice, MarkupSymbols.GetDisplayName(given)))
				{
					Fixes = oneWay
				};
			}

			// A convert that may be null at run time leaves Markup without a converter, so only one written here is certain to need a convertBack.
			return call.FindArgument("convert") is ArgumentSyntax convert && call.IsFunction(convert.Expression) && !call.HasArgument("convertBack") && canUseOneWay
				? new(BindingRule.MissingConvertBack, "getter", getter, call.Method.Name) { Fixes = oneWay }
				: null;
		}

		// A setter alone can't write a number into an enum or an object either.
		var isSourceTypeMismatch = path is not null && TwoWayBindingRules.IsSourceTypeMismatch(call, "getter");
		var isMissingConvertBack = call.HasArgument("convert") && !call.HasArgument("convertBack");
		var passSetterLambda = path is { StartsAtItem: true } && call.GetSourceType("getter") is ITypeSymbol sourceType
			&& !isMissingConvertBack && !isSourceTypeMismatch && unreachableConvertBack is null
			? path.CreateSetterLambda(call.Invocation, sourceType)
			: null;
		var passSetter = passSetterLambda is null ? BindingFixes.None : BindingFixes.PassSetter;
		var isItemItself = path?.IsItemItself is true;

		if (isOneWayToSource)
		{
			var setterAdvice = (isItemItself, isMissingConvertBack) switch
			{
				(false, _) when unreachableConvertBack is (_, ITypeSymbol given, _) => Format(Resources.PassSetterAndConvertersOfTypeAdvice, MarkupSymbols.GetDisplayName(given)),
				(true, _) => Resources.PassSourceAndSetterAdvice,
				(false, true) => Resources.PassSetterAndConvertBackAdvice,
				_ when isSourceTypeMismatch => Resources.PassSetterAndConvertersAdvice,
				_ => Resources.PassSetterAdvice
			};
			var oneWayToSource = mode is oneWayToSourceMode
				? new BindingProblem(BindingRule.OneWayToSourceWithoutSetter, "getter", getter, call.Method.Name, setterAdvice)
				: new BindingProblem(BindingRule.OneWayToSourceByDefaultWithoutSetter, "getter", getter, target!.DisplayName, call.Method.Name, setterAdvice);

			return oneWayToSource with { Fixes = passSetter | oneWay, PassSetterLambda = passSetterLambda };
		}

		var reached = DescribeReached(path);
		// BindTwoWay takes a lambda or an expression in a variable, not a Func.
		var canUseBindTwoWay = !isItemItself && (lambda is not null || call.HasExpressionParameter("getter"))
			&& TwoWayBindingRules.TakesEveryArgument(call)
			&& TwoWayBindingRules.Check(call, "getter") is null;

		var advice = (isItemItself, canUseOneWay, canUseBindTwoWay) switch
		{
			(true, _, _) => Resources.PassSourceOrOneWayAdvice,
			_ when unreachableConvertBack is (_, ITypeSymbol given, _) => Format(
				(canUseOneWay, canUseBindTwoWay) switch
				{
					(false, _) => Resources.PassSetterAndConvertersOfTypeAdvice,
					(true, true) => Resources.UseBindTwoWayOrConvertersOfTypeAdvice,
					_ => Resources.PassSetterAndConvertersOfTypeOrOneWayAdvice
				},
				MarkupSymbols.GetDisplayName(given)),
			(false, false, _) => isMissingConvertBack ? Resources.PassSetterAndConvertBackAdvice : Resources.PassSetterAdvice,
			(false, true, true) => Resources.UseBindTwoWayAdvice,
			_ when isMissingConvertBack => Resources.PassSetterAndConvertBackOrOneWayAdvice,
			_ when isSourceTypeMismatch => target is not null && TwoWayBindingRules.IsPickerIndex(target) && !TwoWayBindingRules.IsEnumSource(call, "getter")
				? Resources.PickerNeverWritesBackAdvice
				: Resources.PassSetterAndConvertersOrOneWayAdvice,
			_ => Resources.PassSetterOrOneWayAdvice
		};

		var fixes = passSetter | oneWay | (canUseBindTwoWay ? BindingFixes.UseBindTwoWay : BindingFixes.None);
		var problem = mode is twoWayMode
			? new BindingProblem(BindingRule.TwoWayWithoutSetter, "getter", getter, call.Method.Name, reached, advice)
			: new BindingProblem(BindingRule.TwoWayByDefaultWithoutSetter, "getter", getter, target!.DisplayName, call.Method.Name, reached, advice);

		return problem with { Fixes = fixes, PassSetterLambda = passSetterLambda };
	}

	public static string DescribeReached(GetterPath? path) => path switch
	{
		{ IsItemItself: true } => Resources.ReachedItem,
		_ when path?.GetMemberDisplayName() is string memberName => Format(Resources.ReachedMember, memberName),
		_ => Resources.ReachedUnnamed
	};

	public static string Format(string format, params object[] arguments) => string.Format(CultureInfo.InvariantCulture, format, arguments);
}