using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using Microsoft.CodeAnalysis.Text;

namespace CommunityToolkit.Maui.Markup.Analyzers;

/// <summary>Reports a .NET MAUI item, such as a ToolbarItem, that is given to Markup's Items method although .NET MAUI throws when it builds a menu with it.</summary>
/// <remarks>It's a build error, so it reports only what the code shows: the created type, not the type of a variable, parameter or result.</remarks>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class UnsupportedMenuItemAnalyzer : DiagnosticAnalyzer
{
	public const string DiagnosticId = "MCTM023";

	const string itemsMethodName = "Items";

	static readonly LocalizableString title = new LocalizableResourceString(nameof(Resources.UnsupportedMenuItemTitle), Resources.ResourceManager, typeof(Resources));
	static readonly LocalizableString messageFormat = new LocalizableResourceString(nameof(Resources.UnsupportedMenuItemMessageFormat), Resources.ResourceManager, typeof(Resources));
	static readonly LocalizableString description = new LocalizableResourceString(nameof(Resources.UnsupportedMenuItemDescription), Resources.ResourceManager, typeof(Resources));

	static readonly DiagnosticDescriptor rule = new(DiagnosticId, title, messageFormat, "Usage", DiagnosticSeverity.Error, isEnabledByDefault: true, description: description, helpLinkUri: "https://learn.microsoft.com/dotnet/communitytoolkit/maui/markup/diagnostics#" + DiagnosticId.ToLowerInvariant());

	public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = [rule];

	public override void Initialize(AnalysisContext context)
	{
		context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
		context.EnableConcurrentExecution();
		context.RegisterCompilationStartAction(static compilationContext =>
		{
			if (MarkupSymbols.TryCreate(compilationContext.Compilation, out var symbols)
				&& symbols is { MenuElementExtensions: not null, MenuElement: not null, MenuFlyoutItemInterface: not null })
			{
				compilationContext.RegisterOperationAction(operationContext => AnalyzeCall(operationContext, symbols), OperationKind.Invocation);
			}
		});
	}

	static void AnalyzeCall(OperationAnalysisContext context, MarkupSymbols symbols)
	{
		var call = (IInvocationOperation)context.Operation;

		if (!string.Equals(call.TargetMethod.Name, itemsMethodName, StringComparison.Ordinal)
			|| !SymbolEqualityComparer.Default.Equals(call.TargetMethod.ContainingType, symbols.MenuElementExtensions)
			|| !call.TargetMethod.TypeArguments.Any(menuType => IsMauiMenu(menuType, symbols))
			|| call.Arguments.FirstOrDefault(static argument => argument.Parameter?.Ordinal is 1) is not IArgumentOperation items)
		{
			return;
		}

		var finder = new CreationFinder(symbols, context.CancellationToken);
		finder.Visit(items.Value, reportedSyntax: null, canBeList: true);

		foreach (var (creation, variable) in finder.Found)
		{
			var creationLocation = GetLocation((BaseObjectCreationExpressionSyntax)creation.Syntax);
			context.ReportDiagnostic(Diagnostic.Create(rule, variable?.GetLocation() ?? creationLocation, [creationLocation], MarkupSymbols.GetDisplayName(creation.Type)));
		}
	}

	// An app's own menu can show its items itself, so only .NET MAUI's menus are known to throw
	static bool IsMauiMenu(ITypeSymbol menuType, MarkupSymbols symbols)
	{
		if (menuType is ITypeParameterSymbol typeParameter)
		{
			return typeParameter.ConstraintTypes.Any(constraint => IsMauiMenu(constraint, symbols));
		}

		for (var type = menuType; type is not null; type = type.BaseType)
		{
			if (symbols.IsControlsType(type) && type.AllInterfaces.Any(candidate => candidate.OriginalDefinition.SpecialType is SpecialType.System_Collections_Generic_IList_T
				&& SymbolEqualityComparer.Default.Equals(candidate.TypeArguments[0], symbols.MenuElement)))
			{
				return true;
			}
		}

		return false;
	}

	// Only `new ToolbarItem`, without the initializer
	static Location GetLocation(BaseObjectCreationExpressionSyntax creation)
		=> Location.Create(creation.SyntaxTree, TextSpan.FromBounds(creation.SpanStart, creation is ObjectCreationExpressionSyntax { Type: TypeSyntax type } ? type.Span.End : creation.ArgumentList!.Span.End));

	sealed class CreationFinder(MarkupSymbols symbols, CancellationToken cancellationToken)
	{
		readonly HashSet<ILocalSymbol> followedLocals = new(SymbolEqualityComparer.Default);

		/// <summary>Each creation of an item that a menu can't show, with the variable that passes it to the call, if any.</summary>
		public List<(IObjectCreationOperation Creation, SyntaxNode? Variable)> Found { get; } = [];

		/// <param name="reportedSyntax">The variable in the call, when the value comes from its declaration.</param>
		/// <param name="canBeList">Whether the value can be a list of items. A list that a variable holds can be changed, so its items are unknown.</param>
		public void Visit(IOperation? value, SyntaxNode? reportedSyntax, bool canBeList)
		{
			switch (value)
			{
				case IObjectCreationOperation creation when IsUnsupported(creation.Type) && creation.Syntax is BaseObjectCreationExpressionSyntax:
					Found.Add((creation, reportedSyntax));
					break;

				// A user-defined conversion creates another object, and `as` can turn the value into null
				case IConversionOperation { OperatorMethod: null } conversion when !conversion.IsTryCast || conversion.Conversion.IsImplicit:
					Visit(conversion.Operand, reportedSyntax, canBeList);
					break;

				case IConditionalOperation conditional:
					Visit(conditional.WhenTrue, reportedSyntax, canBeList);
					Visit(conditional.WhenFalse, reportedSyntax, canBeList);
					break;

				case ISwitchExpressionOperation switchExpression:
					foreach (var arm in switchExpression.Arms)
					{
						Visit(arm.Value, reportedSyntax, canBeList);
					}

					break;

				case ICoalesceOperation coalesce:
					Visit(coalesce.Value, reportedSyntax, canBeList);
					Visit(coalesce.WhenNull, reportedSyntax, canBeList);
					break;

				// `var item = item;` doesn't compile, but the editor analyzes it
				case ILocalReferenceOperation local when followedLocals.Add(local.Local):
					// Unlike an array or a list, what `Select` returns can't be given other items
					var declaredValue = FindOnlyValue(local);
					Visit(declaredValue, reportedSyntax ?? local.Syntax, canBeList && Unconvert(declaredValue) is IInvocationOperation query && IsEnumerableMethod(query, "Select"));
					followedLocals.Remove(local.Local);
					break;

				case ICollectionExpressionOperation collection when canBeList:
					foreach (var element in collection.Elements)
					{
						Visit(element is ISpreadOperation spread ? spread.Operand : element, reportedSyntax, canBeList: true);
					}

					break;

				case IArrayCreationOperation { Initializer: IArrayInitializerOperation initializer } when canBeList:
					foreach (var element in initializer.ElementValues)
					{
						Visit(element, reportedSyntax, canBeList: true);
					}

					break;

				// A chain such as `new ToolbarItem().Text("New")` returns what it starts with
				case IInvocationOperation call when symbols.IsMarkupFluentMethod(call.TargetMethod):
					Visit(GetFirstArgument(call), reportedSyntax, canBeList);
					break;

				case IInvocationOperation call when canBeList && IsEnumerableMethod(call, "ToArray", "ToList") && Unconvert(GetFirstArgument(call)) is IInvocationOperation source && IsEnumerableMethod(source, "Select"):
					Visit(source, reportedSyntax, canBeList);
					break;

				case IInvocationOperation call when canBeList && IsEnumerableMethod(call, "Select"):
					if (call.Arguments.Length > 1 && call.Arguments[1].Value is IDelegateCreationOperation { Target: IAnonymousFunctionOperation lambda })
					{
						foreach (var returnedValue in FindReturnedValues(lambda.Body))
						{
							Visit(returnedValue, reportedSyntax, canBeList: false);
						}
					}

					break;
			}
		}

		bool IsUnsupported(ITypeSymbol? type)
			=> type is not null
				&& symbols.IsControlsType(type)
				&& Implements(type, symbols.MenuElement)
				&& !Implements(type, symbols.MenuFlyoutItemInterface);

		static bool Implements(ITypeSymbol type, INamedTypeSymbol? interfaceType) => type.AllInterfaces.Any(candidate => SymbolEqualityComparer.Default.Equals(candidate, interfaceType));

		/// <summary>Finds the value that a local is declared with, when nothing writes to the local again.</summary>
		IOperation? FindOnlyValue(ILocalReferenceOperation reference)
		{
			var local = reference.Local;

			return reference.SemanticModel is SemanticModel semanticModel
				&& local.DeclaringSyntaxReferences is [SyntaxReference declaration]
				&& declaration.GetSyntax(cancellationToken) is VariableDeclaratorSyntax declarator
				&& !IsWrittenAgain(local, declarator, semanticModel)
					? (semanticModel.GetOperation(declarator, cancellationToken) as IVariableDeclaratorOperation)?.Initializer?.Value
					: null;
		}

		bool IsWrittenAgain(ILocalSymbol local, VariableDeclaratorSyntax declarator, SemanticModel semanticModel)
		{
			var scope = declarator.Ancestors().FirstOrDefault(static node => node is MemberDeclarationSyntax and not GlobalStatementSyntax) ?? declarator.SyntaxTree.GetRoot(cancellationToken);

			return scope.DescendantNodes()
				.OfType<IdentifierNameSyntax>()
				.Any(name => string.Equals(name.Identifier.ValueText, local.Name, StringComparison.Ordinal)
					&& IsWrittenTo(name)
					&& SymbolEqualityComparer.Default.Equals(semanticModel.GetSymbolInfo(name, cancellationToken).Symbol, local));
		}

		static bool IsWrittenTo(ExpressionSyntax name)
		{
			// `(item, other) = ...` writes to each part of the tuple
			var target = name;
			while (target.Parent is ParenthesizedExpressionSyntax or PostfixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.SuppressNullableWarningExpression } or ArgumentSyntax { Parent: TupleExpressionSyntax })
			{
				target = target.Parent is ArgumentSyntax { Parent: TupleExpressionSyntax tuple } ? tuple : (ExpressionSyntax)target.Parent;
			}

			return target.Parent switch
			{
				AssignmentExpressionSyntax assignment => assignment.Left == target,
				ArgumentSyntax argument => argument.RefKindKeyword.Kind() is SyntaxKind.RefKeyword or SyntaxKind.OutKeyword,
				RefExpressionSyntax => true,
				_ => false
			};
		}

		static IOperation? GetFirstArgument(IInvocationOperation call) => call.Arguments.FirstOrDefault(static argument => argument.Parameter?.Ordinal is 0)?.Value;

		static IOperation? Unconvert(IOperation? value) => value is IConversionOperation { OperatorMethod: null } conversion ? Unconvert(conversion.Operand) : value;

		bool IsEnumerableMethod(IInvocationOperation call, params ReadOnlySpan<string> names)
		{
			foreach (var name in names)
			{
				if (string.Equals(call.TargetMethod.Name, name, StringComparison.Ordinal))
				{
					return SymbolEqualityComparer.Default.Equals(call.TargetMethod.ContainingType, symbols.LinqEnumerable);
				}
			}

			return false;
		}

		static IEnumerable<IOperation> FindReturnedValues(IOperation operation)
		{
			foreach (var child in operation.ChildOperations)
			{
				if (child is IReturnOperation { ReturnedValue: IOperation returnedValue })
				{
					yield return returnedValue;
				}
				else if (child is not (IAnonymousFunctionOperation or ILocalFunctionOperation))
				{
					foreach (var found in FindReturnedValues(child))
					{
						yield return found;
					}
				}
			}
		}
	}
}