using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CommunityToolkit.Maui.Markup.Analyzers;

/// <summary>The types whose default property this project may replace with DefaultBindableProperties.Register, read once and only when a binding needs it.</summary>
sealed class AppDefaultPropertyRegistrations(Compilation compilation)
{
	readonly Lazy<(HashSet<string> TypeNames, bool HasUnknownType)> registrations = new(() => Find(compilation));

	// A referenced project or package that uses Markup may register one too, and its code isn't visible here.
	readonly Lazy<bool> mayRegisterElsewhere = new(() => compilation.SourceModule.ReferencedAssemblySymbols
		.Any(static assembly => assembly.Modules.Any(static module => module.ReferencedAssemblies.Any(static reference => reference.Name is "CommunityToolkit.Maui.Markup"))));

	public bool MayRegisterElsewhere => mayRegisterElsewhere.Value;

	public bool MayRegister(INamedTypeSymbol type) => registrations.Value.HasUnknownType || registrations.Value.TypeNames.Contains(type.Name);

	static (HashSet<string>, bool) Find(Compilation compilation)
	{
		var typeNames = new HashSet<string>(StringComparer.Ordinal);
		var hasUnknownType = false;
		var hasGlobalStaticImport = compilation.SyntaxTrees
			.Where(static tree => tree.ToString().Contains("DefaultBindableProperties"))
			.Any(static tree => ImportsStatically(tree, isGlobalOnly: true));
		var invocations = compilation.SyntaxTrees
			.Where(tree => hasGlobalStaticImport || tree.ToString().Contains("DefaultBindableProperties"))
			.SelectMany(tree => tree.GetRoot().DescendantNodes()
				.OfType<InvocationExpressionSyntax>()
				.Select(invocation => (Invocation: invocation, IsImported: hasGlobalStaticImport || ImportsStatically(tree, isGlobalOnly: false))));

		foreach (var (invocation, isImported) in invocations)
		{
			var name = invocation.Expression switch
			{
				MemberAccessExpressionSyntax register when GetRightmostName(register.Expression) is "DefaultBindableProperties" => register.Name,
				SimpleNameSyntax bareName when isImported => bareName,
				_ => null
			};

			if (name is not { Identifier.ValueText: "Register" })
			{
				continue;
			}

			if (name is GenericNameSyntax { TypeArgumentList.Arguments: [TypeSyntax typeArgument] })
			{
				if (IsTypeParameter(typeArgument))
				{
					hasUnknownType = true;
				}
				else
				{
					typeNames.Add(GetRightmostName(typeArgument) ?? string.Empty);
				}

				continue;
			}

			foreach (var argument in invocation.ArgumentList.Arguments)
			{
				if (argument.Expression is MemberAccessExpressionSyntax property && GetRightmostName(property.Expression) is string typeName)
				{
					typeNames.Add(typeName);
				}
				else
				{
					hasUnknownType = true;
				}
			}
		}

		return (typeNames, hasUnknownType);
	}

	static bool IsTypeParameter(TypeSyntax type) => type is IdentifierNameSyntax name
		&& type.Ancestors()
			.Select(static ancestor => ancestor switch
			{
				MethodDeclarationSyntax method => method.TypeParameterList,
				LocalFunctionStatementSyntax localFunction => localFunction.TypeParameterList,
				TypeDeclarationSyntax declaringType => declaringType.TypeParameterList,
				_ => null
			})
			.Any(typeParameters => typeParameters?.Parameters.Any(parameter => parameter.Identifier.ValueText == name.Identifier.ValueText) is true);

	static bool ImportsStatically(SyntaxTree tree, bool isGlobalOnly)
		=> tree.GetRoot().DescendantNodes(static node => node is CompilationUnitSyntax or BaseNamespaceDeclarationSyntax)
			.OfType<UsingDirectiveSyntax>()
			.Any(directive => directive.StaticKeyword.IsKind(SyntaxKind.StaticKeyword)
				&& (!isGlobalOnly || directive.GlobalKeyword.IsKind(SyntaxKind.GlobalKeyword))
				&& directive.Name is NameSyntax name && GetRightmostName(name) is "DefaultBindableProperties");

	static string? GetRightmostName(ExpressionSyntax expression) => expression switch
	{
		SimpleNameSyntax name => name.Identifier.ValueText,
		MemberAccessExpressionSyntax memberAccess => memberAccess.Name.Identifier.ValueText,
		QualifiedNameSyntax qualified => qualified.Right.Identifier.ValueText,
		AliasQualifiedNameSyntax alias => alias.Name.Identifier.ValueText,
		_ => null
	};
}