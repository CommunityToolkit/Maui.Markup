namespace CommunityToolkit.Maui.Markup;

static class BindingSourceHelpers
{
	/// <summary>Checks the source a typed bind was given, and returns the object to pass to MAUI's binding. <see langword="null"/> means the BindingContext.</summary>
	public static object? GetValidSource<TBindingContext>(object? source, BindableObject bindable, string parameterName) where TBindingContext : class?
	{
		var bindingContextType = typeof(TBindingContext);

		return source switch
		{
			// MAUI throws for this too, but for a parameterSource only after the command is bound.
			RelativeBindingSource when bindable is not Element
				=> throw new ArgumentException($"A relative source starts at the bound object and searches its parents, but a {bindable.GetType()} is not an {nameof(Element)}, so it has none. Pass the object to bind to instead, such as the view model.", parameterName),
			RelativeBindingSource { Mode: RelativeBindingSourceMode.Self } when bindable is not TBindingContext
				=> throw new ArgumentException($"{nameof(Relative)}.{nameof(Relative.Self)} is the bound object itself, a {bindable.GetType()}, but the getter takes a {bindingContextType}. Give the getter a parameter of type {bindable.GetType()}, or pass another source, such as {nameof(Relative)}.{nameof(Relative.Ancestor)} to reach a view around it.", parameterName),
			// MAUI looks for AncestorType, then ignores a found object that isn't the getter's type, so a wrong type would bind to nothing without an error.
			RelativeBindingSource { AncestorType: Type ancestorType } when !bindingContextType.IsAssignableFrom(ancestorType)
				=> throw new ArgumentException($"The source looks for an ancestor of type {ancestorType}, but the getter takes a {bindingContextType}. Use the same type in both.", parameterName),
			_ => source
		};
	}
}