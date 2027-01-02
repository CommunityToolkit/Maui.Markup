using System.Collections.Immutable;
using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace CommunityToolkit.Maui.Markup.Analyzers;

/// <summary>Limits a call to the platforms where it works, with an <c>OperatingSystem.Is...</c> check.</summary>
static class CallLimiter
{
	public const string LimitCallEquivalenceKey = "LimitCall";

	/// <summary>Finds the call of a Markup method whose name a diagnostic is on.</summary>
	public static (InvocationExpressionSyntax Call, SimpleNameSyntax Name, ITypeSymbol ReceiverType)? FindCall(SyntaxNode reportedCode, SemanticModel semanticModel, CancellationToken cancellationToken)
		=> reportedCode is SimpleNameSyntax { Parent.Parent: InvocationExpressionSyntax call } name
			&& semanticModel.GetSymbolInfo(call, cancellationToken).Symbol is IMethodSymbol { ReducedFrom: not null, ReturnType: ITypeSymbol receiverType }
				? (call, name, receiverType)
				: null;

	public static CallFix CreateFix(DocumentId documentId, InvocationExpressionSyntax call, SimpleNameSyntax name, ITypeSymbol receiverType, string condition, SemanticModel semanticModel)
		=> new(string.Format(CultureInfo.InvariantCulture, CodeFixResources.LimitCallTitle, name.Identifier.ValueText, condition), LimitCallEquivalenceKey, Limit(documentId, call, name, receiverType, condition, semanticModel));

	/// <summary>Finds the whole statement of a call such as <c>item.ShellFlyoutWidth(300);</c>. Without the call, nothing would be left of it.</summary>
	public static ExpressionStatementSyntax? FindStatement(InvocationExpressionSyntax call)
		=> call is { Expression: MemberAccessExpressionSyntax { Expression: ExpressionSyntax receiver }, Parent: ExpressionStatementSyntax { Parent: BlockSyntax } statement } && IsVariable(receiver) ? statement : null;

	public static bool IsVariable(ExpressionSyntax receiver) => receiver is IdentifierNameSyntax or ThisExpressionSyntax || (receiver is MemberAccessExpressionSyntax { Expression: ExpressionSyntax owner } && IsVariable(owner));

	static ImmutableArray<(DocumentId, TextChange)> Limit(DocumentId documentId, InvocationExpressionSyntax call, SimpleNameSyntax name, ITypeSymbol receiverType, string condition, SemanticModel semanticModel)
	{
		if (semanticModel.LookupNamespacesAndTypes(call.SpanStart, name: nameof(OperatingSystem)).IsEmpty)
		{
			condition = condition.Replace(nameof(OperatingSystem), $"{nameof(System)}.{nameof(OperatingSystem)}");
		}

		if (FindStatement(call) is ExpressionStatementSyntax statement)
		{
			var text = call.SyntaxTree.GetText();
			var line = text.Lines.GetLineFromPosition(statement.SpanStart);
			var lastLine = text.Lines.GetLineFromPosition(statement.Span.End);
			var indentation = text.ToString(TextSpan.FromBounds(line.Start, statement.SpanStart));
			var isAloneOnItsLine = string.IsNullOrWhiteSpace(indentation) && statement.GetTrailingTrivia().Any(static trivia => trivia.IsKind(SyntaxKind.EndOfLineTrivia));
			var lineBreak = isAloneOnItsLine ? text.ToString(TextSpan.FromBounds(line.End, line.EndIncludingLineBreak)) + indentation : " ";
			var innerIndentation = !isAloneOnItsLine ? string.Empty : indentation.StartsWith("\t", StringComparison.Ordinal) ? "\t" : "    ";

			return
			[
				(documentId, new TextChange(new TextSpan(statement.SpanStart, 0), $"if ({condition}){lineBreak}{{{lineBreak}{innerIndentation}")),
				// A line that starts inside a string would change the string
				.. text.Lines.Skip(line.LineNumber + 1).Take(isAloneOnItsLine ? lastLine.LineNumber - line.LineNumber : 0)
					.Where(nextLine => !string.IsNullOrWhiteSpace(nextLine.ToString()) && call.SyntaxTree.GetRoot().FindToken(nextLine.Start).SpanStart >= nextLine.Start)
					.Select(nextLine => (documentId, new TextChange(new TextSpan(nextLine.Start, 0), innerIndentation))),
				(documentId, new TextChange(new TextSpan(statement.Span.End, 0), $"{lineBreak}}}"))
			];
		}

		if (call is { Expression: MemberAccessExpressionSyntax { Expression: ExpressionSyntax receiver }, Parent: LambdaExpressionSyntax lambda } && IsVariable(receiver) && ReturnsNothing(lambda, semanticModel))
		{
			return
			[
				(documentId, new TextChange(new TextSpan(call.SpanStart, 0), $"{{ if ({condition}) {{ ")),
				(documentId, new TextChange(new TextSpan(call.Span.End, 0), "; } }"))
			];
		}

		// The value can use a variable of that name already
		var controlName = AsyncEventHandlerCodeFixProvider.GetUnusedName(char.ToLowerInvariant(receiverType.Name[0]) + receiverType.Name.Substring(1), call.ArgumentList);

		return
		[
			(documentId, new TextChange(new TextSpan(name.SpanStart, 0), $"Invoke({controlName} => {{ if ({condition}) {{ {controlName}.")),
			(documentId, new TextChange(new TextSpan(call.Span.End, 0), "; } })"))
		];
	}

	static bool ReturnsNothing(LambdaExpressionSyntax lambda, SemanticModel semanticModel)
		=> semanticModel.GetTypeInfo(lambda).ConvertedType is INamedTypeSymbol { DelegateInvokeMethod: IMethodSymbol handler }
			&& (handler.ReturnsVoid || (lambda.AsyncKeyword.IsKind(SyntaxKind.AsyncKeyword) && handler.ReturnType is INamedTypeSymbol { IsGenericType: false }));
}