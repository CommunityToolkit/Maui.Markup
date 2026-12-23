using System.Collections.Concurrent;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CommunityToolkit.Maui.Markup.Analyzers;

/// <summary>
/// Finds the app's own types whose code changes a BindingContext. It reads syntax only, matching names rather than symbols,
/// so a member that merely shares the name also counts: that keeps the analyzer silent, never wrong.
/// </summary>
sealed class BindingContextWriterCache(MarkupSymbols symbols)
{
	readonly ConcurrentDictionary<INamedTypeSymbol, bool> typesThatWriteBindingContext = new(SymbolEqualityComparer.Default);
	readonly ConcurrentDictionary<INamedTypeSymbol, BindingContextWriters> membersThatWriteBindingContext = new(SymbolEqualityComparer.Default);
	readonly ConcurrentDictionary<ConstructorDeclarationSyntax, ConstructorBindingContextFacts> factsByConstructor = new();
	readonly ConcurrentDictionary<(ConstructorDeclarationSyntax Constructor, AssignmentExpressionSyntax? BaseConstructorWrite), bool> constructorsWhereBindingContextCanChange = new();
	readonly ConcurrentDictionary<MethodDeclarationSyntax, ImmutableArray<IMethodSymbol>> templateSubclassConstructorsByViewFactory = new();

	public static bool ContainsBindingContextWrite(SyntaxNode node) => CountBindingContextWrites(node, null) > 0;

	public static bool IsBindingContextWriteSyntax(AssignmentExpressionSyntax assignment)
		=> !IsObjectInitializerMember(assignment) && GetAssignedMemberName(assignment.Left) is "BindingContext";

	public static bool ReferencesBindingContextMembers(SyntaxNode node)
		=> node.DescendantNodesAndSelf().OfType<IdentifierNameSyntax>().Any(static identifier => identifier.Identifier.ValueText is "BindingContextProperty" or "SetInheritedBindingContext");

	// Every binding in one constructor asks the same questions, so a long constructor would otherwise be scanned once per binding.
	public ConstructorBindingContextFacts GetOrAddConstructorFacts(ConstructorDeclarationSyntax constructor, Func<ConstructorDeclarationSyntax, ConstructorBindingContextFacts> scanConstructor)
		=> factsByConstructor.GetOrAdd(constructor, scanConstructor);

	// Every binding a view factory creates asks for the same constructors.
	public ImmutableArray<IMethodSymbol> GetOrAddTemplateSubclassConstructors(MethodDeclarationSyntax viewFactory, Func<MethodDeclarationSyntax, ImmutableArray<IMethodSymbol>> findConstructors)
		=> templateSubclassConstructorsByViewFactory.GetOrAdd(viewFactory, findConstructors);

	/// <summary>Whether any code of this type, not counting its base types, changes a BindingContext.</summary>
	public bool WritesBindingContext(INamedTypeSymbol type, CancellationToken cancellationToken)
		=> typesThatWriteBindingContext.GetOrAdd(type, type => type.DeclaringSyntaxReferences.Any(reference => ContainsBindingContextWrite(reference.GetSyntax(cancellationToken))));

	/// <summary>Whether a member other than a constructor, in the app's code of this type or its base types, changes a BindingContext, for example an override of OnBindingContextChanged.</summary>
	public bool HasMembersThatWriteBindingContext(INamedTypeSymbol? type, CancellationToken cancellationToken)
	{
		for (var current = type; current is not null; current = current.BaseType)
		{
			if (current.DeclaringSyntaxReferences.IsEmpty)
			{
				continue;
			}

			var writers = GetMembersThatWriteBindingContext(current, cancellationToken);
			if (writers.IncludesOverrideOrUnnamedMember || writers.MemberNames.Count > 0)
			{
				return true;
			}
		}

		return false;
	}

	/// <summary>
	/// For a page or view whose constructor sets its BindingContext and builds its Content: whether other code that runs during
	/// that constructor could change a BindingContext. That is an override, a member the constructor names (for example an event
	/// handler), or any code of a base type, which can subscribe to BindingContextChanged. A compiled base type from another library can't be read, so it counts.
	/// </summary>
	/// <param name="type">The page or view whose constructor is analyzed.</param>
	/// <param name="constructor">That constructor.</param>
	/// <param name="baseConstructorWrite">The base constructor's assignment that sets the context, which doesn't count as a change.</param>
	public bool CanChangeBindingContextDuringConstructor(INamedTypeSymbol? type, ConstructorDeclarationSyntax constructor, AssignmentExpressionSyntax? baseConstructorWrite, CancellationToken cancellationToken)
		=> constructorsWhereBindingContextCanChange.GetOrAdd((constructor, baseConstructorWrite), _ => ComputeCanChangeBindingContextDuringConstructor(type, constructor, baseConstructorWrite, cancellationToken));

