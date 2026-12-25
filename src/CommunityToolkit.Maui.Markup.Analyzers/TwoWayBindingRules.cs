using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CommunityToolkit.Maui.Markup.Analyzers;

/// <summary>What keeps BindTwoWay from working: MCTM008, then MCTM013, then MCTM012, at most one of them.</summary>
static class TwoWayBindingRules
{
	/// <returns>False when the call passes anything that no BindTwoWay overload takes.</returns>
	public static bool TakesEveryArgument(in TypedBindingArguments call)
	{
		var arguments = call.Invocation.ArgumentList.Arguments;
		var converters = 0;
		var namesTargetProperty = false;

		for (var index = 0; index < arguments.Count; index++)
		{
			var parameterName = arguments[index].NameColon?.Name.Identifier.ValueText
				?? (index < call.Method.Parameters.Length ? call.Method.Parameters[index].Name : null);
			var isNothing = TypedBindingCall.IsNullOrDefaultLiteral(arguments[index].Expression);

			switch (parameterName)
			{
				case "targetProperty":
					namesTargetProperty = true;
					break;
				case "convert" or "convertBack" when !isNothing:
					converters++;
					break;
				case "bindable" or "getter" or "source" or "mode":
					break;
				default:
					if (!isNothing)
					{
						return false;
					}

					break;
			}
		}

		// BindTwoWay takes both converters or none, and converts only a named property.
		return converters is 0 || (converters is 2 && namesTargetProperty);
	}

	/// <param name="call">A BindTwoWay call, or a Bind call that could become one.</param>
	/// <param name="getterName">The parameter that takes the lambda, which names the source's property.</param>
	public static BindingProblem? Check(in TypedBindingArguments call, string getterName)
	{
		return CheckLambda(call, getterName) is BindingProblem problem
			? problem with { NeedsOneWayMode = call.GetTargetProperty() is not { IsDeclaredByMaui: true } property || MauiDefaultBindingModes.OneTimeFields.Contains(property.Key) }
			: null;
	}

	static BindingProblem? CheckLambda(in TypedBindingArguments call, string getterName)
	{
		if (call.FindArgument(getterName) is not { Expression: LambdaExpressionSyntax { ExpressionBody: ExpressionSyntax body } lambda } getter
			|| GetParameter(lambda) is not ParameterSyntax parameter
			|| call.SemanticModel.GetDeclaredSymbol(parameter, call.CancellationToken) is not IParameterSymbol item)
		{
			return null;
		}

		if (FindUnnamedPropertyReason(call, body, item, call.GetSourceType(getterName)) is (string reason, string advice, var fixes))
		{
			return new(BindingRule.UnnamedSourceProperty, getterName, getter, reason, advice) { Fixes = fixes };
		}

		if (GetterPath.Create(lambda, call.SemanticModel, call.CancellationToken) is not { StartsAtItem: true, Members.Count: > 0 } path)
		{
			return null;
		}

		var sourceName = path.GetMemberDisplayName()!;

		if (CheckDefaultProperty(call, getterName, getter) is BindingProblem defaultPropertyProblem)
		{
			// With the default property unknown, only what concerns the source is certain.
			return call.Registrations.MayRegisterElsewhere ? CheckSourceProperty(call, getterName, getter, path) : defaultPropertyProblem;
		}

		return CheckControlProperty(call, getterName, getter, sourceName, path)
			?? CheckSourceProperty(call, getterName, getter, path)
			?? CheckSourceType(call, getterName, getter, sourceName)
			?? CheckConvertBackType(call, getterName, getter, sourceName);
	}

	static ParameterSyntax? GetParameter(LambdaExpressionSyntax lambda) => lambda switch
	{
		SimpleLambdaExpressionSyntax simple => simple.Parameter,
		ParenthesizedLambdaExpressionSyntax { ParameterList.Parameters: [ParameterSyntax only] } => only,
		_ => null
	};

