using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CommunityToolkit.Maui.Markup.SourceGenerators;

/// <summary>The code that the copy runs, and the code of this project that decides what it does</summary>
sealed class UiCode
{
	readonly CodeSymbols symbols;
	readonly ObjectReferenceFinder references;
	readonly HashSet<SyntaxNode> copiedCode;
	readonly HashSet<SyntaxNode> code;
	readonly HashSet<SyntaxNode> classDeclarations;

	// What the code does to a local, a member or a parameter: the values that it assigns, and calls such as style.Setters.Add(...)
	readonly Dictionary<ISymbol, List<SyntaxNode>> changes = new(SymbolEqualityComparer.Default);
	readonly Dictionary<ISymbol, List<SyntaxNode>> calls = new(SymbolEqualityComparer.Default);

	readonly Dictionary<SyntaxNode, ImmutableArray<(SyntaxNode Use, ISymbol Symbol)>> usedSymbols = [];
	readonly Dictionary<SyntaxNode, ImmutableArray<(SyntaxNode Condition, SyntaxNode Scope)>> conditions = [];

	public UiCode(IReadOnlyCollection<StatementFacts> statements, CodeSymbols symbols, ObjectReferenceFinder references)
	{
		this.symbols = symbols;
		this.references = references;
		copiedCode =
		[
			.. statements.Select(static statement => statement.Node),
			.. symbols.GetDeclarations<SyntaxNode>(statements.SelectMany(static statement => statement.CalledMethods))
		];
		code = [.. copiedCode];
		classDeclarations = [.. symbols.GetClassDeclarations()];
		Nodes = [.. FindNodes()];
	}

	/// <summary>Everything that can run while the page gets its UI: also a lambda that goes to a method, unless that adds an event handler. In doubt, the code counts, because an edit of it has to show</summary>
	public ImmutableArray<SyntaxNode> Nodes { get; }

	/// <summary>Whether a method of an app's own helper is likely to run the lambda or method only when something happens: <c>label.OnTapped(ShowDetails)</c></summary>
	public static bool IsHandlerMethod(string name) => name.StartsWith("On", StringComparison.Ordinal) || name.Contains("Gesture");

	/// <summary>Whether the copy runs the code for sure</summary>
	public bool IsCopied(SyntaxNode node)
	{
		for (var current = node; current is not null; current = current.Parent)
		{
			if (copiedCode.Contains(current))
			{
				return true;
			}

			if (current is AnonymousFunctionExpressionSyntax lambda && !references.IsInvokedAtOnce(lambda, out _) && !references.IsRunByCollection(lambda))
			{
				return false;
			}
		}

		return false;
	}

	public bool IsCodeOfAnotherClass(SyntaxNode node) => node.Ancestors().OfType<TypeDeclarationSyntax>().FirstOrDefault() is TypeDeclarationSyntax declaration
		&& !symbols.GetTypeAndBaseTypes().Any(current => SymbolEqualityComparer.Default.Equals(current.OriginalDefinition, symbols.GetDeclaredSymbol(declaration)));

	/// <summary>The method of this class that the call runs, when its code is in <see cref="Nodes"/></summary>
	public IMethodSymbol? FindMethod(InvocationExpressionSyntax call) =>
		symbols.GetSymbol(call) is IMethodSymbol { MethodKind: MethodKind.Ordinary or MethodKind.LocalFunction } method && symbols.GetImplementation(method).OriginalDefinition is IMethodSymbol implementation
		&& symbols.GetDeclarations<SyntaxNode>([implementation]).Any(IsRead)
			? implementation
			: null;

	public void AddChange(ISymbol changed, SyntaxNode change) => Add(changes, changed, change);

	/// <param name="member">A method, or a property whose setter runs</param>
	public void AddCall(ISymbol member, ExpressionSyntax call) => Add(calls, member, call);

	/// <summary>The given code and everything in this project that it uses, then the same for the conditions that decide whether it runs</summary>
	public IEnumerable<(SyntaxNode Node, bool IsCondition)> Follow(IEnumerable<SyntaxNode> start)
	{
		var found = new HashSet<SyntaxNode>();
		var codeOfValue = new Queue<SyntaxNode>(start);
		var codeOfConditions = new Queue<SyntaxNode>();
		while (codeOfValue.Count > 0 || codeOfConditions.Count > 0)
		{
			var isCondition = codeOfValue.Count is 0;
			var unread = isCondition ? codeOfConditions : codeOfValue;
			var node = unread.Dequeue();
			if (!found.Add(node))
			{
				continue;
			}

			yield return (node, isCondition);

			foreach (var condition in GetConditions(node))
			{
				codeOfConditions.Enqueue(condition);
			}

			foreach (var used in GetUsedSymbols(node).SelectMany(used => FindCode(used.Use, used.Symbol)))
			{
				unread.Enqueue(used);
			}
		}
	}

