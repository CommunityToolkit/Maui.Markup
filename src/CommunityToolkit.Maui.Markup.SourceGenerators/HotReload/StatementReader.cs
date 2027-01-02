using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CommunityToolkit.Maui.Markup.SourceGenerators;

enum LambdaReading
{
	/// <summary>A lambda that runs later becomes a <see cref="LaterCode"/> of the statement</summary>
	Separate,
	/// <summary>Lambdas count like the code around them, and so do methods that are handed over: <c>Task.Run(ShowFriends);</c></summary>
	Included,
	Skipped
}

/// <summary>Reads what a statement does as soon as it runs. That includes the methods and properties of the class that it uses, and lambdas such as the one of Markup's Invoke</summary>
sealed class StatementReader : CSharpSyntaxWalker
{
	static readonly string[] beginningsOfAddingMethods = ["Add", "TryAdd", "Insert", "Push", "Enqueue", "Append", "Register", "Subscribe"];
	static readonly string[] beginningsOfPageSettings = ["Set", "Clear", "Bind", "DynamicResource", "Invalidate", "ForceLayout", "ScrollTo"];

	readonly StatementFacts facts;
	readonly CodeSymbols symbols;
	readonly ObjectReferenceFinder references;
	readonly OwnCollections collections;
	readonly LambdaReading lambdaReading;

	// A method is read once for each statement, which also ends the reading of methods that call each other
	readonly HashSet<ISymbol> readMembers = new(SymbolEqualityComparer.Default);

	SyntaxNode? unusedResult;

	// The call in the statement whose method is being read
	SyntaxNode? currentCall;

	StatementReader(StatementFacts facts, CodeSymbols symbols, ObjectReferenceFinder references, LambdaReading lambdaReading)
	{
		this.facts = facts;
		this.symbols = symbols;
		this.references = references;
		this.lambdaReading = lambdaReading;
		collections = new(symbols, references);
	}

	/// <summary>Reads a top-level statement of a constructor. <c>this.BindingContext(vm).Content(grid);</c> means the same as <c>this.BindingContext(vm); Content = grid;</c>, so each call counts as a statement. Its node is the list of its arguments, because the last call of a chain contains all others</summary>
	public static IEnumerable<StatementFacts> ReadStatements(SyntaxNode statement, CodeSymbols symbols, ObjectReferenceFinder references)
	{
		var calls = ((statement as ExpressionStatementSyntax)?.Expression ?? statement) switch
		{
			InvocationExpressionSyntax chain => references.FindCallsWithContent(chain),
			AssignmentExpressionSyntax { Left: IdentifierNameSyntax { Identifier.ValueText: "_" }, Right: InvocationExpressionSyntax chain } => references.FindCallsWithContent(chain),
			_ => []
		};

		return calls.IsEmpty ? [ReadStatement(statement, symbols, references)] : calls.Select(call => ReadCallOfChain(call, symbols, references));
	}

	public static StatementFacts ReadStatement(SyntaxNode statement, CodeSymbols symbols, ObjectReferenceFinder references)
	{
		var facts = new StatementFacts(statement);
		new StatementReader(facts, symbols, references, LambdaReading.Separate).ReadCode(statement);
		AddUsedValues(facts, statement, symbols);

		return facts;
	}

	/// <summary>Reads the initializer like an assignment at the start of the constructor</summary>
	public static StatementFacts ReadInitializer(SyntaxNode declaration, ISymbol member, ExpressionSyntax value, CodeSymbols symbols, ObjectReferenceFinder references)
	{
		var facts = new StatementFacts(declaration);
		new StatementReader(facts, symbols, references, LambdaReading.Separate).Visit(value);
		facts.Assignments.Add(new(ObjectReferenceFinder.GetPlaceOfMember(member), symbols.GetKind(member), value, member));
		AddUsedValues(facts, value, symbols);

		return facts;
	}

	/// <summary>Reads the method like a statement that calls it</summary>
	public static StatementFacts ReadMethod(MethodDeclarationSyntax method, IMethodSymbol symbol, CodeSymbols symbols, ObjectReferenceFinder references)
	{
		var facts = new StatementFacts(method);
		new StatementReader(facts, symbols, references, LambdaReading.Separate).ReadMethodOfClass(symbol, method);
		facts.SetsContent = true;
		MarkChangesOfContentMethod(facts, firstChange: 0);

		return facts;
	}

	/// <summary>Reads everything that the method leads to, also in lambdas and in the methods that it hands over</summary>
	/// <param name="methodsToSkip">Methods whose code doesn't count</param>
	public static StatementFacts ReadMethodWithLambdas(MethodDeclarationSyntax method, IMethodSymbol symbol, IEnumerable<IMethodSymbol> methodsToSkip, CodeSymbols symbols, ObjectReferenceFinder references)
	{
		var facts = new StatementFacts(method);
		var reader = new StatementReader(facts, symbols, references, LambdaReading.Included);
		reader.readMembers.UnionWith(methodsToSkip);
		reader.ReadMethodOfClass(symbol, method);

		return facts;
	}

	/// <summary>The code that sets Content, also in lambdas: <c>Content = grid;</c> and <c>this.Content(grid);</c>. Content = null; doesn't count</summary>
	public static IEnumerable<ExpressionSyntax> FindContentAssignments(SyntaxNode code, ObjectReferenceFinder references) => code.DescendantNodesAndSelf()
		.OfType<ExpressionSyntax>()
		.Where(expression => expression switch
		{
			AssignmentExpressionSyntax { Parent: not InitializerExpressionSyntax } assignment => assignment.IsKind(SyntaxKind.SimpleAssignmentExpression) && references.IsContent(assignment.Left) && !ObjectReferenceFinder.IsNull(assignment.Right),
			InvocationExpressionSyntax call => references.IsContentCall(call) && !ObjectReferenceFinder.IsNull(call.ArgumentList.Arguments[0].Expression),
			_ => false
		});

	/// <summary>nameof is a constant, so it uses nothing at run time</summary>
	public static bool IsInsideNameOf(SyntaxNode node) => node.Ancestors().Any(static ancestor => ancestor is InvocationExpressionSyntax call && IsNameOf(call));

