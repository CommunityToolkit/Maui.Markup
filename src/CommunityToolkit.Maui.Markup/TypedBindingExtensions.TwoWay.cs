using System.Linq.Expressions;

namespace CommunityToolkit.Maui.Markup;

public static partial class TypedBindingExtensions
{
	/// <summary>Binds a property of the control and a property of the source both ways: a change of either one updates the other.</summary>
	/// <remarks>
	/// The binding is always two-way, also for a property of the control that is one-way by default.
	/// To only read, use <c>Bind</c>. To write something else, or for a string format or a fallback value, use <c>Bind</c> with a <c>setter</c>.
	/// When <c>BindTwoWay</c> can't use the property's setter, such as a private setter behind a public getter, the control only shows its value, and the build warns (MCTM012).
	/// </remarks>
	/// <typeparam name="TBindable">The type of the control.</typeparam>
	/// <typeparam name="TBindingContext">The type of the source, usually a view model.</typeparam>
	/// <typeparam name="TSource">The type of the source's property.</typeparam>
	/// <param name="bindable">The control to bind.</param>
	/// <param name="targetProperty">The property of the control, such as <c>Entry.TextProperty</c>.</param>
	/// <param name="sourceProperty">Names the property or field to read and write, such as <c>static (MyViewModel vm) =&gt; vm.Name</c> or <c>static (MyViewModel vm) =&gt; vm.Address.Street</c>.</param>
	/// <param name="source">What <c>sourceProperty</c> reads from and writes to: a <typeparamref name="TBindingContext"/>, or a source from <see cref="Relative"/>, such as <c>Relative.AncestorBindingContext&lt;MyViewModel&gt;()</c>. <see langword="null"/> reads the <see cref="BindableObject.BindingContext"/>.</param>
	/// <returns>The same control.</returns>
	/// <exception cref="ArgumentNullException"><paramref name="sourceProperty"/> is <see langword="null"/>.</exception>
	/// <exception cref="InvalidOperationException"><paramref name="sourceProperty"/> doesn't name a property or field, or the <see cref="BindableObject.BindingContext"/> is not <see langword="null"/> and not a <typeparamref name="TBindingContext"/>, when this method is called or when it changes later, and no <paramref name="source"/> is given.</exception>
	/// <exception cref="ArgumentException">The <c>source</c> can't supply what <c>sourceProperty</c> takes: <see cref="Relative.Self"/> on a control of another type, a <see cref="Relative"/> source that looks for another type, or a <see cref="Relative"/> source other than <see cref="Relative.Self"/> on an object that isn't an <see cref="Element"/>.</exception>
	public static TBindable BindTwoWay<TBindable, TBindingContext, TSource>(
		this TBindable bindable,
		BindableProperty targetProperty,
		Expression<Func<TBindingContext, TSource>> sourceProperty,
		BindingSource<TBindingContext>? source = null)
		where TBindable : BindableObject
		where TBindingContext : class?
		=> SetTwoWayBinding(bindable, targetProperty, sourceProperty, null, source);

	/// <summary>Binds a property of the control and a property of the source both ways, and converts the value in each direction.</summary>
	/// <remarks>
	/// The binding is always two-way, also for a property of the control that is one-way by default.
	/// To only read, use <c>Bind</c>. To write something else, or for an <see cref="IValueConverter"/>, a string format or a fallback value, use <c>Bind</c> with a <c>setter</c>.
	/// When <c>BindTwoWay</c> can't use the property's setter, such as a private setter behind a public getter, the control only shows its value, and the build warns (MCTM012).
	/// </remarks>
	/// <typeparam name="TBindable">The type of the control.</typeparam>
	/// <typeparam name="TBindingContext">The type of the source, usually a view model.</typeparam>
	/// <typeparam name="TSource">The type of the source's property.</typeparam>
	/// <typeparam name="TDest">The type of the control's property.</typeparam>
	/// <param name="bindable">The control to bind.</param>
	/// <param name="targetProperty">The property of the control, such as <c>Entry.TextProperty</c>.</param>
	/// <param name="sourceProperty">Names the property or field to read and write, such as <c>static (MyViewModel vm) =&gt; vm.Name</c> or <c>static (MyViewModel vm) =&gt; vm.Address.Street</c>.</param>
	/// <param name="convert">Converts the source's value to the control's value.</param>
	/// <param name="convertBack">Converts the control's value to the source's value.</param>
	/// <param name="source">What <c>sourceProperty</c> reads from and writes to: a <typeparamref name="TBindingContext"/>, or a source from <see cref="Relative"/>, such as <c>Relative.AncestorBindingContext&lt;MyViewModel&gt;()</c>. <see langword="null"/> reads the <see cref="BindableObject.BindingContext"/>.</param>
	/// <returns>The same control.</returns>
	/// <exception cref="ArgumentNullException"><paramref name="sourceProperty"/>, <paramref name="convert"/> or <paramref name="convertBack"/> is <see langword="null"/>.</exception>
	/// <exception cref="InvalidOperationException"><paramref name="sourceProperty"/> doesn't name a property or field, or the <see cref="BindableObject.BindingContext"/> is not <see langword="null"/> and not a <typeparamref name="TBindingContext"/>, when this method is called or when it changes later, and no <paramref name="source"/> is given.</exception>
	/// <exception cref="ArgumentException">The <c>source</c> can't supply what <c>sourceProperty</c> takes: <see cref="Relative.Self"/> on a control of another type, a <see cref="Relative"/> source that looks for another type, or a <see cref="Relative"/> source other than <see cref="Relative.Self"/> on an object that isn't an <see cref="Element"/>.</exception>
	public static TBindable BindTwoWay<TBindable, TBindingContext, TSource, TDest>(
		this TBindable bindable,
		BindableProperty targetProperty,
		Expression<Func<TBindingContext, TSource>> sourceProperty,
		Func<TSource?, TDest> convert,
		Func<TDest?, TSource> convertBack,
		BindingSource<TBindingContext>? source = null)
		where TBindable : BindableObject
		where TBindingContext : class?
	{
		ArgumentNullException.ThrowIfNull(convert);
		ArgumentNullException.ThrowIfNull(convertBack);

		return SetTwoWayBinding(
			bindable,
			targetProperty,
			sourceProperty,
			new TypedBindingFuncConverter<TSource, TDest, object>((value, _) => convert(value), (value, _) => convertBack(value), takesAnyNumber: true),
			source);
	}

