using System.Linq.Expressions;
using System.Windows.Input;
namespace CommunityToolkit.Maui.Markup;

/// <summary>
/// TypedBinding Extension Methods for Bindable Objects
/// </summary>
public static partial class TypedBindingExtensions
{
	/// <summary>Bind to the <typeparamref name="TBindable"/>'s default Command properties </summary>
	/// <exception cref="InvalidOperationException">The <see cref="BindableObject.BindingContext"/> is not <see langword="null"/> and not a <typeparamref name="TCommandBindingContext"/>, when this method is called or when it changes later, and no <c>source</c> is given. The exception reports a mistake in the binding or the BindingContext; catching it does not restore the view. If the view model comes later, set <see cref="BindableObject.BindingContext"/> to <see langword="null"/> on the view that will receive it, before you add that view to its parent. Analyzers MCTM001 and MCTM002 report this at build time when the code proves the BindingContext's type.</exception>
	public static TBindable BindCommand<TBindable, TCommandBindingContext>(
		this TBindable bindable,
		Expression<Func<TCommandBindingContext, ICommand>> getter,
		Action<TCommandBindingContext, ICommand?>? setter = null,
		BindingMode mode = BindingMode.Default,
		TCommandBindingContext? source = default)
		where TBindable : BindableObject
		where TCommandBindingContext : class?
	{
		return BindCommand<TBindable, TCommandBindingContext, object?, object?>(
			bindable,
			getter,
			setter,
			source,
			mode);
	}

	/// <summary>Bind to the <typeparamref name="TBindable"/>'s default Command and CommandParameter properties </summary>
	/// <remarks>To pass the <see cref="BindableObject.BindingContext"/> (or the <c>parameterSource</c>) itself as the command parameter, such as the item a <see cref="DataTemplate"/> shows, return it from the <c>parameterGetter</c>, for example <c>static (Story story) => story</c>. That binding only reads. A <c>parameterSetter</c>, or a <c>parameterBindingMode</c> of <see cref="BindingMode.TwoWay"/> or <see cref="BindingMode.OneWayToSource"/>, throws an <see cref="InvalidOperationException"/>.</remarks>
	/// <exception cref="InvalidOperationException">The <see cref="BindableObject.BindingContext"/> is not <see langword="null"/> and not a <typeparamref name="TCommandBindingContext"/> (or a <typeparamref name="TParameterBindingContext"/> for the parameter binding), when this method is called or when it changes later, and no <c>source</c> (or <c>parameterSource</c>) is given. The exception reports a mistake in the binding or the BindingContext; catching it does not restore the view. If the view model comes later, set <see cref="BindableObject.BindingContext"/> to <see langword="null"/> on the view that will receive it, before you add that view to its parent. Analyzers MCTM001 and MCTM002 report this at build time when the code proves the BindingContext's type.</exception>
	public static TBindable BindCommand<TBindable, TCommandBindingContext, TParameterBindingContext, TParameterSource>(
		this TBindable bindable,
		Expression<Func<TCommandBindingContext, ICommand>> getter,
		Action<TCommandBindingContext, ICommand?>? setter = null,
		TCommandBindingContext? source = default,
		BindingMode commandBindingMode = BindingMode.Default,
		Expression<Func<TParameterBindingContext, TParameterSource>>? parameterGetter = null,
		Action<TParameterBindingContext, TParameterSource?>? parameterSetter = null,
		BindingMode parameterBindingMode = BindingMode.Default,
		TParameterBindingContext? parameterSource = default)
		where TBindable : BindableObject
		where TCommandBindingContext : class?
		where TParameterBindingContext : class?
	{
		var (commandProperty, parameterProperty) = DefaultBindableProperties.GetCommandAndCommandParameterProperty<TBindable>();

		Bind(bindable,
			commandProperty,
			getter,
			setter,
			commandBindingMode,
			source: source);

		if (parameterGetter is not null)
		{
			Bind(
				bindable,
				parameterProperty,
				parameterGetter,
				parameterSetter,
				parameterBindingMode,
				source: parameterSource);
		}

		return bindable;
	}