	public static bool IsNameOf(InvocationExpressionSyntax call) => call is { Expression: IdentifierNameSyntax { Identifier.Text: "nameof" }, ArgumentList.Arguments.Count: 1 };

	public static bool IsAddingMethod(InvocationExpressionSyntax call) => beginningsOfAddingMethods.Any(beginning => GetNameOfMethod(call).StartsWith(beginning, StringComparison.Ordinal));

	public static string GetNameOfMethod(InvocationExpressionSyntax call) => call.Expression switch
	{
		SimpleNameSyntax name => name.Identifier.ValueText,
		MemberAccessExpressionSyntax access => access.Name.Identifier.ValueText,
		MemberBindingExpressionSyntax binding => binding.Name.Identifier.ValueText,
		_ => ""
	};

	public static bool CreatesObject(ExpressionSyntax value) => value switch
	{
		BaseObjectCreationExpressionSyntax or InvocationExpressionSyntax or CollectionExpressionSyntax or ArrayCreationExpressionSyntax or ImplicitArrayCreationExpressionSyntax or AwaitExpressionSyntax => true,
		ParenthesizedExpressionSyntax parenthesized => CreatesObject(parenthesized.Expression),
		CastExpressionSyntax cast => CreatesObject(cast.Expression),
		PostfixUnaryExpressionSyntax suppression => CreatesObject(suppression.Operand),
		BinaryExpressionSyntax binary => CreatesObject(binary.Left) || CreatesObject(binary.Right),
		ConditionalExpressionSyntax conditional => CreatesObject(conditional.WhenTrue) || CreatesObject(conditional.WhenFalse),
		_ => false
	};

	/// <summary>The names of the event and of its handler. The object can have another name in another method</summary>
	public static string GetTextOfSubscription(AssignmentExpressionSyntax subscription) =>
		$"{ObjectReferenceFinder.GetNameOfMember(subscription.Left) ?? subscription.Left} {subscription.Right}";

	public override void VisitExpressionStatement(ExpressionStatementSyntax node) => ReadExpression(node.Expression);

	public override void VisitReturnStatement(ReturnStatementSyntax node)
	{
		// A return in a lambda doesn't end the constructor
		facts.HasReturn |= currentCall is null && node.FirstAncestorOrSelf<AnonymousFunctionExpressionSyntax>() is null;
		base.VisitReturnStatement(node);
	}

	public override void VisitVariableDeclarator(VariableDeclaratorSyntax node)
	{
		AddDeclaredLocal(node);
		base.VisitVariableDeclarator(node);
	}

	public override void VisitSingleVariableDesignation(SingleVariableDesignationSyntax node) => AddDeclaredLocal(node);

	public override void VisitForEachStatement(ForEachStatementSyntax node)
	{
		AddDeclaredLocal(node);
		base.VisitForEachStatement(node);
	}

	// Its code runs where it is called
	public override void VisitLocalFunctionStatement(LocalFunctionStatementSyntax node) => AddDeclaredLocal(node);

	public override void VisitSimpleLambdaExpression(SimpleLambdaExpressionSyntax node) => ReadLambda(node);

	public override void VisitParenthesizedLambdaExpression(ParenthesizedLambdaExpressionSyntax node) => ReadLambda(node);

	public override void VisitAnonymousMethodExpression(AnonymousMethodExpressionSyntax node) => ReadLambda(node);

	public override void VisitNameColon(NameColonSyntax node)
	{
	}

	public override void VisitAssignmentExpression(AssignmentExpressionSyntax node)
	{
		if (node.Parent is InitializerExpressionSyntax)
		{
			// new Label { Text = text } sets a property of the new object
			Visit(node.Right);
		}
		else if (node.IsKind(SyntaxKind.SimpleAssignmentExpression) || node.IsKind(SyntaxKind.CoalesceAssignmentExpression))
		{
			var given = VisitAndGetGivenValues(node.Right);
			ReadTarget(node.Left, GetAssignedValue(node), given, node);
		}
		else if (IsEventSubscription(node))
		{
			ReadSubscription(node);
		}
		else
		{
			Visit(node.Right);
			ReadCounting(node.Left, node);
		}
	}

	public override void VisitPrefixUnaryExpression(PrefixUnaryExpressionSyntax node)
	{
		if (node.IsKind(SyntaxKind.PreIncrementExpression) || node.IsKind(SyntaxKind.PreDecrementExpression))
		{
			ReadCounting(node.Operand, node);
		}
		else
		{
			base.VisitPrefixUnaryExpression(node);
		}
	}

	public override void VisitPostfixUnaryExpression(PostfixUnaryExpressionSyntax node)
	{
		if (node.IsKind(SyntaxKind.PostIncrementExpression) || node.IsKind(SyntaxKind.PostDecrementExpression))
		{
			ReadCounting(node.Operand, node);
		}
		else
		{
			base.VisitPostfixUnaryExpression(node);
		}
	}

	public override void VisitArgument(ArgumentSyntax node)
	{
		if (node.RefKindKeyword.IsKind(SyntaxKind.OutKeyword) && node.Expression is not DeclarationExpressionSyntax)
		{
			ReadTarget(node.Expression, value: null, given: [], node);
		}
		else
		{
			base.VisitArgument(node);
		}
	}

	public override void VisitInvocationExpression(InvocationExpressionSyntax node)
	{
		if (IsNameOf(node))
		{
			return;
		}

		// A method that an argument calls has unused results of its own
		var isResultUsed = node != unusedResult;
		var given = VisitAndGetGivenValues(node.ArgumentList);

		if (node.Expression is MemberAccessExpressionSyntax access)
		{
			Visit(access.Expression);
		}
		else if (symbols.GetSymbol(node.Expression) is ILocalSymbol or IFieldSymbol or IPropertySymbol)
		{
			Visit(node.Expression);
		}

		ReadCall(node, given, isResultUsed);

		// vm.Attach(label.Row(1)); hands over the label
		if (!references.Find(node).IsNew)
		{
			AddGivenValue(node);
		}
	}

