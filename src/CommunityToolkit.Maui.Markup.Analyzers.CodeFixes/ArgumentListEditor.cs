using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CommunityToolkit.Maui.Markup.Analyzers;

/// <summary>Adds, changes, removes and names one argument, and keeps the comments and line breaks of the others.</summary>
static class ArgumentListEditor
{
	public static ArgumentListSyntax Replace(ArgumentListSyntax argumentList, ArgumentSyntax argument, ExpressionSyntax expression)
		=> argumentList.ReplaceNode(argument, argument.WithExpression(expression.WithTriviaFrom(argument.Expression)));

	/// <summary>Adds a named argument after the given one, or at the end.</summary>
	public static ArgumentListSyntax Insert(ArgumentListSyntax argumentList, ArgumentSyntax? after, string parameterName, ExpressionSyntax expression)
	{
		var arguments = argumentList.Arguments.ToList();
		var separators = argumentList.Arguments.GetSeparators().ToList();
		var index = after is null ? arguments.Count : arguments.IndexOf(after) + 1;
		// Parsed nodes have no elastic trivia, so the editor's formatter leaves the line's indentation as it is.
		var newArgument = SyntaxFactory.ParseArgumentList($"({parameterName}: {expression})").Arguments[0];

		var previous = arguments[index - 1];
		var tokenBeforePrevious = previous.GetFirstToken().GetPreviousToken();
		var isOnOwnLine = tokenBeforePrevious.TrailingTrivia.Any(SyntaxKind.EndOfLineTrivia);

		var lineBreak = GetLineBreak(argumentList);

		if (index < arguments.Count)
		{
			// The existing separator stays behind the previous argument, with its comment and line break.
			var startsLine = separators[index - 1].TrailingTrivia.Any(SyntaxKind.EndOfLineTrivia);
			if (startsLine)
			{
				newArgument = newArgument.WithLeadingTrivia(GetIndentation(arguments[index]));
			}

			arguments.Insert(index, newArgument);
			separators.Insert(index, SyntaxFactory.Token(default, SyntaxKind.CommaToken, SyntaxFactory.TriviaList(startsLine ? lineBreak : SyntaxFactory.Space)));
		}
		else
		{
			// A comment after the last argument has to stay before the line break, and after the new comma.
			var trailing = previous.GetTrailingTrivia();
			var endsLine = trailing.Any(SyntaxKind.EndOfLineTrivia);
			var hasComment = HasComment(trailing);
			if (isOnOwnLine)
			{
				newArgument = newArgument.WithLeadingTrivia(GetIndentation(previous));
			}

			var commaTrivia = hasComment ? trailing : SyntaxFactory.TriviaList();
			if (isOnOwnLine && !commaTrivia.Any(SyntaxKind.EndOfLineTrivia))
			{
				commaTrivia = commaTrivia.Add(lineBreak);
			}
			else if (!commaTrivia.Any(SyntaxKind.EndOfLineTrivia) && (commaTrivia.Count is 0 || commaTrivia.Last().IsKind(SyntaxKind.MultiLineCommentTrivia)))
			{
				commaTrivia = commaTrivia.Add(SyntaxFactory.Space);
			}

			arguments[index - 1] = previous.WithTrailingTrivia();
			separators.Add(SyntaxFactory.Token(default, SyntaxKind.CommaToken, commaTrivia));
			arguments.Add(endsLine ? newArgument.WithTrailingTrivia(lineBreak) : newArgument);
		}

		return argumentList.WithArguments(SyntaxFactory.SeparatedList(arguments, separators));
	}

	/// <summary>Removes the argument, or passes null in its place when removing it would move other arguments or lose a comment.</summary>
	public static ArgumentListSyntax Remove(ArgumentListSyntax argumentList, ArgumentSyntax argument)
	{
		var arguments = argumentList.Arguments.ToList();
		var separators = argumentList.Arguments.GetSeparators().ToList();
		var index = arguments.IndexOf(argument);

		var isFollowedByPositionalArgument = arguments.Skip(index + 1).Any(static later => later.NameColon is null);
		var losesComment = HasComment(argument.DescendantTrivia())
			|| (index > 0 && HasComment(separators[index - 1].TrailingTrivia))
			|| (index < separators.Count && HasComment(separators[index].TrailingTrivia));

		if (isFollowedByPositionalArgument || losesComment || index is 0)
		{
			return Replace(argumentList, argument, SyntaxFactory.LiteralExpression(SyntaxKind.NullLiteralExpression));
		}

		arguments.RemoveAt(index);
		if (index == arguments.Count)
		{
			arguments[index - 1] = arguments[index - 1].WithTrailingTrivia(argument.GetTrailingTrivia());
			separators.RemoveAt(index - 1);
		}
		else
		{
			separators.RemoveAt(index);
		}

		return argumentList.WithArguments(SyntaxFactory.SeparatedList(arguments, separators));
	}

