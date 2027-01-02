using Microsoft.Maui.Controls.Internals;

namespace CommunityToolkit.Maui.Markup;

static class BindingSourceHelpers
{
	/// <summary>Checks the source a typed bind was given, and returns the object to pass to MAUI's binding. <see langword="null"/> means the BindingContext.</summary>
	public static object? GetValidSource<TBindingContext>(object? source, BindableObject bindable, string parameterName) where TBindingContext : class?
	{
		var bindingContextType = typeof(TBindingContext);
		var otherSourceExample = bindable is Element
			? $"{nameof(Relative)}.{nameof(Relative.Ancestor)} to reach a view around it"
			: "the view model";

		return source switch
		{
			RelativeBindingSource { Mode: RelativeBindingSourceMode.Self } when bindable is not TBindingContext
				=> throw new ArgumentException($"{nameof(Relative)}.{nameof(Relative.Self)} is the bound object itself, a {bindable.GetType()}, but the lambda takes a {bindingContextType}. Give its parameter the type {bindable.GetType()}, or pass another source, such as {otherSourceExample}.", parameterName),
			RelativeBindingSource { Mode: RelativeBindingSourceMode.Self } => ReplaceSelfSource(source, bindable),
			// MAUI throws for this too, but for a parameterSource only after the command is bound.
			RelativeBindingSource when bindable is not Element
				=> throw new ArgumentException($"A relative source searches the parents of the bound object, but a {bindable.GetType()} is not an {nameof(Element)}, so it has none. Pass the object to bind to instead, such as the view model, or use {nameof(Relative)}.{nameof(Relative.Self)} to read the {bindable.GetType().Name} itself.", parameterName),
			// MAUI looks for AncestorType, then ignores a found object that isn't the getter's type, so a wrong type would bind to nothing without an error.
			RelativeBindingSource { AncestorType: Type ancestorType } when !bindingContextType.IsAssignableFrom(ancestorType)
				=> throw new ArgumentException($"The source looks for an ancestor of type {ancestorType}, but the lambda takes a {bindingContextType}. Use the same type in both.", parameterName),
			_ => source
		};
	}

	// MAUI throws for every relative source on an object that isn't an Element, so Markup passes that object instead of Relative.Self.
	public static object? ReplaceSelfSource(object? source, BindableObject bindable)
		=> source is RelativeBindingSource { Mode: RelativeBindingSourceMode.Self } && bindable is not Element ? bindable : source;

	public static void ReplaceSelfSource(BindingBase binding, BindableObject bindable)
	{
		if (bindable is Element)
		{
			return;
		}

		switch (binding)
		{
			case Binding { Source: RelativeBindingSource { Mode: RelativeBindingSourceMode.Self } } pathBinding:
				pathBinding.Source = bindable;
				break;
			case TypedBindingBase { Source: RelativeBindingSource { Mode: RelativeBindingSourceMode.Self } } typedBinding:
				typedBinding.Source = bindable;
				break;
			// A child of a MultiBinding reads Relative.Self from a hidden proxy object, not from the bound object
			case MultiBinding multiBinding:
				foreach (var childBinding in multiBinding.Bindings)
				{
					ReplaceSelfSource(childBinding, bindable);
				}

				break;
		}
	}
}