	public override void VisitObjectCreationExpression(ObjectCreationExpressionSyntax node)
	{
		var isResultUsed = node != unusedResult;
		var start = facts.GivenValues.Count;
		base.VisitObjectCreationExpression(node);

		if (!isResultUsed)
		{
			AddChange(ChangeKind.Calls, ObjectReference.Unknown, node, GetGivenValues(start));
		}
	}

	public override void VisitIdentifierName(IdentifierNameSyntax node)
	{
		switch (symbols.GetSymbol(node))
		{
			case null:
				facts.ReadPlaces.Add($"{ObjectReference.Page}.{node.Identifier.ValueText}");
				break;
			case ISymbol { IsStatic: false } member and (IFieldSymbol or IPropertySymbol) when symbols.IsOwnMember(member):
				ReadMember(member, node);
				break;
			case IMethodSymbol { MethodKind: MethodKind.Ordinary or MethodKind.LocalFunction } method:
				ReadMethodGroup(method, node);
				break;
		}

		AddGivenValue(node);
	}

	public override void VisitMemberAccessExpression(MemberAccessExpressionSyntax node)
	{
		if (node.Expression is ThisExpressionSyntax or BaseExpressionSyntax)
		{
			switch (symbols.GetSymbol(node))
			{
				case ISymbol member and (IFieldSymbol or IPropertySymbol):
					ReadMember(member, node);
					break;
				case IMethodSymbol method:
					ReadMethodGroup(method, node);
					break;
			}
		}
		else if (!references.IsType(node.Expression))
		{
			var reference = references.Find(node);
			if (!reference.Places.IsEmpty)
			{
				facts.ReadPlaces.Add(reference.Places[0]);
			}

			Visit(node.Expression);
		}

		AddGivenValue(node);
	}

	static StatementFacts ReadCallOfChain(InvocationExpressionSyntax call, CodeSymbols symbols, ObjectReferenceFinder references)
	{
		var facts = new StatementFacts(call.ArgumentList);
		var reader = new StatementReader(facts, symbols, references, LambdaReading.Separate);
		reader.ReadCall(call, reader.VisitAndGetGivenValues(call.ArgumentList), isResultUsed: false);
		AddUsedValues(facts, call.ArgumentList, symbols);

		return facts;
	}

	static void AddUsedValues(StatementFacts facts, SyntaxNode code, CodeSymbols symbols)
	{
		// In new Card(title: "a"), title is a parameter of another constructor
		foreach (var name in code.DescendantNodesAndSelf().OfType<SimpleNameSyntax>().Where(static name => name.Parent is not NameColonSyntax))
		{
			// The symbol of a call to the local function T Card<T>(T view) is Card<Label>
			if (symbols.GetSymbol(name)?.OriginalDefinition is ISymbol symbol && IsValueOfConstructor(symbol) && !IsInsideNameOf(name) && !facts.UsedValues.ContainsKey(symbol))
			{
				facts.UsedValues.Add(symbol, name);
			}
		}
	}

	// Also await foreach and await using, but not the await of a lambda
	static SyntaxNode? FindFirstAwait(SyntaxNode body) => body
		.DescendantTokens(static node => node is not (AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax))
		.FirstOrDefault(static syntaxToken => syntaxToken.IsKind(SyntaxKind.AwaitKeyword)).Parent;

	static void MarkChangesOfContentMethod(StatementFacts facts, int firstChange)
	{
		for (var index = firstChange; index < facts.Changes.Count; index++)
		{
			facts.Changes[index] = facts.Changes[index] with { IsInContentMethod = true };
		}
	}

	static bool IsValueOfConstructor(ISymbol symbol) =>
		symbol is ILocalSymbol or IMethodSymbol { MethodKind: MethodKind.LocalFunction } or IParameterSymbol { ContainingSymbol: IMethodSymbol { MethodKind: MethodKind.Constructor } };

	static SyntaxNode? GetBody(SyntaxNode? function) => function switch
	{
		LocalFunctionStatementSyntax local => (SyntaxNode?)local.Body ?? local.ExpressionBody?.Expression,
		AnonymousFunctionExpressionSyntax lambda => lambda.Body,
		BaseMethodDeclarationSyntax method => (SyntaxNode?)method.Body ?? method.ExpressionBody?.Expression,
		AccessorDeclarationSyntax accessor => (SyntaxNode?)accessor.Body ?? accessor.ExpressionBody?.Expression,
		ArrowExpressionClauseSyntax arrow => arrow.Expression,
		_ => null
	};

	// The initializer of a local, field or property, or what a method returns when it has one return
	static ExpressionSyntax? FindOnlyValue(SyntaxNode declaration) => declaration switch
	{
		VariableDeclaratorSyntax variable => variable.Initializer?.Value,
		PropertyDeclarationSyntax property => property.Initializer?.Value ?? property.ExpressionBody?.Expression,
		MethodDeclarationSyntax or LocalFunctionStatementSyntax => CodeSymbols.GetReturnedExpressions(declaration).Take(2).ToList() is [ExpressionSyntax returned] ? returned : null,
		_ => null
	};

	static bool IsGiven(ExpressionSyntax expression)
	{
		SyntaxNode value = expression;
		while (value.Parent is ParenthesizedExpressionSyntax or CastExpressionSyntax or ConditionalExpressionSyntax or PostfixUnaryExpressionSyntax or SwitchExpressionArmSyntax or SwitchExpressionSyntax
			|| value.Parent is BinaryExpressionSyntax binary && (binary.IsKind(SyntaxKind.AsExpression) || binary.IsKind(SyntaxKind.CoalesceExpression)))
		{
			if ((value.Parent is ConditionalExpressionSyntax conditional && conditional.Condition == value) || (value.Parent is SwitchExpressionSyntax switchExpression && switchExpression.GoverningExpression == value))
			{
				return false;
			}

			value = value.Parent;
		}

		return value.Parent switch
		{
			AssignmentExpressionSyntax assignment => assignment.Right == value,
			ArgumentSyntax or InitializerExpressionSyntax or ExpressionElementSyntax or SpreadElementSyntax or AnonymousObjectMemberDeclaratorSyntax => true,
			_ => false
		};
	}

