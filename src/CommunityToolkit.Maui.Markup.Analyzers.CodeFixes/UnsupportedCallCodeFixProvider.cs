using System.Collections.Immutable;
using System.Composition;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeFixes;

namespace CommunityToolkit.Maui.Markup.Analyzers;

/// <summary>For a call that does nothing on a platform (MCTM022), offers to limit it to the other platforms.</summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(UnsupportedCallCodeFixProvider)), Shared]
public sealed class UnsupportedCallCodeFixProvider : CodeFixProvider
{
	public const string LimitCallEquivalenceKey = CallLimiter.LimitCallEquivalenceKey;

	public override ImmutableArray<string> FixableDiagnosticIds { get; } = [UnsupportedCallAnalyzer.DiagnosticId];

	public override FixAllProvider GetFixAllProvider() => new CallFixAllProvider(CodeFixResources.FixAllUnsupportedCallsTitle, FindFixesAsync);

	public override Task RegisterCodeFixesAsync(CodeFixContext context) => CallFix.RegisterAsync(context, FindFixesAsync);

	static async Task<ImmutableArray<CallFix>> FindFixesAsync(Document document, Diagnostic diagnostic, CancellationToken cancellationToken)
	{
		var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
		var semanticModel = await document.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false);

		return root is not null && semanticModel is not null
			&& diagnostic.Properties.TryGetValue(PlatformChecks.ConditionKey, out var condition) && condition is not null
			&& CallLimiter.FindCall(root.FindNode(diagnostic.Location.SourceSpan, getInnermostNodeForTie: true), semanticModel, cancellationToken) is var (call, name, receiverType)
				? [CallLimiter.CreateFix(document.Id, call, name, receiverType, condition, semanticModel)]
				: [];
	}
}