namespace CommunityToolkit.Maui.Markup;

public static partial class BindableObjectExtensions
{
	/// <summary>Adds a handler that runs when <see cref="BindableObject.BindingContextChanged"/> is raised and the new <see cref="BindableObject.BindingContext"/> is a <typeparamref name="TBindingContext"/>.</summary>
	/// <typeparam name="TBindableObject">The type of the <paramref name="bindableObject"/>.</typeparam>
	/// <typeparam name="TBindingContext">The type of the binding context that the handler gets.</typeparam>
	/// <param name="bindableObject">The <see cref="BindableObject"/> that raises the event.</param>
	/// <param name="handleBindingContextChanged">The handler to run, which gets the <paramref name="bindableObject"/> and its new binding context. Give its parameters their types, as in <c>(Border border, Item item) => ...</c>. To pass a method, write the type arguments: <c>OnBindingContextChanged&lt;Border, Item&gt;(ShowItem)</c>.</param>
	/// <returns>The same <paramref name="bindableObject"/>, so calls chain.</returns>
	/// <remarks>The handler doesn't run for a binding context that was set before this call, for <see langword="null"/>, or for a binding context of another type.</remarks>
	public static TBindableObject OnBindingContextChanged<TBindableObject, TBindingContext>(this TBindableObject bindableObject, Action<TBindableObject, TBindingContext> handleBindingContextChanged)
		where TBindableObject : BindableObject
		where TBindingContext : class
	{
		ArgumentNullException.ThrowIfNull(handleBindingContextChanged);

		return bindableObject.OnBindingContextChanged((sender, _) =>
		{
			if (sender.BindingContext is TBindingContext bindingContext)
			{
				handleBindingContextChanged(sender, bindingContext);
			}
		});
	}

	/// <summary>Adds an async handler that runs when <see cref="BindableObject.BindingContextChanged"/> is raised and the new <see cref="BindableObject.BindingContext"/> is a <typeparamref name="TBindingContext"/>.</summary>
	/// <typeparam name="TBindableObject">The type of the <paramref name="bindableObject"/>.</typeparam>
	/// <typeparam name="TBindingContext">The type of the binding context that the handler gets.</typeparam>
	/// <param name="bindableObject">The <see cref="BindableObject"/> that raises the event.</param>
	/// <param name="handleBindingContextChangedAsync">The async handler to run, which gets the <paramref name="bindableObject"/> and its new binding context. Give its parameters their types, as in <c>async (Border border, Item item) => ...</c>. To pass a method, write the type arguments: <c>OnBindingContextChanged&lt;Border, Item&gt;(ShowItem)</c>. An exception that it throws surfaces as in an <c>async void</c> event handler.</param>
	/// <returns>The same <paramref name="bindableObject"/>, so calls chain.</returns>
	/// <remarks>The handler doesn't run for a binding context that was set before this call, for <see langword="null"/>, or for a binding context of another type.</remarks>
	public static TBindableObject OnBindingContextChanged<TBindableObject, TBindingContext>(this TBindableObject bindableObject, Func<TBindableObject, TBindingContext, Task> handleBindingContextChangedAsync)
		where TBindableObject : BindableObject
		where TBindingContext : class
	{
		ArgumentNullException.ThrowIfNull(handleBindingContextChangedAsync);

		return bindableObject.OnBindingContextChanged(async (sender, _) =>
		{
			if (sender.BindingContext is TBindingContext bindingContext)
			{
				await handleBindingContextChangedAsync(sender, bindingContext);
			}
		});
	}
}