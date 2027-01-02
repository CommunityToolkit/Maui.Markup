// The Analyzers project compiles the files of this folder too, so that the generator and the analyzer can never disagree
using System.Collections.Immutable;
using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CommunityToolkit.Maui.Markup.SourceGenerators;

/// <summary>Finds what to run again after a Hot Reload for a class with <c>[RebuildOnHotReload]</c></summary>
/// <remarks>
/// <see cref="StatementReader"/> reads what each statement of a constructor does, <see cref="UiStatements"/> picks those that build the UI,
/// <see cref="RebuildChecks"/> finds the reasons why they can't run again, and <see cref="CopyWriter"/> writes them for the generated code.
/// <see cref="LifecycleMethods"/> finds the methods of .NET MAUI that run again too, such as <c>OnAppearing</c>. <see cref="ValuesOfOtherCode"/> finds what the new views take over from the old ones:
/// it reads the UI code with <see cref="ViewSettings"/> and <see cref="UiCode"/>, and <see cref="StartValues"/> notices an edit of a start value
/// </remarks>
sealed class RebuildAnalysis
{
	public const string AttributeName = "CommunityToolkit.Maui.Markup.RebuildOnHotReloadAttribute";

	static readonly RebuildResult inheritedRebuild = new(null, null, InheritsRebuild: true);
	static readonly RebuildResult problemInBaseClass = new(null, null);

	readonly INamedTypeSymbol type;
	readonly Compilation compilation;
	readonly CancellationToken token;
	readonly CodeSymbols symbols;
	readonly KeptValues keptValues;
	readonly ObjectReferenceFinder references;
	readonly LifecycleMethods lifecycle;

	RebuildAnalysis(INamedTypeSymbol type, Compilation compilation, CancellationToken token)
	{
		this.type = type;
		this.compilation = compilation;
		this.token = token;
		symbols = new(type, compilation, token);
		keptValues = new(symbols);
		references = new(symbols, keptValues);
		lifecycle = new(symbols, references);
	}

	public static RebuildResult Analyze(INamedTypeSymbol type, Compilation compilation, CancellationToken token) =>
		new RebuildAnalysis(type, compilation, token).Analyze();

	/// <summary>Whether another file can add members and an interface to the class</summary>
	public static bool CanGetGeneratedCode(INamedTypeSymbol type, CancellationToken token) =>
		!type.IsStatic && GetTypeAndContainingTypes(type).All(current => !current.IsFileLocal && !IsNotPartial(current, token));

	/// <summary>Whether a base class has a generated <c>__RebuildContent</c> that the class can call</summary>
	public static bool InheritsGeneratedCode(INamedTypeSymbol type, Compilation compilation, CancellationToken token)
	{
		for (var current = type.BaseType; current is not null; current = current.BaseType)
		{
			if (SymbolEqualityComparer.Default.Equals(current.ContainingAssembly, compilation.Assembly)
				? HasAttribute(current) && CanGetGeneratedCode(current, token)
				: !current.GetMembers("__RebuildContent").IsEmpty)
			{
				return true;
			}
		}

		return false;
	}

	public static bool HasAttribute(INamedTypeSymbol type) => type.GetAttributes().Any(static attribute => attribute.AttributeClass?.ToDisplayString() is AttributeName);

	/// <summary>The hidden method that a derived class calls to rebuild the Content of this class. The names of two classes never collide</summary>
	public static string GetNameOfRebuildMethod(INamedTypeSymbol type)
	{
		var fullName = GetFullName(type);

		return $"__RebuildContent_{new string([.. fullName.Select(static character => char.IsLetterOrDigit(character) ? character : '_')])}_{GetHash(fullName)}";
	}

