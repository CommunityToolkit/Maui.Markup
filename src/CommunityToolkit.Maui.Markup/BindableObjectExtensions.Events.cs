namespace CommunityToolkit.Maui.Markup;

public static partial class BindableObjectExtensions
{
	/// <summary>Adds a handler that runs when <see cref="BindableObject.BindingContextChanged"/> is raised and the new <see cref="BindableObject.BindingContext"/> is a <typeparamref name="TBindingContext"/>.</summary>
	/// <typeparam name="TBindable">The type of the <paramref name="bindable"/>.</typeparam>
	/// <typeparam name="TBindingContext">The type of the binding context that the handler gets.</typeparam>
	/// <param name="bindable">The <see cref="BindableObject"/> that raises the event.</param>
	/// <param name="handleBindingContextChanged">The handler to run, which gets the <paramref name="bindable"/> and its new binding context. Give its parameters their types, as in <c>(Border border, Item item) => ...</c>. To pass a method, write the type arguments: <c>OnBindingContextChanged&lt;Border, Item&gt;(ShowItem)</c>.</param>
	/// <returns>The same <paramref name="bindable"/>, so calls chain.</returns>
	/// <remarks>The handler doesn't run for a binding context that was set before this call, for <see langword="null"/>, or for a binding context of another type.</remarks>
	public static TBindable OnBindingContextChanged<TBindable, TBindingContext>(this TBindable bindable, Action<TBindable, TBindingContext> handleBindingContextChanged)
		where TBindable : BindableObject
		where TBindingContext : class
	{
		ArgumentNullException.ThrowIfNull(handleBindingContextChanged);

		return bindable.OnBindingContextChanged((sender, _) =>
		{
			if (sender.BindingContext is TBindingContext bindingContext)
			{
				handleBindingContextChanged(sender, bindingContext);
			}
		});
	}

	/// <summary>Adds an async handler that runs when <see cref="BindableObject.BindingContextChanged"/> is raised and the new <see cref="BindableObject.BindingContext"/> is a <typeparamref name="TBindingContext"/>.</summary>
	/// <typeparam name="TBindable">The type of the <paramref name="bindable"/>.</typeparam>
	/// <typeparam name="TBindingContext">The type of the binding context that the handler gets.</typeparam>
	/// <param name="bindable">The <see cref="BindableObject"/> that raises the event.</param>
	/// <param name="handleBindingContextChangedAsync">The async handler to run, which gets the <paramref name="bindable"/> and its new binding context. Give its parameters their types, as in <c>async (Border border, Item item) => ...</c>. To pass a method, write the type arguments: <c>OnBindingContextChanged&lt;Border, Item&gt;(ShowItem)</c>. An exception that it throws surfaces as in an <c>async void</c> event handler.</param>
	/// <returns>The same <paramref name="bindable"/>, so calls chain.</returns>
	/// <remarks>The handler doesn't run for a binding context that was set before this call, for <see langword="null"/>, or for a binding context of another type.</remarks>
	public static TBindable OnBindingContextChanged<TBindable, TBindingContext>(this TBindable bindable, Func<TBindable, TBindingContext, Task> handleBindingContextChangedAsync)
		where TBindable : BindableObject
		where TBindingContext : class
	{
		ArgumentNullException.ThrowIfNull(handleBindingContextChangedAsync);

		return bindable.OnBindingContextChanged(async (sender, _) =>
		{
			if (sender.BindingContext is TBindingContext bindingContext)
			{
				await handleBindingContextChangedAsync(sender, bindingContext);
			}
		});
	}
}