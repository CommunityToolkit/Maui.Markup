using System.Collections.Concurrent;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CommunityToolkit.Maui.Markup.Analyzers;

/// <summary>The parameter of a base page's constructor that becomes the BindingContext.</summary>
/// <param name="Ordinal">Its position in the constructor that was asked about.</param>
/// <param name="TypeThatSetsContext">The base page whose constructor sets the context, which can be further up.</param>
readonly record struct ContextParameter(int Ordinal, INamedTypeSymbol TypeThatSetsContext);

/// <summary>
/// Finds the members of a page or view whose code writes a BindingContext itself, and keeps the answers that many bindings ask for. It reads syntax only, matching names rather than symbols,
/// so a member that merely shares the name also counts: that keeps the analyzer silent, never wrong. The resolver finds the code that lets other code write one.
/// </summary>
sealed class BindingContextWriterCache(MarkupSymbols symbols)
{
	readonly ConcurrentDictionary<INamedTypeSymbol, IReadOnlyCollection<string>> membersThatWriteBindingContext = new(SymbolEqualityComparer.Default);
	readonly ConcurrentDictionary<ConstructorDeclarationSyntax, ConstructorBindingContextFacts> factsByConstructor = new();
	readonly ConcurrentDictionary<ConstructorDeclarationSyntax, bool> constructorsWhereBindingContextCanChange = new();
	readonly ConcurrentDictionary<IMethodSymbol, ContextParameter?> contextParametersByConstructor = new(SymbolEqualityComparer.Default);
	readonly ConcurrentDictionary<IMethodSymbol, ContextParameter?> uncheckedContextParametersByConstructor = new(SymbolEqualityComparer.Default);
	readonly ConcurrentDictionary<(SyntaxNode Code, ContextChangeQuestion Question), bool> contextChangesByCode = new();
	readonly ConcurrentDictionary<MethodDeclarationSyntax, ImmutableArray<IMethodSymbol>> templateSubclassConstructorsByViewFactory = new();

	public static bool IsBindingContextWriteSyntax(AssignmentExpressionSyntax assignment)
		=> !IsObjectInitializerMember(assignment)
			&& (assignment.Left is TupleExpressionSyntax tuple
				? tuple.Arguments.Any(static argument => GetAssignedMemberName(argument.Expression) is "BindingContext")
				: GetAssignedMemberName(assignment.Left) is "BindingContext");

	// Every binding in one constructor asks the same questions, so a long constructor would otherwise be scanned once per binding.
	public ConstructorBindingContextFacts GetOrAddConstructorFacts(ConstructorDeclarationSyntax constructor, Func<ConstructorDeclarationSyntax, ConstructorBindingContextFacts> scanConstructor)
		=> factsByConstructor.GetOrAdd(constructor, scanConstructor);

	// Every page with the same base page asks the same question.
	public ContextParameter? GetOrAddContextParameter(IMethodSymbol constructor, bool skipsContextChanges, Func<IMethodSymbol, ContextParameter?> findContextParameter)
		=> (skipsContextChanges ? uncheckedContextParametersByConstructor : contextParametersByConstructor).GetOrAdd(constructor, findContextParameter);

	// Every binding on a page asks about the same statements, base pages and controls.
	public bool GetOrAddContextChange(SyntaxNode code, ContextChangeQuestion question, Func<SyntaxNode, ContextChangeQuestion, bool> couldChangeContext)
		=> contextChangesByCode.GetOrAdd((code, question), key => couldChangeContext(key.Code, key.Question));

	// Every binding a view factory creates asks for the same constructors.
	public ImmutableArray<IMethodSymbol> GetOrAddTemplateSubclassConstructors(MethodDeclarationSyntax viewFactory, Func<MethodDeclarationSyntax, ImmutableArray<IMethodSymbol>> findConstructors)
		=> templateSubclassConstructorsByViewFactory.GetOrAdd(viewFactory, findConstructors);

	/// <summary>
	/// For a page or view whose constructor sets its BindingContext and builds its Content: whether a member that the constructor names, for example an event handler, writes a BindingContext.
	/// A base type in another project or library can't be read, so it counts too.
	/// </summary>
	/// <param name="type">The page or view whose constructor is analyzed.</param>
	/// <param name="constructor">That constructor.</param>
	public bool CanChangeBindingContextDuringConstructor(INamedTypeSymbol? type, ConstructorDeclarationSyntax constructor, CancellationToken cancellationToken)
		=> constructorsWhereBindingContextCanChange.GetOrAdd(constructor, constructor => ComputeCanChangeBindingContextDuringConstructor(type, constructor, cancellationToken));