	/// <summary>Bind to a specified property</summary>
	/// <remarks>To bind the <see cref="BindableObject.BindingContext"/> (or the <c>source</c>) itself, return it from the <c>getter</c>, for example <c>static (Story story) => story</c>. That binding only reads, also on a property that is two-way by default, such as <c>Entry.Text</c>. A <c>setter</c>, <see cref="BindingMode.TwoWay"/> or <see cref="BindingMode.OneWayToSource"/> throws an <see cref="InvalidOperationException"/>.</remarks>
	/// <exception cref="InvalidOperationException">The <see cref="BindableObject.BindingContext"/> is not <see langword="null"/> and not a <typeparamref name="TBindingContext"/>, when this method is called or when it changes later, and no <c>source</c> is given. The exception reports a mistake in the binding or the BindingContext; catching it does not restore the view. If the view model comes later, set <see cref="BindableObject.BindingContext"/> to <see langword="null"/> on the view that will receive it, before you add that view to its parent. Analyzers MCTM001 and MCTM002 report this at build time when the code proves the BindingContext's type.</exception>
	public static TBindable Bind<TBindable, TBindingContext, TSource>(
		this TBindable bindable,
		BindableProperty targetProperty,
		Expression<Func<TBindingContext, TSource>> getter,
		Action<TBindingContext, TSource?>? setter = null,
		BindingMode mode = BindingMode.Default,
		string? stringFormat = null,
		TBindingContext? source = default)
		where TBindable : BindableObject
		where TBindingContext : class?
	{
		return Bind<TBindable, TBindingContext, TSource, object?, object?>(
			bindable,
			targetProperty,
			getter,
			setter,
			mode,
			null,
			null,
			null,
			stringFormat,
			source);
	}

	/// <summary>Bind to a specified property with inline conversion</summary>
	/// <remarks>To bind the <see cref="BindableObject.BindingContext"/> (or the <c>source</c>) itself, return it from the <c>getter</c>, for example <c>static (Story story) => story</c>. That binding only reads, also on a property that is two-way by default, such as <c>Entry.Text</c>. A <c>setter</c>, <see cref="BindingMode.TwoWay"/> or <see cref="BindingMode.OneWayToSource"/> throws an <see cref="InvalidOperationException"/>.</remarks>
	/// <exception cref="InvalidOperationException">The <see cref="BindableObject.BindingContext"/> is not <see langword="null"/> and not a <typeparamref name="TBindingContext"/>, when this method is called or when it changes later, and no <c>source</c> is given. The exception reports a mistake in the binding or the BindingContext; catching it does not restore the view. If the view model comes later, set <see cref="BindableObject.BindingContext"/> to <see langword="null"/> on the view that will receive it, before you add that view to its parent. Analyzers MCTM001 and MCTM002 report this at build time when the code proves the BindingContext's type.</exception>
	public static TBindable Bind<TBindable, TBindingContext, TSource, TDest>(
		this TBindable bindable,
		BindableProperty targetProperty,
		Expression<Func<TBindingContext, TSource>> getter,
		Action<TBindingContext, TSource?>? setter = null,
		BindingMode mode = BindingMode.Default,
		Func<TSource?, TDest>? convert = null,
		Func<TDest?, TSource>? convertBack = null,
		string? stringFormat = null,
		TBindingContext? source = default,
		TDest? targetNullValue = default,
		TDest? fallbackValue = default)
		where TBindable : BindableObject
		where TBindingContext : class?
	{
		return Bind<TBindable, TBindingContext, TSource, object?, TDest>(
			bindable,
			targetProperty,
			getter,
			setter,
			mode,
			convert is null ? null : (sourceType, _) => convert(sourceType),
			convertBack is null ? null : (dest, _) => convertBack(dest),
			null,
			stringFormat,
			source,
			targetNullValue,
			fallbackValue);
	}