	/// <summary>Takes the argument out of the list, for a method that has no such parameter, and keeps the comments around it.</summary>
	public static ArgumentListSyntax Delete(ArgumentListSyntax argumentList, ArgumentSyntax argument)
	{
		var arguments = argumentList.Arguments.ToList();
		var separators = argumentList.Arguments.GetSeparators().ToList();
		var index = arguments.IndexOf(argument);
		var (ownLineComments, leadingComments) = SplitLeadingComments(argument);
		var comments = leadingComments.Concat(argument.GetTrailingTrivia().Where(IsComment)).ToList();

		if (index == arguments.Count - 1 && ownLineComments.Count > 0)
		{
			var previous = arguments[index - 1];
			var afterComma = separators[index - 1].TrailingTrivia;
			var trailing = previous.GetTrailingTrivia()
				.AddRange(HasComment(afterComma) ? afterComma : default)
				.AddRange(HasComment(argument.GetTrailingTrivia()) ? argument.GetTrailingTrivia() : default);

			if (!trailing.Any(SyntaxKind.EndOfLineTrivia))
			{
				trailing = trailing.Add(GetLineBreak(argumentList));
			}

			trailing = trailing.AddRange(ownLineComments);

			// A parenthesis that shared the removed argument's line has no indentation of its own.
			if (!argument.GetTrailingTrivia().Any(SyntaxKind.EndOfLineTrivia) && !argumentList.CloseParenToken.LeadingTrivia.Any(SyntaxKind.WhitespaceTrivia))
			{
				trailing = trailing.AddRange(GetIndentation(argument));
			}

			arguments[index - 1] = previous.WithTrailingTrivia(trailing);
			separators.RemoveAt(index - 1);
		}
		else if (index == arguments.Count - 1)
		{
			var previous = arguments[index - 1];
			var afterComma = separators[index - 1].TrailingTrivia;
			var trailing = previous.GetTrailingTrivia()
				.AddRange(HasComment(afterComma) ? afterComma : default)
				.AddRange(argument.GetTrailingTrivia());

			arguments[index - 1] = previous.WithTrailingTrivia(trailing);
			separators.RemoveAt(index - 1);
		}
		else
		{
			var followingTrivia = separators[index].TrailingTrivia;
			// The first argument has no argument before it, so the comments on its line move down with those above it.
			IReadOnlyList<SyntaxTrivia> orphaned = index is 0 ? [.. comments, .. followingTrivia.Where(IsComment)] : [];
			if (ownLineComments.Count > 0 || orphaned.Count > 0)
			{
				var next = arguments[index + 1];
				var endsLine = followingTrivia.Concat(argument.GetTrailingTrivia()).Any(static trivia => trivia.IsKind(SyntaxKind.EndOfLineTrivia));
				var nextTrivia = next.GetLeadingTrivia();
				if ((orphaned.Count is 0 || endsLine) && !nextTrivia.Any(SyntaxKind.WhitespaceTrivia))
				{
					nextTrivia = GetIndentation(argument).AddRange(nextTrivia);
				}

				var above = SyntaxFactory.TriviaList(ownLineComments);
				if (orphaned.Count > 0)
				{
					above = above.AddRange(GetIndentation(argument)).AddRange(orphaned.SelectMany(static comment => new[] { comment, SyntaxFactory.Space }));
					if (endsLine)
					{
						above = above.RemoveAt(above.Count - 1).Add(GetLineBreak(argumentList));
					}
				}

				arguments[index + 1] = next.WithLeadingTrivia(above.AddRange(nextTrivia));
			}

			if (index > 0 && (comments.Count > 0 || HasComment(followingTrivia)))
			{
				var previousTrivia = separators[index - 1].TrailingTrivia;

				// The dropped argument's comment can end the line before, which keeps the indentation of the next one.
				var kept = comments.Count is 0 && !HasComment(previousTrivia)
					? followingTrivia
					: previousTrivia.AddRange(comments).AddRange(HasComment(followingTrivia) ? followingTrivia : default);
				separators[index - 1] = separators[index - 1].WithTrailingTrivia(kept);
			}

			separators.RemoveAt(index);
		}

		arguments.RemoveAt(index);
		return argumentList.WithArguments(SyntaxFactory.SeparatedList(arguments, separators));
	}