	// Mirrors ExpressionPathHelpers.GetSourcePropertyHandlers, which reads the expression tree that the compiler makes from this lambda.
	static (string Reason, string Advice, BindingFixes Fixes)? FindUnnamedPropertyReason(in TypedBindingArguments call, ExpressionSyntax body, IParameterSymbol item, ITypeSymbol? sourceType)
	{
		var (semanticModel, cancellationToken) = (call.SemanticModel, call.CancellationToken);
		var expression = StripWrappers(body);
		var converted = expression is CastExpressionSyntax cast ? StripWrappers(cast.Expression) : expression;
		var type = semanticModel.GetTypeInfo(converted, cancellationToken).Type;
		var conversionTarget = expression is CastExpressionSyntax ? semanticModel.GetTypeInfo(expression, cancellationToken).Type : sourceType;
		var isUserDefined = type is not null && conversionTarget is not null
			&& semanticModel.Compilation.ClassifyCommonConversion(type, conversionTarget).IsUserDefined;

		// The expression tree keeps every cast that is written, also to the same type, and the conversions that C# adds for a value type.
		var isConverted = converted != expression
			|| (type is not null && sourceType is not null && AddsConversion(semanticModel.Compilation, type, sourceType));

		var (kind, member) = Classify(semanticModel, converted, item, cancellationToken);
		var namesTargetProperty = call.FindArgument("targetProperty") is not null;
		// An enum still needs converters on a number, and without the app's own conversion the control gets another value.
		var needsConverters = call.HasArgument("convert") || call.HasArgument("convertBack") || type?.TypeKind is TypeKind.Enum || isUserDefined;
		var canRemoveCast = !needsConverters && converted != expression;
		var adviceForConversion = (kind, isConverted) is not (LambdaKind.Member, true)
			? string.Empty
			: needsConverters
				? TypedBindingWriteBack.Format(namesTargetProperty ? Resources.AdviceConverts : Resources.AdviceConvertsDefaultProperty, Display(type!))
				: TypedBindingWriteBack.Format(Resources.AdviceRemoveConversion, $"{item.Name} => {converted}");
		return (kind, isConverted) switch
		{
			(LambdaKind.ItemItself, _) => (Resources.ReasonItemItself, Resources.AdviceItemItself, BindingFixes.UseBindToOnlyRead),
			(LambdaKind.Outside, _) => (Resources.ReasonOutside, Resources.AdviceOutside, BindingFixes.UseBindToOnlyRead),
			(LambdaKind.Indexer, _) => (Resources.ReasonIndexer, Resources.AdviceIndexer, BindingFixes.None),
			(LambdaKind.Member, true) => (
				TypedBindingWriteBack.Format(Resources.ReasonConverts, member!.Name, Display(sourceType!)),
				adviceForConversion,
				BindingFixes.UseBindToOnlyRead | (canRemoveCast ? BindingFixes.RemoveCast : BindingFixes.None)),
			(LambdaKind.Member, false) => null,
			_ => (Resources.ReasonCalculates, namesTargetProperty ? Resources.AdviceCalculates : Resources.AdviceCalculatesDefaultProperty, BindingFixes.None)
		};

		static string Display(ITypeSymbol type) => MarkupSymbols.GetDisplayName(type);
	}

	static bool AddsConversion(Compilation compilation, ITypeSymbol from, ITypeSymbol to)
	{
		var conversion = compilation.ClassifyCommonConversion(from, to);
		if (!conversion.Exists || conversion.IsIdentity)
		{
			return false;
		}

		return conversion.IsUserDefined || !conversion.IsImplicit || from.IsValueType || to.IsValueType;
	}

	enum LambdaKind
	{
		Member,
		ItemItself,
		Outside,
		Indexer,
		Calculation
	}

	static (LambdaKind Kind, ISymbol? Member) Classify(SemanticModel semanticModel, ExpressionSyntax body, IParameterSymbol item, CancellationToken cancellationToken)
	{
		ISymbol? returnedMember = null;
		var current = body;

		while (true)
		{
			if (current is ElementAccessExpressionSyntax)
			{
				return (LambdaKind.Indexer, null);
			}

			var symbol = semanticModel.GetSymbolInfo(current, cancellationToken).Symbol;
			if (SymbolEqualityComparer.Default.Equals(symbol, item))
			{
				return (returnedMember is null ? LambdaKind.ItemItself : LambdaKind.Member, returnedMember);
			}

			if (symbol is IFieldSymbol { IsConst: true } or ILocalSymbol { IsConst: true })
			{
				return (LambdaKind.Calculation, null);
			}

			if (current is ThisExpressionSyntax or BaseExpressionSyntax || symbol is ILocalSymbol or IParameterSymbol or ITypeSymbol)
			{
				return (LambdaKind.Outside, null);
			}

			if (symbol is not (IPropertySymbol { IsIndexer: false } or IFieldSymbol))
			{
				return (symbol is IPropertySymbol ? LambdaKind.Indexer : LambdaKind.Calculation, null);
			}

			if (symbol.IsStatic || current is not MemberAccessExpressionSyntax memberAccess)
			{
				// A member named on its own belongs to the class around the lambda.
				return (LambdaKind.Outside, null);
			}

			// The compiler reads an array's Length with its own expression node, not as a property.
			if (symbol is { Name: "Length", ContainingType.SpecialType: SpecialType.System_Array })
			{
				return (LambdaKind.Calculation, null);
			}

			returnedMember ??= symbol;
			current = StripWrappers(memberAccess.Expression);

			// Markup follows a cast on the object that a property is read from.
			while (current is CastExpressionSyntax cast)
			{
				current = StripWrappers(cast.Expression);
			}
		}
	}

