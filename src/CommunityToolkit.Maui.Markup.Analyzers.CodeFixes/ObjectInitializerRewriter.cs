using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace CommunityToolkit.Maui.Markup.Analyzers;

/// <summary>Turns the members of object initializers into Markup calls. The inner objects change first, so nested initializers never conflict.</summary>
sealed class ObjectInitializerRewriter : CSharpSyntaxRewriter
{
	const int maximumLengthOnOneLine = 100;

	readonly SemanticModel semanticModel;
	readonly SourceText text;
	readonly Dictionary<BaseObjectCreationExpressionSyntax, InitializerConversion> conversions;
	readonly Dictionary<InvocationExpressionSyntax, Alignment> followingCalls = [];
	readonly HashSet<ExpressionSyntax> onlyElements;

	public ObjectInitializerRewriter(IEnumerable<InitializerConversion> conversions, SemanticModel semanticModel, SourceText text)
	{
		this.semanticModel = semanticModel;
		this.text = text;
		this.conversions = conversions.ToDictionary(static conversion => conversion.Creation);

		// A new collection whose elements move to a call goes away, so it has nothing of its own to convert.
		foreach (var collection in this.conversions.Values.SelectMany(GetReplacedCreations).ToList())
		{
			this.conversions.Remove(collection);
		}

		onlyElements = [.. this.conversions.Values.SelectMany(GetOnlyElements).SelectMany(GetResults)];

		foreach (var conversion in this.conversions.Values)
		{
			AlignFollowingCalls(conversion);
		}
	}

	public override SyntaxNode? VisitObjectCreationExpression(ObjectCreationExpressionSyntax node)
		=> Convert(node, (BaseObjectCreationExpressionSyntax)base.VisitObjectCreationExpression(node)!);

	public override SyntaxNode? VisitImplicitObjectCreationExpression(ImplicitObjectCreationExpressionSyntax node)
	{
		var converted = Convert(node, (BaseObjectCreationExpressionSyntax)base.VisitImplicitObjectCreationExpression(node)!);

		// As the only argument of a `params` method, `new()` would create the span instead of its element.
		return converted is ImplicitObjectCreationExpressionSyntax creation && onlyElements.Contains(node) && semanticModel.GetTypeInfo(node).Type is INamedTypeSymbol elementType
			? AddTypeName(creation, elementType, node.SpanStart)
			: converted;
	}

	public override SyntaxNode? VisitInvocationExpression(InvocationExpressionSyntax node)
	{
		var visited = (InvocationExpressionSyntax)base.VisitInvocationExpression(node)!;
		if (!followingCalls.TryGetValue(node, out var alignment) || visited.Expression is not MemberAccessExpressionSyntax memberAccess)
		{
			return visited;
		}

		if (alignment.StartsLine)
		{
			var dot = memberAccess.OperatorToken;
			var leading = IsFirstOnLine(((MemberAccessExpressionSyntax)node.Expression).OperatorToken)
				? Indent(dot.LeadingTrivia, alignment.NewIndentation, isAtLineStart: true)
				: [CreateLineBreak(node), SyntaxFactory.Whitespace(alignment.NewIndentation), .. dot.LeadingTrivia];
			memberAccess = memberAccess.WithOperatorToken(dot.WithLeadingTrivia(leading));
		}

		return visited.WithExpression(memberAccess).WithArgumentList(alignment.MoveLinesOf(visited.ArgumentList));
	}

	static IEnumerable<BaseObjectCreationExpressionSyntax> GetReplacedCreations(InitializerConversion conversion)
		=> conversion.Calls.SelectMany((call, index) => call.Argument is MarkupCallArgument.Elements
			&& conversion.Creation.Initializer!.Expressions[conversion.KeptMemberCount + index] is AssignmentExpressionSyntax { Right: BaseObjectCreationExpressionSyntax collection }
				? new[] { collection }
				: []);

	static IEnumerable<ExpressionSyntax> GetOnlyElements(InitializerConversion conversion)
		=> conversion.Calls.SelectMany((call, index) => call.Argument is MarkupCallArgument.Elements
			&& GetElements(conversion.Creation.Initializer!.Expressions[conversion.KeptMemberCount + index]) is [ExpressionSyntax onlyElement]
				? new[] { onlyElement }
				: []);

