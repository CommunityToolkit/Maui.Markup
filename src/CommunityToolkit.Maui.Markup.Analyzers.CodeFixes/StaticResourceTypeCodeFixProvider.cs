using System.Collections.Immutable;
using System.Composition;
using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CommunityToolkit.Maui.Markup.Analyzers;

/// <summary>
/// Offers fixes for MCTM021: read the resource as its own type, cast it, set it as the style, or use a resource with a similar key and the right type.
/// It offers none when none of these applies.
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(StaticResourceTypeCodeFixProvider)), Shared]
public sealed class StaticResourceTypeCodeFixProvider : CodeFixProvider
{
	public const string ReadAsResourceTypeEquivalenceKey = "ReadAsResourceType";
	public const string CastResourceEquivalenceKey = "CastResource";
	public const string SetStyleEquivalenceKey = "SetStyle";
	public const string UseKeyEquivalenceKey = "UseKey:";

	public override ImmutableArray<string> FixableDiagnosticIds { get; } = [StaticResourceTypeAnalyzer.DiagnosticId];

	public override FixAllProvider GetFixAllProvider() => WellKnownFixAllProviders.BatchFixer;

	public override async Task RegisterCodeFixesAsync(CodeFixContext context)
	{
		if (await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false) is not SyntaxNode root)
		{
			return;
		}

