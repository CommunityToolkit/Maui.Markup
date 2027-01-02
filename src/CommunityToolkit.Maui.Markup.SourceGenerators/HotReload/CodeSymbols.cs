using System.Collections.Concurrent;
using System.Collections.Immutable;
using System.Runtime.CompilerServices;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CommunityToolkit.Maui.Markup.SourceGenerators;

/// <summary>Finds the symbols and types in the code of a class and its base classes</summary>
/// <remarks>
/// A source generator doesn't see what other generators add, such as the commands of the MVVM Toolkit and the names in XAML, but an analyzer does.
/// So members from generated files count as unknown here. Otherwise the two would judge the same constructor differently.
/// </remarks>
sealed class CodeSymbols(INamedTypeSymbol type, Compilation compilation, CancellationToken token)
{
	const string bindablePropertySuffix = "Property";

	static readonly string[] layoutsWithAttachedProperties = ["Grid", "AbsoluteLayout", "FlexLayout", "BindableLayout"];
	static readonly string[] generatedFileEndings = [".g.cs", ".g.i.cs", ".sg.cs", ".generated.cs"];
	static readonly ConditionalWeakTable<Compilation, ProjectSearches> projects = new();

	readonly Dictionary<SyntaxTree, SemanticModel> models = [];
	readonly Dictionary<SyntaxTree, bool> generatedFiles = [];
	readonly HashSet<ISymbol> localsBeingRead = new(SymbolEqualityComparer.Default);
	readonly ProjectSearches projectSearches = projects.GetValue(compilation, static compilation => new(compilation));

	public INamedTypeSymbol Type => type;