	static bool ReturnsResult(ISymbol function) => function switch
	{
		ILocalSymbol { Type: INamedTypeSymbol { DelegateInvokeMethod: IMethodSymbol invoke } } => ReturnsResult(invoke),
		IMethodSymbol { ReturnsVoid: false } method => method.ReturnType is not INamedTypeSymbol { Name: "Task" or "ValueTask", IsGenericType: false },
		_ => false
	};

	static bool SetsStyleClass(InitializerExpressionSyntax? initializer) =>
		initializer?.Expressions.Any(static expression => expression is AssignmentExpressionSyntax { Left: IdentifierNameSyntax { Identifier.ValueText: "Class" } }) is true;

	static ExpressionSyntax GetAssignedValue(AssignmentExpressionSyntax assignment) =>
		assignment.Right is AssignmentExpressionSyntax inner && inner.IsKind(SyntaxKind.SimpleAssignmentExpression) ? GetAssignedValue(inner) : assignment.Right;

	void ReadCall(InvocationExpressionSyntax call, ImmutableArray<ObjectReference> given, bool isResultUsed)
	{
		if (references.IsContentCall(call))
		{
			ReadContentCall(call, given);
			return;
		}

		// this.Title("a").Content(grid) does nothing else with the result of Title("a")
		var givesResult = (isResultUsed && !references.IsInChainWithContent(call)) || call.ArgumentList.Arguments.Any(static argument => argument.RefKindKeyword.IsKind(SyntaxKind.OutKeyword));

		if (!TryReadCalledCode(call) && FindKindOfCall(call, givesResult) is ChangeKind kind)
		{
			var assignments = GetAssignmentsOfSetter(call);
			facts.Assignments.AddRange(assignments);
			var createsState = kind is ChangeKind.Calls && assignments.Any(assignment => assignment is { Kind: ValueKind.State, Value: ExpressionSyntax value } && CreatesObject(value));
			AddChange(createsState ? ChangeKind.CreatesState : kind, references.FindReceiver(call), call, given, isPageSetting: IsPageSetting(call), filledCollection: collections.FindFilledBy(call));
			ReadAddedResource(call);
		}
	}

	// Like Content = grid;
	void ReadContentCall(InvocationExpressionSyntax call, ImmutableArray<ObjectReference> given)
	{
		var value = call.ArgumentList.Arguments[0].Expression;
		facts.Assignments.Add(new(ObjectReference.Content, ValueKind.View, value, symbols.FindMauiProperty("Content")));
		AddChange(ChangeKind.SetsValue, ObjectReference.To(ObjectReference.Page), call, given, assignedPlace: ObjectReference.Content);
		facts.SetsContent |= !ObjectReferenceFinder.IsNull(value);
	}

	void AddChange(ChangeKind kind, ObjectReference target, SyntaxNode site, ImmutableArray<ObjectReference> given, LaterCode? handler = null, string? assignedPlace = null, bool isPageSetting = false, string? filledCollection = null, bool replacesHandler = false) =>
		facts.Changes.Add(new(kind, target, site, currentCall ?? site) { Given = given, Handler = handler, AssignedPlace = assignedPlace, IsPageSetting = isPageSetting, FilledCollection = filledCollection, ReplacesHandler = replacesHandler });

	void AddDeclaredLocal(SyntaxNode declaration)
	{
		if (symbols.GetDeclaredSymbol(declaration) is ISymbol local)
		{
			facts.DeclaredLocals.Add(local);
		}
	}

	void ReadCode(SyntaxNode code)
	{
		if (code is ExpressionSyntax expression)
		{
			ReadExpression(expression);
		}
		else
		{
			Visit(code);
		}
	}

	void ReadExpression(ExpressionSyntax expression)
	{
		var call = expression;
		while (GetInnerExpression(call) is ExpressionSyntax inner)
		{
			call = inner;
		}

		unusedResult = call;
		Visit(expression);

		// await label.FadeTo(0);  _ = LoadAsync();  label?.Focus();
		static ExpressionSyntax? GetInnerExpression(ExpressionSyntax expression) => expression switch
		{
			AwaitExpressionSyntax awaited => awaited.Expression,
			ParenthesizedExpressionSyntax parenthesized => parenthesized.Expression,
			AssignmentExpressionSyntax { Left: IdentifierNameSyntax { Identifier.ValueText: "_" } } discard => discard.Right,
			ConditionalAccessExpressionSyntax access => access.WhenNotNull,
			_ => null
		};
	}

	void ReadLambda(AnonymousFunctionExpressionSyntax lambda)
	{
		if (symbols.GetSymbol(lambda) is ISymbol callback && IsRunToSetContent(lambda, reader => reader.ReadBody(lambda.Body, isResultUsed: false)))
		{
			ReadCalledCode(callback, lambda.Body, lambda, ReturnsResult(callback));
			return;
		}

		// RunOnMainThread(() => Content = grid); with a method of the app, in a method that builds the UI
		var buildsContent = facts.Node is MethodDeclarationSyntax && FindContentAssignments(lambda, references).Any();

		if (lambdaReading is LambdaReading.Included || buildsContent || references.IsInvokedAtOnce(lambda, out _) || references.IsRunByCollection(lambda))
		{
			ReadBody(lambda.Body, symbols.GetSymbol(lambda) is ISymbol function && ReturnsResult(function));
		}
		else if (lambdaReading is LambdaReading.Separate)
		{
			AddPlacesReadLater(reader => reader.ReadCode(lambda.Body));
			if (lambda.FirstAncestorOrSelf<ConstructorDeclarationSyntax>() is not null)
			{
				facts.LaterCode.Add(ReadLater(lambda, lambda.Body));
			}
		}
	}

