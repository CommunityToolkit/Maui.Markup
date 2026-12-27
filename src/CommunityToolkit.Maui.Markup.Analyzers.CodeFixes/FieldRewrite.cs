using System.Diagnostics.CodeAnalysis;
using CommunityToolkit.Maui.Markup.SourceGenerators;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace CommunityToolkit.Maui.Markup.Analyzers;

/// <summary>Turns constructor parameters and locals into fields, which the copy of the UI and the handlers of the constructor can reach</summary>
sealed class FieldRewrite(INamedTypeSymbol type, Compilation compilation, SourceChanges changes, CancellationToken cancellationToken)
{
	readonly CodeSymbols symbols = new(type, compilation, cancellationToken);
	readonly Dictionary<ConstructorDeclarationSyntax, ConstructorRewrite> rewrites = [];
	readonly Dictionary<ConstructorDeclarationSyntax, List<string>> assignments = [];
	readonly List<string> fields = [];
	readonly HashSet<string> takenNames = new(StringComparer.Ordinal);

	// The fields are declared next to the first constructor that needs one
	ConstructorRewrite? first;

	// Finding this out reads every field of the project
	bool? usesUnderscore;

	public ConstructorRewrite GetRewrite(ConstructorDeclarationSyntax constructor) =>
		rewrites.TryGetValue(constructor, out var rewrite) ? rewrite : rewrites[constructor] = new(compilation, constructor, changes, cancellationToken);

	public IReadOnlyList<string> GetAssignments(ConstructorDeclarationSyntax constructor) =>
		assignments.TryGetValue(constructor, out var added) ? added : [];

	public void AddFields() => first?.AddFields(fields);

	/// <summary>Adds the assignments at the start of every constructor that needs one, except <paramref name="excluded"/></summary>
	public void AddAssignments(ConstructorDeclarationSyntax? excluded = null)
	{
		foreach (var constructor in assignments.Keys.Where(constructor => constructor != excluded))
		{
			GetRewrite(constructor).AddAssignments(assignments[constructor], []);
		}
	}

	/// <summary>Stores each value in a field and gets how to use it, or nothing when a value can't be kept</summary>
	public bool TryKeep(IEnumerable<ISymbol> values, [NotNullWhen(true)] out Dictionary<ISymbol, string>? replacements)
	{
		replacements = null;
		var members = new Dictionary<ISymbol, string>(SymbolEqualityComparer.Default);
		var ordered = values.OrderBy(static value => value is IParameterSymbol parameter ? parameter.Ordinal : int.MaxValue)
			.ThenBy(static value => value.Locations.FirstOrDefault()?.SourceSpan.Start)
			.ToList();

		foreach (var value in ordered)
		{
			var member = value switch
			{
				IParameterSymbol parameter when TryKeepParameter(parameter, out var field) => field,
				ILocalSymbol local when TryKeepLocal(local, out var field) => field,
				_ => null
			};

			if (member is null)
			{
				return false;
			}

			members[value] = member;
		}

		replacements = members;
		return true;
	}

	/// <summary>Turns the declaration of a local view into the assignment of a new field, so that handlers always find the newest view</summary>
	public bool TryTurnIntoField(ILocalSymbol local)
	{
		if (local.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax(cancellationToken)
				is not VariableDeclaratorSyntax { Initializer: not null, Parent: VariableDeclarationSyntax { Variables.Count: 1, Parent: LocalDeclarationStatementSyntax statement } declaration } declarator
			|| statement.Modifiers.Count > 0
			|| statement.UsingKeyword.IsKind(SyntaxKind.UsingKeyword)
			|| declarator.FirstAncestorOrSelf<ConstructorDeclarationSyntax>() is not ConstructorDeclarationSyntax constructor
			|| !RunsForEveryObject(constructor)
			// One field would keep only the last view of the loop
			|| statement.Ancestors().TakeWhile(node => node != constructor).Any(static node => node is ForStatementSyntax or CommonForEachStatementSyntax or WhileStatementSyntax or DoStatementSyntax)
			|| !CanBeField(local.Type))
		{
			return false;
		}

		var rewrite = GetRewrite(constructor);
		var name = FindFreeName(local.Name);
		first ??= rewrite;
		fields.Add($"readonly {GetTypeOfField(rewrite, local, declarator)} {ConstructorRewrite.Escape(name)};");
		changes.Add(declaration.SyntaxTree, TextSpan.FromBounds(declaration.SpanStart, declarator.Identifier.Span.End), ConstructorRewrite.Escape(name));

		if (!string.Equals(name, local.Name, StringComparison.Ordinal))
		{
			var renames = new Dictionary<ISymbol, string>(SymbolEqualityComparer.Default) { [local] = ConstructorRewrite.Escape(name) };
			foreach (var (span, newText) in rewrite.FindReplacements(constructor, renames))
			{
				changes.Add(constructor.SyntaxTree, span, newText);
			}
		}

		return true;
	}