	static ExpressionSyntax StripWrappers(ExpressionSyntax expression) => expression switch
	{
		ParenthesizedExpressionSyntax parenthesized => StripWrappers(parenthesized.Expression),
		CheckedExpressionSyntax checkedExpression => StripWrappers(checkedExpression.Expression),
		PostfixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.SuppressNullableWarningExpression } suppressed => StripWrappers(suppressed.Operand),
		_ => expression
	};

	/// <summary>Whether the call finds no default property that takes its value, and so throws.</summary>
	public static BindingProblem? CheckDefaultProperty(in TypedBindingArguments call, string getterName, ArgumentSyntax getter)
	{
		if (call.Method.Parameters.Any(static parameter => parameter.Name is "targetProperty")
			|| call.GetBindableType() is not INamedTypeSymbol bindableType)
		{
			return null;
		}

		if (call.GetTargetProperty() is ControlProperty property)
		{
			if (FindCommandType(property) is not ITypeSymbol commandType
				|| GetBoundType(call, getterName) is not ITypeSymbol { TypeKind: not TypeKind.TypeParameter } boundType
				|| call.SemanticModel.Compilation.HasImplicitConversion(boundType, commandType)
				|| call.SemanticModel.Compilation.HasImplicitConversion(commandType, boundType))
			{
				return null;
			}

			var suggestion = bindableType.Name switch
			{
				"SearchBar" => Resources.NameSearchBarProperty,
				"SearchHandler" => Resources.NameSearchHandlerProperty,
				"RefreshView" => Resources.NameRefreshViewProperty,
				_ => Resources.NameProperty
			};

			return new(BindingRule.CommandDefaultProperty, getterName, getter, bindableType.Name, property.Name, DescribeGetter(call, getterName), suggestion, call.Method.Name);
		}

		return HasNoDefaultProperty(call, bindableType)
			? new(BindingRule.NoDefaultProperty, getterName, getter, bindableType.Name, call.Method.Name)
			: null;
	}

	// Mirrors TypedBindingExtensions.Bind, which looks for the property that takes what convert returns.
	static ITypeSymbol? GetBoundType(in TypedBindingArguments call, string getterName)
	{
		if (!call.HasArgument("convert"))
		{
			return call.GetSourceType(getterName);
		}

		var convertedTypeIndex = call.Method.OriginalDefinition.TypeParameters.Select(static parameter => parameter.Name).ToList().IndexOf("TDest");

		return convertedTypeIndex < 0 ? null : call.Method.TypeArguments[convertedTypeIndex];
	}

	static string DescribeGetter(in TypedBindingArguments call, string getterName)
	{
		var getter = call.FindArgument(getterName)?.Expression as LambdaExpressionSyntax;

		return TypedBindingWriteBack.DescribeReached(getter is null ? null : GetterPath.Create(getter, call.SemanticModel, call.CancellationToken));
	}

	static ITypeSymbol? FindCommandType(ControlProperty property)
	{
		for (ITypeSymbol? type = property.Field.ContainingType; type is not null; type = type.BaseType)
		{
			if (type.GetMembers(property.Name).OfType<IPropertySymbol>().FirstOrDefault() is IPropertySymbol clrProperty)
			{
				return clrProperty.Type is { Name: "ICommand" } commandType ? commandType : null;
			}
		}

		return null;
	}

	// A library of the app may register a default for its own controls, so only MAUI's and this project's types are certain to have none.
	static bool HasNoDefaultProperty(in TypedBindingArguments call, INamedTypeSymbol bindableType)
	{
		if (!call.Symbols.IsControlsType(bindableType) && !call.Symbols.IsDeclaredInThisProject(bindableType))
		{
			return false;
		}

		for (var type = bindableType; type is not null; type = type.BaseType)
		{
			if (call.Registrations.MayRegister(type) || MauiDefaultBindingModes.DefaultProperties.ContainsKey(type.ToDisplayString()))
			{
				return false;
			}
		}

		return true;
	}

	static BindingProblem? CheckControlProperty(in TypedBindingArguments call, string getterName, ArgumentSyntax getter, string sourceName, GetterPath path)
	{
		if (call.GetTargetProperty() is not ControlProperty property)
		{
			return null;
		}

		if (property.IsReadOnly)
		{
			var setterLambda = call.GetSourceType(getterName) is ITypeSymbol sourceType ? path.CreateSetterLambda(call.Invocation, sourceType) : null;

			return new(BindingRule.ReadOnlyControlProperty, getterName, getter, property.DisplayName, sourceName)
			{
				Fixes = setterLambda is null ? BindingFixes.None : BindingFixes.UseBindWithSetter,
				PassSetterLambda = setterLambda
			};
		}

		var userCannotChange = property.DefaultMode is ControlPropertyMode.OneWay
			&& call.Symbols.ControlsAssembly.Identity.Version.Major <= MauiDefaultBindingModes.MauiMajorVersion
			&& call.GetBindableType() is INamedTypeSymbol bindableType && ControlProperty.IsMauiAssembly(bindableType.ContainingAssembly)
			&& !MauiDefaultBindingModes.OneWayFieldsThatTheUserChanges.Contains(property.Key)
			&& !ControlPropertyAssignments.IsSetByTheCallingClass(call, property);

		if (!userCannotChange)
		{
			return null;
		}

		return call.FindArgument("targetProperty") is null
			? ReportDefaultProperty(call, getterName, getter, property, sourceName)
			: new(BindingRule.ControlTheUserCannotChange, getterName, getter, property.DisplayName, sourceName) { Fixes = BindingFixes.UseBind };
	}

	// The developer named no property, so more likely meant another one than a binding that only reads this one.
	static BindingProblem ReportDefaultProperty(in TypedBindingArguments call, string getterName, ArgumentSyntax getter, ControlProperty property, string sourceName)
	{
		var bindableType = (INamedTypeSymbol)call.GetBindableType()!;
		var hasSelectedItem = IsOrDerivesFrom(bindableType, "Microsoft.Maui.Controls.SelectableItemsView");
		var sourceType = call.GetSourceType(getterName);
		var fitsProperty = property.ValueType is ITypeSymbol valueType && sourceType is not null
			&& sourceType.SpecialType is not SpecialType.System_String
			&& call.SemanticModel.Compilation.HasImplicitConversion(sourceType, valueType);
		// A list that fits the default property is meant for it, and only the selected item of another value is.
		var meansSelectedItem = hasSelectedItem && !fitsProperty;
		var advice = (hasSelectedItem, fitsProperty) switch
		{
			(true, true) => Resources.UseBindAdvice,
			(true, false) => TypedBindingWriteBack.Format(Resources.NameSelectedItemAdvice, bindableType.Name),
			_ => Resources.NamePropertyOrUseBindAdvice
		};

		return new(BindingRule.UnchangeableDefaultProperty, getterName, getter, bindableType.Name, property.Name, sourceName, advice)
		{
			Fixes = meansSelectedItem ? BindingFixes.UseSelectedItem : BindingFixes.UseBind
		};
	}

	static bool IsOrDerivesFrom(ITypeSymbol type, string baseTypeName)
	{
		for (ITypeSymbol? current = type; current is not null; current = current.BaseType)
		{
			if (string.Equals(current.ToDisplayString(), baseTypeName, StringComparison.Ordinal))
			{
				return true;
			}
		}

		return false;
	}

	/// <summary>Whether the control gives back a value that can't become the source's type, without converters that would translate it.</summary>
	public static bool IsSourceTypeMismatch(in TypedBindingArguments call, string getterName)
	{
		if ((call.HasArgument("convert") && call.HasArgument("convertBack"))
			|| call.HasArgument("converter")
			|| call.GetTargetProperty() is not { ValueType: ITypeSymbol propertyType } property
			|| call.GetSourceType(getterName) is not ITypeSymbol sourceType)
		{
			return false;
		}

		var controlType = UnwrapNullable(propertyType);
		sourceType = UnwrapNullable(sourceType);
		if (GetValueKind(controlType) is null
			|| sourceType.TypeKind is TypeKind.TypeParameter or TypeKind.Error or TypeKind.Dynamic)
		{
			return false;
		}

		// A string can hold a number, but never the position of an item that the developer had in mind.
		if (MauiDefaultBindingModes.IndexFields.Contains(property.Key) && sourceType.SpecialType is SpecialType.System_String or SpecialType.System_Object)
		{
			return true;
		}

		return !IsAlready(call.SemanticModel.Compilation, controlType, sourceType) && !CanChangeType(controlType.SpecialType, sourceType.SpecialType);
	}

	/// <summary>Finds the type that convertBack takes, when the control's value never is one, and so Markup never calls it.</summary>
	/// <param name="takesAnyNumber">BindTwoWay converts any number to the number that convertBack takes. Bind doesn't.</param>
	public static (ITypeSymbol Taken, ITypeSymbol Given, ControlProperty Property)? FindUnreachableConvertBack(in TypedBindingArguments call, bool takesAnyNumber)
	{
		var converterName = call.HasArgument("convertBack") ? "convertBack" : "convert";
		if (!call.HasArgument(converterName)
			|| call.HasArgument("converter")
			|| call.GetTargetProperty() is not { ValueType: ITypeSymbol propertyType } property
			|| call.Method.Parameters.FirstOrDefault(parameter => string.Equals(parameter.Name, converterName, StringComparison.Ordinal))?.Type is not INamedTypeSymbol { TypeArguments.Length: > 1 } function)
		{
			return null;
		}

		var given = UnwrapNullable(propertyType);
		var taken = UnwrapNullable(converterName is "convert" ? function.TypeArguments[function.TypeArguments.Length - 1] : function.TypeArguments[0]);
		var compilation = call.SemanticModel.Compilation;

		// An object, or a type more derived than the property's, may well be what the control holds at run time.
		if (given.SpecialType is SpecialType.System_Object
			|| given.TypeKind is TypeKind.TypeParameter or TypeKind.Error
			|| taken.TypeKind is TypeKind.TypeParameter or TypeKind.Error or TypeKind.Dynamic
			|| IsAlready(compilation, given, taken)
			|| IsAlready(compilation, taken, given)
			|| (takesAnyNumber && IsNumber(given.SpecialType) && IsNumber(taken.SpecialType)))
		{
			return null;
		}

		return (taken, given, property);
	}

	// What "value is T" accepts: the type itself, a base type or interface, and a boxed value. C#'s numeric and user-defined conversions don't count.
	static bool IsAlready(Compilation compilation, ITypeSymbol from, ITypeSymbol to)
		=> compilation.ClassifyCommonConversion(from, to) is { Exists: true, IsImplicit: true, IsNumeric: false, IsUserDefined: false };

	// Mirrors Convert.ChangeType, which .NET MAUI calls for every other value.
	static bool CanChangeType(SpecialType from, SpecialType to)
		=> IsConvertible(from) && IsConvertible(to) && (from, to) switch
		{
			(_, SpecialType.System_String) or (SpecialType.System_String, _) => true,
			(SpecialType.System_DateTime, _) => to is SpecialType.System_DateTime,
			(_, SpecialType.System_DateTime) => false,
			(SpecialType.System_Boolean or SpecialType.System_Single or SpecialType.System_Double or SpecialType.System_Decimal, SpecialType.System_Char) => false,
			(SpecialType.System_Char, SpecialType.System_Boolean or SpecialType.System_Single or SpecialType.System_Double or SpecialType.System_Decimal) => false,
			_ => true
		};

	static bool IsConvertible(SpecialType type)
		=> IsNumber(type) || type is SpecialType.System_Boolean or SpecialType.System_Char or SpecialType.System_String or SpecialType.System_DateTime;

	static bool IsNumber(SpecialType type) => type is >= SpecialType.System_SByte and <= SpecialType.System_Double;

	enum ValueKind
	{
		Text,
		Bool,
		Number,
		Date,
		Time
	}

	// A control's value of any other type, such as an object or a Color, is not judged.
	static ValueKind? GetValueKind(ITypeSymbol controlType) => controlType.SpecialType switch
	{
		SpecialType.System_String => ValueKind.Text,
		SpecialType.System_Boolean => ValueKind.Bool,
		SpecialType.System_DateTime => ValueKind.Date,
		_ when IsNumber(controlType.SpecialType) => ValueKind.Number,
		_ => IsSystemType(controlType, "TimeSpan") ? ValueKind.Time : null
	};

	static bool IsSystemType(ITypeSymbol type, string name)
		=> string.Equals(type.Name, name, StringComparison.Ordinal) && type.ContainingNamespace?.Name is "System";

	static ITypeSymbol UnwrapNullable(ITypeSymbol type)
		=> type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T, TypeArguments: [ITypeSymbol underlyingType] }
			? underlyingType
			: type;

	public static bool IsPickerIndex(ControlProperty property)
		=> string.Equals(property.Key, "Microsoft.Maui.Controls.Picker.SelectedIndexProperty", StringComparison.Ordinal);

	public static bool IsEnumSource(in TypedBindingArguments call, string getterName)
		=> call.GetSourceType(getterName) is ITypeSymbol sourceType && UnwrapNullable(sourceType).TypeKind is TypeKind.Enum;

	static BindingProblem? CheckSourceType(in TypedBindingArguments call, string getterName, ArgumentSyntax getter, string sourceName)
	{
		if (!IsSourceTypeMismatch(call, getterName)
			|| call.GetTargetProperty() is not { ValueType: ITypeSymbol propertyType } property
			|| GetValueKind(UnwrapNullable(propertyType)) is not ValueKind kind)
		{
			return null;
		}

		var valueDescription = kind switch
		{
			ValueKind.Text => Resources.ValueIsText,
			ValueKind.Bool => Resources.ValueIsBool,
			ValueKind.Date => Resources.ValueIsDate,
			ValueKind.Time => Resources.ValueIsTime,
			_ => Resources.ValueIsNumber
		};
		var isEnum = IsEnumSource(call, getterName);
		// The items of a picker are rarely the view model's enum, so its number is what to convert.
		var meansSelectedItem = IsPickerIndex(property) && !isEnum;
		var advice = (meansSelectedItem, call.FindArgument("targetProperty") is not null) switch
		{
			(true, true) => Resources.PickerSourceAdvice,
			(true, false) => Resources.PickerDefaultSourceAdvice,
			(false, true) => Resources.ConvertersAdvice,
			(false, false) => Resources.DefaultPropertyConvertersAdvice
		};

		// Text shows every type. An enum also shows as its number or as true, a DateOnly as its date and a TimeOnly as its time.
		var canShowValue = call.GetSourceType(getterName) is ITypeSymbol sourceType
			&& UnwrapNullable(sourceType) is var shownType
			&& (kind is ValueKind.Text
				|| (isEnum && kind is ValueKind.Number or ValueKind.Bool)
				|| (kind is ValueKind.Date && IsSystemType(shownType, "DateOnly"))
				|| (kind is ValueKind.Time && IsSystemType(shownType, "TimeOnly")));

		return new(BindingRule.ControlValueType, getterName, getter, sourceName, property.DisplayName, valueDescription, advice)
		{
			Fixes = (meansSelectedItem ? BindingFixes.UseSelectedItem : BindingFixes.None) | (canShowValue ? BindingFixes.UseBindToOnlyRead : BindingFixes.None)
		};
	}

	static BindingProblem? CheckConvertBackType(in TypedBindingArguments call, string getterName, ArgumentSyntax getter, string sourceName)
	{
		if (FindUnreachableConvertBack(call, takesAnyNumber: true) is not (ITypeSymbol taken, ITypeSymbol given, ControlProperty property))
		{
			return null;
		}

		return new(BindingRule.ConvertBackType, getterName, getter, sourceName, MarkupSymbols.GetDisplayName(taken), property.DisplayName, MarkupSymbols.GetDisplayName(given))
		{
			Fixes = BindingFixes.UseBindToOnlyRead
		};
	}

	static BindingProblem? CheckSourceProperty(in TypedBindingArguments call, string getterName, ArgumentSyntax getter, GetterPath path)
	{
		var compilation = call.SemanticModel.Compilation;

		for (var index = 0; index < path.Members.Count; index++)
		{
			var member = path.Members[index];
			if (FindWriteProblem(member.Symbol, compilation) is (var reason, var isRestrictedSetter))
			{
				var setterLambda = call.GetSourceType(getterName) is ITypeSymbol sourceType ? path.CreateSetterLambda(call.Invocation, sourceType) : null;
				var fixes = BindingFixes.UseBindToOnlyRead
					| (setterLambda is null ? BindingFixes.None : BindingFixes.UseBindWithSetter)
					| (isRestrictedSetter ? BindingFixes.MakeSetterAccessible : BindingFixes.None);

				var advice = isRestrictedSetter && setterLambda is not null ? Resources.UseBindWithSetterAdvice : Resources.UnwritableSourceAdvice;

				var (rule, arguments) = reason is null
					? (BindingRule.UnseenSetter, new[] { GetName(path, index), advice })
					: (BindingRule.UnwritableSource, [GetName(path, index), reason, advice]);

				return new(rule, getterName, getter, arguments)
				{
					Fixes = fixes,
					PassSetterLambda = setterLambda,
					NeedsTwoWayMode = call.GetTargetProperty() is not { DefaultMode: ControlPropertyMode.TwoWay },
					UnwritableProperty = isRestrictedSetter ? GetBaseProperty((IPropertySymbol)member.Symbol) : null
				};
			}

			// A struct owner is a copy, which Markup writes back into its own owner.
			if (member.OwnerType?.IsValueType is not true)
			{
				break;
			}
		}

		return null;

		// Value alone doesn't say which member of the view model is meant.
		static string GetName(GetterPath path, int index)
			=> path.Members[index].Symbol.ContainingType.OriginalDefinition.SpecialType is SpecialType.System_Nullable_T && index + 1 < path.Members.Count
				? $"{path.Members[index + 1].Symbol.Name}.{path.Members[index].Symbol.Name}"
				: path.Members[index].Symbol.Name;
	}

	static IPropertySymbol GetBaseProperty(IPropertySymbol property)
	{
		while (property.OverriddenProperty is IPropertySymbol overridden)
		{
			property = overridden;
		}

		return property;
	}

	// Mirrors ExpressionPathHelpers.CreateSetterOrNull.
	// A null reason stands for a setter that the build can't see, which the run time may still use.
	static (string? Reason, bool IsRestrictedSetter)? FindWriteProblem(ISymbol member, Compilation compilation)
	{
		if (member is IFieldSymbol field)
		{
			return field.IsReadOnly || field.IsConst ? (Resources.ReasonReadOnlyField, false) : null;
		}

		var property = GetBaseProperty((IPropertySymbol)member);
		if (property.SetMethod is { IsInitOnly: true })
		{
			return (Resources.ReasonInitOnlySetter, false);
		}

		// Markup also writes another project's internal setter. The editor shows it to the analyzer and the build doesn't, so it counts as unseen in both.
		if (property.SetMethod is IMethodSymbol setter
			&& HasRunTimeAccess(setter, property.GetMethod)
			&& (setter.DeclaredAccessibility is not Accessibility.Internal || compilation.IsSymbolAccessibleWithin(setter, compilation.Assembly)))
		{
			return null;
		}

		// System's value types, such as DateTime and Nullable<T>, have no internal setters that a reference assembly could hide.
		var isEverySetterVisible = SymbolEqualityComparer.Default.Equals(property.ContainingAssembly, compilation.Assembly)
			|| (property.ContainingType.IsValueType && property.ContainingNamespace.ToDisplayString() is "System");

		return property.SetMethod switch
		{
			_ when !isEverySetterVisible => (null, property.SetMethod is { DeclaredAccessibility: Accessibility.Private or Accessibility.Protected } && !property.DeclaringSyntaxReferences.IsEmpty),
			null => (Resources.ReasonNoSetter, false),
			IMethodSymbol restricted => (TypedBindingWriteBack.Format(Resources.ReasonRestrictedSetter, SyntaxFacts.GetText(restricted.DeclaredAccessibility)), true)
		};
	}

	static bool HasRunTimeAccess(IMethodSymbol setter, IMethodSymbol? getter)
		=> setter.DeclaredAccessibility is Accessibility.Public or Accessibility.Internal or Accessibility.ProtectedOrInternal
			|| setter.DeclaredAccessibility == getter?.DeclaredAccessibility
			|| getter?.DeclaredAccessibility is Accessibility.Private
			|| (getter?.DeclaredAccessibility is Accessibility.ProtectedAndInternal && setter.DeclaredAccessibility is Accessibility.Protected);
}