	// Without a type of its own, each branch of a choice would create the span too.
	static IEnumerable<ExpressionSyntax> GetResults(ExpressionSyntax element) => element switch
	{
		ParenthesizedExpressionSyntax parenthesized => GetResults(parenthesized.Expression),
		PostfixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.SuppressNullableWarningExpression } suppression => GetResults(suppression.Operand),
		ConditionalExpressionSyntax choice => GetResults(choice.WhenTrue).Concat(GetResults(choice.WhenFalse)),
		SwitchExpressionSyntax choice => choice.Arms.SelectMany(static arm => GetResults(arm.Expression)),
		_ => [element]
	};

	static IReadOnlyList<ExpressionSyntax> GetElements(ExpressionSyntax member) => member switch
	{
		AssignmentExpressionSyntax { Right: InitializerExpressionSyntax list } => list.Expressions,
		AssignmentExpressionSyntax { Right: ExpressionSyntax value } when CollectionElements.TryGet(value, out var elements) => elements.Expressions,
		_ => []
	};

	// The calls that already follow the initializer line up with the new ones.
	void AlignFollowingCalls(InitializerConversion conversion)
	{
		if (GetNewIndentation(conversion) is not string newIndentation)
		{
			return;
		}

		var oldIndentation = GetLineIndentation(conversion.Creation.Initializer!.CloseBraceToken);
		var isFirstCall = true;
		foreach (var call in FluentChain.FromRoot(conversion.Creation).Calls)
		{
			var dot = ((MemberAccessExpressionSyntax)call.Expression).OperatorToken;
			var isFirstOnLine = IsFirstOnLine(dot);
			if (isFirstOnLine)
			{
				oldIndentation = GetLineIndentation(dot);
			}

			followingCalls[call] = new(oldIndentation, newIndentation, isFirstOnLine || isFirstCall);
			isFirstCall = false;
		}
	}

	/// <summary>Gets the indentation of the new calls, or null when they stay on one line.</summary>
	string? GetNewIndentation(InitializerConversion conversion)
	{
		var initializer = conversion.Creation.Initializer!;
		var firstMovedToken = initializer.Expressions[conversion.KeptMemberCount].GetFirstToken();
		if (initializer.IsKind(SyntaxKind.CollectionInitializerExpression) || !(IsFirstOnLine(initializer.Expressions[0].GetFirstToken()) || IsFirstOnLine(firstMovedToken)))
		{
			return null;
		}

		if (conversion.KeptMemberCount > 0)
		{
			return GetLineIndentation(IsFirstOnLine(initializer.CloseBraceToken) ? initializer.CloseBraceToken : initializer.OpenBraceToken);
		}

		var braceIndentation = GetLineIndentation(initializer.CloseBraceToken);
		return braceIndentation.Length > GetLineIndentation(conversion.Creation.NewKeyword).Length
			? braceIndentation
			: GetLineIndentation(firstMovedToken);
	}

	SyntaxNode Convert(BaseObjectCreationExpressionSyntax original, BaseObjectCreationExpressionSyntax creation)
	{
		if (!conversions.TryGetValue(original, out var conversion))
		{
			return creation;
		}

		var initializer = creation.Initializer!;
		var newIndentation = GetNewIndentation(conversion);
		var oldIndentation = GetLineIndentation(original.Initializer!.Expressions[conversion.KeptMemberCount].GetFirstToken());
		var alignment = new Alignment(oldIndentation, newIndentation ?? oldIndentation, newIndentation is not null);

		var typedCreation = AddTypeName(creation, conversion.CreatedType, original.SpanStart);
		ExpressionSyntax result;
		List<SyntaxTrivia> gap;
		if (conversion.KeptMemberCount > 0)
		{
			List<SyntaxTrivia> afterLastKeptMember = [.. GetAllTrivia(initializer.Expressions.GetSeparator(conversion.KeptMemberCount - 1))];
			// A comment that ends the line belongs to the member that stays. Any other one stands in front of the first member that moves.
			var staysOnItsLine = afterLastKeptMember.Exists(IsLineBreak);

			result = KeepFirstMembers(typedCreation, conversion.KeptMemberCount, newIndentation is null
				? [SyntaxFactory.Space]
				: [.. staysOnItsLine ? afterLastKeptMember : [CreateLineBreak(original)], SyntaxFactory.Whitespace(newIndentation)]);
			gap = newIndentation is null ? [] : [CreateLineBreak(original)];
			if (!staysOnItsLine)
			{
				gap.AddRange([SyntaxFactory.Space, .. afterLastKeptMember.SkipWhile(IsSpace)]);
			}
		}
		else
		{
			var head = typedCreation.WithInitializer(null).WithArgumentList(typedCreation.ArgumentList ?? SyntaxFactory.ParseArgumentList("()"));
			gap = [.. (typedCreation.ArgumentList ?? (SyntaxNode)typedCreation.Type).GetTrailingTrivia(), .. GetTriviaLeftBy(initializer.OpenBraceToken)];
			result = head.WithType(head.Type.WithoutTrailingTrivia()).WithArgumentList(head.ArgumentList!.WithoutTrailingTrivia());
		}

		if (initializer.IsKind(SyntaxKind.CollectionInitializerExpression))
		{
			var afterType = (typedCreation.ArgumentList ?? (SyntaxNode)typedCreation.Type).GetTrailingTrivia();
			var elements = AlignElements(original.Initializer.OpenBraceToken, original.NewKeyword).MoveLinesOf(CreateElementArguments(initializer, afterType));
			return AddCall(result, [], conversion.Calls[0].MethodName, elements).WithTrailingTrivia(initializer.CloseBraceToken.TrailingTrivia);
		}

		var lastGap = GetTriviaBeforeCloseBrace(initializer);
		var isLastCommentAbove = lastGap.Exists(IsComment) && !IsFollowedByCallOnNewLine(original);

		for (var index = conversion.KeptMemberCount; index < initializer.Expressions.Count; index++)
		{
			var assignment = (AssignmentExpressionSyntax)initializer.Expressions[index];
			var call = conversion.Calls[index - conversion.KeptMemberCount];
			gap.AddRange(assignment.GetLeadingTrivia());

			if (isLastCommentAbove && index == initializer.Expressions.Count - 1)
			{
				// `;`, `,` or `)` follows the last call, and would move to the line below a comment that ends the line.
				// A commented-out member has its own line break in front of it, and `gap` may end with one already.
				gap.AddRange(gap.Exists(IsLineBreak)
					? lastGap.SkipWhile(static trivia => IsSpace(trivia) || IsLineBreak(trivia))
					: gap.Count is 0 ? lastGap : lastGap.SkipWhile(IsSpace));
			}

			var originalMember = (AssignmentExpressionSyntax)original.Initializer.Expressions[index];
			var arguments = call.Argument switch
			{
				MarkupCallArgument.Elements => CreateElementArguments(assignment, originalMember),
				MarkupCallArgument.Lengths => CreateLengthArguments(assignment, originalMember, call.Lengths!),
				MarkupCallArgument.OwnArguments => MoveArguments(assignment, originalMember),
				_ => CreateArguments(assignment, call.Argument)
			};

			arguments = alignment.MoveLinesOf(arguments);
			result = AddCall(result, RemoveBlankLines(gap, newIndentation), call.MethodName, arguments);
			gap = [.. assignment.GetTrailingTrivia(), .. index < initializer.Expressions.SeparatorCount ? GetAllTrivia(initializer.Expressions.GetSeparator(index)) : []];
		}

		return result.WithTrailingTrivia(lastGap.Exists(IsComment) && !isLastCommentAbove
			? [.. RemoveBlankLines(TrimAfterLastComment(lastGap), newIndentation), .. initializer.CloseBraceToken.TrailingTrivia]
			: initializer.CloseBraceToken.TrailingTrivia);
	}

	/// <summary>Elements between indented braces, or between several levels of them, are deeper than arguments.</summary>
	Alignment AlignElements(SyntaxToken openBrace, SyntaxToken firstTokenOfOwner)
	{
		var newIndentation = GetLineIndentation(firstTokenOfOwner);
		var braceIndentation = GetLineIndentation(openBrace);
		return new(braceIndentation.Length > newIndentation.Length ? braceIndentation : newIndentation, newIndentation, StartsLine: false);
	}

	ArgumentListSyntax CreateElementArguments(AssignmentExpressionSyntax assignment, AssignmentExpressionSyntax originalMember)
	{
		if (originalMember.Right is InitializerExpressionSyntax originalList)
		{
			return AlignElements(originalList.OpenBraceToken, originalMember.GetFirstToken())
				.MoveLinesOf(CreateElementArguments((InitializerExpressionSyntax)assignment.Right, GetTriviaBeforeValue(assignment)));
		}

		if (!CollectionElements.TryGet(originalMember.Right, out var originalCollection) || !CollectionElements.TryGet(assignment.Right, out var collection))
		{
			throw new InvalidOperationException($"`{originalMember.Right}` doesn't create a collection");
		}

		return CreateNewCollectionArguments(originalCollection, collection, collection.Expressions, assignment, originalMember);
	}

	ArgumentListSyntax CreateNewCollectionArguments(CollectionElements originalCollection, CollectionElements collection, IReadOnlyList<ExpressionSyntax> arguments, AssignmentExpressionSyntax assignment, AssignmentExpressionSyntax originalMember)
	{
		var firstElement = originalCollection.Expressions[0].GetFirstToken();
		var startsLine = IsFirstOnLine(firstElement);
		var braceIndentation = GetLineIndentation(originalCollection.OpenBrace);
		var elementIndentation = startsLine ? GetLineIndentation(firstElement) : braceIndentation + (braceIndentation.EndsWith(" ", StringComparison.Ordinal) ? "    " : "\t");

		return AlignElements(originalCollection.OpenBrace, originalMember.GetFirstToken())
			.MoveLinesOf(CreateElementArguments(collection, arguments, assignment.Right, GetTriviaBeforeValue(assignment), startsLine, elementIndentation, braceIndentation));
	}

	// The collection goes, with its type name and however many braces, so only the comments of what goes stay.
	static ArgumentListSyntax CreateElementArguments(CollectionElements collection, IReadOnlyList<ExpressionSyntax> arguments, ExpressionSyntax value, IEnumerable<SyntaxTrivia> beforeValue, bool startsLine, string elementIndentation, string braceIndentation)
	{
		var (first, last) = (collection.Expressions[0], collection.Expressions[collection.Expressions.Count - 1]);
		var tokens = value.DescendantTokens().ToList();
		var beforeElements = beforeValue
			.Concat(tokens.Where(token => token.Span.End <= first.SpanStart).SelectMany(GetAllTrivia))
			.Concat(first.GetLeadingTrivia());
		var afterElements = last.GetTrailingTrivia()
			.Concat(tokens.Where(token => token.SpanStart >= last.Span.End).SelectMany(token => token == tokens[tokens.Count - 1] ? token.LeadingTrivia : GetAllTrivia(token)));

		var keptBefore = KeepComments(beforeElements, elementIndentation);
		// The line breaks belonged to the braces that go, and only a comment still needs one.
		if (!startsLine && !keptBefore.Exists(IsComment))
		{
			keptBefore.Clear();
		}

		if (keptBefore.Count > 0)
		{
			keptBefore.Add(IsLineBreak(keptBefore[keptBefore.Count - 1]) ? SyntaxFactory.Whitespace(elementIndentation) : SyntaxFactory.Space);
		}

		var keptAfter = KeepComments(afterElements, elementIndentation);
		if (keptAfter.Count > 0 && IsLineBreak(keptAfter[keptAfter.Count - 1]))
		{
			keptAfter.Add(SyntaxFactory.Whitespace(braceIndentation));
		}

		return CreateArgumentList(keptBefore, CreateSeparatedArguments(arguments, collection.Separators), keptAfter);
	}

	/// <summary>Writes the lengths on one line, because they are much shorter than the definitions. A list with a comment, or one that is too long for a line, keeps its lines.</summary>
	ArgumentListSyntax CreateLengthArguments(AssignmentExpressionSyntax assignment, AssignmentExpressionSyntax originalMember, IReadOnlyList<ExpressionSyntax> lengths)
	{
		var list = GridDefinitionsReader.FindList(assignment.Right);
		var originalList = GridDefinitionsReader.FindList(originalMember.Right);
		if (list is null || originalList is null)
		{
			throw new InvalidOperationException($"`{originalMember.Right}` isn't a list of definitions");
		}

		var beforeValue = GetTriviaBeforeValue(assignment);
		var fitsOnOneLine = lengths.Sum(static length => length.Span.Length) <= maximumLengthOnOneLine && !lengths.Any(static length => length.DescendantTrivia().Any(IsLineBreak));
		if (fitsOnOneLine && !beforeValue.Exists(IsComment) && !HasCommentAroundElements(assignment.Right, list))
		{
			return CreateArgumentList([], SyntaxFactory.SeparatedList(lengths.Select(SyntaxFactory.Argument), Enumerable.Repeat(SyntaxFactory.Token([], SyntaxKind.CommaToken, [SyntaxFactory.Space]), lengths.Count - 1)), []);
		}

		List<ExpressionSyntax> movedLengths = [.. lengths.Select((length, index) => AlignWithDefinition(length, originalList.Expressions[index])
			.WithLeadingTrivia(list.Expressions[index].GetLeadingTrivia())
			.WithTrailingTrivia(list.Expressions[index].GetTrailingTrivia()))];
		if (originalMember.Right is not InitializerExpressionSyntax)
		{
			return CreateNewCollectionArguments(originalList, list, movedLengths, assignment, originalMember);
		}

		var movedList = SyntaxFactory.InitializerExpression(
			SyntaxKind.CollectionInitializerExpression,
			SyntaxFactory.Token([], SyntaxKind.OpenBraceToken, []),
			SyntaxFactory.SeparatedList(movedLengths, list.Separators),
			SyntaxFactory.Token(list.CloseBrace.LeadingTrivia, SyntaxKind.CloseBraceToken, []));

		return AlignElements(originalList.OpenBrace, originalMember.GetFirstToken())
			.MoveLinesOf(CreateElementArguments(movedList, [.. beforeValue, .. GetTriviaLeftBy(list.OpenBrace)]));
	}

	// The braces or parentheses that made the length's lines deeper than its definition go away.
	ExpressionSyntax AlignWithDefinition(ExpressionSyntax length, ExpressionSyntax originalDefinition)
		=> GridDefinitionsReader.FindLength(originalDefinition) is ExpressionSyntax originalLength
			? new Alignment(GetLineIndentation(originalLength.GetFirstToken()), GetLineIndentation(originalDefinition.GetFirstToken()), StartsLine: false).MoveLinesOf(length)
			: length;

	// A comment inside a length moves with it.
	static bool HasCommentAroundElements(ExpressionSyntax value, CollectionElements list)
		=> value.DescendantTrivia().Any(trivia => IsComment(trivia)
			&& value.Span.Contains(trivia.Span)
			&& !list.Expressions.Any(element => element.Span.Contains(trivia.Span)))
			|| value.GetLeadingTrivia().Any(IsComment);

	/// <summary>Moves the arguments of <c>Rows.Define(...)</c> or <c>new DataTemplate(...)</c> as they are.</summary>
	ArgumentListSyntax MoveArguments(AssignmentExpressionSyntax assignment, AssignmentExpressionSyntax originalMember)
	{
		// Only the arguments were one level deeper for standing after `Rows.Define(`. A comment in front of the call moves with the member.
		var argumentList = AlignElements(originalMember.Right.GetFirstToken(), originalMember.GetFirstToken())
			.MoveLinesOf(assignment.Right is BaseObjectCreationExpressionSyntax creation ? creation.ArgumentList! : ((InvocationExpressionSyntax)assignment.Right).ArgumentList);
		var arguments = argumentList.Arguments;
		var beforeClose = argumentList.CloseParenToken.LeadingTrivia.InsertRange(0, arguments.Last().GetTrailingTrivia());
		List<SyntaxTrivia> beforeValue = [.. GetTriviaBeforeValue(assignment), .. assignment.Right.GetLeadingTrivia()];
		List<SyntaxTrivia> afterOpen = [.. beforeValue.Exists(IsComment) ? beforeValue : [], .. argumentList.OpenParenToken.TrailingTrivia, .. arguments[0].GetLeadingTrivia()];
		arguments = arguments.Replace(arguments[0], arguments[0].WithoutLeadingTrivia());
		arguments = arguments.Replace(arguments.Last(), arguments.Last().WithoutTrailingTrivia());
		return CreateArgumentList(afterOpen, arguments, beforeClose);
	}

	/// <summary>Keeps the comments and, after each line that has one, its line break. A comment that starts a line gets <paramref name="indentation"/>.</summary>
	static List<SyntaxTrivia> KeepComments(IEnumerable<SyntaxTrivia> trivia, string indentation)
	{
		var result = new List<SyntaxTrivia>();
		var isAtLineStart = false;
		foreach (var item in trivia)
		{
			if (IsComment(item))
			{
				result.AddRange([isAtLineStart ? SyntaxFactory.Whitespace(indentation) : SyntaxFactory.Space, item]);
				isAtLineStart = item.IsKind(SyntaxKind.SingleLineDocumentationCommentTrivia);
			}
			else if (IsLineBreak(item) && !isAtLineStart)
			{
				result.Add(item);
				isAtLineStart = true;
			}
		}

		return result;
	}

	ObjectCreationExpressionSyntax AddTypeName(BaseObjectCreationExpressionSyntax creation, INamedTypeSymbol createdType, int position)
		=> creation as ObjectCreationExpressionSyntax
			?? SyntaxFactory.ObjectCreationExpression(
				creation.NewKeyword.WithTrailingTrivia(SyntaxFactory.Space),
				SyntaxFactory.ParseTypeName(createdType.WithNullableAnnotation(NullableAnnotation.None).ToMinimalDisplayString(semanticModel, position)),
				creation.ArgumentList,
				creation.Initializer);

	static ObjectCreationExpressionSyntax KeepFirstMembers(ObjectCreationExpressionSyntax creation, int keptMemberCount, SyntaxTriviaList beforeCloseBrace)
	{
		var initializer = creation.Initializer!;
		var keptMembers = SyntaxFactory.SeparatedList(initializer.Expressions.Take(keptMemberCount), initializer.Expressions.GetSeparators().Take(keptMemberCount - 1));

		return creation.WithInitializer(initializer
			.WithExpressions(keptMembers)
			.WithCloseBraceToken(SyntaxFactory.Token(beforeCloseBrace, SyntaxKind.CloseBraceToken, [])));
	}

	static ExpressionSyntax AddCall(ExpressionSyntax receiver, IEnumerable<SyntaxTrivia> beforeDot, string methodName, ArgumentListSyntax arguments)
		=> SyntaxFactory.InvocationExpression(
			SyntaxFactory.MemberAccessExpression(
				SyntaxKind.SimpleMemberAccessExpression,
				receiver,
				SyntaxFactory.Token([.. beforeDot], SyntaxKind.DotToken, []),
				SyntaxFactory.IdentifierName(SyntaxFactory.ParseToken(methodName))),
			arguments);

	static List<SyntaxTrivia> GetTriviaBeforeValue(AssignmentExpressionSyntax assignment)
		=> [.. assignment.Left.GetTrailingTrivia(), .. GetAllTrivia(assignment.OperatorToken)];

	static ArgumentListSyntax CreateArguments(AssignmentExpressionSyntax assignment, MarkupCallArgument argument)
	{
		var beforeValue = GetTriviaBeforeValue(assignment);
		return argument is MarkupCallArgument.Value
			? CreateArgumentList([.. beforeValue, .. assignment.Right.GetLeadingTrivia()], [SyntaxFactory.Argument(assignment.Right.WithoutTrivia())], [])
			: CreateArgumentList([], [], [.. beforeValue.SkipWhile(IsSpace), .. assignment.Right.GetLeadingTrivia()]);
	}

	static ArgumentListSyntax CreateElementArguments(InitializerExpressionSyntax collection, IEnumerable<SyntaxTrivia> beforeOpenBrace)
	{
		var elements = collection.Expressions;
		List<SyntaxTrivia> beforeElements = [.. beforeOpenBrace, .. GetTriviaLeftBy(collection.OpenBraceToken), .. elements[0].GetLeadingTrivia()];

		return CreateArgumentList(beforeElements, CreateSeparatedArguments(elements, elements.GetSeparators()), GetTriviaBeforeCloseBrace(collection));
	}

	// The trivia before the first element and after the last one goes inside the parentheses.
	static SeparatedSyntaxList<ArgumentSyntax> CreateSeparatedArguments(IReadOnlyList<ExpressionSyntax> elements, IEnumerable<SyntaxToken> separators)
		=> SyntaxFactory.SeparatedList(
			elements.Select((element, index) => SyntaxFactory.Argument(index switch
			{
				_ when elements.Count is 1 => element.WithoutTrivia(),
				0 => element.WithoutLeadingTrivia(),
				_ when index == elements.Count - 1 => element.WithoutTrailingTrivia(),
				_ => element
			})),
			separators.Take(elements.Count - 1));

	static ArgumentListSyntax CreateArgumentList(IEnumerable<SyntaxTrivia> afterOpenParenthesis, SeparatedSyntaxList<ArgumentSyntax> arguments, IReadOnlyCollection<SyntaxTrivia> beforeCloseParenthesis)
	{
		var (lineEnd, nextLines) = SplitAfterFirstLineBreak(RemoveBlankLines(afterOpenParenthesis, null));
		if (nextLines.Count > 0 && arguments.Count > 0)
		{
			arguments = arguments.Replace(arguments[0], arguments[0].WithLeadingTrivia(nextLines));
		}

		return SyntaxFactory.ArgumentList(
			SyntaxFactory.Token([], SyntaxKind.OpenParenToken, [.. nextLines.Count is 0 ? lineEnd.SkipWhile(IsSpace) : lineEnd]),
			arguments,
			SyntaxFactory.Token(beforeCloseParenthesis.Any(IsComment) ? [.. beforeCloseParenthesis] : [], SyntaxKind.CloseParenToken, []));
	}

	/// <summary>Everything between the last member and the closing brace.</summary>
	static List<SyntaxTrivia> GetTriviaBeforeCloseBrace(InitializerExpressionSyntax initializer)
	{
		var members = initializer.Expressions;
		return [.. members.Last().GetTrailingTrivia(), .. members.SeparatorCount == members.Count ? GetAllTrivia(members.GetSeparator(members.Count - 1)) : [], .. initializer.CloseBraceToken.LeadingTrivia];
	}

	/// <summary>What stays when a brace goes: nothing when it is alone on its line, which goes with it.</summary>
	static IEnumerable<SyntaxTrivia> GetTriviaLeftBy(SyntaxToken brace)
	{
		var trivia = GetAllTrivia(brace);
		return IsFirstOnLine(brace) && brace.TrailingTrivia.Any(SyntaxKind.EndOfLineTrivia) && !trivia.Any(IsComment) ? [] : trivia;
	}

	static IEnumerable<SyntaxTrivia> GetAllTrivia(SyntaxToken token) => token.LeadingTrivia.Concat(token.TrailingTrivia);

	/// <summary>Keeps the comments and one line break of what stood between two members, because chains have no blank lines.</summary>
	static List<SyntaxTrivia> RemoveBlankLines(IEnumerable<SyntaxTrivia> trivia, string? newIndentation)
	{
		var gap = trivia.ToList();
		var firstLineBreak = gap.FindIndex(IsLineBreak);

		if (!gap.Exists(IsComment))
		{
			return firstLineBreak < 0 ? [] : [gap[firstLineBreak], .. newIndentation is null ? gap.Skip(gap.FindLastIndex(IsLineBreak) + 1) : [SyntaxFactory.Whitespace(newIndentation)]];
		}

		if (firstLineBreak < 0)
		{
			return [SyntaxFactory.Space, .. gap.SkipWhile(IsSpace)];
		}

		if (!gap.Take(firstLineBreak).Any(IsComment))
		{
			gap.RemoveRange(0, firstLineBreak);
		}

		return newIndentation is null ? gap : [.. Indent(gap, newIndentation, isAtLineStart: false)];
	}

	static IEnumerable<SyntaxTrivia> Indent(IEnumerable<SyntaxTrivia> trivia, string newIndentation, bool isAtLineStart)
	{
		foreach (var item in trivia)
		{
			yield return isAtLineStart && IsSpace(item) ? SyntaxFactory.Whitespace(newIndentation) : item;
			isAtLineStart = EndsLine(item);
		}

		if (isAtLineStart)
		{
			yield return SyntaxFactory.Whitespace(newIndentation);
		}
	}

	static List<SyntaxTrivia> TrimAfterLastComment(List<SyntaxTrivia> trivia) => trivia.GetRange(0, trivia.FindLastIndex(IsComment) + 1);

	static (IReadOnlyList<SyntaxTrivia> LineEnd, IReadOnlyList<SyntaxTrivia> NextLines) SplitAfterFirstLineBreak(List<SyntaxTrivia> trivia)
	{
		var count = trivia.FindIndex(IsLineBreak) + 1;
		return count is 0 ? (trivia, []) : (trivia.GetRange(0, count), trivia.GetRange(count, trivia.Count - count));
	}

	bool IsFollowedByCallOnNewLine(BaseObjectCreationExpressionSyntax creation)
		=> FluentChain.FromRoot(creation).Calls is [var firstCall, ..] && followingCalls.TryGetValue(firstCall, out var alignment) && alignment.StartsLine;

	SyntaxTrivia CreateLineBreak(SyntaxNode node)
	{
		var line = text.Lines.GetLineFromPosition(node.SpanStart);
		return SyntaxFactory.EndOfLine(line.End < line.EndIncludingLineBreak ? text.ToString(TextSpan.FromBounds(line.End, line.EndIncludingLineBreak)) : "\n");
	}

	string GetLineIndentation(SyntaxToken token)
	{
		var line = text.ToString(text.Lines.GetLineFromPosition(token.SpanStart).Span);
		return line.Substring(0, line.Length - line.TrimStart().Length);
	}

	static bool IsFirstOnLine(SyntaxToken token)
		=> token.LeadingTrivia.Any(SyntaxKind.EndOfLineTrivia) || token.GetPreviousToken().TrailingTrivia.Any(SyntaxKind.EndOfLineTrivia);

	static bool EndsLine(SyntaxTrivia trivia) => IsLineBreak(trivia) || trivia.IsDirective || trivia.IsKind(SyntaxKind.DisabledTextTrivia);

	static bool IsLineBreak(SyntaxTrivia trivia) => trivia.IsKind(SyntaxKind.EndOfLineTrivia);

	static bool IsSpace(SyntaxTrivia trivia) => trivia.IsKind(SyntaxKind.WhitespaceTrivia);

	static bool IsComment(SyntaxTrivia trivia)
		=> trivia.Kind() is SyntaxKind.SingleLineCommentTrivia or SyntaxKind.MultiLineCommentTrivia or SyntaxKind.SingleLineDocumentationCommentTrivia or SyntaxKind.MultiLineDocumentationCommentTrivia;

	/// <summary>How far the lines of a call move.</summary>
	readonly record struct Alignment(string OldIndentation, string NewIndentation, bool StartsLine)
	{
		// Only the spaces in front of a line's first token change, never the text of a multi-line string.
		public TNode MoveLinesOf<TNode>(TNode node) where TNode : SyntaxNode
		{
			var (oldIndentation, newIndentation) = (OldIndentation, NewIndentation);
			if (string.Equals(oldIndentation, newIndentation, StringComparison.Ordinal))
			{
				return node;
			}

			return node.ReplaceTokens(
				node.DescendantTokens().Where(static token => token.LeadingTrivia.Any(SyntaxKind.WhitespaceTrivia)),
				(original, token) => token.WithLeadingTrivia(MoveLines(token.LeadingTrivia, original.GetPreviousToken().TrailingTrivia.Any(SyntaxKind.EndOfLineTrivia), oldIndentation, newIndentation)));
		}

		static IEnumerable<SyntaxTrivia> MoveLines(SyntaxTriviaList trivia, bool isAtLineStart, string oldIndentation, string newIndentation)
		{
			foreach (var item in trivia)
			{
				yield return isAtLineStart && IsSpace(item) && item.ToString().StartsWith(oldIndentation, StringComparison.Ordinal)
					? SyntaxFactory.Whitespace(newIndentation + item.ToString().Substring(oldIndentation.Length))
					: item;
				isAtLineStart = EndsLine(item);
			}
		}
	}
}