	/// <summary>The non-nullable fields and properties of the class without an initializer that the code assigns</summary>
	public IReadOnlyList<string> GetAssignedMembers(IEnumerable<SyntaxNode> code) =>
	[
		.. code.SelectMany(static node => node.DescendantNodesAndSelf(static child => child is not AnonymousFunctionExpressionSyntax))
			.OfType<IdentifierNameSyntax>()
			.Where(KeptValues.IsWritten)
			.Select(symbols.GetSymbol)
			.OfType<ISymbol>()
			.Where(member => member is { IsStatic: false } and (IFieldSymbol { Type: { IsReferenceType: true, NullableAnnotation: NullableAnnotation.NotAnnotated } } or IPropertySymbol { Type: { IsReferenceType: true, NullableAnnotation: NullableAnnotation.NotAnnotated } })
				&& SymbolEqualityComparer.Default.Equals(member.ContainingType, type)
				&& member.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax(cancellationToken) is VariableDeclaratorSyntax { Initializer: null } or PropertyDeclarationSyntax { Initializer: null, AccessorList.Accessors: [{ Body: null, ExpressionBody: null }, ..] })
			.Select(static member => member.Name)
			.Distinct(StringComparer.Ordinal)
	];

	static string GetAssignment(string field, string value)
	{
		var target = string.Equals(field, value, StringComparison.Ordinal) ? $"this.{ConstructorRewrite.Escape(field)}" : ConstructorRewrite.Escape(field);

		return $"{target} = {ConstructorRewrite.Escape(value)};";
	}

	static bool CanBeField(ITypeSymbol type) =>
		type is { IsAnonymousType: false, IsRefLikeType: false, TypeKind: not (TypeKind.Pointer or TypeKind.FunctionPointer or TypeKind.Error) };

	// Static and constant fields, and those that other classes see, often have a style of their own
	static IEnumerable<string> GetNamesOfPrivateFields(IEnumerable<SyntaxNode> members) => members.OfType<FieldDeclarationSyntax>()
		.Where(static field => !field.Modifiers.Any(static modifier => modifier.Kind() is SyntaxKind.PublicKeyword or SyntaxKind.ProtectedKeyword or SyntaxKind.InternalKeyword or SyntaxKind.StaticKeyword or SyntaxKind.ConstKeyword))
		.SelectMany(static field => field.Declaration.Variables)
		.Select(static variable => variable.Identifier.ValueText);

	static bool StartsWithUnderscore(string name) => name.StartsWith("_", StringComparison.Ordinal);

	static bool IsUnqualified(SimpleNameSyntax name) => name.Parent switch
	{
		MemberAccessExpressionSyntax access => access.Expression == name,
		QualifiedNameSyntax qualified => qualified.Left == name,
		AssignmentExpressionSyntax { Parent: InitializerExpressionSyntax } assignment => assignment.Left != name,
		MemberBindingExpressionSyntax or NameColonSyntax or NameEqualsSyntax => false,
		_ => true
	};

