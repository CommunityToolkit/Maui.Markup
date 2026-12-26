using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CommunityToolkit.Maui.Markup.Analyzers;

enum ControlPropertyMode
{
	Unknown,
	OneWay,
	TwoWay,
	OneWayToSource
}

/// <summary>A BindableProperty that a binding targets, and what is known about it without running the app.</summary>
/// <param name="DisplayName">The property as an app developer writes it, such as <c>Entry.Text</c>.</param>
sealed record ControlProperty(IFieldSymbol Field, string DisplayName, string Name, ControlPropertyMode DefaultMode, bool IsReadOnly, bool IsDeclaredByMaui)
{
	public string Key => GetKey(Field);

	public bool IsWritingByDefault => DefaultMode is ControlPropertyMode.TwoWay or ControlPropertyMode.OneWayToSource;

	public static ControlProperty? FromArgument(ExpressionSyntax expression, SemanticModel semanticModel, CancellationToken cancellationToken)
	{
		if (semanticModel.GetSymbolInfo(expression, cancellationToken).Symbol is not IFieldSymbol { IsStatic: true } field)
		{
			return null;
		}

		var typeName = expression is MemberAccessExpressionSyntax { Expression: ExpressionSyntax owner } && GetRightmostName(owner) is string name
			? name
			: field.ContainingType.Name;

		return Create(field, typeName);
	}

	public static ControlProperty? FromKey(string fieldKey, string typeName, Compilation compilation)
	{
		var separator = fieldKey.LastIndexOf('.');

		var fieldName = fieldKey.Substring(separator + 1);

		// A type such as CollectionView inherits its default property's field.
		for (var type = compilation.GetTypeByMetadataName(fieldKey.Substring(0, separator)); type is not null; type = type.BaseType)
		{
			if (type.GetMembers(fieldName).OfType<IFieldSymbol>().FirstOrDefault() is IFieldSymbol field)
			{
				return Create(field, typeName);
			}
		}

		return null;
	}

	public static bool IsMauiAssembly(IAssemblySymbol? assembly)
		=> assembly?.Name is string name && (name is "Microsoft.Maui" || name.StartsWith("Microsoft.Maui.", StringComparison.Ordinal));

	/// <summary>The type of the .NET MAUI property's value, when the property has a CLR property that says it.</summary>
	public ITypeSymbol? ValueType => IsDeclaredByMaui ? FindClrProperty(Field.ContainingType, Name)?.Type : null;

	static string GetKey(IFieldSymbol field) => $"{field.ContainingType.OriginalDefinition.ToDisplayString()}.{field.Name}";

	static ControlProperty Create(IFieldSymbol field, string typeName)
	{
		var name = field.Name.EndsWith("Property", StringComparison.Ordinal) ? field.Name.Substring(0, field.Name.Length - "Property".Length) : field.Name;
		var isDeclaredByMaui = IsMauiAssembly(field.ContainingAssembly);
		var isReadOnly = isDeclaredByMaui && FindClrProperty(field.ContainingType, name) is { SetMethod: null or { DeclaredAccessibility: not Accessibility.Public } };
		var key = GetKey(field);

		var defaultMode = !isDeclaredByMaui
			? ControlPropertyMode.Unknown
			: MauiDefaultBindingModes.TwoWayFields.Contains(key)
				? ControlPropertyMode.TwoWay
				// A property that only MAUI can set, such as VisualElement.Width, is OneWayToSource by default.
				: isReadOnly || MauiDefaultBindingModes.OneWayToSourceFields.Contains(key)
					? ControlPropertyMode.OneWayToSource
					: ControlPropertyMode.OneWay;

		return new(field, $"{typeName}.{name}", name, defaultMode, isReadOnly, isDeclaredByMaui);
	}

	static IPropertySymbol? FindClrProperty(ITypeSymbol type, string name)
	{
		for (ITypeSymbol? current = type; current is not null; current = current.BaseType)
		{
			if (current.GetMembers(name).OfType<IPropertySymbol>().FirstOrDefault() is IPropertySymbol property)
			{
				return property;
			}
		}

		return null;
	}

	static string? GetRightmostName(ExpressionSyntax expression) => expression switch
	{
		SimpleNameSyntax name => name.Identifier.ValueText,
		MemberAccessExpressionSyntax memberAccess => memberAccess.Name.Identifier.ValueText,
		AliasQualifiedNameSyntax alias => alias.Name.Identifier.ValueText,
		_ => null
	};
}