	static bool ContainsBindingContextWrite(SyntaxNode node)
		=> node.DescendantNodesAndSelf().Any(static descendant => descendant switch
		{
			AssignmentExpressionSyntax assignment => IsBindingContextWriteSyntax(assignment),
			IdentifierNameSyntax { Identifier.ValueText: "BindingContextProperty" or "SetInheritedBindingContext" } => true,
			InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax { Name.Identifier.ValueText: "BindingContext" } or MemberBindingExpressionSyntax { Name.Identifier.ValueText: "BindingContext" } } call => FluentChain.FromCall(call).Root is not BaseObjectCreationExpressionSyntax,
			_ => false
		});

	static bool IsObjectInitializerMember(AssignmentExpressionSyntax assignment)
		=> assignment.Left is IdentifierNameSyntax && assignment.Parent is InitializerExpressionSyntax initializer && initializer.IsKind(SyntaxKind.ObjectInitializerExpression);

	static string? GetAssignedMemberName(ExpressionSyntax target)
		=> target switch
		{
			IdentifierNameSyntax identifier => identifier.Identifier.ValueText,
			MemberAccessExpressionSyntax memberAccess => memberAccess.Name.Identifier.ValueText,
			MemberBindingExpressionSyntax memberBinding => memberBinding.Name.Identifier.ValueText,
			_ => null
		};

	bool ComputeCanChangeBindingContextDuringConstructor(INamedTypeSymbol? type, ConstructorDeclarationSyntax constructor, CancellationToken cancellationToken)
	{
		if (type is null || constructor.Initializer is ConstructorInitializerSyntax { RawKind: (int)SyntaxKind.ThisConstructorInitializer })
		{
			return true;
		}

		var namesUsedByConstructor = new HashSet<string>(
			constructor.DescendantNodes().OfType<IdentifierNameSyntax>().Select(static identifier => identifier.Identifier.ValueText),
			StringComparer.Ordinal);

		if (GetMembersThatWriteBindingContext(type, cancellationToken).Any(namesUsedByConstructor.Contains))
		{
			return true;
		}

		for (var baseType = type.BaseType; baseType is not null; baseType = baseType.BaseType)
		{
			if (symbols.IsControlsType(baseType))
			{
				return false;
			}

			// In an IDE, a base type in another project has source too. A build can't read it, and both must give the same answer.
			if (!symbols.IsDeclaredInThisProject(baseType))
			{
				return true;
			}
		}

		return true;
	}

	IReadOnlyCollection<string> GetMembersThatWriteBindingContext(INamedTypeSymbol type, CancellationToken cancellationToken)
		=> membersThatWriteBindingContext.GetOrAdd(type, type =>
		{
			var names = new HashSet<string>(StringComparer.Ordinal);
			foreach (var reference in type.DeclaringSyntaxReferences)
			{
				if (reference.GetSyntax(cancellationToken) is not TypeDeclarationSyntax declaration)
				{
					continue;
				}

				foreach (var member in declaration.Members)
				{
					if (member is ConstructorDeclarationSyntax || !ContainsBindingContextWrite(member))
					{
						continue;
					}

					var name = member switch
					{
						MethodDeclarationSyntax method => method.Identifier.ValueText,
						PropertyDeclarationSyntax property => property.Identifier.ValueText,
						FieldDeclarationSyntax field => field.Declaration.Variables.FirstOrDefault()?.Identifier.ValueText,
						EventDeclarationSyntax @event => @event.Identifier.ValueText,
						_ => null
					};

					if (name is not null)
					{
						names.Add(name);
					}
				}
			}

			return names;
		});

	/// <summary>What a constructor's syntax says about the statement that sets its BindingContext.</summary>
	/// <param name="WritesBindingContextAtMostOnceInTopLevelStatement">False when the constructor writes the context in a way that can't be followed, for example twice or inside a nested block.</param>
	/// <param name="BindingContextStatement">The top-level statement that sets the context, or null when the constructor sets none.</param>
	/// <param name="BindingContextValue">The context that the statement sets.</param>
	public readonly record struct ConstructorBindingContextFacts(bool WritesBindingContextAtMostOnceInTopLevelStatement, ExpressionStatementSyntax? BindingContextStatement, ExpressionSyntax? BindingContextValue);
}