	static int CountBindingContextWrites(SyntaxNode node, SyntaxNode? allowedWrite)
		=> node.DescendantNodesAndSelf().Count(descendant => descendant switch
		{
			AssignmentExpressionSyntax assignment => assignment != allowedWrite && IsBindingContextWriteSyntax(assignment),
			IdentifierNameSyntax { Identifier.ValueText: "BindingContextProperty" or "SetInheritedBindingContext" } => true,
			_ => false
		});

	static bool IsObjectInitializerMember(AssignmentExpressionSyntax assignment)
		=> assignment.Left is IdentifierNameSyntax && assignment.Parent is InitializerExpressionSyntax initializer && initializer.IsKind(SyntaxKind.ObjectInitializerExpression);

	static string? GetAssignedMemberName(ExpressionSyntax target)
		=> target switch
		{
			IdentifierNameSyntax identifier => identifier.Identifier.ValueText,
			MemberAccessExpressionSyntax memberAccess => memberAccess.Name.Identifier.ValueText,
			ConditionalAccessExpressionSyntax { WhenNotNull: MemberBindingExpressionSyntax memberBinding } => memberBinding.Name.Identifier.ValueText,
			_ => null
		};

	bool ComputeCanChangeBindingContextDuringConstructor(INamedTypeSymbol? type, ConstructorDeclarationSyntax constructor, AssignmentExpressionSyntax? baseConstructorWrite, CancellationToken cancellationToken)
	{
		if (type is null || constructor.Initializer is ConstructorInitializerSyntax { RawKind: (int)SyntaxKind.ThisConstructorInitializer })
		{
			return true;
		}

		var namesUsedByConstructor = new HashSet<string>(
			constructor.DescendantNodes().OfType<IdentifierNameSyntax>().Select(static identifier => identifier.Identifier.ValueText),
			StringComparer.Ordinal);

		var writers = GetMembersThatWriteBindingContext(type, cancellationToken);
		if (writers.IncludesOverrideOrUnnamedMember || writers.MemberNames.Any(namesUsedByConstructor.Contains))
		{
			return true;
		}

		for (var baseType = type.BaseType; baseType is not null; baseType = baseType.BaseType)
		{
			if (symbols.IsControlsType(baseType))
			{
				return false;
			}

			if (baseType.DeclaringSyntaxReferences.IsEmpty
				|| (baseConstructorWrite is null ? WritesBindingContext(baseType, cancellationToken) : baseType.DeclaringSyntaxReferences.Sum(reference => CountBindingContextWrites(reference.GetSyntax(cancellationToken), baseConstructorWrite)) > 0))
			{
				return true;
			}
		}

		return true;
	}

	BindingContextWriters GetMembersThatWriteBindingContext(INamedTypeSymbol type, CancellationToken cancellationToken)
		=> membersThatWriteBindingContext.GetOrAdd(type, type =>
		{
			var names = new HashSet<string>(StringComparer.Ordinal);
			var includesOverrideOrUnnamedMember = false;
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

					// MAUI calls overrides such as OnBindingContextChanged while it sets the context.
					if (name is null || member.Modifiers.Any(SyntaxKind.OverrideKeyword))
					{
						includesOverrideOrUnnamedMember = true;
					}
					else
					{
						names.Add(name);
					}
				}
			}

			return new BindingContextWriters(includesOverrideOrUnnamedMember, names);
		});

	/// <summary>What a constructor's syntax says about the statement that sets its BindingContext.</summary>
	/// <param name="WritesBindingContextAtMostOnceInTopLevelStatement">False when the constructor writes the context in a way that can't be followed, for example twice or inside a nested block.</param>
	/// <param name="BindingContextStatement">The top-level statement that sets the context, or null when the constructor sets none.</param>
	public readonly record struct ConstructorBindingContextFacts(bool WritesBindingContextAtMostOnceInTopLevelStatement, ExpressionStatementSyntax? BindingContextStatement);

	readonly record struct BindingContextWriters(bool IncludesOverrideOrUnnamedMember, IReadOnlyCollection<string> MemberNames);
}