	void ReadMethodGroup(IMethodSymbol method, ExpressionSyntax site)
	{
		if (lambdaReading is LambdaReading.Included || references.IsRunByCollection(site) || IsRunToSetContent(site, reader => reader.ReadHandedOverMethod(method, site)))
		{
			ReadHandedOverMethod(method, site);
		}
		else if (lambdaReading is LambdaReading.Separate)
		{
			AddPlacesReadLater(reader => reader.ReadHandedOverMethod(method, site));
		}
	}

	// MainThread.BeginInvokeOnMainThread(() => Content = grid);  Dispatcher.Dispatch(ShowFriends);
	bool IsRunToSetContent(ExpressionSyntax function, Action<StatementReader> read)
	{
		if (lambdaReading is not LambdaReading.Separate || !references.IsRunByCodeAround(function))
		{
			return false;
		}

		var callbackFacts = new StatementFacts(facts.Node);
		var reader = new StatementReader(callbackFacts, symbols, references, LambdaReading.Separate);
		reader.readMembers.UnionWith(readMembers);
		read(reader);

		return callbackFacts.SetsContent;
	}

	void AddPlacesReadLater(Action<StatementReader> read)
	{
		var laterFacts = new StatementFacts(facts.Node);
		read(new StatementReader(laterFacts, symbols, references, LambdaReading.Included));
		facts.PlacesReadLater.UnionWith(laterFacts.ReadPlaces);
	}

	LaterCode ReadLater(SyntaxNode function, SyntaxNode? body)
	{
		var laterFacts = new StatementFacts(function);
		if (body is not null)
		{
			new StatementReader(laterFacts, symbols, references, LambdaReading.Skipped).ReadCode(body);
		}

		var locals = ImmutableDictionary.CreateBuilder<ISymbol, IdentifierNameSyntax>(SymbolEqualityComparer.Default);
		AddLocalsUsedIn(function, locals);

		return new(locals.ToImmutable(), [.. laterFacts.Changes]);
	}

	void AddLocalsUsedIn(SyntaxNode code, ImmutableDictionary<ISymbol, IdentifierNameSyntax>.Builder locals)
	{
		foreach (var name in code.DescendantNodes().OfType<IdentifierNameSyntax>())
		{
			if (symbols.GetSymbol(name) is ISymbol local and (ILocalSymbol or IMethodSymbol { MethodKind: MethodKind.LocalFunction }) && !locals.ContainsKey(local) && !IsInsideNameOf(name))
			{
				locals.Add(local, name);

				if (FindLocalFunction(local) is SyntaxNode function)
				{
					AddLocalsUsedIn(function, locals);
				}
			}
		}
	}

	// A local function, or a lambda that a local holds
	SyntaxNode? FindLocalFunction(ISymbol local) => symbols.GetDeclarations<SyntaxNode>([local]).FirstOrDefault() switch
	{
		LocalFunctionStatementSyntax function => function,
		VariableDeclaratorSyntax { Initializer.Value: AnonymousFunctionExpressionSyntax lambda } => lambda,
		_ => null
	};

	ImmutableArray<ObjectReference> VisitAndGetGivenValues(SyntaxNode node)
	{
		var start = facts.GivenValues.Count;
		Visit(node);

		return GetGivenValues(start);
	}

	ImmutableArray<ObjectReference> GetGivenValues(int start) => [.. facts.GivenValues.Skip(start).Select(static value => value.Reference)];

	void AddGivenValue(ExpressionSyntax expression)
	{
		if (!IsGiven(expression))
		{
			return;
		}

		// vm.Changed += label.Update; hands over the label
		var isMethodOfObject = expression is MemberAccessExpressionSyntax && symbols.GetSymbol(expression) is IMethodSymbol;
		var kind = symbols.GetKind(isMethodOfObject ? ((MemberAccessExpressionSyntax)expression).Expression : expression);

		if (kind is not ValueKind.Value)
		{
			facts.GivenValues.Add(new(references.Find(expression), kind));
		}
	}

	void ReadMember(ISymbol member, ExpressionSyntax site)
	{
		facts.ReadPlaces.Add(ObjectReferenceFinder.GetPlaceOfMember(member));

		if (member is IPropertySymbol { GetMethod: IMethodSymbol getter })
		{
			ReadMethodOfClass(getter, site);
		}
	}

	void ReadHandedOverMethod(IMethodSymbol method, ExpressionSyntax site)
	{
		if (FindLocalFunction(method) is SyntaxNode function)
		{
			ReadCalledCode(method, GetBody(function), site, ReturnsResult(method));
		}
		else if (symbols.IsOwnMember(method))
		{
			ReadMethodOfClass(symbols.GetImplementation(method), site);
		}
	}

	// Returns false for a method without source, or of another class
	bool TryReadCalledCode(InvocationExpressionSyntax call)
	{
		var callee = symbols.GetSymbol(call.Expression is SimpleNameSyntax ? call.Expression : call) ?? symbols.GetSymbol(call);
		if (callee is ILocalSymbol or IMethodSymbol { MethodKind: MethodKind.LocalFunction } && FindLocalFunction(callee) is SyntaxNode function)
		{
			ReadCalledCode(callee, GetBody(function), call, isResultOfBodyUsed: ReturnsResult(callee));
			return true;
		}

		if (callee is not IMethodSymbol { MethodKind: MethodKind.Ordinary } method || !symbols.IsOwnMember(method)
			|| call.Expression is MemberAccessExpressionSyntax { Expression: not (ThisExpressionSyntax or BaseExpressionSyntax) } access && !references.IsType(access.Expression)
			// this.Content(grid).ShowData() calls a method of this class too
			&& !references.IsInChainWithContent(call))
		{
			return false;
		}

		var isBaseCall = call.Expression is MemberAccessExpressionSyntax { Expression: BaseExpressionSyntax };
		return ReadMethodOfClass(isBaseCall ? method : symbols.GetImplementation(method), call);
	}

	bool ReadMethodOfClass(IMethodSymbol method, SyntaxNode call)
	{
		// Also an abstract method, whose code is in a derived class
		facts.CalledMethods.Add(method.OriginalDefinition);

		if (GetBody(symbols.GetDeclarations<SyntaxNode>([method.OriginalDefinition]).FirstOrDefault()) is not SyntaxNode body)
		{
			return false;
		}

		ReadCalledCode(method.OriginalDefinition, body, call, ReturnsResult(method));
		return true;
	}