	public string NameOfType { get; } = type.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat);

	public static bool IsMauiSymbol(ISymbol symbol) => symbol.ContainingType is INamedTypeSymbol containingType && ValueKinds.IsInMauiAssembly(containingType);

	public SemanticModel GetModel(SyntaxNode node)
	{
		if (!models.TryGetValue(node.SyntaxTree, out var model))
		{
#pragma warning disable RS1030 // The code can come from any file of the class, or of a base class
			models[node.SyntaxTree] = model = compilation.GetSemanticModel(node.SyntaxTree);
#pragma warning restore RS1030
		}

		return model;
	}

	/// <summary>Returns null when only generated code declares the symbol, and the likeliest symbol when an argument doesn't resolve</summary>
	public ISymbol? GetSymbol(SyntaxNode node)
	{
		var info = GetModel(node).GetSymbolInfo(node, token);
		var symbol = info.Symbol ?? FindCandidate(node, info);

		return symbol is null || IsGenerated(symbol) ? null : symbol;
	}

	/// <summary>The method of a fluent call. C# finds none after <c>this.Bind(TitleProperty, static (ViewModel vm) => vm.Title)</c> when another generator adds Title, because that call has no type then</summary>
	public IMethodSymbol? FindFluentMethod(InvocationExpressionSyntax call)
	{
		if (GetSymbol(call) is ISymbol symbol)
		{
			return symbol as IMethodSymbol;
		}

		if (call.Expression is not MemberAccessExpressionSyntax { Expression: InvocationExpressionSyntax earlierCall } access || FindType(earlierCall) is not ITypeSymbol receiver)
		{
			return null;
		}

		var argumentCount = call.ArgumentList.Arguments.Count;
		var methods = GetModel(call).LookupSymbols(call.SpanStart, receiver, access.Name.Identifier.ValueText, includeReducedExtensionMethods: true).OfType<IMethodSymbol>().ToImmutableArray();

		// Margins(left: 4) leaves out parameters, so no method has to have as many as the call has arguments
		return methods.FirstOrDefault(method => method.Parameters.Length == argumentCount) ?? methods.FirstOrDefault();
	}

	public ISymbol? GetDeclaredSymbol(SyntaxNode node) => GetModel(node).GetDeclaredSymbol(node, token);

	public object? GetConstantValue(ExpressionSyntax expression) => GetModel(expression).GetConstantValue(expression, token).Value;

	public ITypeSymbol? GetDeclaredType(TypeSyntax node) => GetModel(node).GetTypeInfo(node, token).Type;

	public ValueKind GetKind(ExpressionSyntax expression) => GetKind(FindType(expression));

	public ValueKind GetKind(ISymbol symbol) => symbol switch
	{
		ILocalSymbol local => GetKind(FindType(local)),
		IParameterSymbol parameter => GetKind(parameter.Type),
		IFieldSymbol field => GetKind(field.Type),
		IPropertySymbol property => GetKind(property.Type),
		_ => ValueKind.State
	};

	public ITypeSymbol? GetTypeOf(ExpressionSyntax expression) => FindType(expression);

	/// <summary>Whether the expression is one object with bindable properties. The kind of a collection of views is <see cref="ValueKind.View"/> too</summary>
	public bool IsBindableObject(ExpressionSyntax expression) => IsBindableObject(FindType(expression));

	public static bool IsBindableObject(ITypeSymbol? type) => IsOrDerivesFrom(type, "BindableObject");

	/// <summary>Whether the type is the .NET MAUI class, or derives from it</summary>
	public static bool IsOrDerivesFrom(ITypeSymbol? type, string nameOfMauiClass) => type is ITypeParameterSymbol parameter
		? parameter.ConstraintTypes.Any(constraint => IsOrDerivesFrom(constraint, nameOfMauiClass))
		: GetTypeAndBaseTypes(type).Any(current => string.Equals(current.Name, nameOfMauiClass, StringComparison.Ordinal) && ValueKinds.IsInMauiAssembly(current));

	public static IEnumerable<INamedTypeSymbol> GetTypeAndBaseTypes(ITypeSymbol? type)
	{
		for (var current = type as INamedTypeSymbol; current is not null; current = current.BaseType)
		{
			yield return current;
		}
	}

	/// <summary>What the method or local function returns. A lambda inside it returns something else</summary>
	public static IEnumerable<ExpressionSyntax> GetReturnedExpressions(SyntaxNode function) => GetArrow(function) is ArrowExpressionClauseSyntax arrow
		? [arrow.Expression]
		: function.DescendantNodes(node => node == function || node is not (AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax))
			.OfType<ReturnStatementSyntax>()
			.Select(static statement => statement.Expression)
			.OfType<ExpressionSyntax>();

	public static IEnumerable<IMethodSymbol> GetOverriddenMethods(IMethodSymbol method)
	{
		for (var current = method.OverriddenMethod; current is not null; current = current.OverriddenMethod)
		{
			yield return current.OriginalDefinition;
		}
	}

	/// <summary>The layout that gets a child from <c>layout.Children.Add(view);</c>, <c>layout.Add(view);</c> or <c>layout.Children(view);</c></summary>
	public ExpressionSyntax? FindLayoutOfNewChild(InvocationExpressionSyntax call)
	{
		if (ObjectReferenceFinder.GetNameOfMember(call.Expression)?.Identifier.ValueText is not ("Add" or "Insert" or "Children")
			|| ObjectReferenceFinder.GetObjectOfMember(call.Expression) is not ExpressionSyntax target)
		{
			return null;
		}

		var layout = ObjectReferenceFinder.GetNameOfMember(target)?.Identifier.ValueText is "Children" ? ObjectReferenceFinder.GetObjectOfMember(target) ?? target : target;

		return IsOrDerivesFrom(FindType(layout), "Layout") ? layout : null;
	}

	/// <summary>The Add method that <c>{ label, 0, 1 }</c> calls in a collection initializer</summary>
	public IMethodSymbol? FindAddMethod(InitializerExpressionSyntax element) => GetModel(element).GetCollectionInitializerSymbolInfo(element, token).Symbol as IMethodSymbol;

	/// <summary>Text for <c>Label.TextProperty</c>, and null for everything else</summary>
	public string? FindNameOfBindableProperty(ExpressionSyntax expression) =>
		expression is SimpleNameSyntax or MemberAccessExpressionSyntax && GetSymbol(expression) is ISymbol { IsStatic: true } symbol && IsBindableProperty(symbol)
			? symbol.Name.Substring(0, symbol.Name.Length - bindablePropertySuffix.Length)
			: null;

	/// <summary>The property that the class inherits from .NET MAUI</summary>
	public IPropertySymbol? FindMauiProperty(string name) => GetTypeAndBaseTypes().SelectMany(current => current.GetMembers(name)).OfType<IPropertySymbol>().FirstOrDefault(IsMauiSymbol);

	/// <summary>The public field for a property of a view, such as <c>Label.TextProperty</c></summary>
	public ISymbol? FindBindableProperty(ITypeSymbol? view, string property) => GetTypeAndBaseTypes(view)
		.SelectMany(current => current.GetMembers($"{property}{bindablePropertySuffix}"))
		.FirstOrDefault(member => IsBindableProperty(member) && compilation.IsSymbolAccessibleWithin(member, type));

	/// <summary>Such as <c>Grid.RowProperty</c> for "Row". Null when no layout of .NET MAUI has an attached property with this name</summary>
	public ISymbol? FindAttachedProperty(string property) => layoutsWithAttachedProperties
		.Select(name => compilation.GetTypeByMetadataName($"Microsoft.Maui.Controls.{name}"))
		// A Grid also has RowSpacing, which isn't attached
		.Where(layout => layout?.GetMembers($"Set{property}").Any(static member => member.IsStatic) is true)
		.Select(layout => FindBindableProperty(layout, property))
		.FirstOrDefault(static found => found is not null);

	/// <summary>The view and the property of <c>Grid.SetRow(label, 1)</c> and <c>grid.SetRow(label, 1)</c></summary>
	public (ExpressionSyntax View, string Property)? FindAttachedSetter(InvocationExpressionSyntax call)
	{
		if (GetSymbol(call) is not IMethodSymbol { Parameters: [IParameterSymbol view, _] } method || !method.Name.StartsWith("Set", StringComparison.Ordinal))
		{
			return null;
		}

		var property = method.Name.Substring("Set".Length);
		var arguments = call.ArgumentList.Arguments;
		var argumentOfView = arguments.FirstOrDefault(argument => string.Equals(argument.NameColon?.Name.Identifier.ValueText, view.Name, StringComparison.Ordinal)) ?? arguments.FirstOrDefault();

		return argumentOfView is not null && SymbolEqualityComparer.Default.Equals(FindAttachedProperty(property)?.ContainingType, method.ContainingType)
			? (argumentOfView.Expression, property)
			: null;
	}

	/// <summary>Whether the code of the symbol is in this project. An IDE also shows the code of the projects that this one references</summary>
	public bool IsInThisProject(ISymbol symbol) => symbol.DeclaringSyntaxReferences.Any(IsInThisProject);

	/// <summary>Whether the class or one of its base classes declares the member</summary>
	public bool IsOwnMember(ISymbol member) =>
		GetTypeAndBaseTypes().Any(current => SymbolEqualityComparer.Default.Equals(current.OriginalDefinition, member.ContainingType?.OriginalDefinition));

	public IEnumerable<INamedTypeSymbol> GetTypeAndBaseTypes() => GetTypeAndBaseTypes(type);

	/// <summary>The code of the class and of its base classes, as far as it is in this project</summary>
	public IEnumerable<ClassDeclarationSyntax> GetDeclarationsWithBaseTypes(INamedTypeSymbol current) =>
		GetTypeAndBaseTypes(current).SelectMany(declared => GetDeclarations<ClassDeclarationSyntax>([declared.OriginalDefinition]));

	/// <summary>The declarations that the developer wrote, always in the same order</summary>
	public IEnumerable<T> GetDeclarations<T>(IEnumerable<ISymbol> symbols) where T : SyntaxNode => symbols
		.SelectMany(static symbol => (symbol is IMethodSymbol { PartialImplementationPart: IMethodSymbol implementation } ? implementation : symbol).DeclaringSyntaxReferences)
		.Where(reference => IsInThisProject(reference) && !IsGeneratedFile(reference.SyntaxTree))
		.Select(reference => reference.GetSyntax(token))
		.OfType<T>()
		.OrderBy(static declaration => declaration.SyntaxTree.FilePath, StringComparer.Ordinal)
		.ThenBy(static declaration => declaration.SpanStart);

	/// <summary>Whether the local gets a new object of a class of this project, such as a view model. A second one would start without the data that the first one loaded</summary>
	public bool CreatesObjectOfApp(ILocalSymbol local) => GetDeclarations<VariableDeclaratorSyntax>([local])
		.Any(declaration => declaration.Initializer?.Value is BaseObjectCreationExpressionSyntax creation
			&& GetSymbol(creation) is IMethodSymbol { ContainingType: INamedTypeSymbol created }
			&& GetDeclarations<TypeDeclarationSyntax>([created.OriginalDefinition]).Any());

	public IEnumerable<ClassDeclarationSyntax> GetClassDeclarations() => GetDeclarations<ClassDeclarationSyntax>([type.OriginalDefinition]);

	public MethodDeclarationSyntax? FindDeclaration(IMethodSymbol method) => GetDeclarations<MethodDeclarationSyntax>([method.OriginalDefinition]).FirstOrDefault();

	/// <summary>The files that the developer wrote and that contain the text and the name</summary>
	public IEnumerable<SyntaxNode> GetFilesWith(string text, string name = "") => projectSearches.FilesWithText
		.GetOrAdd(text, searched => [.. compilation.SyntaxTrees.Where(tree => HasText(tree, searched) && !IsGeneratedFile(tree))])
		.Where(tree => HasText(tree, name))
		.Select(tree => tree.GetRoot(token));

	/// <summary>Whether the generated part of the class can contain the call</summary>
	public bool CanCompile(string call)
	{
		var declaration = GetClassDeclarations().First();
		// C# knows no "this" at the start of the class, where the names of every member can be used
		var callWithoutThis = SyntaxFactory.ParseExpression(call.Replace($"({ObjectReference.Page}.", $"(default({type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)})."));

		return GetModel(declaration).GetSpeculativeSymbolInfo(declaration.OpenBraceToken.Span.End, callWithoutThis, SpeculativeBindingOption.BindAsExpression).Symbol is not null;
	}

	/// <summary>Whether the object is one of this class or of a class that derives from it</summary>
	public bool IsOfThisClass(ExpressionSyntax expression) => IsThisClassOrDerived(GetModel(expression).GetTypeInfo(expression, token).Type);

	/// <summary>Whether the code is in a class that derives from this one</summary>
	public bool IsInDerivedClass(SyntaxNode code) =>
		code.FirstAncestorOrSelf<ClassDeclarationSyntax>() is ClassDeclarationSyntax declaration
		&& GetDeclaredSymbol(declaration) is INamedTypeSymbol declared
		&& IsThisClassOrDerived(declared.BaseType);

	/// <summary>The fields and properties of the class that have an initializer</summary>
	public IEnumerable<(SyntaxNode Declaration, ExpressionSyntax Value)> GetInitializers()
	{
		foreach (var member in GetClassDeclarations().SelectMany(static declaration => declaration.Members))
		{
			foreach (var variable in (member as FieldDeclarationSyntax)?.Declaration.Variables ?? default)
			{
				if (variable.Initializer is EqualsValueClauseSyntax { Value: ExpressionSyntax value })
				{
					yield return (variable, value);
				}
			}

			if (member is PropertyDeclarationSyntax { Initializer.Value: ExpressionSyntax initialValue })
			{
				yield return (member, initialValue);
			}
		}
	}

	/// <summary>The method that a virtual call runs on an object of this class</summary>
	public IMethodSymbol GetImplementation(IMethodSymbol method) => GetTypeAndBaseTypes()
		.SelectMany(current => current.GetMembers(method.Name).OfType<IMethodSymbol>())
		.FirstOrDefault(candidate => GetOverriddenMethods(candidate).Contains(method.OriginalDefinition, SymbolEqualityComparer.Default)) ?? method;

	/// <summary>The members that a call of an interface, abstract or virtual member of this project can run</summary>
	public IEnumerable<ISymbol> GetImplementations(ISymbol member)
	{
		if (!(member.IsAbstract || member.IsVirtual || member.IsOverride) || member is not (IMethodSymbol or IPropertySymbol) || !IsInThisProject(member))
		{
			return [];
		}

		return projectSearches.Implementations.GetOrAdd(member, searched =>
		[
			.. projectSearches.Classes.Value
				.SelectMany(declared => FindImplementationsIn(declared, searched))
				.OfType<ISymbol>()
				.Select(static implementation => implementation.OriginalDefinition)
		]);

		static IEnumerable<ISymbol?> FindImplementationsIn(INamedTypeSymbol declared, ISymbol member) => member.ContainingType.TypeKind is TypeKind.Interface
			? declared.AllInterfaces
				.Where(contract => SymbolEqualityComparer.Default.Equals(contract.OriginalDefinition, member.ContainingType))
				.SelectMany(contract => contract.GetMembers(member.Name))
				.Where(other => SymbolEqualityComparer.Default.Equals(other.OriginalDefinition, member))
				.Select(declared.FindImplementationForInterfaceMember)
			: GetTypeAndBaseTypes(declared.BaseType).Any(baseClass => SymbolEqualityComparer.Default.Equals(baseClass.OriginalDefinition, member.ContainingType))
				// The first GetMembers of a class makes Roslyn read all of its members, so only the derived classes get one
				? declared.GetMembers(member.Name).Where(other => Overrides(other, member))
				: [];

		static bool Overrides(ISymbol candidate, ISymbol member)
		{
			for (var current = candidate; current is not null; current = GetOverridden(current))
			{
				if (!ReferenceEquals(current, candidate) && SymbolEqualityComparer.Default.Equals(current.OriginalDefinition, member))
				{
					return true;
				}
			}

			return false;
		}

		static ISymbol? GetOverridden(ISymbol member) => member switch
		{
			IMethodSymbol method => method.OverriddenMethod,
			IPropertySymbol property => property.OverriddenProperty,
			_ => null
		};
	}

	public bool IsGeneratedFile(SyntaxTree tree)
	{
		if (!generatedFiles.TryGetValue(tree, out var isGenerated))
		{
			generatedFiles[tree] = isGenerated =
				generatedFileEndings.Any(ending => tree.FilePath.EndsWith(ending, StringComparison.OrdinalIgnoreCase))
				|| tree.GetRoot(token).GetLeadingTrivia().Any(static trivia =>
					trivia.IsKind(SyntaxKind.SingleLineCommentTrivia) && trivia.ToString().IndexOf("<auto-generated", StringComparison.OrdinalIgnoreCase) >= 0);
		}

		return isGenerated;
	}

	static bool IsBindableProperty(ISymbol symbol) =>
		symbol is { IsStatic: true } and (IFieldSymbol { Type.Name: "BindableProperty" } or IPropertySymbol { Type.Name: "BindableProperty" })
		&& symbol.Name.EndsWith(bindablePropertySuffix, StringComparison.Ordinal);

	static ArrowExpressionClauseSyntax? GetArrow(SyntaxNode function) => function switch
	{
		BaseMethodDeclarationSyntax method => method.ExpressionBody,
		LocalFunctionStatementSyntax local => local.ExpressionBody,
		_ => null
	};

	static IEnumerable<ISymbol> GetMembersWithInherited(ITypeSymbol owner, string name)
	{
		for (var current = owner; current is not null; current = current.BaseType)
		{
			foreach (var member in current.GetMembers(name))
			{
				yield return member;
			}
		}
	}

	static ISymbol? FindCandidate(SyntaxNode node, SymbolInfo info)
	{
		if (node is not InvocationExpressionSyntax call)
		{
			return info.CandidateSymbols.FirstOrDefault();
		}

		var argumentCount = call.ArgumentList.Arguments.Count;
		return info.CandidateSymbols.OfType<IMethodSymbol>().FirstOrDefault(method => method.Parameters.Length == argumentCount) ?? info.CandidateSymbols.FirstOrDefault();
	}

	bool IsThisClassOrDerived(ITypeSymbol? current)
	{
		while (current is not null && !SymbolEqualityComparer.Default.Equals(current.OriginalDefinition, type.OriginalDefinition))
		{
			current = current.BaseType;
		}

		return current is not null;
	}

	ValueKind GetKind(ITypeSymbol? found) => found is null || IsGenerated(found) ? ValueKind.State : ValueKinds.GetKind(found);

	ITypeSymbol? FindType(ILocalSymbol local)
	{
		if (local.Type is not IErrorTypeSymbol)
		{
			return local.Type;
		}

		// While the developer types, two locals can depend on each other
		if (local.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax(token) is not VariableDeclaratorSyntax { Initializer.Value: ExpressionSyntax value } || !localsBeingRead.Add(local))
		{
			return null;
		}

		var found = FindType(value);
		localsBeingRead.Remove(local);

		return found;
	}

	ITypeSymbol? FindType(ExpressionSyntax expression) => expression switch
	{
		ParenthesizedExpressionSyntax parenthesized => FindType(parenthesized.Expression),
		PostfixUnaryExpressionSyntax suppression when suppression.IsKind(SyntaxKind.SuppressNullableWarningExpression) => FindType(suppression.Operand),
		AssignmentExpressionSyntax assignment => FindType(assignment.Right),
		CastExpressionSyntax cast => GetDeclaredType(cast.Type),
		ObjectCreationExpressionSyntax creation => GetDeclaredType(creation.Type),
		InvocationExpressionSyntax call => FindReturnType(call),
		IdentifierNameSyntax name when GetSymbol(name) is not ISymbol => null,
		IdentifierNameSyntax name when GetSymbol(name) is ILocalSymbol local => FindType(local),
		MemberAccessExpressionSyntax access => FindMemberType(access),
		_ => GetModel(expression).GetTypeInfo(expression, token) is var info && info.Type is ITypeSymbol known and not IErrorTypeSymbol ? known : info.ConvertedType
	};

	// A fluent method returns the object that it was called on. That also gives the type when an argument doesn't resolve
	ITypeSymbol? FindReturnType(InvocationExpressionSyntax call)
	{
		var isResolved = GetModel(call).GetSymbolInfo(call, token).Symbol is not null;
		var method = GetSymbol(call) as IMethodSymbol;
		if (method is not null && (isResolved || method.OriginalDefinition.ReturnType is not ITypeParameterSymbol) && method.ReturnType is not IErrorTypeSymbol)
		{
			return method.ReturnType;
		}

		return call.Expression is MemberAccessExpressionSyntax access ? FindType(access.Expression) : null;
	}

	ITypeSymbol? FindMemberType(MemberAccessExpressionSyntax access)
	{
		var member = GetSymbol(access);
		if (member is null && FindType(access.Expression) is ITypeSymbol owner)
		{
			member = GetMembersWithInherited(owner, access.Name.Identifier.ValueText).FirstOrDefault(candidate => !IsGenerated(candidate));
		}

		return member switch
		{
			IPropertySymbol property => property.Type,
			IFieldSymbol field => field.Type,
			_ => null
		};
	}

	bool HasText(SyntaxTree tree, string text) => tree.GetText(token).ToString().Contains(text);

	bool IsInThisProject(SyntaxReference reference) => compilation.ContainsSyntaxTree(reference.SyntaxTree);

	bool IsGenerated(ISymbol symbol)
	{
		var definition = ((symbol as IMethodSymbol)?.ReducedFrom ?? symbol).OriginalDefinition;

		return IsInThisProject(definition) && definition.DeclaringSyntaxReferences.All(reference => IsGeneratedFile(reference.SyntaxTree));
	}

	/// <summary>What the searches through the whole project find. Every page of a compilation shares it, so that each search runs once after an edit, and only when a page needs it</summary>
	sealed class ProjectSearches(Compilation compilation)
	{
		public ConcurrentDictionary<string, ImmutableArray<SyntaxTree>> FilesWithText { get; } = new(StringComparer.Ordinal);

		public Lazy<ImmutableArray<INamedTypeSymbol>> Classes { get; } = new(() => FindClasses(compilation.Assembly.GlobalNamespace));

		public ConcurrentDictionary<ISymbol, ImmutableArray<ISymbol>> Implementations { get; } = new(SymbolEqualityComparer.Default);

		static ImmutableArray<INamedTypeSymbol> FindClasses(INamespaceOrTypeSymbol container) =>
		[
			.. (container is INamespaceSymbol ? container.GetMembers().OfType<INamespaceOrTypeSymbol>() : container.GetTypeMembers())
				.SelectMany(static member => member is INamedTypeSymbol { TypeKind: TypeKind.Class or TypeKind.Struct } declared
					? FindClasses(declared).Insert(0, declared)
					: FindClasses(member))
		];
	}
}