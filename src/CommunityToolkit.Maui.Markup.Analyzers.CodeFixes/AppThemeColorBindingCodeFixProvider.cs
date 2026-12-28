using System.Collections.Immutable;
using System.Composition;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Simplification;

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
			SyntaxNode newName = SyntaxFactory.IdentifierName(replacementName).WithTriviaFrom(methodName);
			var newRoot = FindColorToName(methodName) is ImplicitObjectCreationExpressionSyntax color
				? root.ReplaceNodes(new SyntaxNode[] { methodName, color }, (oldNode, _) => oldNode == methodName ? newName : NameColorType(color))
				: root.ReplaceNode(methodName, newName);
			context.RegisterCodeFix(CodeAction.Create(CodeFixResources.UseAppThemeBindingTitle, _ => Task.FromResult(context.Document.WithSyntaxRoot(newRoot)), replacementName), diagnostic);
		}
	}

	// AppThemeBinding infers the type of its colors, so one of them has to name it
	static ImplicitObjectCreationExpressionSyntax? FindColorToName(SimpleNameSyntax methodName)
	{
		if (methodName.FirstAncestorOrSelf<InvocationExpressionSyntax>()?.ArgumentList.Arguments is not { Count: >= 3 } arguments)
		{
			return null;
		}

		return arguments[arguments.Count - 2].Expression is ImplicitObjectCreationExpressionSyntax color && arguments[arguments.Count - 1].Expression is ImplicitObjectCreationExpressionSyntax
			? color
			: null;
	}

	static ObjectCreationExpressionSyntax NameColorType(ImplicitObjectCreationExpressionSyntax color)
	{
		var type = SyntaxFactory.ParseTypeName("global::Microsoft.Maui.Graphics.Color").WithAdditionalAnnotations(Simplifier.Annotation).WithTrailingTrivia(color.NewKeyword.TrailingTrivia);
		return SyntaxFactory.ObjectCreationExpression(color.NewKeyword.WithTrailingTrivia(SyntaxFactory.Space), type, color.ArgumentList, color.Initializer);
	}

	static SimpleNameSyntax? FindMethodName(SyntaxNode node) => node switch
	{
		InvocationExpressionSyntax call => FindMethodName(call.Expression),
		MemberAccessExpressionSyntax memberAccess => memberAccess.Name,
		MemberBindingExpressionSyntax memberBinding => memberBinding.Name,
		_ => node as SimpleNameSyntax
	};
}