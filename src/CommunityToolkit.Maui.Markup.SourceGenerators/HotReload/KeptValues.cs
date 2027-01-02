using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CommunityToolkit.Maui.Markup.SourceGenerators;

/// <summary>Finds the field or property that keeps a constructor parameter or a local. The copy uses it, because it can't reach the constructor's own values</summary>
sealed class KeptValues(CodeSymbols symbols)
{
	readonly Dictionary<ISymbol, ISymbol?> members = new(SymbolEqualityComparer.Default);

	public static ITypeSymbol? GetTypeOf(ISymbol symbol) => symbol switch
	{
		IFieldSymbol field => field.Type,
		IPropertySymbol property => property.Type,
		IParameterSymbol parameter => parameter.Type,
		ILocalSymbol local => local.Type,
		_ => null
	};

	public static bool IsWritten(IdentifierNameSyntax name)
	{
		// this.size, and also ((CardView)bindable).size and view?.size in a static callback
		var target = name.Parent switch
		{
			MemberAccessExpressionSyntax member when member.Name == name => member,
			MemberBindingExpressionSyntax binding => binding,
			_ => (ExpressionSyntax)name
		};

		// (first, second) = ... writes every element
		while (target.Parent is ArgumentSyntax { Parent: TupleExpressionSyntax tuple })
		{
			target = tuple;
		}

		return target.Parent switch
		{
			// new Label { Text = title } sets a property of the label, but new View[] { header = new Label() } assigns the field
			AssignmentExpressionSyntax assignment => assignment.Left == target && !assignment.Parent.IsKind(SyntaxKind.ObjectInitializerExpression) && !assignment.Parent.IsKind(SyntaxKind.WithInitializerExpression),
			PrefixUnaryExpressionSyntax prefix => prefix.IsKind(SyntaxKind.PreIncrementExpression) || prefix.IsKind(SyntaxKind.PreDecrementExpression),
			PostfixUnaryExpressionSyntax postfix => postfix.IsKind(SyntaxKind.PostIncrementExpression) || postfix.IsKind(SyntaxKind.PostDecrementExpression),
			ArgumentSyntax argument => argument.RefKindKeyword.IsKind(SyntaxKind.RefKeyword) || argument.RefKindKeyword.IsKind(SyntaxKind.OutKeyword),
			RefExpressionSyntax => true,
			_ => false
		};
	}

	/// <summary>Returns null when no member keeps the value, or when the member or the value changes later</summary>
	public ISymbol? FindMember(ISymbol value)
	{
		if (!members.TryGetValue(value, out var member))
		{
			members[value] = member = GetConstructor(value) is ConstructorDeclarationSyntax constructor ? FindMember(value, constructor) : FindInitializedMember(value);
		}

		return member;
	}

	/// <summary>Whether the copy can't use the parameter itself. A primary constructor's parameter works too, but the compiler warns when the first use after the constructor is in the copy, and a field or the base class keeps the parameter already</summary>
	public bool NeedsMember(IParameterSymbol parameter) => GetConstructor(parameter) is not null || parameter.Name is "value" || FindMember(parameter) is not null || IsOnlyKeptByBaseClass(parameter);

	/// <summary>Whether the field or property always has the value of its initializer</summary>
	public bool IsOnlyInitialized(ISymbol member) =>
		(member is { DeclaredAccessibility: Accessibility.Private } or IFieldSymbol { IsReadOnly: true } or IPropertySymbol { SetMethod: null or { DeclaredAccessibility: Accessibility.Private } })
		&& !symbols.GetClassDeclarations().Any(declaration => FindWrites(declaration, member).Any());

	/// <summary>Whether a lambda or a local function assigns the local</summary>
	public bool IsChangedLater(ILocalSymbol local) => GetConstructor(local) is ConstructorDeclarationSyntax constructor && FindWrites(constructor, local).Any(IsInLaterCode);

