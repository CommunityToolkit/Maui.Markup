using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CommunityToolkit.Maui.Markup.Analyzers;

/// <summary>The types whose default property this project may replace with DefaultBindableProperties.Register, read once and only when a binding needs it.</summary>
sealed class AppDefaultPropertyRegistrations(Compilation compilation)
{
	readonly Lazy<(HashSet<string> TypeNames, bool HasUnknownType)> registrations = new(() => Find(compilation));

	public bool MayRegister(INamedTypeSymbol type) => registrations.Value.HasUnknownType || registrations.Value.TypeNames.Contains(type.Name);

	static (HashSet<string>, bool) Find(Compilation compilation)
	{
		var typeNames = new HashSet<string>(StringComparer.Ordinal);
		var hasUnknownType = false;
		var invocations = compilation.SyntaxTrees
			.Where(static tree => tree.ToString().Contains("DefaultBindableProperties"))
			.SelectMany(static tree => tree.GetRoot().DescendantNodes())
			.OfType<InvocationExpressionSyntax>();

		foreach (var invocation in invocations)
		{
			if (invocation.Expression is not MemberAccessExpressionSyntax { Name.Identifier.ValueText: "Register" } register
				|| GetRightmostName(register.Expression) is not "DefaultBindableProperties")
			{
				continue;
			}

			if (register.Name is GenericNameSyntax { TypeArgumentList.Arguments: [TypeSyntax typeArgument] })
			{
				typeNames.Add(GetRightmostName(typeArgument) ?? string.Empty);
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

	static string? GetRightmostName(ExpressionSyntax expression) => expression switch
	{
		SimpleNameSyntax name => name.Identifier.ValueText,
		MemberAccessExpressionSyntax memberAccess => memberAccess.Name.Identifier.ValueText,
		QualifiedNameSyntax qualified => qualified.Right.Identifier.ValueText,
		AliasQualifiedNameSyntax alias => alias.Name.Identifier.ValueText,
		_ => null
	};
}