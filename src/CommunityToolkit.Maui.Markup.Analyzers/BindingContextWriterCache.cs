using System.Collections.Concurrent;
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

	public static bool ContainsBindingContextWrite(SyntaxNode node) => CountBindingContextWrites(node, null) > 0;

	public static bool IsBindingContextWriteSyntax(AssignmentExpressionSyntax assignment)
		=> !IsObjectInitializerMember(assignment) && GetAssignedMemberName(assignment.Left) is "BindingContext";

	public static bool ReferencesBindingContextMembers(SyntaxNode node)
		=> node.DescendantNodesAndSelf().OfType<IdentifierNameSyntax>().Any(static identifier => identifier.Identifier.ValueText is "BindingContextProperty" or "SetInheritedBindingContext");

	static int CountBindingContextWrites(SyntaxNode node, SyntaxNode? allowedWrite)
		=> node.DescendantNodesAndSelf().Count(descendant => descendant switch
		{
			AssignmentExpressionSyntax assignment => assignment != allowedWrite && IsBindingContextWriteSyntax(assignment),
			IdentifierNameSyntax { Identifier.ValueText: "BindingContextProperty" or "SetInheritedBindingContext" } => true,
			_ => false
		});

	/// <summary>Whether any code of this type, not counting its base types, changes a BindingContext.</summary>
	public bool WritesBindingContext(INamedTypeSymbol type)
		=> typesThatWriteBindingContext.GetOrAdd(type, static type => type.DeclaringSyntaxReferences.Any(static reference => ContainsBindingContextWrite(reference.GetSyntax())));

	/// <summary>
	/// For a page or view whose constructor sets its BindingContext and builds its Content: whether other code that runs during
	/// that constructor could change a BindingContext. That is an override, a member the constructor names (for example an event
	/// handler), or any code of a base type, which can subscribe to BindingContextChanged. A compiled base type from another library can't be read, so it counts.
	/// </summary>
	/// <param name="type">The page or view whose constructor is analyzed.</param>
	/// <param name="constructor">That constructor.</param>
	/// <param name="baseConstructorWrite">The base constructor's assignment that sets the context, which doesn't count as a change.</param>
	public bool CanChangeBindingContextDuringConstructor(INamedTypeSymbol? type, ConstructorDeclarationSyntax constructor, AssignmentExpressionSyntax? baseConstructorWrite)
	{
		if (type is null || constructor.Initializer is ConstructorInitializerSyntax { RawKind: (int)SyntaxKind.ThisConstructorInitializer })
		{
			return true;
		}

		var namesUsedByConstructor = new HashSet<string>(
			constructor.DescendantNodes().OfType<IdentifierNameSyntax>().Select(static identifier => identifier.Identifier.ValueText),
			StringComparer.Ordinal);

		var writers = GetMembersThatWriteBindingContext(type);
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
				|| (baseConstructorWrite is null ? WritesBindingContext(baseType) : baseType.DeclaringSyntaxReferences.Sum(reference => CountBindingContextWrites(reference.GetSyntax(), baseConstructorWrite)) > 0))
			{
				return true;
			}
		}

		return true;
	}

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

	BindingContextWriters GetMembersThatWriteBindingContext(INamedTypeSymbol type)
		=> membersThatWriteBindingContext.GetOrAdd(type, static type =>
		{
			var names = new HashSet<string>(StringComparer.Ordinal);
			var includesOverrideOrUnnamedMember = false;
			foreach (var reference in type.DeclaringSyntaxReferences)
			{
				if (reference.GetSyntax() is not TypeDeclarationSyntax declaration)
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

	readonly record struct BindingContextWriters(bool IncludesOverrideOrUnnamedMember, IReadOnlyCollection<string> MemberNames);
}