		foreach (var diagnostic in context.Diagnostics)
		{
			if (root.FindNode(diagnostic.Location.SourceSpan, getInnermostNodeForTie: true).FirstAncestorOrSelf<ArgumentSyntax>() is not ArgumentSyntax { Parent.Parent: InvocationExpressionSyntax call } keyArgument
				|| GetMethodName(call) is not SimpleNameSyntax methodName)
			{
				continue;
			}

			if (GetValue(StaticResourceTypeAnalyzer.ReadAsTypeProperty) is string readAsType && methodName is GenericNameSyntax { TypeArgumentList.Arguments: [TypeSyntax typeArgument] })
			{
				var title = string.Format(CultureInfo.CurrentCulture, CodeFixResources.ReadResourceAsTitle, readAsType);
				context.RegisterCodeFix(CodeAction.Create(title, token => ReadAsResourceTypeAsync(context.Document, root, call, typeArgument, readAsType, token), ReadAsResourceTypeEquivalenceKey), diagnostic);
			}

			if (GetValue(StaticResourceTypeAnalyzer.CastTypeProperty) is string castType
				&& GetValue(StaticResourceTypeAnalyzer.ResourceTypeProperty) is string resourceType
				&& TryCast(call, methodName, keyArgument, castType, resourceType, GetValue(StaticResourceTypeAnalyzer.ValuesCallProperty), GetValue(StaticResourceTypeAnalyzer.SetterNameProperty), out var newCall))
			{
				Register(string.Format(CultureInfo.CurrentCulture, CodeFixResources.CastResourceTitle, resourceType, castType), CastResourceEquivalenceKey, call, newCall);
			}

			if (GetValue(StaticResourceTypeAnalyzer.StyledTypeProperty) is string styledType
				&& call.ArgumentList.Arguments.FirstOrDefault(argument => argument != keyArgument && !IsReceiver(call, argument)) is ArgumentSyntax propertyArgument)
			{
				var styleProperty = SyntaxFactory.ParseExpression($"{styledType}.StyleProperty").WithTriviaFrom(propertyArgument.Expression);
				Register(CodeFixResources.SetStyleTitle, SetStyleEquivalenceKey, propertyArgument.Expression, styleProperty);
			}

			for (var i = 0; GetValue(StaticResourceTypeAnalyzer.SimilarKeyProperty + i.ToString(CultureInfo.InvariantCulture)) is string key; i++)
			{
				var literal = SyntaxFactory.LiteralExpression(SyntaxKind.StringLiteralExpression, SyntaxFactory.Literal(key)).WithTriviaFrom(keyArgument.Expression);
				Register(string.Format(CultureInfo.CurrentCulture, CodeFixResources.UseResourceKeyTitle, key), UseKeyEquivalenceKey + key, keyArgument.Expression, literal);
			}

			string? GetValue(string name) => diagnostic.Properties.TryGetValue(name, out var value) ? value : null;

			void Register(string title, string equivalenceKey, SyntaxNode oldNode, SyntaxNode newNode)
				=> context.RegisterCodeFix(CodeAction.Create(title, _ => Task.FromResult(context.Document.WithSyntaxRoot(root.ReplaceNode(oldNode, newNode))), equivalenceKey), diagnostic);
		}
	}

	static async Task<Document> ReadAsResourceTypeAsync(Document document, SyntaxNode root, InvocationExpressionSyntax call, TypeSyntax typeArgument, string resourceType, CancellationToken token)
	{
		var read = document.WithSyntaxRoot(root.ReplaceNode(typeArgument, SyntaxFactory.ParseTypeName(resourceType).WithTriviaFrom(typeArgument)));

		// Where C# infers a type from the call, such as for OnPlatform, the new type can stop the code from compiling
		return await CountErrorsAsync(read, token).ConfigureAwait(false) > await CountErrorsAsync(document, token).ConfigureAwait(false)
			? document.WithSyntaxRoot(root.ReplaceNode(call, CreateCast(call, typeArgument, typeArgument.WithoutTrivia().ToString(), resourceType)))
			: read;
	}

	static async Task<int> CountErrorsAsync(Document document, CancellationToken token)
		=> await document.GetSemanticModelAsync(token).ConfigureAwait(false) is SemanticModel semanticModel
			? semanticModel.GetDiagnostics(cancellationToken: token).Count(static diagnostic => diagnostic.Severity is DiagnosticSeverity.Error)
			: 0;

	static ExpressionSyntax CreateCast(InvocationExpressionSyntax call, TypeSyntax typeArgument, string castType, string resourceType)
	{
		var read = call.ReplaceNode(typeArgument, SyntaxFactory.ParseTypeName(resourceType).WithTriviaFrom(typeArgument));
		// `(float)x.ToString()` would cast the string
		var isUsedAsReceiver = call.Parent is MemberAccessExpressionSyntax or ConditionalAccessExpressionSyntax or ElementAccessExpressionSyntax;
		var cast = $"({castType}){read.WithoutTrivia()}";
		return SyntaxFactory.ParseExpression(isUsedAsReceiver ? $"({cast})" : cast).WithTriviaFrom(call);
	}

	/// <summary>Changes <c>StaticResource&lt;float&gt;(key)</c> to <c>(float)StaticResource&lt;double&gt;(key)</c>, and <c>.StaticResource(property, key)</c> to <c>.Set(property, (float)...)</c>, or to <c>.Add</c> for a <c>Style&lt;T&gt;</c>.</summary>
	static bool TryCast(InvocationExpressionSyntax call, SimpleNameSyntax methodName, ArgumentSyntax keyArgument, string castType, string resourceType, string? valuesCall, string? setterName, out ExpressionSyntax newCall)
	{
		newCall = call;

		if (setterName is null && methodName is GenericNameSyntax { TypeArgumentList.Arguments: [TypeSyntax typeArgument] })
		{
			newCall = CreateCast(call, typeArgument, castType, resourceType);
			return true;
		}

		// Set and Add take the property and a value. A call of the static method has the element as an argument, too
		if (setterName is null
			|| valuesCall is null
			|| call.ArgumentList.Arguments is not [ArgumentSyntax propertyArgument, ArgumentSyntax secondArgument]
			|| secondArgument != keyArgument
			|| propertyArgument == keyArgument)
		{
			return false;
		}

		// Parsed as one text, because nodes from SyntaxFactory would make the formatter indent the line again
		var value = SyntaxFactory.ParseExpression($"({castType}){valuesCall}<{resourceType}>({keyArgument.Expression.WithoutTrivia()})").WithTriviaFrom(keyArgument);
		var newName = SyntaxFactory.IdentifierName(SyntaxFactory.Identifier(methodName.GetLeadingTrivia(), setterName, methodName.GetTrailingTrivia()));

		newCall = call.ReplaceNodes(new SyntaxNode[] { methodName, keyArgument }, (oldNode, _) => oldNode == methodName ? newName : keyArgument.WithNameColon(null).WithExpression(value));
		return true;
	}

	static bool IsReceiver(InvocationExpressionSyntax call, ArgumentSyntax argument)
		=> call.ArgumentList.Arguments.Count is 3 && call.ArgumentList.Arguments.IndexOf(argument) is 0;

	static SimpleNameSyntax? GetMethodName(InvocationExpressionSyntax call) => call.Expression switch
	{
		MemberAccessExpressionSyntax memberAccess => memberAccess.Name,
		MemberBindingExpressionSyntax memberBinding => memberBinding.Name,
		ExpressionSyntax expression => expression as SimpleNameSyntax
	};
}
