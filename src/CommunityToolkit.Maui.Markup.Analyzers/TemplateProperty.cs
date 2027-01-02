using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using Microsoft.CodeAnalysis;

namespace CommunityToolkit.Maui.Markup.Analyzers;

/// <summary>
/// A .NET MAUI property that takes a template, the type of what its template must create,
/// and the property that what it creates gets its BindingContext from, when that is known.
/// A property such as Header, next to HeaderTemplate, takes what it shows itself, so it has no type of created content.
/// </summary>
sealed record TemplateProperty(string OwnerName, string Name, string? ContentTypeName, string? ContextPropertyName = null)
{
	const string view = "View";
	const string page = "Page";
	const string bindableLayout = "BindableLayout";
	const string shell = "Shell";
	const string attachedPropertySetterPrefix = "Set";

	// Read in .NET MAUI 11.0.20. A Markup method named after its property needs only the property's row.
	public static ImmutableArray<TemplateProperty> All { get; } =
	[
		new("ItemsView", "ItemTemplate", view, "ItemsSource"),
		new("ItemsView", "EmptyViewTemplate", view, "EmptyView"),
		new("StructuredItemsView", "HeaderTemplate", view, "Header"),
		new("StructuredItemsView", "FooterTemplate", view, "Footer"),
		new("GroupableItemsView", "GroupHeaderTemplate", view, "ItemsSource"),
		new("GroupableItemsView", "GroupFooterTemplate", view, "ItemsSource"),
		new("IndicatorView", "IndicatorTemplate", view),
		new("TemplatedView", "ControlTemplate", view, "BindingContext"),
		// A page gives its BindingContext to its Content, but not to what its ControlTemplate creates
		new("TemplatedPage", "ControlTemplate", view),
		new(bindableLayout, "ItemTemplate", view, "ItemsSource"),
		new(bindableLayout, "ItemTemplateSelector", view),
		new(bindableLayout, "EmptyViewTemplate", view, "BindingContext"),
		new("ItemsView", "EmptyView", null),
		new("StructuredItemsView", "Header", null),
		new("StructuredItemsView", "Footer", null),
		new(bindableLayout, "EmptyView", null),
		new(shell, "ItemTemplate", view),
		new(shell, "MenuItemTemplate", view),
		new(shell, "FlyoutHeaderTemplate", view),
		new(shell, "FlyoutFooterTemplate", view),
		new(shell, "FlyoutContentTemplate", view),
		new("SearchHandler", "ItemTemplate", view),
		new("ShellContent", "ContentTemplate", page),
		new("MultiPage`1", "ItemTemplate", page),
		// ListView. It shows the item's ToString() instead of a view.
		new("ItemsView`1", "ItemTemplate", "Cell", "ItemsSource")
	];

	static readonly ImmutableHashSet<string> candidateNames = All.SelectMany(static property => new[] { property.Name, attachedPropertySetterPrefix + property.Name, shell + property.Name }).ToImmutableHashSet(StringComparer.Ordinal);

	/// <summary>Whether a property or a method with this name can take a template. It skips most code before any semantic work.</summary>
	public static bool IsCandidateName(string memberName) => candidateNames.Contains(memberName);

	public static bool TryFind(IPropertySymbol property, MarkupSymbols symbols, [NotNullWhen(true)] out TemplateProperty? templateProperty)
		=> TryFind(property.ContainingType, property.Name, symbols, out templateProperty);

	/// <summary>Finds the property that a Markup method, or a .NET MAUI method such as <c>BindableLayout.SetItemTemplate</c>, sets.</summary>
	public static bool TryFindSetBy(IMethodSymbol method, MarkupSymbols symbols, [NotNullWhen(true)] out TemplateProperty? templateProperty)
	{
		if (method.IsStatic && method.Name.StartsWith(attachedPropertySetterPrefix, StringComparison.Ordinal) && symbols.IsControlsType(method.ContainingType))
		{
			return TryFind(method.ContainingType, method.Name.Substring(attachedPropertySetterPrefix.Length), symbols, out templateProperty);
		}

		if (symbols.IsMarkupMethod(method, symbols.BindableLayoutExtensions, method.Name))
		{
			return TryFind(symbols.BindableLayout, method.Name, symbols, out templateProperty);
		}

		// ShellItemTemplate and ShellMenuItemTemplate set an attached property, so no property of their object
		if (method is { Name: string name, ContainingType.Name: "ShellExtensions" } && name.StartsWith(shell, StringComparison.Ordinal) && symbols.IsMarkupFluentMethod(method))
		{
			return TryFind(symbols.FindControlsType(shell), name.Substring(shell.Length), symbols, out templateProperty);
		}

		if (symbols.IsMarkupFluentMethod(method)
			&& MarkupMethodProperties.FindSetProperties(method, method.ReceiverType as INamedTypeSymbol ?? symbols.BindableObject, symbols) is [IPropertySymbol property])
		{
			return TryFind(property, symbols, out templateProperty);
		}

		templateProperty = null;
		return false;
	}

	static bool TryFind(INamedTypeSymbol? owner, string name, MarkupSymbols symbols, [NotNullWhen(true)] out TemplateProperty? templateProperty)
	{
		templateProperty = owner is not null && symbols.IsControlsType(owner)
			? All.FirstOrDefault(property => string.Equals(property.Name, name, StringComparison.Ordinal) && string.Equals(property.OwnerName, owner.MetadataName, StringComparison.Ordinal))
			: null;

		return templateProperty is not null;
	}
}