	public ConstructorDeclarationSyntax? GetConstructor(ISymbol value) =>
		symbols.GetDeclarations<SyntaxNode>([value]).FirstOrDefault()?.FirstAncestorOrSelf<ConstructorDeclarationSyntax>();

	static ExpressionSyntax? GetAssignedValue(AssignmentExpressionSyntax assignment)
	{
		if (!assignment.IsKind(SyntaxKind.SimpleAssignmentExpression))
		{
			return null;
		}

		return assignment.Right switch
		{
			AssignmentExpressionSyntax inner => GetAssignedValue(inner),
			var value => GetCheckedValue(value)
		};
	}

	static ExpressionSyntax GetCheckedValue(ExpressionSyntax value) =>
		value is BinaryExpressionSyntax { Right: ThrowExpressionSyntax } check && check.IsKind(SyntaxKind.CoalesceExpression) ? check.Left : value;

	static IEnumerable<ExpressionSyntax> GetTargets(AssignmentExpressionSyntax assignment)
	{
		for (var current = assignment; current is not null; current = current.Right as AssignmentExpressionSyntax)
		{
			yield return current.Left;
		}
	}

	// Two uses of a type that another generator adds are different error types
	static bool AreSameType(ITypeSymbol first, ITypeSymbol second) =>
		SymbolEqualityComparer.Default.Equals(first, second)
		|| (first is IErrorTypeSymbol && second is IErrorTypeSymbol && string.Equals(first.ToDisplayString(), second.ToDisplayString(), StringComparison.Ordinal));

	static bool CallsConstructorOfThisClass(ConstructorDeclarationSyntax constructor) => constructor.Initializer?.IsKind(SyntaxKind.ThisConstructorInitializer) is true;

	static bool IsInLaterCode(SyntaxNode node) => node.Ancestors().Any(static ancestor => ancestor is AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax);

	// partial class Page(ViewModel vm) : ContentPage { readonly ViewModel _vm = vm; ... }, also with a property ViewModel { get; } = vm;
	ISymbol? FindInitializedMember(ISymbol value)
	{
		if (value is not IParameterSymbol parameter || symbols.GetClassDeclarations().Any(declaration => FindWrites(declaration, value).Any()))
		{
			return null;
		}

		return symbols.GetInitializers()
			.Where(initializer => SymbolEqualityComparer.Default.Equals(symbols.GetSymbol(GetCheckedValue(initializer.Value)), value))
			.Select(initializer => symbols.GetDeclaredSymbol(initializer.Declaration))
			.FirstOrDefault(member => member is { IsStatic: false, CanBeReferencedByName: true } && GetTypeOf(member) is ITypeSymbol type && AreSameType(type, parameter.Type) && IsOnlyInitialized(member));
	}

	// partial class Page(ViewModel vm) : BasePage<ViewModel>(vm)
	bool IsOnlyKeptByBaseClass(IParameterSymbol parameter)
	{
		var uses = symbols.GetClassDeclarations()
			.SelectMany(static declaration => declaration.DescendantNodes().OfType<IdentifierNameSyntax>())
			.Where(name => string.Equals(name.Identifier.ValueText, parameter.Name, StringComparison.Ordinal) && SymbolEqualityComparer.Default.Equals(symbols.GetSymbol(name), parameter))
			.ToList();

		return uses.Any(static use => use.Parent is ArgumentSyntax { Parent.Parent: PrimaryConstructorBaseTypeSyntax }) && uses.All(IsInInitializer);

		// A method, an accessor or a lambda that uses the parameter keeps it, so the compiler warns without the copy too
		static bool IsInInitializer(SyntaxNode use) => use.Ancestors().TakeWhile(static ancestor => ancestor is not BaseTypeDeclarationSyntax)
			.All(static ancestor => ancestor is not (BaseMethodDeclarationSyntax or AccessorDeclarationSyntax or ArrowExpressionClauseSyntax or AnonymousFunctionExpressionSyntax));
	}