	void ReadCalledCode(ISymbol member, SyntaxNode? body, SyntaxNode call, bool isResultOfBodyUsed)
	{
		if (body is null || !readMembers.Add(member))
		{
			return;
		}

		var hasSetContentBefore = facts.SetsContent;
		var firstChange = facts.Changes.Count;
		var callAround = currentCall;
		facts.SetsContent = false;
		currentCall ??= call;

		ReadBody(body, isResultOfBodyUsed);

		currentCall = callAround;
		if (facts.SetsContent)
		{
			MarkChangesOfContentMethod(facts, firstChange);

			// The rebuild can't log an exception of an async method, and protects the view model only until the first await
			if (FindFirstAwait(body) is SyntaxNode firstAwait)
			{
				facts.UnrepeatableCode.Add(new(firstAwait, currentCall ?? call, RebuildFailureReason.AsyncMethod));
			}
		}

		facts.SetsContent |= hasSetContentBefore;
	}

	void ReadBody(SyntaxNode body, bool isResultUsed)
	{
		// View CreateHeader() => new Label();
		if (isResultUsed)
		{
			Visit(body);
		}
		else
		{
			ReadCode(body);
		}
	}

	void ReadAddedResource(InvocationExpressionSyntax call)
	{
		if (symbols.GetSymbol(call) is not IMethodSymbol { Name: "Add", ContainingType.Name: "ResourceDictionary" } || references.FindReceiver(call).Places is not [ObjectReference.Resources, ..])
		{
			return;
		}

		if (FindResourceKey(call.ArgumentList) is string key)
		{
			facts.AddedResourceKeys.Add(key);
		}
		// The rebuild can't remove a key that only the running app knows, and adding it again throws
		else if ((call.ArgumentList.Arguments.Count is 2 || IsStyleWithUnknownCreation(call.ArgumentList)) && !IsResourcesCheckedOrCleared())
		{
			facts.UnrepeatableCode.Add(new(call, currentCall ?? call, RebuildFailureReason.OtherWork));
		}
	}

	// Resources.ContainsKey(key), Resources.Clear() and Resources = [] can be in another method than the Add
	bool IsResourcesCheckedOrCleared() => symbols.GetTypeAndBaseTypes()
		.SelectMany(current => symbols.GetDeclarations<ClassDeclarationSyntax>([current.OriginalDefinition]))
		.SelectMany(static declaration => declaration.DescendantNodes())
		.Any(node => node switch
		{
			InvocationExpressionSyntax call => GetNameOfMethod(call) is not "Add" && references.FindReceiver(call).Places is [ObjectReference.Resources, ..],
			AssignmentExpressionSyntax assignment => references.Find(assignment.Left).Places is [ObjectReference.Resources, ..],
			_ => false
		});

	// Resources.Add("Title", new Style(typeof(Label)));  Resources.Add(new Style(typeof(Label)));
	string? FindResourceKey(ArgumentListSyntax arguments) => arguments.Arguments switch
	{
		[var key, _] when symbols.GetConstantValue(key.Expression) is string text => SymbolDisplay.FormatLiteral(text, quote: true),
		// .NET MAUI uses the full name of its target type as the key
		[var style] when FindTargetOfImplicitStyle(style.Expression) is INamedTypeSymbol { IsFileLocal: false, TypeKind: not TypeKind.Error } target => $"typeof({target.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)}).FullName",
		_ => null
	};

	// A ResourceDictionary and a StyleSheet have no key, so .NET MAUI adds them again without an exception
	bool IsStyleWithUnknownCreation(ArgumentListSyntax arguments) =>
		arguments.Arguments is [var style] && symbols.GetTypeOf(style.Expression) is { Name: "Style" } && FindTargetOfImplicitStyle(style.Expression) is null or ITypeParameterSymbol && !SetsStyleClass(FindCreation(style.Expression)?.Initializer);

	ITypeSymbol? FindTargetOfImplicitStyle(ExpressionSyntax style) =>
		FindCreation(style) is not BaseObjectCreationExpressionSyntax creation || SetsStyleClass(creation.Initializer) ? null
		: symbols.GetTypeOf(creation) switch
		{
			INamedTypeSymbol { Name: "Style", TypeArguments: [ITypeSymbol target] } => target,
			{ Name: "Style" } when creation.ArgumentList?.Arguments is [{ Expression: TypeOfExpressionSyntax target }] => symbols.GetDeclaredType(target.Type),
			_ => null
		};

	// Resources.Add(labelStyle);  Resources.Add(Styles.Labels);  Resources.Add(CreateLabelStyle().CanCascade(true));
	BaseObjectCreationExpressionSyntax? FindCreation(ExpressionSyntax value, HashSet<ISymbol>? followedSymbols = null)
	{
		switch (value)
		{
			case BaseObjectCreationExpressionSyntax creation:
				return creation;
			// The methods of Markup's Style<T> return the style that they are called on
			case InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax access } call when IsMethodOfMarkupStyle(call):
				return FindCreation(access.Expression, followedSymbols);
		}

		if (symbols.GetSymbol(value) is not ISymbol symbol)
		{
			return null;
		}

		if (symbol is IMethodSymbol method && symbols.IsOwnMember(method))
		{
			symbol = symbols.GetImplementation(method);
		}