	/// <summary>The members, locals and parameters that the code uses, and the classes that it creates. The new object can do anything that its class does, also later</summary>
	public ImmutableArray<(SyntaxNode Use, ISymbol Symbol)> GetUsedSymbols(SyntaxNode node)
	{
		if (!usedSymbols.TryGetValue(node, out var symbolsOfNode))
		{
			usedSymbols[node] = symbolsOfNode =
			[
				.. from use in node.DescendantNodesAndSelf()
				   where use is SimpleNameSyntax or BaseObjectCreationExpressionSyntax
				   let symbol = symbols.GetSymbol(use)?.OriginalDefinition
				   where symbol is not (null or INamespaceOrTypeSymbol) && !IsCallbackOfBindableProperty(use, symbol)
				   select (use, symbol is IMethodSymbol { MethodKind: MethodKind.Constructor } ? symbol.ContainingType : symbol)
			];
		}

		return symbolsOfNode;
	}

	static void Add(Dictionary<ISymbol, List<SyntaxNode>> nodes, ISymbol symbol, SyntaxNode node)
	{
		if (!nodes.TryGetValue(symbol.OriginalDefinition, out var nodesOfSymbol))
		{
			nodes[symbol.OriginalDefinition] = nodesOfSymbol = [];
		}

		nodesOfSymbol.Add(node);
	}

	// Content = new Grid(); changes the page, and not the card in card.Content
	static bool IsMemberOfAnotherObject(SyntaxNode use) => use.Parent switch
	{
		MemberAccessExpressionSyntax access => access.Name == use && access.Expression is not (ThisExpressionSyntax or BaseExpressionSyntax),
		AssignmentExpressionSyntax { Parent: InitializerExpressionSyntax } assignment => assignment.Left == use,
		_ => false
	};