	/// <summary>Bind to a specified property with inline conversion</summary>
	/// <remarks>To bind the <see cref="BindableObject.BindingContext"/> (or the <c>source</c>) itself, return it from the <c>getter</c>, for example <c>static (Story story) => story</c>. That binding only reads, also on a property that is two-way by default, such as <c>Entry.Text</c>. A <c>setter</c>, <see cref="BindingMode.TwoWay"/> or <see cref="BindingMode.OneWayToSource"/> throws an <see cref="InvalidOperationException"/>.</remarks>
	/// <exception cref="InvalidOperationException">The <see cref="BindableObject.BindingContext"/> is not <see langword="null"/> and not a <typeparamref name="TBindingContext"/>, when this method is called or when it changes later, and no <c>source</c> is given. The exception reports a mistake in the binding or the BindingContext; catching it does not restore the view. If the view model comes later, set <see cref="BindableObject.BindingContext"/> to <see langword="null"/> on the view that will receive it, before you add that view to its parent. Analyzers MCTM001 and MCTM002 report this at build time when the code proves the BindingContext's type.</exception>
	public static TBindable Bind<TBindable, TBindingContext, TSource, TDest>(
		this TBindable bindable,
		BindableProperty targetProperty,
		Expression<Func<TBindingContext, TSource>> getter,
		Action<TBindingContext, TSource?>? setter = null,
		BindingMode mode = BindingMode.Default,
		IValueConverter? converter = null,
		string? stringFormat = null,
		TBindingContext? source = default,
		TDest? targetNullValue = default,
		TDest? fallbackValue = default)
		where TBindable : BindableObject
		where TBindingContext : class?
	{
		return Bind<TBindable, TBindingContext, TSource, object?, TDest>(
			bindable,
			targetProperty,
			getter,
			setter,
			mode,
			converter,
			null,
			stringFormat,
			source,
			targetNullValue,
			fallbackValue);
	}

	/// <summary>Bind to a specified property with inline conversion</summary>
	/// <remarks>Each <c>handlers</c> entry names one property to watch and returns the object that owns it. List one entry per level of a nested path, for example <c>(vm => vm, nameof(ViewModel.Child))</c> and <c>(vm => vm.Child, nameof(Child.Title))</c>.</remarks>
	/// <exception cref="InvalidOperationException">The <see cref="BindableObject.BindingContext"/> is not <see langword="null"/> and not a <typeparamref name="TBindingContext"/>, when this method is called or when it changes later, and no <c>source</c> is given. The exception reports a mistake in the binding or the BindingContext; catching it does not restore the view. If the view model comes later, set <see cref="BindableObject.BindingContext"/> to <see langword="null"/> on the view that will receive it, before you add that view to its parent. Analyzers MCTM001 and MCTM002 report this at build time when the code proves the BindingContext's type.</exception>
	public static TBindable Bind<TBindable, TBindingContext, TSource, TDest>(
		this TBindable bindable,
		BindableProperty targetProperty,
		Func<TBindingContext, TSource> getter,
		(Func<TBindingContext, object?>, string)[] handlers,
		Action<TBindingContext, TSource?>? setter = null,
		BindingMode mode = BindingMode.Default,
		IValueConverter? converter = null,
		string? stringFormat = null,
		TBindingContext? source = default,
		TDest? targetNullValue = default,
		TDest? fallbackValue = default)
		where TBindable : BindableObject
		where TBindingContext : class?

	{
		return Bind<TBindable, TBindingContext, TSource, object?, TDest>(
			bindable,
			targetProperty,
			getter,
			handlers,
			setter,
			mode,
			converter,
			null,
			stringFormat,
			source,
			targetNullValue,
			fallbackValue);
	}