		// Properties can return each other
		followedSymbols ??= new(SymbolEqualityComparer.Default);
		return followedSymbols.Add(symbol) && symbols.GetDeclarations<SyntaxNode>([symbol.OriginalDefinition]).Select(FindOnlyValue).FirstOrDefault() is ExpressionSyntax source
			? FindCreation(source, followedSymbols)
			: null;
	}

	bool IsMethodOfMarkupStyle(InvocationExpressionSyntax call) =>
		symbols.GetSymbol(call) is IMethodSymbol { IsStatic: false, ContainingType: { Name: "Style", ContainingAssembly.Name: "CommunityToolkit.Maui.Markup" } };

	// Null for a call that only gets a value, such as Math.Min(width, 300)
	ChangeKind? FindKindOfCall(InvocationExpressionSyntax call, bool isResultUsed)
	{
		// The result of an awaited call comes from loading data, asking the user or an animation
		if (isResultUsed && call.Parent is not AwaitExpressionSyntax)
		{
			return call.Expression is MemberAccessExpressionSyntax receiver && !references.IsType(receiver.Expression) && !IsMethodOfDotNet(call) && symbols.GetKind(receiver.Expression) is ValueKind.View
				? AddsToView(call) && !IsCreatedEachTime(receiver.Expression) ? ChangeKind.Adds : ChangeKind.CallsForResult
				: null;
		}

		if (IsDebugOutputOrCheck(call))
		{
			return null;
		}

		// names.ForEach(AddRow) does what AddRow does, and nothing else
		if (call.ArgumentList.Arguments.Any(argument => IsFunction(argument.Expression) && references.IsRunByCollection(argument.Expression)))
		{
			return ChangeKind.CallsForResult;
		}

		var isStatic = call.Expression is MemberAccessExpressionSyntax access && references.IsType(access.Expression);
		return !isStatic && IsAddingMethod(call)
			? ChangeKind.Adds
			: ChangeKind.Calls;
	}

	// label.TapGesture(ShowDetails) and button.OnClicked(Save) return the view too, but a second call adds a second one
	bool AddsToView(InvocationExpressionSyntax call) =>
		symbols.GetSymbol(call) is IMethodSymbol { ContainingAssembly.Name: "CommunityToolkit.Maui.Markup", Name: string name }
		&& (name.Contains("Gesture") || name is "Children" or "Behaviors" or "Effects" || (name.StartsWith("On", StringComparison.Ordinal) && name.Length > 2 && char.IsUpper(name[2])));

	// View Header => new Label();  Header.TapGesture(ShowDetails) adds the gesture to a new label each time
	bool IsCreatedEachTime(ExpressionSyntax view) =>
		symbols.GetSymbol(ObjectReferenceFinder.FindStartOfChain(view)) is IPropertySymbol { SetMethod: null } property
		&& symbols.GetDeclarations<PropertyDeclarationSyntax>([property.OriginalDefinition]).Any(static declaration => declaration.ExpressionBody is ArrowExpressionClauseSyntax arrow && ObjectReferenceFinder.FindStartOfChain(arrow.Expression) is BaseObjectCreationExpressionSyntax);

	// Debug.WriteLine("building");  ArgumentNullException.ThrowIfNull(vm);
	bool IsDebugOutputOrCheck(InvocationExpressionSyntax call) =>
		symbols.GetSymbol(call) is IMethodSymbol { IsStatic: true } method
		&& (method.ContainingType.ToDisplayString() is "System.Diagnostics.Debug" or "System.Diagnostics.Trace" or "System.Console"
			|| (method.Name.StartsWith("ThrowIf", StringComparison.Ordinal) && IsMethodOfDotNet(call)));

	bool IsFunction(ExpressionSyntax expression) => expression is AnonymousFunctionExpressionSyntax || symbols.GetSymbol(expression) is IMethodSymbol { MethodKind: MethodKind.Ordinary or MethodKind.LocalFunction };

	// grid.Children.First() changes nothing
	bool IsMethodOfDotNet(InvocationExpressionSyntax call) =>
		symbols.GetSymbol(call)?.ContainingNamespace?.ToDisplayString() is string name && (name is "System" || name.StartsWith("System.", StringComparison.Ordinal));

	// this.BindingContext(new ViewModel()); is BindingContext = new ViewModel();
	ImmutableArray<Assignment> GetAssignmentsOfSetter(InvocationExpressionSyntax call)
	{
		if (!IsSetterOfMarkupOnPage(call))
		{
			return [];
		}

		var arguments = call.ArgumentList.Arguments;
		var value = arguments.Count is 1 ? arguments[0].Expression : null;

		return
		[
			.. MarkupMethodPropertyNames.Get(GetNameOfMethod(call), arguments.Count)
				.Select(symbols.FindMauiProperty)
				.OfType<IPropertySymbol>()
				.Select(property => new Assignment(ObjectReferenceFinder.GetPlaceOfMember(property), symbols.GetKind(value ?? call), value, property))
		];
	}

	// this.Title("News");  Not this.ToolbarItems(item); or this.OnLoaded(Refresh); which add one more each time
	bool IsSetterOfMarkupOnPage(InvocationExpressionSyntax call) =>
		references.FindReceiver(call).Places is [ObjectReference.Page]
		&& references.IsFluentCallOfMarkup(call)
		&& !AddsToView(call)
		&& collections.FindFilledBy(call) is null
		&& !call.ArgumentList.Arguments.Any(argument => IsFunction(argument.Expression));

	// Shell.SetNavBarIsVisible(this, false);  On<iOS>().SetUseSafeArea(true);  this.Bind(TitleProperty, "Name");  this.Title("News");
	bool IsPageSetting(InvocationExpressionSyntax call)
	{
		if (IsSetterOfMarkupOnPage(call))
		{
			return true;
		}

		var name = GetNameOfMethod(call);
		var isOfMaui = symbols.GetSymbol(call) is not ISymbol method || CodeSymbols.IsMauiSymbol(method);
		var isOfPage = references.FindReceiver(call).Places is [ObjectReference.Page];
		var isOfMauiType = call.Expression is MemberAccessExpressionSyntax access && references.IsType(access.Expression);

		return isOfMaui && (isOfPage || isOfMauiType) && beginningsOfPageSettings.Any(beginning => name.StartsWith(beginning, StringComparison.Ordinal));
	}

	void ReadTarget(ExpressionSyntax target, ExpressionSyntax? value, ImmutableArray<ObjectReference> given, SyntaxNode site)
	{
		switch (target)
		{
			case TupleExpressionSyntax tuple:
				foreach (var element in tuple.Arguments)
				{
					ReadTarget(element.Expression, value: null, given, site);
				}

				break;
			case DeclarationExpressionSyntax declaration:
				Visit(declaration);
				break;
			case ElementAccessExpressionSyntax element:
				Visit(element.Expression);
				Visit(element.ArgumentList);
				AddAssignment(target, references.Find(element.Expression), place: null, value, given, site);
				break;
			case MemberAccessExpressionSyntax or MemberBindingExpressionSyntax
				when ObjectReferenceFinder.GetObjectOfMember(target) is ExpressionSyntax owningObject and not (ThisExpressionSyntax or BaseExpressionSyntax) && !references.IsType(owningObject):
				Visit(owningObject);
				AddAssignment(target, references.Find(owningObject), references.Find(target).Places.FirstOrDefault(), value, given, site);
				break;
			case SimpleNameSyntax when symbols.GetSymbol(target) is ILocalSymbol or IParameterSymbol:
				AddAssignmentOfLocal(target, value);
				break;
			case SimpleNameSyntax { Identifier.ValueText: "_" }:
				break;
			case SimpleNameSyntax or MemberAccessExpressionSyntax:
				var member = references.Find(target);
				var owner = symbols.GetSymbol(target) is { IsStatic: true } ? member : ObjectReference.To(ObjectReference.Page);
				AddAssignment(target, owner, member.Places.FirstOrDefault(), value, given, site);
				ReadAssignedMember(target, value);
				break;
		}
	}

	void AddAssignmentOfLocal(ExpressionSyntax target, ExpressionSyntax? value)
	{
		if (symbols.GetSymbol(target) is ISymbol local)
		{
			facts.Assignments.Add(new(references.GetPlace(local), GetAssignedKind(target, value), value, local));
		}
	}

	void AddAssignment(ExpressionSyntax target, ObjectReference owner, string? place, ExpressionSyntax? value, ImmutableArray<ObjectReference> given, SyntaxNode site)
	{
		var kind = GetAssignedKind(target, value);
		if (place is not null)
		{
			facts.Assignments.Add(new(place, kind, value, symbols.GetSymbol(target)));
		}

		var createsState = kind is ValueKind.State && value is not null && CreatesObject(value);
		AddChange(createsState ? ChangeKind.CreatesState : ChangeKind.SetsValue, owner, site, given, value is null ? null : FindHandler(value), place);
	}

	void ReadAssignedMember(ExpressionSyntax target, ExpressionSyntax? value)
	{
		var isContent = references.IsContent(target);
		if (isContent && value is not null && ObjectReferenceFinder.IsNull(value))
		{
			return;
		}

		var firstChange = facts.Changes.Count;
		if (symbols.GetSymbol(target) is IPropertySymbol { IsStatic: false, SetMethod: IMethodSymbol setter } && target is not MemberAccessExpressionSyntax { Expression: BaseExpressionSyntax })
		{
			ReadMethodOfClass(setter, target);
		}

		if (isContent)
		{
			facts.SetsContent = true;

			// The Content property of an app can do more, such as adding a toolbar item
			MarkChangesOfContentMethod(facts, firstChange);
		}
	}

	// object header = new Label(); holds a view
	ValueKind GetAssignedKind(ExpressionSyntax target, ExpressionSyntax? value)
	{
		var kind = symbols.GetSymbol(target) is ISymbol symbol ? symbols.GetKind(symbol) : symbols.GetKind(target);

		return kind is ValueKind.State && value is not null ? symbols.GetKind(value) : kind;
	}

	bool IsEventSubscription(AssignmentExpressionSyntax node)
	{
		if (!node.IsKind(SyntaxKind.AddAssignmentExpression) && !node.IsKind(SyntaxKind.SubtractAssignmentExpression))
		{
			return false;
		}

		return symbols.GetSymbol(node.Left) switch
		{
			IEventSymbol => true,
			// Another generator adds the member
			null => node.Right is AnonymousFunctionExpressionSyntax || symbols.GetSymbol(node.Right) is IMethodSymbol,
			_ => false
		};
	}

	void ReadSubscription(AssignmentExpressionSyntax node)
	{
		var owningObject = ObjectReferenceFinder.GetObjectOfMember(node.Left);
		var owner = owningObject is null ? ObjectReference.To(ObjectReference.Page)
			: references.IsType(owningObject) ? ObjectReference.Unknown
			: references.Find(owningObject);

		if (owningObject is not null)
		{
			Visit(owningObject);
		}

		// Before the handler is read, because its own code can remove it
		var replacesHandler = facts.RemovedHandlers.Contains(GetTextOfSubscription(node));
		var given = VisitAndGetGivenValues(node.Right);
		if (node.IsKind(SyntaxKind.AddAssignmentExpression))
		{
			AddChange(ChangeKind.Subscribes, owner, node, given, FindHandler(node.Right), replacesHandler: replacesHandler);
		}
		else if (node.Right is not AnonymousFunctionExpressionSyntax)
		{
			facts.RemovedHandlers.Add(GetTextOfSubscription(node));
		}
	}

	LaterCode? FindHandler(ExpressionSyntax handler)
	{
		var function = handler as AnonymousFunctionExpressionSyntax ?? (symbols.GetSymbol(handler) is ISymbol local ? FindLocalFunction(local) : null);
		if (function is null || lambdaReading is not LambdaReading.Separate)
		{
			return null;
		}

		var laterCode = ReadLater(function, GetBody(function));
		if (function != handler)
		{
			// SizeChanged += UpdateLayout; uses what the local function uses
			facts.LaterCode.Add(laterCode);
		}

		return laterCode;
	}

	void ReadCounting(ExpressionSyntax target, SyntaxNode site)
	{
		Visit(target);

		if (symbols.GetSymbol(target) is ILocalSymbol or IParameterSymbol)
		{
			AddAssignmentOfLocal(target, value: null);
		}
		else
		{
			var owner = target is MemberAccessExpressionSyntax access && !references.IsType(access.Expression) ? references.Find(access.Expression) : ObjectReference.Unknown;
			AddChange(ChangeKind.Counts, owner, site, given: []);
		}
	}
}