	/// <summary>Adds a positional argument in front of the others.</summary>
	public static ArgumentListSyntax InsertFirst(ArgumentListSyntax argumentList, ExpressionSyntax expression)
	{
		var arguments = argumentList.Arguments.ToList();
		var separators = argumentList.Arguments.GetSeparators().ToList();
		var startsLine = argumentList.OpenParenToken.TrailingTrivia.Any(SyntaxKind.EndOfLineTrivia);
		var newArgument = SyntaxFactory.ParseArgumentList($"({expression})").Arguments[0];

		arguments.Insert(0, startsLine ? newArgument.WithLeadingTrivia(GetIndentation(arguments[0])) : newArgument);
		separators.Insert(0, SyntaxFactory.Token(default, SyntaxKind.CommaToken, SyntaxFactory.TriviaList(startsLine ? GetLineBreak(argumentList) : SyntaxFactory.Space)));

		return argumentList.WithArguments(SyntaxFactory.SeparatedList(arguments, separators));
	}

	/// <summary>Names the argument, or renames it.</summary>
	public static ArgumentListSyntax Name(ArgumentListSyntax argumentList, ArgumentSyntax argument, string parameterName)
	{
		var name = SyntaxFactory.IdentifierName(parameterName);
		var named = argument.NameColon is NameColonSyntax nameColon
			? argument.WithNameColon(nameColon.WithName(name.WithTriviaFrom(nameColon.Name)))
			: argument.WithoutLeadingTrivia()
				.WithNameColon(SyntaxFactory.NameColon(name).WithColonToken(SyntaxFactory.Token(SyntaxKind.ColonToken).WithTrailingTrivia(SyntaxFactory.Space)))
				.WithLeadingTrivia(argument.GetLeadingTrivia());

		return argumentList.ReplaceNode(argument, named);
	}

	static SyntaxTrivia GetLineBreak(ArgumentListSyntax argumentList)
	{
		var lineBreak = argumentList.SyntaxTree.GetRoot().DescendantTrivia().FirstOrDefault(static trivia => trivia.IsKind(SyntaxKind.EndOfLineTrivia));
		return lineBreak == default ? SyntaxFactory.LineFeed : lineBreak;
	}

	/// <returns>The lines above the argument that hold a comment, and the comments that share the argument's own line.</returns>
	static (IReadOnlyList<SyntaxTrivia> OwnLines, IReadOnlyList<SyntaxTrivia> SameLine) SplitLeadingComments(ArgumentSyntax argument)
	{
		var leading = argument.GetLeadingTrivia().ToList();
		var end = leading.FindLastIndex(static trivia => trivia.IsKind(SyntaxKind.EndOfLineTrivia)) + 1;
		var ownLines = leading.Take(end).ToList();

		return (HasComment(ownLines) ? ownLines : [], leading.Skip(end).Where(IsComment).ToList());
	}

	// Only the last one: the lines of a comment above the argument have their own.
	static SyntaxTriviaList GetIndentation(ArgumentSyntax argument)
		=> SyntaxFactory.TriviaList(argument.GetLeadingTrivia().Reverse().Where(static trivia => trivia.IsKind(SyntaxKind.WhitespaceTrivia)).Take(1));

	static bool HasComment(IEnumerable<SyntaxTrivia> trivia) => trivia.Any(IsComment);

	static bool IsComment(SyntaxTrivia trivia)
		=> trivia.IsKind(SyntaxKind.SingleLineCommentTrivia) || trivia.IsKind(SyntaxKind.MultiLineCommentTrivia);
}