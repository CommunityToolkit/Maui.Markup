using System.Collections.Immutable;
using System.Composition;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CommunityToolkit.Maui.Markup.Analyzers;

/// <summary>Replaces the obsolete <c>AppThemeColorBinding</c> with <c>AppThemeBinding</c>, which takes the same arguments and does the same.</summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(AppThemeColorBindingCodeFixProvider)), Shared]
public sealed class AppThemeColorBindingCodeFixProvider : CodeFixProvider
{
	// The compiler reports it, because it is the DiagnosticId of the method's [Obsolete] attribute
	public const string DiagnosticId = "MCTM101";

	const string replacementName = "AppThemeBinding";

	public override ImmutableArray<string> FixableDiagnosticIds { get; } = [DiagnosticId];

	public override FixAllProvider GetFixAllProvider() => WellKnownFixAllProviders.BatchFixer;

	public override async Task RegisterCodeFixesAsync(CodeFixContext context)
	{
		if (await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false) is not SyntaxNode root)
		{
			return;
		}

		foreach (var diagnostic in context.Diagnostics)
		{
			if (FindMethodName(root.FindNode(diagnostic.Location.SourceSpan, getInnermostNodeForTie: true)) is not SimpleNameSyntax methodName)
			{
				continue;
			}

			// Without the type argument of AppThemeColorBinding<Label>(...), because AppThemeBinding has two type parameters
			var newRoot = root.ReplaceNode(methodName, SyntaxFactory.IdentifierName(replacementName).WithTriviaFrom(methodName));
			context.RegisterCodeFix(CodeAction.Create(CodeFixResources.UseAppThemeBindingTitle, _ => Task.FromResult(context.Document.WithSyntaxRoot(newRoot)), replacementName), diagnostic);
		}
	}

	static SimpleNameSyntax? FindMethodName(SyntaxNode node) => node switch
	{
		InvocationExpressionSyntax call => FindMethodName(call.Expression),
		MemberAccessExpressionSyntax memberAccess => memberAccess.Name,
		MemberBindingExpressionSyntax memberBinding => memberBinding.Name,
		_ => node as SimpleNameSyntax
	};
}
