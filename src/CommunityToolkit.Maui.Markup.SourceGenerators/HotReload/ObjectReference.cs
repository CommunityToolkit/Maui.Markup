using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace CommunityToolkit.Maui.Markup.SourceGenerators;

/// <summary>The object that an expression refers to</summary>
/// <param name="Places">Where the object is, and every object that it is reached through: <c>grid.Children</c> and <c>grid</c>. Empty when that is unknown</param>
/// <param name="IsNew">The code around it created the object, so nothing else uses it yet</param>
readonly record struct ObjectReference(ImmutableArray<string> Places, bool IsNew)
{
	public const string Page = "this";
	public const string Content = "this.Content";
	public const string Resources = "this.Resources";

	public static ObjectReference New { get; } = new([], true);
	public static ObjectReference Unknown { get; } = new([], false);

	public static ObjectReference To(string place) => new([place], false);

	public ObjectReference GetMember(string name) => Places.IsEmpty ? this : this with { Places = Places.Insert(0, $"{Places[0]}.{name}") };

	public ObjectReference Combine(ObjectReference other) => new([.. Places, .. other.Places], IsNew && other.IsNew);
}

/// <summary>Finds the object that an expression refers to, also through locals such as <c>var grid = (Grid)Content;</c></summary>
sealed class ObjectReferenceFinder(CodeSymbols symbols, KeptValues keptValues)
{
	readonly Dictionary<ISymbol, string> localPlaces = new(SymbolEqualityComparer.Default);
	readonly Dictionary<ISymbol, ObjectReference> references = new(SymbolEqualityComparer.Default);
	readonly HashSet<ISymbol> methodsBeingRead = new(SymbolEqualityComparer.Default);

	public static string GetPlaceOfMember(ISymbol member) => $"{ObjectReference.Page}.{member.Name}";

	/// <summary>The expression without parentheses, casts and !, and without the targets of an assignment: they don't change which object it is</summary>
	public static ExpressionSyntax GetInnerExpression(ExpressionSyntax expression) => expression switch
	{
		ParenthesizedExpressionSyntax parenthesized => GetInnerExpression(parenthesized.Expression),
		CastExpressionSyntax cast => GetInnerExpression(cast.Expression),
		BinaryExpressionSyntax conversion when conversion.IsKind(SyntaxKind.AsExpression) => GetInnerExpression(conversion.Left),
		PostfixUnaryExpressionSyntax suppression when suppression.IsKind(SyntaxKind.SuppressNullableWarningExpression) => GetInnerExpression(suppression.Operand),
		AssignmentExpressionSyntax assignment => GetInnerExpression(assignment.Right),
		_ => expression
	};

	/// <summary>What the member is of: <c>_label</c> for <c>_label.Text</c> and for <c>_label?.Text</c></summary>
	public static ExpressionSyntax? GetObjectOfMember(ExpressionSyntax member) => member switch
	{
		MemberAccessExpressionSyntax access => access.Expression,
		// In a?.b?.c, the object of c is b: the innermost ?. that has the binding after it
		MemberBindingExpressionSyntax binding => binding.Ancestors().OfType<ConditionalAccessExpressionSyntax>().FirstOrDefault(access => access.WhenNotNull.Span.Contains(binding.Span))?.Expression,
		_ => null
	};

	public static SimpleNameSyntax? GetNameOfMember(ExpressionSyntax member) => member switch
	{
		MemberAccessExpressionSyntax access => access.Name,
		MemberBindingExpressionSyntax binding => binding.Name,
		_ => null
	};

	public static bool IsNull(ExpressionSyntax expression) => GetInnerExpression(expression).IsKind(SyntaxKind.NullLiteralExpression);