	public static string GetFullName(INamedTypeSymbol type) =>
		type.OriginalDefinition.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat.WithGlobalNamespaceStyle(SymbolDisplayGlobalNamespaceStyle.Omitted));

	// FNV-1a, because string.GetHashCode differs between processes
	public static string GetHash(string text) =>
		text.Aggregate(2166136261u, static (value, character) => unchecked((value ^ character) * 16777619u)).ToString("x8", CultureInfo.InvariantCulture);

	static bool SetsContent(ImmutableArray<StatementFacts> statements) => statements.Any(static statement => statement.SetsContent);

	static IEnumerable<INamedTypeSymbol> GetTypeAndContainingTypes(INamedTypeSymbol type)
	{
		for (var current = type; current is not null; current = current.ContainingType)
		{
			yield return current;
		}
	}

	static bool IsNotPartial(INamedTypeSymbol current, CancellationToken token) => current.DeclaringSyntaxReferences
		.Select(reference => reference.GetSyntax(token))
		.OfType<TypeDeclarationSyntax>()
		.Any(static declaration => !declaration.Modifiers.Any(SyntaxKind.PartialKeyword));

	static IEnumerable<SyntaxNode> GetStatements(ConstructorDeclarationSyntax constructor) => constructor.ExpressionBody is ArrowExpressionClauseSyntax arrow
		? [arrow.Expression]
		: constructor.Body?.Statements ?? Enumerable.Empty<SyntaxNode>();

	// readonly Label title = new(); is never seen when the constructor always assigns title
	static ImmutableArray<StatementFacts> AddInitializers(ImmutableArray<StatementFacts> initializers, ImmutableArray<StatementFacts> statements)
	{
		var assignedPlaces = new HashSet<string>(statements
			.Where(static statement => statement.Node is AssignmentExpressionSyntax or ExpressionStatementSyntax { Expression: AssignmentExpressionSyntax })
			.SelectMany(static statement => statement.Changes)
			.Where(static change => change.Site == change.Call && change.Site is AssignmentExpressionSyntax)
			.Select(static change => change.AssignedPlace)
			.OfType<string>());

		return [.. initializers.Where(initializer => !initializer.Assignments.Any(assignment => assignedPlaces.Contains(assignment.Place))), .. statements];
	}

	static ImmutableArray<ImmutableArray<StatementFacts>> AddMethod(ImmutableArray<ImmutableArray<StatementFacts>> constructors, StatementFacts method, bool runsFirst) =>
		[.. constructors.Select(statements => statements.Insert(runsFirst ? statements.Count(static statement => statement.Constructor is null) : statements.Length, method))];

	// Also in a lambda or a catch
	static bool IsDeclaredIn(SyntaxNode node, ISymbol value) =>
		value.DeclaringSyntaxReferences.Any(declaration => declaration.SyntaxTree == node.SyntaxTree && node.Span.Contains(declaration.Span));

	static bool CanShareMember(SyntaxNode first, SyntaxNode second) =>
		first.SyntaxTree == second.SyntaxTree && (first is not ConstructorDeclarationSyntax || second is not ConstructorDeclarationSyntax || first == second);

	Location FindFirstDifference(RebuildCopy first, RebuildCopy second, UiStatements uiOfSecond)
	{
		var statementsOfFirst = first.Parts.SelectMany(static part => part.Statements).Select(CopyWriter.GetTokenText);
		var statementsOfSecond = second.Parts.SelectMany(static part => part.Statements).Select(CopyWriter.GetTokenText);
		var countOfEqualStatements = statementsOfFirst.Zip(statementsOfSecond, static (one, other) => string.Equals(one, other, StringComparison.Ordinal)).TakeWhile(static areEqual => areEqual).Count();
		var nodes = uiOfSecond.Copied.Select(static statement => statement.Node).ToList();

		return references.GetLocation(nodes[Math.Min(countOfEqualStatements, nodes.Count - 1)]);
	}

	RebuildResult Analyze()
	{
		var constructors = ReadConstructors();
		StatementFacts? onHandlerChanging = null;
		if (!constructors.Any(SetsContent))
		{
			var baseClass = FindBaseClassWithContent();
			if (FindMethodThatBuildsContent(baseClass) is (StatementFacts method, bool runsFirst))
			{
				constructors = AddMethod(constructors, method, runsFirst);
				onHandlerChanging = lifecycle.ReadOnHandlerChangingThatRuns(symbols.GetDeclaredSymbol(method.Node));
			}
			else if (baseClass is not null)
			{
				return AnalyzeChangesOfBaseContent(constructors, baseClass);
			}
			else
			{
				return Fail(RebuildFailureReason.NoContent);
			}
		}

		return FindUnsupportedDeclaration() ?? CreateCopy([.. constructors.Where(SetsContent)], baseClass: null, placesOfBaseClass: [], methodsOfBaseClass: [], onHandlerChanging);
	}

	RebuildResult Fail(RebuildFailureReason reason, params ImmutableArray<string> details) =>
		new(null, new(reason, GetAttributedDeclaration().Identifier.GetLocation(), [symbols.NameOfType, .. details]));

	RebuildResult? FindUnsupportedDeclaration()
	{
		if (GetTypeAndContainingTypes(type).Any(static current => current.IsFileLocal))
		{
			return Fail(RebuildFailureReason.FileLocalClass);
		}

		return GetTypeAndContainingTypes(type).FirstOrDefault(current => IsNotPartial(current, token)) is INamedTypeSymbol notPartial ? Fail(RebuildFailureReason.NotPartial, notPartial.Name) : null;
	}

	ClassDeclarationSyntax GetAttributedDeclaration()
	{
		var attribute = type.GetAttributes().FirstOrDefault(static attribute => attribute.AttributeClass?.ToDisplayString() is AttributeName);

		return attribute?.ApplicationSyntaxReference?.GetSyntax(token).FirstAncestorOrSelf<ClassDeclarationSyntax>()
			?? type.DeclaringSyntaxReferences.Select(reference => reference.GetSyntax(token)).OfType<ClassDeclarationSyntax>().First();
	}

	/// <summary>For each constructor, everything that runs when it creates the page: the initializers of fields and properties, the constructors that it calls with this(...), and its own statements</summary>
	ImmutableArray<ImmutableArray<StatementFacts>> ReadConstructors()
	{
		var initializers = ReadInitializers();
		var constructors = symbols.GetDeclarations<ConstructorDeclarationSyntax>(type.InstanceConstructors).ToList();
		var statements = constructors.ToDictionary(static constructor => constructor, constructor => GetStatements(constructor)
			.SelectMany(statement => StatementReader.ReadStatements(statement, symbols, references))
			.ToImmutableArray());

		return constructors.Count is 0
			? [initializers]
			: [.. constructors.Where(constructor => !IsOnlyCalledByConstructors(constructor)).Select(constructor => AddInitializers(initializers, [.. GetCalledConstructors(constructor).Reverse().SelectMany(called => statements[called])]))];
	}

	// Page(string title) : this() { ... } always runs both, when nothing else can call a private Page()
	bool IsOnlyCalledByConstructors(ConstructorDeclarationSyntax constructor)
	{
		if (symbols.GetDeclaredSymbol(constructor) is not IMethodSymbol { DeclaredAccessibility: Accessibility.Private } privateConstructor)
		{
			return false;
		}

		var callers = symbols.GetClassDeclarations()
			.SelectMany(static declaration => declaration.DescendantNodes())
			.Where(node => node is ConstructorInitializerSyntax or BaseObjectCreationExpressionSyntax && SymbolEqualityComparer.Default.Equals(symbols.GetSymbol(node)?.OriginalDefinition, privateConstructor.OriginalDefinition))
			.ToList();

		return callers.Count > 0 && callers.All(static caller => caller is ConstructorInitializerSyntax);
	}

	// The constructor, the one that it calls with this(...), and so on
	IEnumerable<ConstructorDeclarationSyntax> GetCalledConstructors(ConstructorDeclarationSyntax constructor)
	{
		var called = new HashSet<ConstructorDeclarationSyntax>();
		for (var current = constructor; current is not null && called.Add(current);)
		{
			yield return current;

			current = current.Initializer is ConstructorInitializerSyntax initializer && initializer.IsKind(SyntaxKind.ThisConstructorInitializer) && symbols.GetSymbol(initializer) is IMethodSymbol next
				? symbols.GetDeclarations<ConstructorDeclarationSyntax>([next.OriginalDefinition]).FirstOrDefault()
				: null;
		}
	}

	ImmutableArray<StatementFacts> ReadInitializers() => [.. symbols.GetInitializers().Select(ReadInitializer).OfType<StatementFacts>()];

	StatementFacts? ReadInitializer((SyntaxNode Declaration, ExpressionSyntax Value) initializer) =>
		symbols.GetDeclaredSymbol(initializer.Declaration) is ISymbol { IsStatic: false } member
			? StatementReader.ReadInitializer(initializer.Declaration, member, initializer.Value, symbols, references)
			: null;

	/// <summary>The method that builds the UI when no constructor does, whoever calls it</summary>
	(StatementFacts Method, bool RunsFirst)? FindMethodThatBuildsContent(INamedTypeSymbol? baseClass)
	{
		if (FindMethodCalledByBaseConstructor() is IMethodSymbol calledByBase)
		{
			return ReadMethod(calledByBase) is StatementFacts method ? (method, true) : null;
		}

		// The base class already sets Content, and a method such as ShowError() replaces it later
		if (baseClass is not null)
		{
			return null;
		}

		var methods = type.GetMembers().OfType<IMethodSymbol>()
			.Where(method => method.MethodKind is MethodKind.Ordinary or MethodKind.ExplicitInterfaceImplementation && !method.IsStatic && symbols.FindDeclaration(method) is MethodDeclarationSyntax declaration
				&& StatementReader.FindContentAssignments(declaration, references).Any())
			.ToList();

		if (methods is [{ IsOverride: true } overriding] && CanReturnBeforeContent(overriding))
		{
			return null;
		}

		return methods is [IMethodSymbol { MethodKind: MethodKind.Ordinary, Parameters.IsEmpty: true, ReturnsVoid: true, IsGenericMethod: false } only] && !CodeSymbols.GetOverriddenMethods(only).Any(CodeSymbols.IsMauiSymbol)
			&& ReadMethod(only) is StatementFacts onlyMethod
				? (onlyMethod, false)
				: null;
	}

	StatementFacts? ReadMethod(IMethodSymbol method) =>
		symbols.FindDeclaration(method) is MethodDeclarationSyntax declaration ? StatementReader.ReadMethod(declaration, method, symbols, references) : null;

	// The constructor of a base class calls an abstract or virtual method, and this class overrides it to set Content
	IMethodSymbol? FindMethodCalledByBaseConstructor() => symbols.GetTypeAndBaseTypes().Skip(1)
		.SelectMany(baseClass => symbols.GetDeclarations<ConstructorDeclarationSyntax>(baseClass.OriginalDefinition.InstanceConstructors))
		.SelectMany(GetStatements)
		.Select(static node => node is ExpressionStatementSyntax statement ? statement.Expression : node)
		.OfType<InvocationExpressionSyntax>()
		.Select(symbols.GetSymbol)
		.OfType<IMethodSymbol>()
		.Where(static method => method is { Parameters.IsEmpty: true } && (method.IsAbstract || method.IsVirtual || method.IsOverride))
		.Select(symbols.GetImplementation)
		.FirstOrDefault(method => method.IsOverride && SymbolEqualityComparer.Default.Equals(method.ContainingType.OriginalDefinition, type.OriginalDefinition) && SetsContent(method) && !CanReturnBeforeContent(method));

	// OnBreakpointChanged() { if (!hasChanged) { return; } Content = GetView(); }
	bool CanReturnBeforeContent(IMethodSymbol method) =>
		symbols.FindDeclaration(method) is MethodDeclarationSyntax declaration
		&& StatementReader.FindContentAssignments(declaration, references).FirstOrDefault() is ExpressionSyntax assignment
		&& declaration.DescendantNodes(static node => node is not (AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax))
			.OfType<ReturnStatementSyntax>()
			.Any(statement => statement.SpanStart < assignment.SpanStart);

	bool SetsContent(IMethodSymbol method) =>
		symbols.FindDeclaration(method) is MethodDeclarationSyntax declaration
		&& (declaration.Body ?? (SyntaxNode?)declaration.ExpressionBody?.Expression) is SyntaxNode body
		&& StatementReader.ReadStatement(body, symbols, references).SetsContent;

	/// <summary>The nearest base class that sets Content, or that changes what its own base class sets</summary>
	INamedTypeSymbol? FindBaseClassWithContent()
	{
		for (var current = type.BaseType; current is not null; current = current.BaseType)
		{
			// A class of another project has the method when its rebuild was generated
			var hasContent = symbols.IsInThisProject(current)
				? new RebuildAnalysis(current.OriginalDefinition, compilation, token).HasContent()
				: !current.GetMembers(GetNameOfRebuildMethod(current)).IsEmpty;

			if (hasContent)
			{
				return current;
			}
		}

		return null;
	}

	bool HasContent() =>
		ReadUi().Any(static ui => ui.Copied.Any())
		|| (HasAttribute(type) && FindMethodThatBuildsContent(baseClass: null) is not null);

	RebuildResult AnalyzeChangesOfBaseContent(ImmutableArray<ImmutableArray<StatementFacts>> constructors, INamedTypeSymbol baseClass)
	{
		var isInThisProject = symbols.IsInThisProject(baseClass);
		if (isInThisProject && !HasAttribute(baseClass))
		{
			var result = Fail(RebuildFailureReason.BaseClassWithoutAttribute, baseClass.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat));

			return result with { Failure = result.Failure is RebuildFailure failure ? failure with { BaseClass = baseClass } : null };
		}

		var baseAnalysis = isInThisProject ? new RebuildAnalysis(baseClass.OriginalDefinition, compilation, token) : null;
		var placesOfBaseClass = baseAnalysis?.FindReplacedMembers() ?? [ObjectReference.Content];
		var methodsOfBaseClass = baseAnalysis is null ? [] : ReadOverridesCalledBy(baseAnalysis);
		var changing = constructors.Where(statements => FindUi(statements, placesOfBaseClass, methodsOfBaseClass).Copied.Any()).ToImmutableArray();

		var baseCopy = baseAnalysis?.Analyze().Copy;
		var hasBaseRebuild = baseAnalysis is null || baseCopy is not null;
		if (changing.IsEmpty)
		{
			// The class inherits the rebuild, but the code of the base class doesn't know what the OnAppearing and the OnSizeAllocated of this class use
			var needsOnAppearing = lifecycle.NeedsOnAppearing(placesOfBaseClass, methodsOfCopy: [], isNeededByBaseClass: baseCopy is { NeedsOnAppearing: true });
			var runsOnSizeAllocated = lifecycle.NeedsOnSizeAllocated(placesOfBaseClass, methodsOfCopy: []);
			var needsMoreThanBaseClass = (needsOnAppearing, runsOnSizeAllocated) != (baseCopy is { NeedsOnAppearing: true }, baseCopy is { RunsOnSizeAllocated: true });

			return hasBaseRebuild && needsMoreThanBaseClass
				? FindUnsupportedDeclaration() ?? new(new([new(GetAttributedDeclaration(), [])], baseClass, needsOnAppearing, runsOnSizeAllocated), null)
				: inheritedRebuild;
		}

		// When the base class has a problem, only the base class reports it
		var changes = FindUnsupportedDeclaration() ?? CreateCopy(changing, baseClass, placesOfBaseClass, methodsOfBaseClass);

		return changes.Copy is RebuildCopy copy && !hasBaseRebuild ? problemInBaseClass with { UnusedCode = copy.Parts } : changes;
	}

	ImmutableArray<string> FindReplacedMembers() => [.. ReadUi().SelectMany(static ui => ui.ReplacedMembers).Distinct()];

	IEnumerable<UiStatements> ReadUi()
	{
		var constructors = ReadConstructors();
		// rows.Add(label); changes the UI when a base class creates rows
		var placesOfBaseClass = constructors.Any(SetsContent) ? [] : FindPlacesOfBaseClass();

		return constructors.Select(statements => FindUi(statements, placesOfBaseClass));
	}

	ImmutableArray<string> FindPlacesOfBaseClass() => FindBaseClassWithContent() switch
	{
		null => [],
		INamedTypeSymbol baseClass when symbols.IsInThisProject(baseClass) => new RebuildAnalysis(baseClass.OriginalDefinition, compilation, token).FindReplacedMembers(),
		_ => [ObjectReference.Content]
	};

	UiStatements FindUi(IReadOnlyList<StatementFacts> statements, ImmutableArray<string>? placesOfBaseClass = null, ImmutableArray<StatementFacts>? methodsOfBaseClass = null) =>
		new(statements, placesOfBaseClass ?? [], methodsOfBaseClass ?? [], lifecycle.ReadOnAppearing(methodsToSkip: []), symbols, references, keptValues);

	// The base page has Content = CreateContent(); and this class overrides View CreateContent() => new VerticalStackLayout { title };
	ImmutableArray<StatementFacts> ReadOverridesCalledBy(RebuildAnalysis baseAnalysis) =>
	[
		.. baseAnalysis.ReadUi().SelectMany(static ui => ui.Copied).SelectMany(static statement => statement.CalledMethods)
			.Select(symbols.GetImplementation)
			.Where(method => method.IsOverride && SymbolEqualityComparer.Default.Equals(method.ContainingType.OriginalDefinition, type.OriginalDefinition))
			.Select(ReadMethod)
			.OfType<StatementFacts>()
	];

	RebuildResult CreateCopy(ImmutableArray<ImmutableArray<StatementFacts>> constructors, INamedTypeSymbol? baseClass, ImmutableArray<string> placesOfBaseClass, ImmutableArray<StatementFacts> methodsOfBaseClass, StatementFacts? onHandlerChanging = null)
	{
		RebuildCopy? copy = null;
		foreach (var statements in constructors)
		{
			var ui = FindUi(statements, placesOfBaseClass, methodsOfBaseClass);
			var checks = new RebuildChecks(ui, symbols, references, keptValues);
			if (checks.FindFailure() is RebuildFailure failure)
			{
				return new(null, failure) { UnusedCode = WriteUnusedCode(ui, checks, hasBaseClass: baseClass is not null) };
			}

			var parts = WriteParts([.. ui.Copied], checks.GetKeptValues(), [.. ui.EmptiedCollections], hasBaseClass: baseClass is not null);
			var replacedMembers = ui.ReplacedMembers.ToList();
			var methodsOfCopy = ui.Copied.SelectMany(static statement => statement.CalledMethods).ToList();
			var needsOnAppearing = lifecycle.NeedsOnAppearing(replacedMembers, methodsOfCopy);
			// The copy can also create the views of fields again and empty ToolbarItems. OnHandlerChanging does neither
			var codeInsteadOfCopy = parts is [{ Statements.Length: 1 }] ? onHandlerChanging : null;
			var current = new RebuildCopy(parts, baseClass, needsOnAppearing, lifecycle.NeedsOnSizeAllocated(replacedMembers, methodsOfCopy))
			{
				RunsOnHandlerChanging = codeInsteadOfCopy is not null,
				PreviousUI = WritePreviousUI(ui, hasBaseClass: baseClass is not null),
				RemovesResources = ui.Copied.Any(static statement => statement.AddedResourceKeys.Count > 0),
				FindValuesOfOtherCode = () => new ValuesOfOtherCode(ui, codeInsteadOfCopy, runsOnAppearing: needsOnAppearing, symbols, references).Find()
			};
			if (copy is not null && !string.Equals(CopyWriter.GetTokenText(copy), CopyWriter.GetTokenText(current), StringComparison.Ordinal))
			{
				return new(null, new(RebuildFailureReason.DifferentContent, FindFirstDifference(copy, current, ui), [symbols.NameOfType])) { UnusedCode = copy.Parts };
			}

			copy ??= current;
		}

		return new(copy, null);
	}

	ImmutableArray<string> WritePreviousUI(UiStatements ui, bool hasBaseClass) =>
	[
		CopyWriter.WriteKeepViews(ObjectReference.Page, type),
		.. ui.GetCreatedViews()
			.Where(view => !SymbolEqualityComparer.Default.Equals(view.DeclaringType, type) && !ValueKinds.IsInMauiAssembly(view.DeclaringType))
			.Select(static view => CopyWriter.WriteKeepViews(view.Place.Substring(0, view.Place.LastIndexOf('.')), view.DeclaringType))
			.Distinct(),
		.. ui.EmptiedCollections.Select(CopyWriter.WriteKeepItems),
		// Before the Content, because its views look up their styles when they return to the page
		.. ui.Copied.SelectMany(static statement => statement.AddedResourceKeys).Distinct().Select(CopyWriter.WriteKeepResource),
		// The base class has finished its Content, and its views have the values of other code already
		.. !hasBaseClass && symbols.FindBindableProperty(type, "Content") is ISymbol content ? [CopyWriter.WriteKeepContent(content)] : ImmutableArray<string>.Empty
	];

	ImmutableArray<RebuildCode> WriteUnusedCode(UiStatements ui, RebuildChecks checks, bool hasBaseClass)
	{
		var statements = ui.CopiedOrUsingCopiedView.Where(statement => checks.CanBeCopied(statement.Node)).ToList();
		var kept = checks.GetKeptValues();
		var missingValues = new HashSet<ISymbol>(statements.SelectMany(static statement => statement.UsedValues.Keys)
			.Where(value => !kept.ContainsKey(value) && !statements.Any(statement => IsDeclaredIn(statement.Node, value))), SymbolEqualityComparer.Default);

		return WriteParts(statements, kept, [], hasBaseClass, [.. missingValues]);
	}

	ImmutableArray<RebuildCode> WriteParts(IReadOnlyList<StatementFacts> statements, ImmutableDictionary<ISymbol, string> kept, ImmutableArray<string> collectionsToEmpty, bool hasBaseClass, IReadOnlyList<ISymbol>? valuesToDeclare = null)
	{
		var writer = new CopyWriter(symbols, kept);
		var parts = new List<RebuildCode>();
		var declaredValues = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
		var emptiedCollections = new HashSet<string>();
		foreach (var statement in statements)
		{
			var filledFirst = statement.Changes.Select(static change => change.FilledCollection).OfType<string>().Where(collection => collectionsToEmpty.Contains(collection) && emptiedCollections.Add(collection)).ToList();
			var context = statement.Constructor ?? (statement.Node is MethodDeclarationSyntax ? parts.LastOrDefault()?.Context ?? GetAttributedDeclaration() : statement.Node);
			var runsBeforeBaseClass = hasBaseClass && statement.Constructor is null && statement.Node is not MethodDeclarationSyntax;
			if (parts.LastOrDefault() is not RebuildCode last || last.RunsBeforeBaseClass != runsBeforeBaseClass || !CanShareMember(last.Context, context))
			{
				last = new(context, [], runsBeforeBaseClass);
				parts.Add(last);
				declaredValues.Clear();
			}

			ImmutableArray<string> code =
			[
				// Before the first statement, because that one can call a local function which uses the value further down
				.. (valuesToDeclare ?? []).Where(value => statements.Any(other => other.Constructor == statement.Constructor && other.UsedValues.ContainsKey(value)) && declaredValues.Add(value)).Select(CopyWriter.WriteDeclaration).OfType<string>(),
				.. statement.AddedResourceKeys.Select(CopyWriter.WriteRemovalOfResource),
				.. filledFirst.Select(CopyWriter.WriteRemovalOfItems),
				writer.Write(statement.Node),
				.. filledFirst.Select(CopyWriter.WriteReturnOfItems)
			];

			var hasLambdas = statement.Node is not MethodDeclarationSyntax && statement.Node.DescendantNodesAndSelf().Any(static node => node is AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax or QueryExpressionSyntax);
			parts[parts.Count - 1] = last with { Context = context, Statements = last.Statements.AddRange(code), HasLambdas = last.HasLambdas || hasLambdas };
		}

		return [.. parts];
	}
}