	// One field, which every constructor that doesn't call another one with this(...) assigns
	bool TryKeepParameter(IParameterSymbol parameter, [NotNullWhen(true)] out string? field)
	{
		field = null;

		if (!CanBeField(parameter.Type) || parameter.RefKind is RefKind.Ref or RefKind.Out)
		{
			return false;
		}

		var constructors = symbols.GetDeclarations<ConstructorDeclarationSyntax>(type.InstanceConstructors)
			.Where(static constructor => constructor.Initializer?.IsKind(SyntaxKind.ThisConstructorInitializer) is not true)
			.ToList();
		var parameters = constructors
			.Select(constructor => (Constructor: constructor, Parameter: symbols.GetDeclaredSymbol(constructor) is IMethodSymbol method
				? method.Parameters.FirstOrDefault(other => string.Equals(other.Name, parameter.Name, StringComparison.Ordinal) && SymbolEqualityComparer.Default.Equals(other.Type, parameter.Type))
				: null))
			.ToList();

		if (constructors.Count is 0 || parameters.Any(static pair => pair.Parameter is null))
		{
			return false;
		}

		var keptValues = new KeptValues(symbols);
		var keptMember = parameters.Select(pair => pair.Parameter is IParameterSymbol found ? keptValues.FindMember(found) : null).FirstOrDefault(static member => member is not null);
		var name = keptMember?.Name ?? FindFreeName(parameter.Name);

		foreach (var (constructor, found) in parameters)
		{
			if (found is not null && !string.Equals(keptValues.FindMember(found)?.Name, name, StringComparison.Ordinal))
			{
				if (IsAssigned(found, constructor))
				{
					return false;
				}

				AddAssignment(constructor, GetAssignment(name, parameter.Name));
			}
		}

		if (keptMember is null)
		{
			var declaring = constructors.First(constructor => constructor.ParameterList.Parameters.Any(syntax => string.Equals(syntax.Identifier.ValueText, parameter.Name, StringComparison.Ordinal)));
			first ??= GetRewrite(declaring);
			var typeSyntax = declaring.ParameterList.Parameters.First(syntax => string.Equals(syntax.Identifier.ValueText, parameter.Name, StringComparison.Ordinal)).Type;
			fields.Add($"readonly {typeSyntax} {ConstructorRewrite.Escape(name)};");
		}

		field = $"this.{ConstructorRewrite.Escape(name)}";
		return true;
	}

	// The local stays, and the field gets its value right after the declaration
	bool TryKeepLocal(ILocalSymbol local, [NotNullWhen(true)] out string? field)
	{
		field = null;

		if (local.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax(cancellationToken) is not SyntaxNode declaration
			|| declaration.FirstAncestorOrSelf<ConstructorDeclarationSyntax>() is not { Body: BlockSyntax body } constructor
			|| declaration.FirstAncestorOrSelf<StatementSyntax>(statement => statement.Parent == body) is not StatementSyntax statement
			|| !CanBeField(local.Type)
			|| !RunsForEveryObject(constructor)
			|| IsAssigned(local, constructor))
		{
			return false;
		}

		var rewrite = GetRewrite(constructor);
		var name = FindFreeName(local.Name);
		first ??= rewrite;
		fields.Add($"readonly {GetTypeOfField(rewrite, local, declaration)} {ConstructorRewrite.Escape(name)};");
		rewrite.AddStatementAfter(statement, GetAssignment(name, local.Name));

		field = $"this.{ConstructorRewrite.Escape(name)}";
		return true;
	}

	// Another constructor that doesn't call this one would leave the field null
	bool RunsForEveryObject(ConstructorDeclarationSyntax constructor) => symbols.GetDeclarations<ConstructorDeclarationSyntax>(type.InstanceConstructors)
		.All(other => other == constructor || other.Initializer?.IsKind(SyntaxKind.ThisConstructorInitializer) is true);

	// The field gets the value once, so a later assignment would leave it with the old one
	bool IsAssigned(ISymbol value, ConstructorDeclarationSyntax constructor) => constructor.DescendantNodes().OfType<IdentifierNameSyntax>()
		.Any(name => string.Equals(name.Identifier.ValueText, value.Name, StringComparison.Ordinal)
			&& KeptValues.IsWritten(name)
			&& SymbolEqualityComparer.Default.Equals(symbols.GetSymbol(name), value));

	void AddAssignment(ConstructorDeclarationSyntax constructor, string assignment)
	{
		if (!assignments.TryGetValue(constructor, out var added))
		{
			assignments.Add(constructor, added = []);
		}

		added.Add(assignment);
	}