	// BindableProperty.Create(..., propertyChanged: OnTitleChanged) runs it when the property changes, not when the UI code reads the property
	static bool IsCallbackOfBindableProperty(SyntaxNode use, ISymbol symbol) =>
		symbol is IMethodSymbol { ReturnsVoid: true } && use.Parent is ArgumentSyntax { Parent.Parent: InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax { Expression: SimpleNameSyntax { Identifier.ValueText: "BindableProperty" } } } };

	/// <param name="code">A member or a class</param>
	/// <returns>Each condition, and the code that can depend on it</returns>
	static IEnumerable<(SyntaxNode Condition, SyntaxNode Scope)> FindConditions(SyntaxNode code)
	{
		foreach (var node in code.DescendantNodes())
		{
			switch (node)
			{
				case ConditionalExpressionSyntax conditional:
					yield return (conditional.Condition, conditional);
					break;
				case SwitchExpressionSyntax expression:
					yield return (expression.GoverningExpression, expression);
					break;
				case SwitchExpressionArmSyntax { Parent: SwitchExpressionSyntax expression } arm:
					yield return (arm.Pattern, expression);
					if (arm.WhenClause is WhenClauseSyntax when)
					{
						yield return (when, expression);
					}

					break;
				case SwitchLabelSyntax:
					yield return (node, GetFunction(node));
					break;
				case IfStatementSyntax or SwitchStatementSyntax or WhileStatementSyntax or DoStatementSyntax or ForStatementSyntax or CommonForEachStatementSyntax:
					foreach (var condition in node.ChildNodes().Where(static child => child is ExpressionSyntax or VariableDeclarationSyntax))
					{
						yield return (condition, GetFunction(node));
					}

					break;
			}
		}

		SyntaxNode GetFunction(SyntaxNode node) => node.Ancestors().TakeWhile(ancestor => ancestor != code).FirstOrDefault(static ancestor => ancestor is AnonymousFunctionExpressionSyntax) ?? code;
	}

	static bool CanRunAtOnce(ExpressionSyntax function) => function.Parent switch
	{
		InvocationExpressionSyntax => true,
		ArgumentSyntax { Parent.Parent: InvocationExpressionSyntax call } => !StatementReader.IsNameOf(call) && !IsHandlerMethod(StatementReader.GetNameOfMethod(call)),
		// Action showTitle = () => label.Text = "a"; showTitle();
		EqualsValueClauseSyntax => function is AnonymousFunctionExpressionSyntax,
		_ => false
	};

	// Not the block of if (TryGetValue("Title", out var title)) { ... }, because an edit of another view in it is no edit of the title
	static SyntaxNode FindCodeOfVariable(SyntaxNode variable) =>
		variable.Ancestors().TakeWhile(static ancestor => ancestor is not StatementSyntax).OfType<ExpressionSyntax>().LastOrDefault(static expression => expression is not DeclarationExpressionSyntax)
		?? variable.FirstAncestorOrSelf<StatementSyntax>()
		?? variable;

	bool IsRead(SyntaxNode declaration) => declaration.AncestorsAndSelf().Any(code.Contains);

	IEnumerable<SyntaxNode> FindCode(SyntaxNode use, ISymbol symbol)
	{
		var declarations = symbol switch
		{
			// What the UI code gives to a parameter is one of its changes. void SetText(string text = "a")
			IParameterSymbol => symbols.GetDeclarations<ParameterSyntax>([symbol]).Select(static parameter => parameter.Default?.Value).OfType<SyntaxNode>(),
			INamedTypeSymbol created => symbols.GetDeclarations<SyntaxNode>(CodeSymbols.GetTypeAndBaseTypes(created).Select(static type => type.OriginalDefinition)),
			IMethodSymbol method => symbols.GetDeclarations<SyntaxNode>([symbols.GetImplementation(method), .. symbols.GetImplementations(method)]),
			IPropertySymbol property => symbols.GetDeclarations<SyntaxNode>([property, .. symbols.GetImplementations(property)]),
			// var (title, hint) = GetTexts(); and TryGetValue("Title", out var title); have the value next to the name
			ILocalSymbol => symbols.GetDeclarations<SyntaxNode>([symbol]).Select(static declaration => declaration is SingleVariableDesignationSyntax ? FindCodeOfVariable(declaration) : declaration),
			_ => symbols.GetDeclarations<SyntaxNode>([symbol])
		};

		return IsMemberOfAnotherObject(use) || !changes.TryGetValue(symbol, out var changesOfSymbol) ? declarations : declarations.Concat(changesOfSymbol);
	}

	/// <summary>Every condition in the member around the code, because <c>if (isPhone) { return; }</c> can also stand before it, and those around the calls of that member. In another class, such as the app's own control, all of its conditions</summary>
	IEnumerable<SyntaxNode> GetConditions(SyntaxNode node)
	{
		var readMembers = new HashSet<SyntaxNode>();
		var nodes = new Stack<SyntaxNode>([node]);
		while (nodes.Count > 0)
		{
			var current = nodes.Pop();
			if (FindMemberOrOtherClass(current) is not SyntaxNode member)
			{
				continue;
			}

			if (!conditions.TryGetValue(member, out var conditionsOfMember))
			{
				conditions[member] = conditionsOfMember = [.. FindConditions(member)];
			}

			foreach (var (condition, scope) in conditionsOfMember.Where(condition => condition.Scope.Span.Contains(current.Span)))
			{
				yield return condition;
			}

			if (readMembers.Add(member) && symbols.GetDeclaredSymbol(member) is ISymbol called && calls.TryGetValue(called.OriginalDefinition, out var callsOfMember))
			{
				callsOfMember.ForEach(nodes.Push);
			}
		}
	}

	SyntaxNode? FindMemberOrOtherClass(SyntaxNode code) =>
		code.FirstAncestorOrSelf<ClassDeclarationSyntax>() is ClassDeclarationSyntax declaration && !classDeclarations.Contains(declaration) ? declaration
		: code.Ancestors().FirstOrDefault(static ancestor => ancestor is MemberDeclarationSyntax and not (BaseTypeDeclarationSyntax or BaseNamespaceDeclarationSyntax));

	IEnumerable<SyntaxNode> FindNodes()
	{
		var unread = new Queue<SyntaxNode>(copiedCode.OrderBy(static root => root.SyntaxTree.FilePath, StringComparer.Ordinal).ThenBy(static root => root.SpanStart));
		while (unread.Count > 0)
		{
			var root = unread.Dequeue();
			// One call of a chain counts like a statement, but the code of its other calls doesn't
			if (root is ArgumentListSyntax { Parent: InvocationExpressionSyntax call })
			{
				yield return call;
			}

			foreach (var node in root.DescendantNodesAndSelf(static node => node is not AnonymousFunctionExpressionSyntax lambda || CanRunAtOnce(lambda)))
			{
				yield return node;

				if (node is SimpleNameSyntax name && CanRunAtOnce(name.Parent is MemberAccessExpressionSyntax access && access.Name == name ? access : name)
					&& symbols.GetSymbol(name) is IMethodSymbol { MethodKind: MethodKind.LocalFunction or MethodKind.Ordinary } method && (method.MethodKind is MethodKind.LocalFunction || symbols.IsOwnMember(method)))
				{
					foreach (var declaration in symbols.GetDeclarations<SyntaxNode>([symbols.GetImplementation(method)]).Where(declaration => !IsRead(declaration)))
					{
						code.Add(declaration);
						unread.Enqueue(declaration);
					}
				}
			}
		}
	}
}