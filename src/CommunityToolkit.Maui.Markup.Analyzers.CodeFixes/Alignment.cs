using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace CommunityToolkit.Maui.Markup.Analyzers;

/// <summary>How far to move the lines of code that a fix puts in another place.</summary>
readonly record struct Alignment(string OldIndentation, string NewIndentation, bool StartsLine)
{
	/// <summary>Moves the lines of a node that replaces a node around it.</summary>
	public static TNode MoveTo<TNode>(TNode node, SyntaxNode replacedNode) where TNode : SyntaxNode
		=> new Alignment(GetLineIndentation(node), GetLineIndentation(replacedNode), StartsLine: false).MoveLinesOf(node);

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
			yield return isAtLineStart && item.IsKind(SyntaxKind.WhitespaceTrivia) && item.ToString().StartsWith(oldIndentation, StringComparison.Ordinal)
				? SyntaxFactory.Whitespace(newIndentation + item.ToString().Substring(oldIndentation.Length))
				: item;
			isAtLineStart = item.IsKind(SyntaxKind.EndOfLineTrivia) || item.IsDirective || item.IsKind(SyntaxKind.DisabledTextTrivia);
		}
	}

	public static string GetIndentationStep(string indentation) => indentation.EndsWith(" ", StringComparison.Ordinal) ? "    " : "\t";

	public static string GetLineIndentation(SyntaxNode node)
	{
		var text = node.SyntaxTree.GetText();
		var line = text.ToString(text.Lines.GetLineFromPosition(node.SpanStart).Span);
		return line.Substring(0, line.Length - line.TrimStart().Length);
	}
}