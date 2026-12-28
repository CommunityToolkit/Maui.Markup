using System.Collections.Concurrent;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;

namespace CommunityToolkit.Maui.Markup.Analyzers;

/// <summary>One definition of a resource key.</summary>
/// <param name="Type">Null when the type can't be known.</param>
/// <param name="IsAppWide">False when only one element's resources are known to get it, or a XAML file's root isn't known.</param>
sealed record ResourceDefinition(ITypeSymbol? Type, bool IsAppWide);

/// <summary>The resource keys that the project defines in C# and XAML. A type is resolved when its key is asked for.</summary>
sealed class ResourceDefinitions
{
	readonly Compilation compilation;
	readonly MarkupSymbols symbols;
	readonly INamedTypeSymbol? resourceDictionary;
	readonly INamedTypeSymbol? visualElement;
	readonly Lazy<XamlTypeResolver> xamlTypes;
	readonly ImmutableDictionary<string, ImmutableArray<CandidateDefinition>> candidates;
	readonly ConcurrentDictionary<string, ImmutableArray<ResourceDefinition>> definitions = new(StringComparer.Ordinal);

	ResourceDefinitions(Compilation compilation, MarkupSymbols symbols, ImmutableDictionary<string, ImmutableArray<CandidateDefinition>> candidates)
	{
		this.compilation = compilation;
		this.symbols = symbols;
		this.candidates = candidates;
		resourceDictionary = compilation.GetTypeByMetadataName("Microsoft.Maui.Controls.ResourceDictionary");
		visualElement = compilation.GetTypeByMetadataName("Microsoft.Maui.Controls.VisualElement");
		xamlTypes = new(() => new XamlTypeResolver(compilation));
	}

	public IEnumerable<string> Keys => candidates.Keys;

	public static ResourceDefinitions Read(Compilation compilation, MarkupSymbols symbols, ImmutableArray<AdditionalText> additionalFiles, Func<SyntaxTree, ImmutableArray<ResourceWrite>> readCSharp, Func<SourceText, XamlResourceFile?> readXaml, CancellationToken cancellationToken)
	{
		var candidates = new Dictionary<string, List<CandidateDefinition>>(StringComparer.Ordinal);

		// C# comes before XAML, each sorted, so that the message names the same definition on every build
		foreach (var tree in compilation.SyntaxTrees.Where(static tree => !IsGeneratedFromXaml(tree)).OrderBy(static tree => tree.FilePath, StringComparer.Ordinal))
		{
			AddCSharp(compilation, tree, readCSharp(tree), Add, cancellationToken);
		}

		foreach (var file in additionalFiles.Where(static file => file.Path.EndsWith(".xaml", StringComparison.OrdinalIgnoreCase)).OrderBy(static file => file.Path, StringComparer.Ordinal))
		{
			cancellationToken.ThrowIfCancellationRequested();

			if (file.GetText(cancellationToken) is SourceText text && readXaml(text) is XamlResourceFile xaml)
			{
				foreach (var resource in xaml.Resources)
				{
					Add(resource.Key, new XamlCandidate(resource.Type, xaml.Root));
				}
			}
		}

		return new ResourceDefinitions(compilation, symbols, candidates.ToImmutableDictionary(static pair => pair.Key, static pair => pair.Value.ToImmutableArray(), StringComparer.Ordinal));

		void Add(string key, CandidateDefinition candidate)
		{
			if (!candidates.TryGetValue(key, out var found))
			{
				candidates.Add(key, found = []);
			}

			found.Add(candidate);
		}
	}

	// .NET MAUI's XAML source generator writes a page's resources through a variable, which hides that they are the page's own. The XAML file says the same, with its root
	static bool IsGeneratedFromXaml(SyntaxTree tree) => tree.FilePath.EndsWith(".xsg.cs", StringComparison.OrdinalIgnoreCase);

	public ImmutableArray<ResourceDefinition> Find(string key, CancellationToken cancellationToken)
	{
		if (definitions.TryGetValue(key, out var found))
		{
			return found;
		}

		found = candidates.TryGetValue(key, out var keyCandidates)
			? [.. keyCandidates.Select(candidate => Resolve(candidate, cancellationToken)).OfType<ResourceDefinition>()]
			: [];

		return definitions.GetOrAdd(key, found);
	}

	/// <returns>Null when the C# code writes to another kind of dictionary.</returns>
	ResourceDefinition? Resolve(CandidateDefinition candidate, CancellationToken cancellationToken)
	{
		switch (candidate)
		{
			case XamlCandidate xaml:
				var type = xaml.Type is null ? null : xamlTypes.Value.Resolve(xaml.Type);
				var rootType = xamlTypes.Value.Resolve(xaml.Root);
				return new ResourceDefinition(GetKnownType(type), rootType is not null && !symbols.DerivesFrom(rootType, visualElement));

			case CSharpCandidate code:
#pragma warning disable RS1030 // Definitions are in other files than the one being analyzed, and each key is bound once
				var semanticModel = compilation.GetSemanticModel(code.Member.SyntaxTree);
#pragma warning restore RS1030
				if (FindWriter(code.Member, semanticModel, cancellationToken) is not ISymbol writer)
				{
					return null;
				}

				// A derived class can declare its own Add or indexer, which can store something else than it is given
				var valueType = SymbolEqualityComparer.Default.Equals(writer.ContainingType, resourceDictionary)
					? GetKnownType(semanticModel.GetTypeInfo(code.Value, cancellationToken).Type)
					: null;
				return new ResourceDefinition(valueType, !IsElementResources(FindDictionary(code.Member), semanticModel, cancellationToken));

			default:
				return null;
		}
	}