	// var is nullable even when its value never is null
	string GetTypeOfField(ConstructorRewrite rewrite, ILocalSymbol local, SyntaxNode declaration)
	{
		var written = declaration switch
		{
			VariableDeclaratorSyntax { Parent: VariableDeclarationSyntax { Type: TypeSyntax type } } => type,
			SingleVariableDesignationSyntax { Parent: DeclarationExpressionSyntax { Type: TypeSyntax type } } => type,
			_ => null
		};

		if (written is { IsVar: false })
		{
			return written.ToString();
		}

		var isNeverNull = declaration is VariableDeclaratorSyntax { Initializer.Value: ExpressionSyntax value }
			&& rewrite.Model.GetTypeInfo(value, cancellationToken).Nullability.FlowState is NullableFlowState.NotNull;

		return rewrite.Display(isNeverNull ? local.Type.WithNullableAnnotation(NullableAnnotation.NotAnnotated) : local.Type);
	}

	// Named like the other fields of the class or project, and otherwise the next name that nothing in the class means
	string FindFreeName(string name)
	{
		var plain = name.TrimStart('_');
		var startsWithUnderscore = usesUnderscore ??= UsesUnderscore();
		var preferred = startsWithUnderscore ? $"_{plain}" : name;

		var candidate = startsWithUnderscore || IsFree(preferred) ? preferred : $"_{plain}";
		for (var number = 1; !IsFree(candidate); number++)
		{
			candidate = FormattableString.Invariant($"{preferred}{number}");
		}

		takenNames.Add(candidate);
		return candidate;
	}

	// In many projects a private field without the underscore is a build error (IDE1006), so a class without private fields follows the rest of the project
	bool UsesUnderscore()
	{
		var fieldsOfClass = GetNamesOfPrivateFields(symbols.GetClassDeclarations().SelectMany(static declaration => declaration.Members)).ToList();
		if (fieldsOfClass.Count > 0)
		{
			return fieldsOfClass.Any(StartsWithUnderscore);
		}

		// Fix All compiles the project again for each class, and reading the syntax is much faster than creating every symbol again
		var fieldsOfProject = GetNamesOfPrivateFields(compilation.SyntaxTrees.Where(tree => !symbols.IsGeneratedFile(tree))
			.SelectMany(tree => tree.GetRoot(cancellationToken).DescendantNodes(static node => node is CompilationUnitSyntax or BaseNamespaceDeclarationSyntax or TypeDeclarationSyntax))).ToList();

		return fieldsOfProject.Count(StartsWithUnderscore) > fieldsOfProject.Count / 2;
	}

	// A new field must not hide a member or a type that the class means by this name
	bool IsFree(string name)
	{
		if (takenNames.Contains(name)
			|| name.Length is 0
			|| string.Equals(type.Name, name, StringComparison.Ordinal)
			|| type.TypeParameters.Any(parameter => string.Equals(parameter.Name, name, StringComparison.Ordinal)))
		{
			return false;
		}

		for (var current = type; current is not null; current = current.BaseType)
		{
			if (current.GetMembers(name).Any(member => SymbolEqualityComparer.Default.Equals(current, type) || member.DeclaredAccessibility is not Accessibility.Private))
			{
				return false;
			}
		}

		return !symbols.GetClassDeclarations()
			.SelectMany(static declaration => declaration.DescendantNodes().OfType<SimpleNameSyntax>())
			.Any(use => string.Equals(use.Identifier.ValueText, name, StringComparison.Ordinal)
				&& IsUnqualified(use)
				&& symbols.GetSymbol(use) is ISymbol symbol and not (ILocalSymbol or IParameterSymbol or IRangeVariableSymbol or ILabelSymbol)
				&& !IsMemberOfNestedType(use, symbol));
	}

	// A nested type finds its own members first, so a new field of the class around it doesn't hide them
	bool IsMemberOfNestedType(SyntaxNode use, ISymbol symbol)
	{
		foreach (var declaration in use.Ancestors().OfType<BaseTypeDeclarationSyntax>())
		{
			if (symbols.GetDeclaredSymbol(declaration) is not INamedTypeSymbol nestedType || SymbolEqualityComparer.Default.Equals(nestedType.OriginalDefinition, type.OriginalDefinition))
			{
				return false;
			}

			for (var current = nestedType; current is not null; current = current.BaseType)
			{
				if (SymbolEqualityComparer.Default.Equals(current.OriginalDefinition, symbol.ContainingType?.OriginalDefinition))
				{
					return true;
				}
			}
		}

		return false;
	}
}