	/// <summary>Binds the control's default property, such as <c>Entry.Text</c> or <c>Picker.SelectedIndex</c>, and a property of the source both ways: a change of either one updates the other.</summary>
	/// <remarks>To convert the value, or to bind another property of the control, use the overloads with a <c>targetProperty</c>. For the selected item of a <see cref="Picker"/>, pass <see cref="Picker.SelectedItemProperty"/>.</remarks>
	/// <typeparam name="TBindable">The type of the control.</typeparam>
	/// <typeparam name="TBindingContext">The type of the source, usually a view model.</typeparam>
	/// <typeparam name="TSource">The type of the source's property.</typeparam>
	/// <param name="bindable">The control to bind.</param>
	/// <param name="sourceProperty">Names the property or field to read and write, such as <c>static (MyViewModel vm) =&gt; vm.Name</c> or <c>static (MyViewModel vm) =&gt; vm.Address.Street</c>.</param>
	/// <param name="source">What <c>sourceProperty</c> reads from and writes to: a <typeparamref name="TBindingContext"/>, or a source from <see cref="Relative"/>, such as <c>Relative.AncestorBindingContext&lt;MyViewModel&gt;()</c>. <see langword="null"/> reads the <see cref="BindableObject.BindingContext"/>.</param>
	/// <returns>The same control.</returns>
	/// <exception cref="ArgumentNullException"><paramref name="sourceProperty"/> is <see langword="null"/>.</exception>
	/// <exception cref="ArgumentException">The control has no default property, or it takes a command and the source's property isn't one, as for <see cref="SearchBar"/> and <see cref="RefreshView"/>. Also thrown when the <c>source</c> can't supply what <c>sourceProperty</c> takes: <see cref="Relative.Self"/> on a control of another type, a <see cref="Relative"/> source that looks for another type, or a <see cref="Relative"/> source other than <see cref="Relative.Self"/> on an object that isn't an <see cref="Element"/>.</exception>
	/// <exception cref="InvalidOperationException"><paramref name="sourceProperty"/> doesn't name a property or field, or the <see cref="BindableObject.BindingContext"/> is not <see langword="null"/> and not a <typeparamref name="TBindingContext"/>, when this method is called or when it changes later, and no <paramref name="source"/> is given.</exception>
	public static TBindable BindTwoWay<TBindable, TBindingContext, TSource>(
		this TBindable bindable,
		Expression<Func<TBindingContext, TSource>> sourceProperty,
		BindingSource<TBindingContext>? source = null)
		where TBindable : BindableObject
		where TBindingContext : class?
		=> SetTwoWayBinding(bindable, DefaultBindableProperties.GetDefaultPropertyFor<TBindable, TSource>(), sourceProperty, null, source);

	static TBindable SetTwoWayBinding<TBindable, TBindingContext, TSource>(
		TBindable bindable,
		BindableProperty targetProperty,
		Expression<Func<TBindingContext, TSource>> sourceProperty,
		IValueConverter? converter,
		BindingSource<TBindingContext>? source)
		where TBindable : BindableObject
		where TBindingContext : class?
	{
		var handlers = ExpressionPathHelpers.GetSourcePropertyHandlers(sourceProperty);

		return SetTypedBinding<TBindable, TBindingContext, TSource, object, object>(
			bindable,
			targetProperty,
			ExpressionPathHelpers.ConvertExpressionToFunc(sourceProperty),
			handlers,
			ExpressionPathHelpers.CreateSetterOrNull(sourceProperty, handlers),
			BindingMode.TwoWay,
			converter,
			source: source,
			hasEveryNestedOwner: ExpressionPathHelpers.CreateHasEveryNestedOwner(sourceProperty, handlers));
	}
}