	static ITypeSymbol? GetKnownType(ITypeSymbol? type)
		=> type is null || type.SpecialType is SpecialType.System_Object || ResourceConversion.IsOpen(type) ? null : ResourceConversion.RemoveNullable(type);

	/// <returns>What the code writes to: an expression, or the initializer or <c>new</c> that fills a dictionary. Null for <c>this</c>.</returns>
	static SyntaxNode? FindDictionary(SyntaxNode member) => member switch
	{
		InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax memberAccess } => memberAccess.Expression,
		InvocationExpressionSyntax { Expression: MemberBindingExpressionSyntax } or ElementBindingExpressionSyntax => FindConditionalReceiver(member),
		ElementAccessExpressionSyntax elementAccess => elementAccess.Expression,
		// ["key"] = value is one assignment deeper in the initializer than { "key", value }
		ImplicitElementAccessSyntax => member.Parent?.Parent?.Parent,
		InitializerExpressionSyntax => member.Parent?.Parent,
		_ => null
	};

	static ExpressionSyntax? FindConditionalReceiver(SyntaxNode member)
		=> member.Ancestors().OfType<ConditionalAccessExpressionSyntax>().FirstOrDefault(access => access.WhenNotNull.Span.Contains(member.Span))?.Expression;

	/// <summary>Whether the code writes to the <c>Resources</c> of a VisualElement, directly or with Markup's <c>Resources</c> method, which only that element's calls read.</summary>
	bool IsElementResources(SyntaxNode? dictionary, SemanticModel semanticModel, CancellationToken cancellationToken)
	{
		switch (dictionary)
		{
			case ParenthesizedExpressionSyntax parenthesized:
				return IsElementResources(parenthesized.Expression, semanticModel, cancellationToken);
			case PostfixUnaryExpressionSyntax postfix:
				return IsElementResources(postfix.Operand, semanticModel, cancellationToken);
			case AssignmentExpressionSyntax assignment:
				return IsElementResources(assignment.Left, semanticModel, cancellationToken);
			case BaseObjectCreationExpressionSyntax { Parent: AssignmentExpressionSyntax assignment }:
				return IsElementResources(assignment.Left, semanticModel, cancellationToken);
			case BaseObjectCreationExpressionSyntax { Parent: ArgumentSyntax { Parent.Parent: InvocationExpressionSyntax invocation } }
				when IsMarkupResourcesCall(invocation, semanticModel, cancellationToken):
				return true;
			case ExpressionSyntax expression:
				return semanticModel.GetSymbolInfo(expression, cancellationToken).Symbol is IPropertySymbol { Name: "Resources" } property
					&& SymbolEqualityComparer.Default.Equals(property.ContainingType, visualElement);
			default:
				return false;
		}
	}

	bool IsMarkupResourcesCall(InvocationExpressionSyntax invocation, SemanticModel semanticModel, CancellationToken cancellationToken)
		=> semanticModel.GetSymbolInfo(invocation, cancellationToken).Symbol is IMethodSymbol { Name: "Resources" } method
			&& SymbolEqualityComparer.Default.Equals(method.ContainingAssembly, symbols.MarkupAssembly);

	/// <returns>The <c>Add</c> or indexer that the code calls, or null when it writes to another kind of dictionary.</returns>
	ISymbol? FindWriter(SyntaxNode member, SemanticModel semanticModel, CancellationToken cancellationToken)
	{
		var symbol = member is ExpressionSyntax expression && member.Parent is InitializerExpressionSyntax initializer && initializer.IsKind(SyntaxKind.CollectionInitializerExpression)
			? semanticModel.GetCollectionInitializerSymbolInfo(expression, cancellationToken).Symbol
			: semanticModel.GetSymbolInfo(member, cancellationToken).Symbol;

		return symbol is not null && symbols.DerivesFrom(symbol.ContainingType, resourceDictionary) ? symbol : null;
	}

	/// <summary>Adds the writes of one file whose key is constant. Whether they write to a ResourceDictionary is checked later.</summary>
	static void AddCSharp(Compilation compilation, SyntaxTree tree, ImmutableArray<ResourceWrite> writes, Action<string, CandidateDefinition> add, CancellationToken cancellationToken)
	{
		SemanticModel? semanticModel = null;

		foreach (var write in writes)
		{
			cancellationToken.ThrowIfCancellationRequested();

			var key = write.Key switch
			{
				LiteralExpressionSyntax literal => literal.Token.Value as string,
#pragma warning disable RS1030 // Keys are in other files than the one being analyzed, and the files are read once
				_ => (semanticModel ??= compilation.GetSemanticModel(tree)).GetConstantValue(write.Key, cancellationToken).Value as string
#pragma warning restore RS1030
			};

			if (key is not null)
			{
				add(key, new CSharpCandidate(write.Member, write.Value));
			}
		}
	}

	abstract record CandidateDefinition;

	sealed record CSharpCandidate(SyntaxNode Member, ExpressionSyntax Value) : CandidateDefinition;

	sealed record XamlCandidate(XamlTypeName? Type, XamlTypeName Root) : CandidateDefinition;
}