	/// <summary>What the first call of a chain is called on: <c>label</c> for <c>label.Row(1).Margin(4)</c></summary>
	public static ExpressionSyntax FindStartOfChain(ExpressionSyntax expression) => GetInnerExpression(expression) switch
	{
		InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax access } => FindStartOfChain(access.Expression),
		_ => expression
	};

	/// <summary>The place of the local or parameter itself. Two locals of different methods can have the same name, so it has a number</summary>
	public string GetPlace(ISymbol localOrParameter)
	{
		if (!localPlaces.TryGetValue(localOrParameter, out var place))
		{
			localPlaces[localOrParameter] = place = FormattableString.Invariant($"{localOrParameter.Name}#{localPlaces.Count}");
		}

		return place;
	}

	/// <summary>Whether the local is only another name for an object that exists already, so that declaring it again creates nothing</summary>
	public bool IsOtherName(ILocalSymbol local) => !Find(local).Places.Contains(GetPlace(local));

	public bool IsContent(ExpressionSyntax target) => Find(target).Places is [ObjectReference.Content, ..];

	/// <summary>Whether Markup's <c>Content</c> method sets the Content of this class: <c>this.Content(grid)</c>, also after other methods of Markup, such as <c>this.BindingContext(vm).Content(grid)</c></summary>
	public bool IsContentCall(InvocationExpressionSyntax call) =>
		call is { Expression: MemberAccessExpressionSyntax { Name.Identifier.ValueText: "Content" }, ArgumentList.Arguments.Count: 1 }
		&& GetCallsOfChain(call) is var calls
		&& calls.All(IsFluentCallOfMarkup)
		&& Find(FindStartOfChain(call)).Places is [ObjectReference.Page];

	/// <summary>The calls of a chain that starts at the page and has Markup's <c>Content</c> method, in the order in which they run. Empty when a method of another library or of the app stands in the middle, because its result can be another object</summary>
	public ImmutableArray<InvocationExpressionSyntax> FindCallsWithContent(ExpressionSyntax chain)
	{
		var calls = GetCallsOfChain(chain);

		return calls.Any(IsContentCall) && calls.Take(calls.Length - 1).All(IsFluentCallOfMarkup) ? calls : [];
	}

	/// <summary>Whether the call is part of a chain with Markup's <c>Content</c> method of this class</summary>
	public bool IsInChainWithContent(InvocationExpressionSyntax call)
	{
		var chain = call;
		while (chain.Parent is MemberAccessExpressionSyntax { Parent: InvocationExpressionSyntax next })
		{
			chain = next;
		}

		return GetCallsOfChain(chain).Any(IsContentCall);
	}

	/// <summary>The location of the code, and only <c>Content(grid)</c> for a call in the chain <c>this.BindingContext(vm).Content(grid)</c></summary>
	public Location GetLocation(SyntaxNode code) =>
		(code is ArgumentListSyntax ? code.Parent : code) is InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax access } call && IsInChainWithContent(call)
			? Location.Create(call.SyntaxTree, TextSpan.FromBounds(access.Name.SpanStart, call.Span.End))
			: code.GetLocation();

	/// <summary>Whether it is one of Markup's methods that return the object which they are called on: <c>label.Row(1)</c></summary>
	public bool IsFluentCallOfMarkup(InvocationExpressionSyntax call) =>
		symbols.FindFluentMethod(call) is IMethodSymbol { ReducedFrom: IMethodSymbol { ContainingAssembly.Name: "CommunityToolkit.Maui.Markup" } method }
		&& SymbolEqualityComparer.Default.Equals(method.Parameters[0].Type, method.ReturnType);

	public ObjectReference Find(ExpressionSyntax expression) => GetInnerExpression(expression) switch
	{
		AwaitExpressionSyntax awaited => Find(awaited.Expression),
		ConditionalExpressionSyntax conditional => Find(conditional.WhenTrue).Combine(Find(conditional.WhenFalse)),
		ThisExpressionSyntax or BaseExpressionSyntax => ObjectReference.To(ObjectReference.Page),
		SimpleNameSyntax name => FindName(name),
		MemberAccessExpressionSyntax access => FindMember(access),
		MemberBindingExpressionSyntax binding when GetObjectOfMember(binding) is ExpressionSyntax target => Find(target).GetMember(binding.Name.Identifier.ValueText),
		ConditionalAccessExpressionSyntax access => Find(access.Expression),
		ElementAccessExpressionSyntax access => Find(access.Expression),
		InvocationExpressionSyntax call => FindResult(call),
		_ => ObjectReference.New
	};

	public ObjectReference Find(ILocalSymbol local)
	{
		if (!references.TryGetValue(local, out var reference))
		{
			// Ends the search for code that doesn't compile, such as var label = label;
			references[local] = ObjectReference.To(GetPlace(local));
			references[local] = reference = FindUncached(local);
		}

		return reference;
	}

	/// <summary>The object that a call changes or asks: the page itself for a method of the class</summary>
	public ObjectReference FindReceiver(InvocationExpressionSyntax call) => call.Expression switch
	{
		MemberAccessExpressionSyntax access when !IsType(access.Expression) => Find(access.Expression),
		// In label?.GetText()?.Trim(), GetText() is called on the label and Trim() on the text
		MemberBindingExpressionSyntax binding when GetObjectOfMember(binding) is ExpressionSyntax target => Find(target),
		SimpleNameSyntax name when symbols.GetSymbol(name) is null || (symbols.GetSymbol(name) is IMethodSymbol { IsStatic: false } method && symbols.IsOwnMember(method)) => ObjectReference.To(ObjectReference.Page),
		SimpleNameSyntax name when symbols.GetSymbol(name) is ILocalSymbol or IParameterSymbol or IFieldSymbol or IPropertySymbol => Find(name),
		_ => ObjectReference.Unknown
	};

	public bool IsType(ExpressionSyntax expression) => symbols.GetSymbol(expression) is INamespaceOrTypeSymbol;

	/// <summary>Whether the lambda runs while the view is built: Markup's Invoke runs it, and so does the Apply or Do that apps write themselves</summary>
	public bool IsInvokedAtOnce(AnonymousFunctionExpressionSyntax lambda, out ExpressionSyntax? invokedObject)
	{
		invokedObject = lambda.Parent is ArgumentSyntax { Parent.Parent: InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax access } call }
			&& (access.Name.Identifier.ValueText is "Invoke" || GivesReceiverToAction(call))
				? access.Expression
				: null;

		return invokedObject is not null;
	}

	/// <summary>Whether a method of .NET's collections runs the lambda or the method: <c>names.ForEach(AddRow)</c>, <c>names.Select(CreateRow)</c></summary>
	public bool IsRunByCollection(ExpressionSyntax function) =>
		function is AnonymousFunctionExpressionSyntax or SimpleNameSyntax or MemberAccessExpressionSyntax
		&& function.Parent is ArgumentSyntax { Parent.Parent: InvocationExpressionSyntax call }
		&& symbols.GetSymbol(call) is IMethodSymbol method
		// Not handlers.Add(OnSaved), which keeps the method
		&& method.OriginalDefinition.Parameters.Any(static parameter => parameter.Type.TypeKind is TypeKind.Delegate)
		&& (method.Name is "ForEach"
			|| method.ContainingType.SpecialType is SpecialType.System_Array
			|| (method.ContainingNamespace.ToDisplayString() is string name && (name is "System.Linq" || name.StartsWith("System.Collections.", StringComparison.Ordinal))));

	/// <summary>Whether the code that contains the lambda or the name of the method also runs it, unlike the handler of an event or the action of a command</summary>
	public bool IsRunByCodeAround(ExpressionSyntax function) =>
		(function is AnonymousFunctionExpressionSyntax lambda && IsInvokedAtOnce(lambda, out _)) || IsRunByCollection(function) || IsRunByDispatcherOrTask(function);

	static ExpressionSyntax? GetReceiver(InvocationExpressionSyntax call) => (call.Expression as MemberAccessExpressionSyntax)?.Expression;

	static ImmutableArray<InvocationExpressionSyntax> GetCallsOfChain(ExpressionSyntax chain)
	{
		var calls = ImmutableArray.CreateBuilder<InvocationExpressionSyntax>();
		for (var current = chain; current is not null && GetInnerExpression(current) is InvocationExpressionSyntax call; current = GetReceiver(call))
		{
			calls.Insert(0, call);
		}

		return calls.ToImmutable();
	}

	static string GetPlaceOfStaticMember(ISymbol member) => $"static {member.OriginalDefinition.ToDisplayString()}";

	static bool IsReference(ExpressionSyntax value) =>
		value is ThisExpressionSyntax or SimpleNameSyntax or MemberAccessExpressionSyntax or ElementAccessExpressionSyntax or ConditionalAccessExpressionSyntax { WhenNotNull: MemberBindingExpressionSyntax };

	// MainThread.BeginInvokeOnMainThread(async () => ...);  Dispatcher.DispatchAsync(LoadAsync);  Task.Run(async () => ...);
	bool IsRunByDispatcherOrTask(ExpressionSyntax function) =>
		function.Parent is ArgumentSyntax { Parent.Parent: InvocationExpressionSyntax call }
		&& symbols.GetSymbol(call) is IMethodSymbol { ContainingType.Name: "MainThread" or "IDispatcher" or "DispatcherExtensions" or "Task" or "TaskFactory" };

	ObjectReference FindName(SimpleNameSyntax name) => symbols.GetSymbol(name) switch
	{
		ILocalSymbol local => Find(local),
		IParameterSymbol parameter => Find(parameter),
		IFieldSymbol or IPropertySymbol or IEventSymbol => FindOwnMember(name),
		IRangeVariableSymbol => ObjectReference.New,
		// Another generator adds the member
		null => ObjectReference.To(ObjectReference.Page).GetMember(name.Identifier.ValueText),
		_ => ObjectReference.Unknown
	};

	ObjectReference FindOwnMember(SimpleNameSyntax name)
	{
		var member = symbols.GetSymbol(name);

		return member is { IsStatic: true }
			? ObjectReference.To(GetPlaceOfStaticMember(member))
			: ObjectReference.To(ObjectReference.Page).GetMember(name.Identifier.ValueText);
	}

	ObjectReference FindMember(MemberAccessExpressionSyntax access)
	{
		if (symbols.GetSymbol(access) is ISymbol { IsStatic: true } and (IFieldSymbol or IPropertySymbol or IEventSymbol) && symbols.GetSymbol(access) is ISymbol member)
		{
			return ObjectReference.To(GetPlaceOfStaticMember(member));
		}

		return IsType(access.Expression) ? ObjectReference.Unknown : Find(access.Expression).GetMember(access.Name.Identifier.ValueText);
	}

	ObjectReference FindResult(InvocationExpressionSyntax call)
	{
		// label.Row(1) is the label, and grid.Children.First() belongs to the grid
		var receiver = FindReceiver(call);
		if (receiver.IsNew || receiver.Places is not ([] or [ObjectReference.Page])
			// this.NavigationPageTitleView(searchBar) is the page, and not the search bar
			|| (receiver.Places is [ObjectReference.Page] && IsFluentCallOfMarkup(call)))
		{
			return receiver;
		}

		// AddHint(entry) can return the entry. On<iOS>() belongs to the page
		var results = FindReturnedObjects(call)
			.Concat(call.ArgumentList.Arguments.Select(static argument => argument.Expression).Where(argument => symbols.GetKind(argument) is ValueKind.View).Select(Find))
			.ToList();

		return results.Count is 0 ? receiver : results.Aggregate(static (first, second) => first.Combine(second));
	}

	IEnumerable<ObjectReference> FindReturnedObjects(InvocationExpressionSyntax call)
	{
		if (symbols.GetSymbol(call) is not IMethodSymbol { MethodKind: MethodKind.Ordinary or MethodKind.LocalFunction } method || !methodsBeingRead.Add(method.OriginalDefinition))
		{
			return [];
		}

		var returned = symbols.GetDeclarations<SyntaxNode>([method.OriginalDefinition]).SelectMany(CodeSymbols.GetReturnedExpressions).Select(Find).ToList();
		methodsBeingRead.Remove(method.OriginalDefinition);

		return returned;
	}

	ObjectReference Find(IParameterSymbol parameter)
	{
		if (keptValues.FindMember(parameter) is ISymbol member)
		{
			return ObjectReference.To(GetPlaceOfMember(member));
		}

		if (FindInvokedObject(parameter) is ExpressionSyntax invokedObject)
		{
			return Find(invokedObject);
		}

		var isGivenView = parameter.ContainingSymbol is IMethodSymbol { MethodKind: not MethodKind.Constructor } && symbols.GetKind(parameter) is ValueKind.View or ValueKind.Template;
		var isLambdaParameter = parameter.ContainingSymbol is IMethodSymbol { MethodKind: MethodKind.AnonymousFunction };

		return isGivenView || isLambdaParameter ? ObjectReference.New : ObjectReference.To(GetPlace(parameter));
	}

	// new Button().Invoke(button => button.Clicked += ...)
	ExpressionSyntax? FindInvokedObject(IParameterSymbol parameter) =>
		symbols.GetDeclarations<ParameterSyntax>([parameter]).FirstOrDefault()?.FirstAncestorOrSelf<AnonymousFunctionExpressionSyntax>() is AnonymousFunctionExpressionSyntax lambda
		&& IsInvokedAtOnce(lambda, out var invokedObject)
			? invokedObject
			: null;

	// static T Apply<T>(this T view, Action<T> action), but OnTapped with the same parameters runs the action later
	bool GivesReceiverToAction(InvocationExpressionSyntax call) =>
		symbols.GetSymbol(call) is IMethodSymbol { IsExtensionMethod: true } method
		&& !method.Name.StartsWith("On", StringComparison.Ordinal)
		&& (method.ReducedFrom ?? method).OriginalDefinition.Parameters is [{ Type: ITypeParameterSymbol receiver }, { Type: INamedTypeSymbol { Name: "Action", TypeArguments: [ITypeParameterSymbol argument] } }]
		&& SymbolEqualityComparer.Default.Equals(receiver, argument);

	ObjectReference FindUncached(ILocalSymbol local)
	{
		var self = ObjectReference.To(GetPlace(local));

		switch (symbols.GetDeclarations<SyntaxNode>([local]).FirstOrDefault())
		{
			case VariableDeclaratorSyntax { Initializer.Value: ExpressionSyntax value }:
				return GetInnerExpression(value) switch
				{
					// Changing var first = grid.Children.First(); changes the grid too
					InvocationExpressionSyntax call => self.Combine(Find(call)),
					var inner when IsReference(inner) => AddOtherName(self, local, Find(inner)),
					_ => self
				};
			case ForEachStatementSyntax loop:
				return AddOtherName(self, local, Find(loop.Expression));
			case SingleVariableDesignationSyntax { Parent: DeclarationPatternSyntax { Parent: IsPatternExpressionSyntax check } }:
				return AddOtherName(self, local, Find(check.Expression));
			default:
				return self;
		}
	}

	// A property such as Grid Header => new Grid(); creates a view each time, so a view local also counts as an object of its own
	ObjectReference AddOtherName(ObjectReference self, ILocalSymbol local, ObjectReference other) =>
		other.Places.IsEmpty || symbols.GetKind(local) is ValueKind.View or ValueKind.Template
			? self.Combine(other)
			: other;
}