	/// <summary>Bind to a specified property with inline conversion and conversion parameter</summary>
	/// <remarks>To bind the <see cref="BindableObject.BindingContext"/> (or the <c>source</c>) itself, return it from the <c>getter</c>, for example <c>static (Story story) => story</c>. That binding only reads, also on a property that is two-way by default, such as <c>Entry.Text</c>. A <c>setter</c>, <see cref="BindingMode.TwoWay"/> or <see cref="BindingMode.OneWayToSource"/> throws an <see cref="InvalidOperationException"/>.</remarks>
	/// <exception cref="InvalidOperationException">The <see cref="BindableObject.BindingContext"/> is not <see langword="null"/> and not a <typeparamref name="TBindingContext"/>, when this method is called or when it changes later, and no <c>source</c> is given. The exception reports a mistake in the binding or the BindingContext; catching it does not restore the view. If the view model comes later, set <see cref="BindableObject.BindingContext"/> to <see langword="null"/> on the view that will receive it, before you add that view to its parent. Analyzers MCTM001 and MCTM002 report this at build time when the code proves the BindingContext's type.</exception>
	public static TBindable Bind<TBindable, TBindingContext, TSource, TParam, TDest>(
		this TBindable bindable,
		BindableProperty targetProperty,
		Expression<Func<TBindingContext, TSource>> getter,
		Action<TBindingContext, TSource?>? setter = null,
		BindingMode mode = BindingMode.Default,
		Func<TSource?, TParam?, TDest>? convert = null,
		Func<TDest?, TParam?, TSource>? convertBack = null,
		TParam? converterParameter = default,
		string? stringFormat = null,
		TBindingContext? source = default,
		TDest? targetNullValue = default,
		TDest? fallbackValue = default)
		where TBindable : BindableObject
		where TBindingContext : class?

	{
		ExpressionPathHelpers.ThrowIfIdentityGetterWritesBack(getter, setter, mode);

		var getterFunc = ExpressionPathHelpers.ConvertExpressionToFunc(getter);
		var handlers = ExpressionPathHelpers.GetHandlersOrNull(getter);
		var hasEveryNestedOwner = ExpressionPathHelpers.CreateHasEveryNestedOwner(getter, handlers);
		var converter = CreateTypedBindingFuncConverter(convert, convertBack);

		return SetTypedBinding(
			bindable,
			targetProperty,
			getterFunc,
			handlers,
			setter,
			mode,
			converter,
			converterParameter,
			stringFormat,
			source,
			targetNullValue,
			fallbackValue,
			hasEveryNestedOwner);
	}

	/// <summary>Bind to a specified property with inline conversion and conversion parameter</summary>
	/// <remarks>To bind the <see cref="BindableObject.BindingContext"/> (or the <c>source</c>) itself, return it from the <c>getter</c>, for example <c>static (Story story) => story</c>. That binding only reads, also on a property that is two-way by default, such as <c>Entry.Text</c>. A <c>setter</c>, <see cref="BindingMode.TwoWay"/> or <see cref="BindingMode.OneWayToSource"/> throws an <see cref="InvalidOperationException"/>.</remarks>
	/// <exception cref="InvalidOperationException">The <see cref="BindableObject.BindingContext"/> is not <see langword="null"/> and not a <typeparamref name="TBindingContext"/>, when this method is called or when it changes later, and no <c>source</c> is given. The exception reports a mistake in the binding or the BindingContext; catching it does not restore the view. If the view model comes later, set <see cref="BindableObject.BindingContext"/> to <see langword="null"/> on the view that will receive it, before you add that view to its parent. Analyzers MCTM001 and MCTM002 report this at build time when the code proves the BindingContext's type.</exception>
	public static TBindable Bind<TBindable, TBindingContext, TSource, TParam, TDest>(
		this TBindable bindable,
		BindableProperty targetProperty,
		Expression<Func<TBindingContext, TSource>> getter,
		Action<TBindingContext, TSource?>? setter = null,
		BindingMode mode = BindingMode.Default,
		IValueConverter? converter = null,
		TParam? converterParameter = default,
		string? stringFormat = null,
		TBindingContext? source = default,
		TDest? targetNullValue = default,
		TDest? fallbackValue = default)
		where TBindable : BindableObject
		where TBindingContext : class?

	{
		ExpressionPathHelpers.ThrowIfIdentityGetterWritesBack(getter, setter, mode);

		var getterFunc = ExpressionPathHelpers.ConvertExpressionToFunc(getter);
		var handlers = ExpressionPathHelpers.GetHandlersOrNull(getter);
		var hasEveryNestedOwner = ExpressionPathHelpers.CreateHasEveryNestedOwner(getter, handlers);

		return SetTypedBinding(
			bindable,
			targetProperty,
			getterFunc,
			handlers,
			setter,
			mode,
			converter,
			converterParameter,
			stringFormat,
			source,
			targetNullValue,
			fallbackValue,
			hasEveryNestedOwner);
	}

}