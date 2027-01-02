namespace CommunityToolkit.Maui.Markup;

/// <summary>Relative binding sources for the <c>source</c> parameter of a typed bind, replacing XAML's <c>{RelativeSource}</c> and <c>{TemplateBinding}</c>.</summary>
public static class Relative
{
	/// <summary>The object that is bound (<c>{RelativeSource Self}</c>). On a gesture bind, that is the gesture recognizer; use <see cref="Ancestor{TElement}(int)"/> to reach the view.</summary>
	/// <remarks>Markup's binding methods accept it on every bindable object, also on one that isn't an <see cref="Element"/>, such as a <see cref="SearchHandler"/> or a <see cref="Behavior"/>. The other relative sources need an <see cref="Element"/>.</remarks>
	public static RelativeBindingSource Self => RelativeBindingSource.Self;

	/// <summary>The control whose <see cref="ControlTemplate"/> contains the element (<c>{RelativeSource TemplatedParent}</c>). A getter for another control type shows the default value without an error.</summary>
	public static RelativeBindingSource TemplatedParent => RelativeBindingSource.TemplatedParent;

	/// <summary>The nearest parent element of type <typeparamref name="TElement"/> (<c>{RelativeSource AncestorType={x:Type TElement}}</c>).</summary>
	/// <remarks>Until such a parent exists, the binding shows its default value without an error. While the control isn't in a window and this source finds nothing, the control's two-way Markup bindings don't write to their source.
	/// Once the source is found, and at the latest when the control is in a window, those bindings show their source's value again, so a value that code set on the control before that is lost. Set it on the source instead.
	/// Until the minimum or maximum that a <see cref="Slider"/>, <see cref="Stepper"/> or <see cref="DatePicker"/> gets from this source arrives, showing a value that the control's default one cuts off doesn't change the view model, except in a window while this source finds nothing. A minimum or maximum that equals the control's default counts as arrived. Another control that cuts off its value itself, such as your own, can change the view model before its limit arrives, so pass the object itself, such as the view model, as the <c>source</c> of its minimum or maximum.</remarks>
	/// <typeparam name="TElement">The type of the parent element.</typeparam>
	/// <param name="level">Which matching parent to use, counting from 1 (the nearest).</param>
	/// <returns>A source for a Markup bind or for any .NET MAUI binding.</returns>
	/// <exception cref="ArgumentOutOfRangeException"><paramref name="level"/> is less than 1.</exception>
	public static RelativeBindingSource Ancestor<TElement>(int level = 1) where TElement : Element
		=> Create(RelativeBindingSourceMode.FindAncestor, typeof(TElement), level);

	/// <summary>The <see cref="BindableObject.BindingContext"/> of the nearest parent element whose BindingContext is a <typeparamref name="TBindingContext"/>, such as the view model of the page around a <see cref="DataTemplate"/> item.</summary>
	/// <remarks>Pass the type of the view model, not of the page: for the parent itself use <see cref="Ancestor{TElement}(int)"/>. Until such a BindingContext exists, the binding shows its default value without an error. While the control isn't in a window and this source finds nothing, the control's two-way Markup bindings don't write to their source.
	/// Once the source is found, and at the latest when the control is in a window, those bindings show their source's value again, so a value that code set on the control before that is lost. In .NET MAUI 11.0.20, a two-way binding that has this source is the exception: the control keeps that value, the view model keeps its own, and the control stops showing the view model's changes. Either way, set the value on the binding's source instead.
	/// Until the minimum or maximum that a <see cref="Slider"/>, <see cref="Stepper"/> or <see cref="DatePicker"/> gets from this source arrives, showing a value that the control's default one cuts off doesn't change the view model, except in a window while this source finds nothing. A minimum or maximum that equals the control's default counts as arrived. Another control that cuts off its value itself, such as your own, can change the view model before its limit arrives, so pass the object itself, such as the view model, as the <c>source</c> of its minimum or maximum.</remarks>
	/// <typeparam name="TBindingContext">The type of the BindingContext.</typeparam>
	/// <param name="level">Which different matching BindingContext to use, counting from 1 (the nearest).</param>
	/// <returns>A source for a Markup bind or for any .NET MAUI binding.</returns>
	/// <exception cref="ArgumentOutOfRangeException"><paramref name="level"/> is less than 1.</exception>
	public static RelativeBindingSource AncestorBindingContext<TBindingContext>(int level = 1) where TBindingContext : class
		=> Create(RelativeBindingSourceMode.FindAncestorBindingContext, typeof(TBindingContext), level);

	static RelativeBindingSource Create(RelativeBindingSourceMode mode, Type ancestorType, int level)
	{
		ArgumentOutOfRangeException.ThrowIfLessThan(level, 1);

		return new RelativeBindingSource(mode, ancestorType, level);
	}
}