	ISymbol? FindMember(ISymbol value, ConstructorDeclarationSyntax constructor)
	{
		foreach (var (assignment, source) in GetAssignmentsOf(value, constructor))
		{
			foreach (var target in GetTargets(assignment))
			{
				if (FindOwnMember(target) is ISymbol member
					&& GetTypeOf(member) is ITypeSymbol memberType && GetTypeOf(value) is ITypeSymbol valueType && AreSameType(memberType, valueType)
					&& !IsWrittenAgain(member, assignment, constructor)
					&& !IsChangedAfter(value, source, constructor))
				{
					return member;
				}
			}
		}

		return null;
	}

	// _vm = vm;  BindingContext = _vm = vm;  _vm = vm ?? throw ...;  var vm = _vm = new ViewModel();
	IEnumerable<(AssignmentExpressionSyntax Assignment, ExpressionSyntax Source)> GetAssignmentsOf(ISymbol value, ConstructorDeclarationSyntax constructor)
	{
		foreach (var statement in constructor.Body?.Statements ?? Enumerable.Empty<StatementSyntax>())
		{
			if (statement is ExpressionStatementSyntax { Expression: AssignmentExpressionSyntax assignment }
				&& GetAssignedValue(assignment) is ExpressionSyntax source
				&& SymbolEqualityComparer.Default.Equals(symbols.GetSymbol(source), value))
			{
				yield return (assignment, source);
			}
			else if (statement is LocalDeclarationStatementSyntax declaration)
			{
				foreach (var variable in declaration.Declaration.Variables)
				{
					if (variable.Initializer?.Value is AssignmentExpressionSyntax initializer && SymbolEqualityComparer.Default.Equals(symbols.GetDeclaredSymbol(variable), value))
					{
						yield return (initializer, initializer);
					}
				}
			}
		}
	}

	ISymbol? FindOwnMember(ExpressionSyntax target) =>
		target is IdentifierNameSyntax or MemberAccessExpressionSyntax { Expression: ThisExpressionSyntax }
		&& symbols.GetSymbol(target) is ISymbol { IsStatic: false } member and (IFieldSymbol or IPropertySymbol { GetMethod: not null })
		&& SymbolEqualityComparer.Default.Equals(member.ContainingType.OriginalDefinition, symbols.Type.OriginalDefinition)
			? member
			: null;

	bool IsWrittenAgain(ISymbol member, AssignmentExpressionSyntax assignment, ConstructorDeclarationSyntax constructor)
	{
		return symbols.GetClassDeclarations()
			.SelectMany(declaration => FindWrites(declaration, member))
			.Any(write => !IsInThisAssignment(write) && !IsInConstructorOfOtherObjects(write));

		bool IsInThisAssignment(SyntaxNode write) => assignment.SyntaxTree == write.SyntaxTree && assignment.Span.Contains(write.Span);

		bool IsInConstructorOfOtherObjects(SyntaxNode write) =>
			write.FirstAncestorOrSelf<ConstructorDeclarationSyntax>() is ConstructorDeclarationSyntax other && other != constructor && !CallsConstructorOfThisClass(other);
	}

	bool IsChangedAfter(ISymbol value, ExpressionSyntax source, ConstructorDeclarationSyntax constructor) =>
		FindWrites(constructor, value).Any(write => write.SpanStart > source.Span.End || IsInLaterCode(write));

	IEnumerable<IdentifierNameSyntax> FindWrites(SyntaxNode node, ISymbol symbol) => node.DescendantNodes().OfType<IdentifierNameSyntax>()
		.Where(name => string.Equals(name.Identifier.ValueText, symbol.Name, StringComparison.Ordinal) && IsWritten(name) && SymbolEqualityComparer.Default.Equals(symbols.GetSymbol(name)?.OriginalDefinition, symbol.OriginalDefinition));
}