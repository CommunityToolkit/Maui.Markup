using System.Collections.Concurrent;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Linq.Expressions;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using Microsoft.Maui.Controls.Internals;

namespace CommunityToolkit.Maui.Markup;

/// <summary>
/// TypedBinding Extension Methods for Bindable Objects
/// </summary>
public static partial class TypedBindingExtensions
{
	static readonly ConditionalWeakTable<BindableObject, Dictionary<BindableProperty, EventHandler>> bindingContextTypeChecks = [];
	static readonly ConditionalWeakTable<BindableObject, Dictionary<BindableProperty, (RelativeBindingSource Source, Func<object, object?> ReadTargetValue)>> ancestorSources = [];
	static readonly ConditionalWeakTable<BindableObject, Dictionary<BindableProperty, PropertyChangedEventHandler>> showSourceAgainHandlers = [];
	// Once per process, so that a DataTemplate doesn't repeat the warning for every item.
	static readonly ConcurrentDictionary<(BindableProperty, Type?, string), bool> tracedBindings = [];

	/// <summary>Bind to the <typeparamref name="TBindable"/>'s default Command properties </summary>
	/// <remarks>
	/// <para>The property depends on the type of <typeparamref name="TBindable"/> and its base types: <see cref="Entry.ReturnCommand"/>, <see cref="Editor.ReturnCommand"/>, <see cref="SearchBar.SearchCommand"/>, <see cref="SelectableItemsView.SelectionChangedCommand"/> (such as <see cref="CollectionView"/>), or <c>Command</c> on the other types, such as <see cref="Button"/>. An <see cref="Editor"/> runs its command when it loses focus, not when the user presses the return key. <see cref="DefaultBindableProperties.RegisterForCommand{TBindable}(BindableProperty, BindableProperty)"/> registers or replaces the command and command parameter properties of a type.</para>
	/// <para>Each <c>handlers</c> entry names one property to watch and returns the object that owns it. List one entry per level of a nested path, for example <c>(vm => vm, nameof(ViewModel.Child))</c> and <c>(vm => vm.Child, nameof(Child.Title))</c>.</para>
	/// </remarks>
	/// <param name="bindable">The view to bind.</param>
	/// <param name="getter">Reads the command from the source, such as <c>static (MyViewModel vm) =&gt; vm.SaveCommand</c>.</param>
	/// <param name="handlers">The properties to watch for changes, each with a function that returns the object that owns it.</param>
	/// <param name="setter">Writes a changed value back to the source. Without one, the binding only reads.</param>
	/// <param name="mode">Which way the value flows. <see cref="BindingMode.Default"/> uses the default of the bound property.</param>
	/// <param name="source">What <c>getter</c> reads from: a <typeparamref name="TCommandBindingContext"/>, or a source from <see cref="Relative"/>, such as <c>Relative.AncestorBindingContext&lt;MyViewModel&gt;()</c>. <see langword="null"/> reads the <see cref="BindableObject.BindingContext"/>.</param>
	/// <exception cref="InvalidOperationException">The <see cref="BindableObject.BindingContext"/> is not <see langword="null"/> and not a <typeparamref name="TCommandBindingContext"/>, when this method is called or when it changes later, and no <c>source</c> is given. The exception reports a mistake in the binding or the BindingContext; catching it does not restore the view. If the view model comes later, set <see cref="BindableObject.BindingContext"/> to <see langword="null"/> on the view that will receive it, before you add that view to its parent. Analyzers MCTM001 and MCTM002 report this at build time when the code proves the BindingContext's type.</exception>
	/// <exception cref="ArgumentException">The <c>source</c> can't supply what its getter takes: <see cref="Relative.Self"/> on a view of another type, a <see cref="Relative"/> source that looks for another type, or a <see cref="Relative"/> source other than <see cref="Relative.Self"/> on an object that isn't an <see cref="Element"/>.</exception>
	public static TBindable BindCommand<TBindable, TCommandBindingContext>(
		this TBindable bindable,
		Func<TCommandBindingContext, ICommand> getter,
		(Func<TCommandBindingContext, object?>, string)[] handlers,
		Action<TCommandBindingContext, ICommand?>? setter = null,
		BindingMode mode = BindingMode.Default,
		BindingSource<TCommandBindingContext>? source = null)
		where TBindable : BindableObject
		where TCommandBindingContext : class?
	{
		return BindCommand<TBindable, TCommandBindingContext, object?, object?>(
			bindable,
			getter,
			handlers,
			setter,
			source,
			mode);
	}

	/// <summary>Bind to the <typeparamref name="TBindable"/>'s default Command and CommandParameter properties </summary>
	/// <remarks>
	/// <para>The properties depend on the type of <typeparamref name="TBindable"/> and its base types: <see cref="Entry.ReturnCommand"/>, <see cref="Editor.ReturnCommand"/>, <see cref="SearchBar.SearchCommand"/>, <see cref="SelectableItemsView.SelectionChangedCommand"/> (such as <see cref="CollectionView"/>), or <c>Command</c> on the other types, such as <see cref="Button"/>, each with its parameter property. An <see cref="Editor"/> runs its command when it loses focus, not when the user presses the return key. <see cref="DefaultBindableProperties.RegisterForCommand{TBindable}(BindableProperty, BindableProperty)"/> registers or replaces the command and command parameter properties of a type.</para>
	/// <para>Each <c>handlers</c> entry names one property to watch and returns the object that owns it. List one entry per level of a nested path, for example <c>(vm => vm, nameof(ViewModel.Child))</c> and <c>(vm => vm.Child, nameof(Child.Title))</c>.</para>
	/// </remarks>
	/// <param name="bindable">The view to bind.</param>
	/// <param name="getter">Reads the command from the source, such as <c>static (MyViewModel vm) =&gt; vm.SaveCommand</c>.</param>
	/// <param name="handlers">The properties to watch for changes, each with a function that returns the object that owns it.</param>
	/// <param name="setter">Writes a changed value back to the source. Without one, the binding only reads.</param>
	/// <param name="source">What <c>getter</c> reads from: a <typeparamref name="TCommandBindingContext"/>, or a source from <see cref="Relative"/>, such as <c>Relative.AncestorBindingContext&lt;MyViewModel&gt;()</c>. <see langword="null"/> reads the <see cref="BindableObject.BindingContext"/>.</param>
	/// <param name="commandBindingMode">Which way the command flows. <see cref="BindingMode.Default"/> uses the default of the command property.</param>
	/// <param name="parameterGetter">Reads the command parameter, such as <c>static (Story story) =&gt; story</c>. <see langword="null"/> binds no command parameter.</param>
	/// <param name="parameterHandlers">Like <c>handlers</c>, for <c>parameterGetter</c>.</param>
	/// <param name="parameterSetter">Writes a changed command parameter back to its source.</param>
	/// <param name="parameterSource">What <c>parameterGetter</c> reads from: a <typeparamref name="TParameterBindingContext"/>, or a source from <see cref="Relative"/>, such as <c>Relative.AncestorBindingContext&lt;MyViewModel&gt;()</c>. <see langword="null"/> reads the <see cref="BindableObject.BindingContext"/>.</param>
	/// <param name="parameterBindingMode">Which way the command parameter flows.</param>
	/// <exception cref="InvalidOperationException">The <see cref="BindableObject.BindingContext"/> is not <see langword="null"/> and not a <typeparamref name="TCommandBindingContext"/> (or a <typeparamref name="TParameterBindingContext"/> for the parameter binding), when this method is called or when it changes later, and no <c>source</c> (or <c>parameterSource</c>) is given. The exception reports a mistake in the binding or the BindingContext; catching it does not restore the view. If the view model comes later, set <see cref="BindableObject.BindingContext"/> to <see langword="null"/> on the view that will receive it, before you add that view to its parent. Analyzers MCTM001 and MCTM002 report this at build time when the code proves the BindingContext's type.</exception>
	/// <exception cref="ArgumentException">The <c>source</c> or <c>parameterSource</c> can't supply what its getter takes: <see cref="Relative.Self"/> on a view of another type, a <see cref="Relative"/> source that looks for another type, or a <see cref="Relative"/> source other than <see cref="Relative.Self"/> on an object that isn't an <see cref="Element"/>.</exception>
	public static TBindable BindCommand<TBindable, TCommandBindingContext, TParameterBindingContext, TParameterSource>(
		this TBindable bindable,
		Func<TCommandBindingContext, ICommand> getter,
		(Func<TCommandBindingContext, object?>, string)[] handlers,
		Action<TCommandBindingContext, ICommand?>? setter = null,
		BindingSource<TCommandBindingContext>? source = null,
		BindingMode commandBindingMode = BindingMode.Default,
		Func<TParameterBindingContext, TParameterSource>? parameterGetter = null,
		(Func<TParameterBindingContext, object?>, string)[]? parameterHandlers = null,
		Action<TParameterBindingContext, TParameterSource?>? parameterSetter = null,
		BindingSource<TParameterBindingContext>? parameterSource = null,
		BindingMode parameterBindingMode = BindingMode.Default)
		where TBindable : BindableObject
		where TCommandBindingContext : class?
		where TParameterBindingContext : class?
	{
		var (commandProperty, parameterProperty) = DefaultBindableProperties.GetCommandAndCommandParameterProperty<TBindable>();
		_ = BindingSourceHelpers.GetValidSource<TParameterBindingContext>(parameterSource?.Value, bindable, nameof(parameterSource));

		SetTypedBinding<TBindable, TCommandBindingContext, ICommand, object?, object?>(bindable,
			commandProperty,
			getter,
			ExpressionPathHelpers.ValidateHandlers(handlers),
			setter,
			commandBindingMode,
			source: source);

		if (parameterGetter is not null)
		{
			if (parameterSetter is not null && parameterHandlers is null)
			{
				throw new ArgumentNullException(nameof(parameterHandlers));
			}

			var resolvedParameterBindingMode = parameterHandlers is null && parameterSetter is null && parameterBindingMode is BindingMode.Default
				? BindingMode.OneTime
				: parameterBindingMode;

			SetTypedBinding<TBindable, TParameterBindingContext, TParameterSource, object?, object?>(
				bindable,
				parameterProperty,
				parameterGetter,
				parameterHandlers is null ? null : ExpressionPathHelpers.ValidateHandlers(parameterHandlers),
				parameterSetter,
				resolvedParameterBindingMode,
				source: parameterSource);
		}

		return bindable;
	}

	/// <summary>Bind to a specified property</summary>
	/// <remarks>Each <c>handlers</c> entry names one property to watch and returns the object that owns it. List one entry per level of a nested path, for example <c>(vm => vm, nameof(ViewModel.Child))</c> and <c>(vm => vm.Child, nameof(Child.Title))</c>.</remarks>
	/// <typeparam name="TBindable">The type of the object to bind</typeparam>
	/// <typeparam name="TBindingContext">The type of the <see cref="BindableObject.BindingContext"/> or of <c>source</c></typeparam>
	/// <typeparam name="TSource">The type that <c>getter</c> returns</typeparam>
	/// <param name="bindable">The object to bind</param>
	/// <param name="targetProperty">The property of <paramref name="bindable"/> to bind</param>
	/// <param name="getter">Reads the value to show</param>
	/// <param name="handlers">Names each property to watch, and returns the object that owns it</param>
	/// <param name="setter">Writes a changed value back to the source. Without one, the binding only reads. To write back to the property that the getter reads, use BindTwoWay.</param>
	/// <param name="mode">The binding mode; <see cref="BindingMode.Default"/> uses the default mode of the property</param>
	/// <param name="stringFormat">The format string applied to the shown value</param>
	/// <param name="source">What <c>getter</c> reads from: a <typeparamref name="TBindingContext"/>, or a source from <see cref="Relative"/>, such as <c>Relative.AncestorBindingContext&lt;MyViewModel&gt;()</c>. <see langword="null"/> reads the <see cref="BindableObject.BindingContext"/>.</param>
	/// <returns><paramref name="bindable"/>, to chain more calls</returns>
	/// <exception cref="InvalidOperationException">The <see cref="BindableObject.BindingContext"/> is not <see langword="null"/> and not a <typeparamref name="TBindingContext"/>, when this method is called or when it changes later, and no <c>source</c> is given. The exception reports a mistake in the binding or the BindingContext; catching it does not restore the view. If the view model comes later, set <see cref="BindableObject.BindingContext"/> to <see langword="null"/> on the view that will receive it, before you add that view to its parent. Analyzers MCTM001 and MCTM002 report this at build time when the code proves the BindingContext's type.</exception>
	/// <exception cref="ArgumentException">The <c>source</c> can't supply what its getter takes: <see cref="Relative.Self"/> on a view of another type, a <see cref="Relative"/> source that looks for another type, or a <see cref="Relative"/> source other than <see cref="Relative.Self"/> on an object that isn't an <see cref="Element"/>.</exception>
	public static TBindable Bind<TBindable, TBindingContext, TSource>(
		this TBindable bindable,
		BindableProperty targetProperty,
		Func<TBindingContext, TSource> getter,
		(Func<TBindingContext, object?>, string)[] handlers,
		Action<TBindingContext, TSource?>? setter = null,
		BindingMode mode = BindingMode.Default,
		string? stringFormat = null,
		BindingSource<TBindingContext>? source = null)
		where TBindable : BindableObject
		where TBindingContext : class?
	{
		return Bind<TBindable, TBindingContext, TSource, object?, object?>(
			bindable,
			targetProperty,
			getter,
			handlers,
			setter,
			mode,
			convert: null,
			convertBack: null,
			stringFormat: stringFormat,
			source: source);
	}

	/// <summary>Bind to a specified property with inline conversion</summary>
	/// <remarks>Each <c>handlers</c> entry names one property to watch and returns the object that owns it. List one entry per level of a nested path, for example <c>(vm => vm, nameof(ViewModel.Child))</c> and <c>(vm => vm.Child, nameof(Child.Title))</c>.</remarks>
	/// <typeparam name="TBindable">The type of the object to bind</typeparam>
	/// <typeparam name="TBindingContext">The type of the <see cref="BindableObject.BindingContext"/> or of <c>source</c></typeparam>
	/// <typeparam name="TSource">The type that <c>getter</c> returns</typeparam>
	/// <typeparam name="TDest">The type of the value to show</typeparam>
	/// <param name="bindable">The object to bind</param>
	/// <param name="targetProperty">The property of <paramref name="bindable"/> to bind</param>
	/// <param name="getter">Reads the value to show</param>
	/// <param name="handlers">Names each property to watch, and returns the object that owns it</param>
	/// <param name="setter">Writes a changed value back to the source. Without one, the binding only reads. To write back to the property that the getter reads, use BindTwoWay.</param>
	/// <param name="mode">The binding mode; <see cref="BindingMode.Default"/> uses the default mode of the property</param>
	/// <param name="convert">Converts the value from <c>getter</c> to the value to show</param>
	/// <param name="convertBack">Converts the shown value back to the value to write</param>
	/// <param name="stringFormat">The format string applied to the shown value</param>
	/// <param name="source">What <c>getter</c> reads from: a <typeparamref name="TBindingContext"/>, or a source from <see cref="Relative"/>, such as <c>Relative.AncestorBindingContext&lt;MyViewModel&gt;()</c>. <see langword="null"/> reads the <see cref="BindableObject.BindingContext"/>.</param>
	/// <param name="targetNullValue">Shown when the converted value is <see langword="null"/></param>
	/// <param name="fallbackValue">Shown when <c>getter</c> can't be read, such as when an object on its path is <see langword="null"/></param>
	/// <returns><paramref name="bindable"/>, to chain more calls</returns>
	/// <exception cref="InvalidOperationException">The <see cref="BindableObject.BindingContext"/> is not <see langword="null"/> and not a <typeparamref name="TBindingContext"/>, when this method is called or when it changes later, and no <c>source</c> is given. The exception reports a mistake in the binding or the BindingContext; catching it does not restore the view. If the view model comes later, set <see cref="BindableObject.BindingContext"/> to <see langword="null"/> on the view that will receive it, before you add that view to its parent. Analyzers MCTM001 and MCTM002 report this at build time when the code proves the BindingContext's type.</exception>
	/// <exception cref="ArgumentException">The <c>source</c> can't supply what its getter takes: <see cref="Relative.Self"/> on a view of another type, a <see cref="Relative"/> source that looks for another type, or a <see cref="Relative"/> source other than <see cref="Relative.Self"/> on an object that isn't an <see cref="Element"/>.</exception>
	[OverloadResolutionPriority(1)]
	public static TBindable Bind<TBindable, TBindingContext, TSource, TDest>(
		this TBindable bindable,
		BindableProperty targetProperty,
		Func<TBindingContext, TSource> getter,
		(Func<TBindingContext, object?>, string)[] handlers,
		Action<TBindingContext, TSource?>? setter = null,
		BindingMode mode = BindingMode.Default,
		Func<TSource?, TDest>? convert = null,
		Func<TDest?, TSource>? convertBack = null,
		string? stringFormat = null,
		BindingSource<TBindingContext>? source = null,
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
			convert is null ? null : (sourceType, _) => convert(sourceType),
			convertBack is null ? null : (dest, _) => convertBack(dest),
			null,
			stringFormat,
			source,
			targetNullValue,
			fallbackValue);
	}

	/// <summary>Bind to a specified property with inline conversion and conversion parameter</summary>
	/// <remarks>Each <c>handlers</c> entry names one property to watch and returns the object that owns it. List one entry per level of a nested path, for example <c>(vm => vm, nameof(ViewModel.Child))</c> and <c>(vm => vm.Child, nameof(Child.Title))</c>.</remarks>
	/// <typeparam name="TBindable">The type of the object to bind</typeparam>
	/// <typeparam name="TBindingContext">The type of the <see cref="BindableObject.BindingContext"/> or of <c>source</c></typeparam>
	/// <typeparam name="TSource">The type that <c>getter</c> returns</typeparam>
	/// <typeparam name="TParam">The type of <c>converterParameter</c></typeparam>
	/// <typeparam name="TDest">The type of the value to show</typeparam>
	/// <param name="bindable">The object to bind</param>
	/// <param name="targetProperty">The property of <paramref name="bindable"/> to bind</param>
	/// <param name="getter">Reads the value to show</param>
	/// <param name="handlers">Names each property to watch, and returns the object that owns it</param>
	/// <param name="setter">Writes a changed value back to the source. Without one, the binding only reads. To write back to the property that the getter reads, use BindTwoWay.</param>
	/// <param name="mode">The binding mode; <see cref="BindingMode.Default"/> uses the default mode of the property</param>
	/// <param name="convert">Converts the value from <c>getter</c> to the value to show</param>
	/// <param name="convertBack">Converts the shown value back to the value to write</param>
	/// <param name="converterParameter">Passed to the conversion</param>
	/// <param name="stringFormat">The format string applied to the shown value</param>
	/// <param name="source">What <c>getter</c> reads from: a <typeparamref name="TBindingContext"/>, or a source from <see cref="Relative"/>, such as <c>Relative.AncestorBindingContext&lt;MyViewModel&gt;()</c>. <see langword="null"/> reads the <see cref="BindableObject.BindingContext"/>.</param>
	/// <param name="targetNullValue">Shown when the converted value is <see langword="null"/></param>
	/// <param name="fallbackValue">Shown when <c>getter</c> can't be read, such as when an object on its path is <see langword="null"/></param>
	/// <returns><paramref name="bindable"/>, to chain more calls</returns>
	/// <exception cref="InvalidOperationException">The <see cref="BindableObject.BindingContext"/> is not <see langword="null"/> and not a <typeparamref name="TBindingContext"/>, when this method is called or when it changes later, and no <c>source</c> is given. The exception reports a mistake in the binding or the BindingContext; catching it does not restore the view. If the view model comes later, set <see cref="BindableObject.BindingContext"/> to <see langword="null"/> on the view that will receive it, before you add that view to its parent. Analyzers MCTM001 and MCTM002 report this at build time when the code proves the BindingContext's type.</exception>
	/// <exception cref="ArgumentException">The <c>source</c> can't supply what its getter takes: <see cref="Relative.Self"/> on a view of another type, a <see cref="Relative"/> source that looks for another type, or a <see cref="Relative"/> source other than <see cref="Relative.Self"/> on an object that isn't an <see cref="Element"/>.</exception>
	[OverloadResolutionPriority(1)]
	public static TBindable Bind<TBindable, TBindingContext, TSource, TParam, TDest>(
		this TBindable bindable,
		BindableProperty targetProperty,
		Func<TBindingContext, TSource> getter,
		(Func<TBindingContext, object?>, string)[] handlers,
		Action<TBindingContext, TSource?>? setter = null,
		BindingMode mode = BindingMode.Default,
		Func<TSource?, TParam?, TDest>? convert = null,
		Func<TDest?, TParam?, TSource>? convertBack = null,
		TParam? converterParameter = default,
		string? stringFormat = null,
		BindingSource<TBindingContext>? source = null,
		TDest? targetNullValue = default,
		TDest? fallbackValue = default)
		where TBindable : BindableObject
		where TBindingContext : class?
	{
		var converter = CreateTypedBindingFuncConverter(convert, convertBack);

		return SetTypedBinding(bindable,
			targetProperty,
			getter,
			ExpressionPathHelpers.ValidateHandlers(handlers),
			setter,
			mode,
			converter,
			converterParameter,
			stringFormat,
			source,
			targetNullValue,
			fallbackValue);
	}

	/// <summary>Bind to a specified property with inline conversion and conversion parameter</summary>
	/// <remarks>Each <c>handlers</c> entry names one property to watch and returns the object that owns it. List one entry per level of a nested path, for example <c>(vm => vm, nameof(ViewModel.Child))</c> and <c>(vm => vm.Child, nameof(Child.Title))</c>.</remarks>
	/// <typeparam name="TBindable">The type of the object to bind</typeparam>
	/// <typeparam name="TBindingContext">The type of the <see cref="BindableObject.BindingContext"/> or of <c>source</c></typeparam>
	/// <typeparam name="TSource">The type that <c>getter</c> returns</typeparam>
	/// <typeparam name="TParam">The type of <c>converterParameter</c></typeparam>
	/// <typeparam name="TDest">The type of the value to show</typeparam>
	/// <param name="bindable">The object to bind</param>
	/// <param name="targetProperty">The property of <paramref name="bindable"/> to bind</param>
	/// <param name="getter">Reads the value to show</param>
	/// <param name="handlers">Names each property to watch, and returns the object that owns it</param>
	/// <param name="setter">Writes a changed value back to the source. Without one, the binding only reads. To write back to the property that the getter reads, use BindTwoWay.</param>
	/// <param name="mode">The binding mode; <see cref="BindingMode.Default"/> uses the default mode of the property</param>
	/// <param name="converter">Converts the value in both directions</param>
	/// <param name="converterParameter">Passed to the conversion</param>
	/// <param name="stringFormat">The format string applied to the shown value</param>
	/// <param name="source">What <c>getter</c> reads from: a <typeparamref name="TBindingContext"/>, or a source from <see cref="Relative"/>, such as <c>Relative.AncestorBindingContext&lt;MyViewModel&gt;()</c>. <see langword="null"/> reads the <see cref="BindableObject.BindingContext"/>.</param>
	/// <param name="targetNullValue">Shown when the converted value is <see langword="null"/></param>
	/// <param name="fallbackValue">Shown when <c>getter</c> can't be read, such as when an object on its path is <see langword="null"/></param>
	/// <returns><paramref name="bindable"/>, to chain more calls</returns>
	/// <exception cref="InvalidOperationException">The <see cref="BindableObject.BindingContext"/> is not <see langword="null"/> and not a <typeparamref name="TBindingContext"/>, when this method is called or when it changes later, and no <c>source</c> is given. The exception reports a mistake in the binding or the BindingContext; catching it does not restore the view. If the view model comes later, set <see cref="BindableObject.BindingContext"/> to <see langword="null"/> on the view that will receive it, before you add that view to its parent. Analyzers MCTM001 and MCTM002 report this at build time when the code proves the BindingContext's type.</exception>
	/// <exception cref="ArgumentException">The <c>source</c> can't supply what its getter takes: <see cref="Relative.Self"/> on a view of another type, a <see cref="Relative"/> source that looks for another type, or a <see cref="Relative"/> source other than <see cref="Relative.Self"/> on an object that isn't an <see cref="Element"/>.</exception>
	public static TBindable Bind<TBindable, TBindingContext, TSource, TParam, TDest>(
		this TBindable bindable,
		BindableProperty targetProperty,
		Func<TBindingContext, TSource> getter,
		(Func<TBindingContext, object?>, string)[] handlers,
		Action<TBindingContext, TSource?>? setter = null,
		BindingMode mode = BindingMode.Default,
		IValueConverter? converter = null,
		TParam? converterParameter = default,
		string? stringFormat = null,
		BindingSource<TBindingContext>? source = null,
		TDest? targetNullValue = default,
		TDest? fallbackValue = default)
		where TBindable : BindableObject
		where TBindingContext : class?
	{
		return SetTypedBinding(bindable,
			targetProperty,
			getter,
			ExpressionPathHelpers.ValidateHandlers(handlers),
			setter,
			mode,
			converter,
			converterParameter,
			stringFormat,
			source,
			targetNullValue,
			fallbackValue);
	}

	/// <summary>Remove a typed binding from a specified property.</summary>
	/// <remarks>
	/// Removes the binding, as <see cref="BindableObject.RemoveBinding(BindableProperty)"/> does; that also stops the write-back to the source.
	/// Unlike <see cref="BindableObject.RemoveBinding(BindableProperty)"/>, it also removes the check that throws when the <see cref="BindableObject.BindingContext"/> has the wrong type. <see cref="BindableObject.RemoveBinding(BindableProperty)"/>, or replacing the binding with <see cref="BindableObject.SetBinding(BindableProperty, BindingBase)"/>, with Markup's <c>Bind</c> overload that takes a <see cref="BindingBase"/>, or with a multi-binding <c>Bind</c>, leaves that check in place.
	/// To replace the binding with one of those, call <c>RemoveTypedBinding(property)</c> first.
	/// <see cref="BindableObject.RemoveBinding(BindableProperty)"/> and <see cref="BindableObject.SetBinding(BindableProperty, BindingBase)"/> also leave in place a binding that waits for a source, or for the control's minimum or maximum, from an ancestor, so it can come back once that arrives.
	/// </remarks>
	public static TBindable RemoveTypedBinding<TBindable>(this TBindable bindable, BindableProperty targetProperty)
		where TBindable : BindableObject
	{
		RemoveBindingContextTypeCheck(bindable, targetProperty);
		ForgetAncestorSource(bindable, targetProperty);
		bindable.RemoveBinding(targetProperty);

		return bindable;
	}

	static TBindable SetTypedBinding<TBindable, TBindingContext, TSource, TParam, TDest>(
		TBindable bindable,
		BindableProperty targetProperty,
		Func<TBindingContext, TSource> getter,
		(Func<TBindingContext, object?>, string)[]? handlers,
		Action<TBindingContext, TSource?>? setter = null,
		BindingMode mode = BindingMode.Default,
		IValueConverter? converter = null,
		TParam? converterParameter = default,
		string? stringFormat = null,
		BindingSource<TBindingContext>? source = null,
		TDest? targetNullValue = default,
		TDest? fallbackValue = default,
		Func<TBindingContext, bool>? hasEveryNestedOwner = null)
		where TBindable : BindableObject
		where TBindingContext : class?
	{
		ArgumentNullException.ThrowIfNull(getter);

		if (handlers is null && setter is not null)
		{
			throw ExpressionPathHelpers.CreateInvalidGetterException();
		}

		var sourceObject = BindingSourceHelpers.GetValidSource<TBindingContext>(source?.Value, bindable, nameof(source));

		var resolvedMode = mode is BindingMode.Default ? targetProperty.DefaultBindingMode : mode;
		var sourceSetter = CanWriteBack(setter, resolvedMode, converter) ? setter : null;

		// Without a way to write back, a TwoWay binding only reads, and a OneWayToSource binding does nothing.
		var bindingMode = (resolvedMode, sourceSetter) switch
		{
			(BindingMode.TwoWay, null) => BindingMode.OneWay,
			(BindingMode.OneWayToSource, null) => (BindingMode?)null,
			_ => resolvedMode
		};

		if (bindingMode is null)
		{
			RemoveBindingContextTypeCheck(bindable, targetProperty);
			ForgetAncestorSource(bindable, targetProperty);
			bindable.RemoveBinding(targetProperty);
			return bindable;
		}

		// A binding on BindingContext itself reads the parent's context, so the bindable's own BindingContext is its result and says nothing about the source type.
		var shouldCheckBindingContextType = sourceObject is null && targetProperty != BindableObject.BindingContextProperty;
		if (shouldCheckBindingContextType)
		{
			ThrowIfBindingContextHasWrongType<TBindingContext>(bindable, targetProperty);
		}

		var writeBackConverter = sourceSetter is null ? null : new WriteBackConverter<TSource>(bindable, targetProperty, converter, stringFormat, targetNullValue, fallbackValue);

		TypedBinding<TBindingContext, TSource>? binding = null;
		binding = new TypedBinding<TBindingContext, TSource>(
			ReadSource,
			sourceSetter is null || writeBackConverter is null ? null : CreateSourceSetter(getter, sourceSetter, writeBackConverter, CreateCanWriteToSourceOrNull(sourceObject, bindable, targetProperty, () => binding, writeBackConverter.IsShownValueCutByALimitStillToCome)),
			handlers?.Select(static handler => Tuple.Create(CreateSafePartGetter(handler.Item1), handler.Item2)).ToArray())
		{
			Mode = bindingMode.Value,
			Converter = writeBackConverter ?? converter,
			ConverterParameter = converterParameter,
			StringFormat = stringFormat,
			Source = sourceObject,
			TargetNullValue = targetNullValue,
			FallbackValue = fallbackValue
		};

		// MAUI stores a TwoWay binding above a OneWay one, so without this a later OneWay Bind on the same property would never apply.
		// BindingContext is the exception: MAUI hands a new BindingContext binding the parent's context only from the binding it replaces.
		if (targetProperty != BindableObject.BindingContextProperty)
		{
			bindable.RemoveBinding(targetProperty);
		}

		RememberAncestorSource(bindable, targetProperty, sourceObject, ReadTargetValue);
		bindable.SetBinding(targetProperty, binding);

		RemoveBindingContextTypeCheck(bindable, targetProperty);
		if (shouldCheckBindingContextType)
		{
			AddBindingContextTypeCheck<TBindingContext>(bindable, targetProperty);
		}

		return bindable;

		(TSource, bool) ReadSource(TBindingContext bindingContext)
		{
			return CanReadSource(bindingContext) ? (getter(bindingContext), true) : (default!, false);
		}

		// MAUI keeps reading the last source after a view leaves the page. A page's list that was replaced meanwhile would not change when the view returns, so nothing would show the item's choice again.
		bool CanReadSource(TBindingContext bindingContext)
		{
			if (sourceObject is RelativeBindingSource { AncestorType: not null } ancestorSource && !ReferenceEquals(FindAncestorSource(bindable, ancestorSource), bindingContext))
			{
				return false;
			}

			return hasEveryNestedOwner is null || hasEveryNestedOwner(bindingContext);
		}

		// MAUI swallows what this binding's getter or converter throws and shows the fallback value. Here it would reach the binding of another property, or the app.
		object? ReadTargetValue(object source)
		{
			try
			{
				var (sourceValue, canRead) = ReadSource((TBindingContext)source);
				if (!canRead)
				{
					return fallbackValue;
				}

				var value = converter is null ? sourceValue : converter.Convert(sourceValue, targetProperty.ReturnType, converterParameter, CultureInfo.CurrentUICulture);

				return (ReferenceEquals(value, BindableProperty.UnsetValue) ? fallbackValue : value) ?? targetNullValue;
			}
			catch (Exception)
			{
				return fallbackValue;
			}
		}
	}

	// MAUI reads each part getter while subscribing, without the null tolerance of its own getter; 9.0.0 treated a missing level as null.
	static Func<TBindingContext, object?> CreateSafePartGetter<TBindingContext>(Func<TBindingContext, object?> getPart)
		=> bindingContext =>
		{
			try
			{
				return getPart(bindingContext);
			}
			catch (Exception ex) when (ex is NullReferenceException or KeyNotFoundException or IndexOutOfRangeException or ArgumentOutOfRangeException)
			{
				return null;
			}
		};

	// MAUI's TypedBinding only logs a wrong-type BindingContext and shows the default value, and it swallows exceptions thrown in its getter.
	// Throwing from the Bind call and from BindingContextChanged, which MAUI raises after it applies the bindings, makes the mistake visible.
	static void ThrowIfBindingContextHasWrongType<TBindingContext>(BindableObject bindable, BindableProperty targetProperty)
	{
		var bindingContext = bindable.BindingContext;
		if (bindingContext is null or TBindingContext
			|| IsWindowsItemsViewPlaceholder(bindingContext)
			|| IsInheritedFromHostOrOwner(bindable, bindingContext))
		{
			return;
		}

		throw new InvalidOperationException(
			$"{bindable.GetType()}.{targetProperty.PropertyName} has a typed binding for a BindingContext of type {typeof(TBindingContext)}, but its BindingContext is of type {bindingContext.GetType()}. Give it a {typeof(TBindingContext)} BindingContext, or pass the binding a source; {GetRelativeSourceAdvice<TBindingContext>(bindable)}. When you add or swap in a view with another view model, set that view's own BindingContext, not its parent's, before you add it; if its view model comes later, set it to null until then. If you removed or replaced this binding, remove it with {nameof(RemoveTypedBinding)} first.");
	}

	// AncestorBindingContext<APage> would look for a BindingContext that is a page, find none, and show nothing without an error.
	static string GetRelativeSourceAdvice<TBindingContext>(BindableObject bindable)
	{
		if (bindable is TBindingContext)
		{
			return $"to read the {bindable.GetType()} itself, that is {nameof(Relative)}.{nameof(Relative.Self)}";
		}

		if (bindable is not Element)
		{
			return $"a {bindable.GetType()} has no parents for a relative source to search, so pass the object itself, such as the view model";
		}

		var bindingContextType = typeof(TBindingContext);
		var method = typeof(Element).IsAssignableFrom(bindingContextType) ? nameof(Relative.Ancestor) : nameof(Relative.AncestorBindingContext);

		return $"in an item template, that is usually {nameof(Relative)}.{method}<{GetCSharpName(bindingContextType)}>()";
	}

	static string GetCSharpName(Type type)
	{
		var arityIndex = type.Name.IndexOf('`', StringComparison.Ordinal);

		return arityIndex < 0
			? type.Name
			: $"{type.Name[..arityIndex]}<{string.Join(", ", type.GetGenericArguments().Select(GetCSharpName))}>";
	}

	// Windows' CollectionView gives a HeaderTemplate or FooterTemplate view an empty string, or with the older handler the DataTemplate itself, until Header or Footer is set.
	static bool IsWindowsItemsViewPlaceholder(object bindingContext) => bindingContext is "" or DataTemplate;

	// MAUI passes a host's BindingContext (Shell, NavigationPage, TabbedPage, FlyoutPage, Window) to a Page that has none of its own yet,
	// and on Windows a ListView's BindingContext to each new cell before its item, so neither is the view model the bindings were written for.
	static bool IsInheritedFromHostOrOwner(BindableObject bindable, object bindingContext)
	{
		var current = bindable;
		while (!current.IsSet(BindableObject.BindingContextProperty))
		{
			// MAUI passes an owner's BindingContext to objects that never get it as their Parent: a Page's SearchHandler and BackButtonBehavior, a Grid's row and column definitions, a view's Background brush.
			if (current is not Element { Parent: Element parent })
			{
				return true;
			}

			if (!ReferenceEquals(parent.BindingContext, bindingContext))
			{
				return false;
			}

#pragma warning disable CS0618 // Type or member is obsolete
			if (current is Page || (current is Cell && parent is ListView))
#pragma warning restore CS0618 // Type or member is obsolete
			{
				return true;
			}

			current = parent;
		}

		return false;
	}

	static void AddBindingContextTypeCheck<TBindingContext>(BindableObject bindable, BindableProperty targetProperty)
	{
		EventHandler checkBindingContextType = (sender, _) =>
		{
			if (sender is BindableObject changedBindable)
			{
				ThrowIfBindingContextHasWrongType<TBindingContext>(changedBindable, targetProperty);
			}
		};

		bindable.BindingContextChanged += checkBindingContextType;
		bindingContextTypeChecks.GetOrCreateValue(bindable).Add(targetProperty, checkBindingContextType);
	}

	static void RemoveBindingContextTypeCheck(BindableObject bindable, BindableProperty targetProperty)
	{
		if (bindingContextTypeChecks.TryGetValue(bindable, out var checks)
			&& checks.Remove(targetProperty, out var checkBindingContextType))
		{
			bindable.BindingContextChanged -= checkBindingContextType;
		}
	}

	// Only at run time is the default mode of another library's or the app's own property known. For .NET MAUI's properties the build warns (MCTM010).
	static void TraceWhenEditsAreLost<TBindingContext, TSource>(
		BindableObject bindable,
		BindableProperty targetProperty,
		Expression<Func<TBindingContext, TSource>> getter,
		(Func<TBindingContext, object?>, string)[]? handlers,
		Action<TBindingContext, TSource?>? setter,
		BindingMode mode)
	{
		// Without handlers the getter reads nothing of the binding context that an edit could be written to.
		if (setter is not null
			|| handlers is null
			|| mode is not BindingMode.Default
			|| targetProperty.DefaultBindingMode is not (BindingMode.TwoWay or BindingMode.OneWayToSource)
			|| IsDeclaredByMaui(targetProperty))
		{
			return;
		}

		var sourceMember = ExpressionPathHelpers.GetGetterMember(getter).Member;
		if (tracedBindings.TryAdd((targetProperty, sourceMember.DeclaringType, sourceMember.Name), true))
		{
			var advice = ExpressionPathHelpers.CanBeSet(sourceMember)
				? "Use BindTwoWay, pass a setter, or only read with mode: BindingMode.OneWay."
				: $"'{sourceMember.Name}' can't be set, so only read with mode: BindingMode.OneWay.";

			Trace.TraceWarning($"{bindable.GetType()}.{targetProperty.PropertyName} writes back to its source by default, but its Bind has no setter, so a change in the control never reaches '{sourceMember.Name}'. {advice}");
		}
	}

	static bool IsDeclaredByMaui(BindableProperty property)
	{
		var assemblyName = property.DeclaringType.Assembly.GetName().Name;
		return assemblyName is "Microsoft.Maui" || assemblyName?.StartsWith("Microsoft.Maui.", StringComparison.Ordinal) is true;
	}

	static bool CanWriteBack<TBindingContext, TSource>(Action<TBindingContext, TSource?>? setter, BindingMode resolvedMode, IValueConverter? converter)
		=> setter is not null
			&& resolvedMode is BindingMode.TwoWay or BindingMode.OneWayToSource
			&& converter is not ITypedBindingFuncConverter { CanConvertBack: false };

	// MAUI calls the setter for every change of the target; skipping values the source already holds,
	// and sources whose getter can't be read, keeps the write-back behavior of earlier releases.
	// A Picker or Slider can reset its value while its BindingContext changes; that value must not reach the view model it is leaving.
	static Action<TBindingContext, TSource> CreateSourceSetter<TBindingContext, TSource>(
		Func<TBindingContext, TSource> getter,
		Action<TBindingContext, TSource?> setter,
		WriteBackConverter<TSource> writeBackConverter,
		Func<object?, bool>? canWriteToSource)
		=> (sourceObject, sourceValue) =>
		{
			// canWriteToSource comes before the skip request, because it also has to show the source again after a Picker's null that a converter can't convert back.
			if (writeBackConverter.IsShownValue
				|| (canWriteToSource is not null && !canWriteToSource(sourceObject))
				|| writeBackConverter.ConsumeSkipRequest()
				|| !TryGetCurrentSourceValue(sourceObject, getter, out var currentSourceValue)
				|| Equals(currentSourceValue, sourceValue))
			{
				return;
			}

			writeBackConverter.WarnWhenOutsideControlLimits();
			writeBackConverter.RememberWrittenValue();
			setter(sourceObject, sourceValue);
		};

	// Only a binding on BindingContext itself needs no check: its source is the parent's context, which the control never holds.
	static Func<object?, bool>? CreateCanWriteToSourceOrNull(object? source, BindableObject bindable, BindableProperty targetProperty, Func<BindingBase?> getBinding, Func<bool> isShownValueCut) => source switch
	{
		null when targetProperty != BindableObject.BindingContextProperty => sourceObject => ReferenceEquals(bindable.BindingContext, sourceObject) && !TrySkipWrite(bindable, targetProperty, getBinding, isShownValueCut),
		RelativeBindingSource { Mode: RelativeBindingSourceMode.FindAncestor or RelativeBindingSourceMode.FindAncestorBindingContext } relativeSource => sourceObject => ReferenceEquals(FindAncestorSource(bindable, relativeSource), sourceObject) && !TrySkipWrite(bindable, targetProperty, getBinding, isShownValueCut),
		null => null,
		_ => _ => !TrySkipWrite(bindable, targetProperty, getBinding, isShownValueCut)
	};

	// A replaced binding's ancestor source must not keep values set from code outside a window from being written.
	internal static void ForgetAncestorSource(BindableObject bindable, BindableProperty targetProperty)
	{
		CancelShowingSourceAgain(bindable, targetProperty);

		if (ancestorSources.TryGetValue(bindable, out var sources))
		{
			sources.Remove(targetProperty);
		}
	}

	static void RememberAncestorSource(BindableObject bindable, BindableProperty targetProperty, object? source, Func<object, object?> readTargetValue)
	{
		ForgetAncestorSource(bindable, targetProperty);

		if (source is RelativeBindingSource { AncestorType: not null } ancestorSource)
		{
			ancestorSources.GetOrCreateValue(bindable)[targetProperty] = (ancestorSource, readTargetValue);
		}
	}

	// A control has its item before its page is in a window and after it left. A Maximum or ItemsSource from an ancestor is at its default then, so a Slider or Picker resets the item's value.
	// Nobody can edit a control outside a window, so that reset is no edit (dotnet/maui#42334, dotnet/maui#25842). In a window, an edit always counts, even while a source finds nothing.
	static bool IsWaitingForAnAncestorSource(BindableObject bindable)
		=> ancestorSources.TryGetValue(bindable, out var sources)
			&& !IsInAWindow(bindable)
			&& sources.Values.Any(ancestor => FindAncestorSource(bindable, ancestor.Source) is null);

	static bool TrySkipWrite(BindableObject bindable, BindableProperty targetProperty, Func<BindingBase?> getBinding, Func<bool> isShownValueCut)
	{
		if (IsWaitingForAnAncestorSource(bindable) || isShownValueCut())
		{
			ShowSourceAgainOnceAncestorValuesArrive(bindable, targetProperty, getBinding, isShownValueCut);
			return true;
		}

		return false;
	}

	// Android gives a recycled row its old item back without a BindingContext change, so nothing else shows the item's value again after the page's list or limit returns.
	static void ShowSourceAgainOnceAncestorValuesArrive(BindableObject bindable, BindableProperty targetProperty, Func<BindingBase?> getBinding, Func<bool> isShownValueCut)
	{
		var handlers = showSourceAgainHandlers.GetOrCreateValue(bindable);
		if (handlers.ContainsKey(targetProperty))
		{
			return;
		}

		handlers.Add(targetProperty, OnBindablePropertyChanged);
		bindable.PropertyChanged += OnBindablePropertyChanged;

		// Showing the source again changes the target property itself. A converter that makes a new object for each read would keep that going without end.
		void OnBindablePropertyChanged(object? sender, PropertyChangedEventArgs e)
		{
			// An ancestor value that equals the control's own, such as a null Placeholder, raises nothing when it arrives.
			var isShownInAWindow = e.PropertyName == nameof(VisualElement.Window) && !IsWaitingForAnAncestorSource(bindable);
			if (!isShownInAWindow
				&& (!ancestorSources.TryGetValue(bindable, out var sources)
					|| !sources.Keys.Any(property => property != targetProperty && property.PropertyName == e.PropertyName)))
			{
				return;
			}

			// Another source may never be found or equal the control's default, so this value can be the last one to arrive.
			// The window alone doesn't end the wait, because a page can get its view model, or a limit in it, after it is shown.
			if (!isShownInAWindow && !IsWaitingForAnAncestorSource(bindable) && !isShownValueCut())
			{
				CancelShowingSourceAgain(bindable, targetProperty);
			}

			ShowSourceAgain(bindable, targetProperty, getBinding);
		}
	}

	static void ShowSourceAgain(BindableObject bindable, BindableProperty targetProperty, Func<BindingBase?> getBinding)
	{
		if (getBinding() is BindingBase binding)
		{
			bindable.RemoveBinding(targetProperty);
			bindable.SetBinding(targetProperty, binding);
		}
	}

	static bool IsChoiceFromAListOfAnAncestor(BindableObject bindable, BindableProperty targetProperty)
		=> targetProperty == Picker.SelectedItemProperty
			&& ancestorSources.TryGetValue(bindable, out var sources)
			&& sources.ContainsKey(Picker.ItemsSourceProperty);

	// A binding that was removed or replaced in the meantime must not come back.
	static void CancelShowingSourceAgain(BindableObject bindable, BindableProperty targetProperty)
	{
		if (showSourceAgainHandlers.TryGetValue(bindable, out var handlers)
			&& handlers.Remove(targetProperty, out var handler))
		{
			bindable.PropertyChanged -= handler;
		}
	}

	static bool IsInAWindow(BindableObject bindable)
	{
		for (var element = bindable as Element; element is not null; element = element.RealParent)
		{
			if (element is Window)
			{
				return true;
			}
		}

		return false;
	}

	// Finds what MAUI's binding finds: the match at AncestorLevel, where the same BindingContext on several ancestors counts once.
	static object? FindAncestorSource(BindableObject bindable, RelativeBindingSource relativeSource)
	{
		object? lastMatch = null;
		var level = 0;

		for (var ancestor = (bindable as Element)?.RealParent; ancestor is not null; ancestor = ancestor.RealParent)
		{
			var candidate = relativeSource.Mode is RelativeBindingSourceMode.FindAncestor ? ancestor : ancestor.BindingContext;
			if (relativeSource.AncestorType?.IsInstanceOfType(candidate) is not true || ReferenceEquals(candidate, lastMatch))
			{
				continue;
			}

			lastMatch = candidate;
			if (++level >= relativeSource.AncestorLevel)
			{
				return candidate;
			}
		}

		return null;
	}

	static IValueConverter? CreateTypedBindingFuncConverter<TSource, TDest, TParam>(
		Func<TSource?, TParam?, TDest>? convert,
		Func<TDest?, TParam?, TSource>? convertBack)
		=> convert is null && convertBack is null
			? null
			: new TypedBindingFuncConverter<TSource, TDest, TParam>(convert, convertBack);

	static bool TryGetCurrentSourceValue<TBindingContext, TSource>(
		TBindingContext sourceObject,
		Func<TBindingContext, TSource> getter,
		out TSource sourceValue)
	{
		try
		{
			sourceValue = getter(sourceObject);
			return true;
		}
		catch (Exception ex) when (ex is NullReferenceException or KeyNotFoundException or IndexOutOfRangeException or ArgumentOutOfRangeException)
		{
			sourceValue = default!;
			return false;
		}
	}

	interface ITypedBindingFuncConverter
	{
		bool CanConvertBack { get; }
	}

	static bool IsNumber(Type type) => !type.IsEnum && Type.GetTypeCode(type) is >= TypeCode.SByte and <= TypeCode.Decimal;

	// As of MAUI 11.0.20, these are the only two-way properties that a control clamps to its own minimum and maximum properties.
	// Numbers are compared as float: a float view model property stores a maximum of 0.8 as 0.800000012, which is not outside the limits.
	static bool IsOutsideControlLimits(BindableObject bindable, BindableProperty targetProperty, object? value) => (bindable, value) switch
	{
		(IRange range, sbyte or byte or short or ushort or int or uint or long or ulong or float or double or decimal) when targetProperty == Slider.ValueProperty || targetProperty == Stepper.ValueProperty
			=> Convert.ToSingle(value, CultureInfo.InvariantCulture) < (float)range.Minimum || Convert.ToSingle(value, CultureInfo.InvariantCulture) > (float)range.Maximum,
		(DatePicker datePicker, DateTime date) when targetProperty == DatePicker.DateProperty
			=> date.Date < datePicker.MinimumDate || date.Date > datePicker.MaximumDate,
		_ => false
	};

	// A control gets its page's values one after the other, and its item's value can come before them, so a value can be shown while a limit is still the control's default, such as a Slider's Maximum of 1.
	static IEnumerable<BindableProperty> GetLimitsStillToCome(BindableObject bindable)
		=> ancestorSources.TryGetValue(bindable, out var sources)
			? sources
				.Where(source => source.Key.PropertyName is nameof(IRange.Minimum) or nameof(IRange.Maximum) or nameof(DatePicker.MinimumDate) or nameof(DatePicker.MaximumDate)
					&& Equals(bindable.GetValue(source.Key), source.Key.DefaultValue)
					&& FindAncestorSource(bindable, source.Value.Source) is object ancestor
					&& !IsDefaultValue(source.Key, source.Value.ReadTargetValue(ancestor)))
				.Select(static source => source.Key)
			: [];

	// A page's limit that equals the control's default changes nothing on the control when it arrives, so no wait for it would ever end.
	static bool IsDefaultValue(BindableProperty property, object? value)
		=> (property.DefaultValue, value) switch
		{
			// .NET MAUI converts a text limit with the current culture
			(double number, string text) => double.TryParse(text, CultureInfo.CurrentCulture, out var limit) && limit.Equals(number),
			(double number, not null) when IsNumber(value.GetType()) => Convert.ToDouble(value, CultureInfo.InvariantCulture).Equals(number),
			_ => Equals(value, property.DefaultValue)
		};

	static bool IsLimitStillToCome(BindableObject bindable) => GetLimitsStillToCome(bindable).Any();

	sealed class TypedBindingFuncConverter<TSource, TDest, TParam>(
		Func<TSource?, TParam?, TDest>? convert,
		Func<TDest?, TParam?, TSource>? convertBack,
		bool takesAnyNumber = false) : IValueConverter, ITypedBindingFuncConverter
	{
		public bool CanConvertBack => convertBack is not null;

		public object? Convert(object? value, Type? targetType, object? parameter, CultureInfo? culture)
		{
			if (convert is null || ReferenceEquals(value, BindableProperty.UnsetValue))
			{
				return value;
			}

			var typedParameter = parameter is TParam typed ? typed : default;

			if (value is null)
			{
				return convert(default, typedParameter);
			}

			return value is TSource typedValue
				? convert(typedValue, typedParameter)
				: BindableProperty.UnsetValue;
		}

		// UnsetValue tells WriteBackConverter to skip the write-back.
		public object? ConvertBack(object? value, Type? targetType, object? parameter, CultureInfo? culture)
		{
			if (convertBack is null || ReferenceEquals(value, BindableProperty.UnsetValue))
			{
				return BindableProperty.UnsetValue;
			}

			var typedParameter = parameter is TParam typed ? typed : default;

			if (value is null)
			{
				return convertBack(default, typedParameter);
			}

			if (value is TDest typedValue)
			{
				return convertBack(typedValue, typedParameter);
			}

			// Without converters, MAUI converts the double of a Slider or Stepper to the source's number type too.
			var destinationType = Nullable.GetUnderlyingType(typeof(TDest)) ?? typeof(TDest);
			return takesAnyNumber && IsNumber(value.GetType()) && IsNumber(destinationType)
				? convertBack((TDest)System.Convert.ChangeType(value, destinationType, CultureInfo.InvariantCulture), typedParameter)
				: BindableProperty.UnsetValue;
		}

		public override string? ToString() => new FuncConverter<TSource, TDest, TParam>(convert, convertBack).ToString();
	}

	// MAUI writes back every target change, including the value it just displayed; 9.0.0 never did, so a StringFormat or
	// TargetNullValue would change the source. This converter recognizes that value and failed ConvertBack calls and skips the write.
	sealed class WriteBackConverter<TSource>(BindableObject bindable, BindableProperty targetProperty, IValueConverter? converter, string? stringFormat, object? targetNullValue, object? fallbackValue) : IValueConverter
	{
		object? lastTargetValue;
		bool hasLastTargetValue;
		bool shouldSkipNextSourceWrite;
		object? valueToWarnAbout;
		bool isWrittenValue;

		// When the decimal separators differ, the Entry keeps the typed text: the UI format can use a separator or minus sign that the region culture can't parse and Android's numeric key listener deletes.
		string? lastTypedDecimalText;

		public bool IsShownValue { get; private set; }

		static bool IsShownInUICulture => typeof(TSource) == typeof(decimal) || typeof(TSource) == typeof(decimal?)
			|| typeof(TSource) == typeof(DateTime) || typeof(TSource) == typeof(DateTime?);

		// Earlier releases showed FallbackValue for UnsetValue, and formatted TargetNullValue, on bindings that write back; MAUI does neither.
		public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
		{
			var convertedValue = converter is null ? value : converter.Convert(value, targetType, parameter, culture);
			if (ReferenceEquals(convertedValue, BindableProperty.UnsetValue))
			{
				convertedValue = fallbackValue;
			}

			convertedValue ??= targetNullValue;

			if (lastTypedDecimalText is string typedText && value is decimal sourceValue && DoesTypedTextStillReadAs(typedText, sourceValue))
			{
				convertedValue = typedText;
			}
			else
			{
				lastTypedDecimalText = null;
			}

			if (!Equals(valueToWarnAbout, convertedValue))
			{
				valueToWarnAbout = convertedValue;
				isWrittenValue = false;
			}

			if (!IsWaitingForAnAncestorSource(bindable) && !IsLimitStillToCome(bindable))
			{
				WarnWhenOutsideControlLimits();
			}

			lastTargetValue = ApplyStringFormat(convertedValue);
			hasLastTargetValue = true;

			return convertedValue;
		}

		// An item that doesn't raise PropertyChanged never shows the edit again, so the next check would still look at the value before it.
		public void RememberWrittenValue()
		{
			valueToWarnAbout = bindable.GetValue(targetProperty);
			isWrittenValue = true;
		}

		// A limit from the page can arrive after the value, so the control replaces the value only then. A DatePicker's new date can then look inside the limits.
		public void WarnWhenOutsideControlLimits()
		{
			if (IsOutsideControlLimits(bindable, targetProperty, valueToWarnAbout) || (bindable is DatePicker && !isWrittenValue && valueToWarnAbout is DateTime && IsLimitStillToCome(bindable)))
			{
				valueToWarnAbout = null;
				Trace.TraceWarning($"{bindable.GetType()}.{targetProperty.PropertyName} has a two-way binding to a value outside the control's minimum and maximum. .NET MAUI shows the nearest value the control allows and can write it to the view model. Bind the control's limits first, then set the ones that are not bound, then bind the value. Keep the view model's value between them.");
			}
		}

		// On a form page, MAUI gives a control its item before it updates the control's limits from the same page, so the control cuts the item's value to a default limit.
		// That is no edit.
		public bool IsShownValueCutByALimitStillToCome()
			=> IsOutsideControlLimits(bindable, targetProperty, valueToWarnAbout)
				&& GetLimitsStillToCome(bindable).Any(limit => Equals(bindable.GetValue(limit), bindable.GetValue(targetProperty)));

		// MAUI converts the returned value to the source type before calling the setter, so a skipped write returns a value that always converts.
		public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
		{
			IsShownValue = IsLastTargetValue(value);
			shouldSkipNextSourceWrite = false;
			ClearLastTargetValue();
			lastTypedDecimalText = null;
			if (IsShownValue)
			{
				return default(TSource);
			}

			// MAUI never calls the setter for a null that TSource can't take, such as an enum, so nothing would show the choice again after the Picker cleared it.
			if (converter is null && value is null && default(TSource) is not null && IsChoiceFromAListOfAnAncestor(bindable, targetProperty))
			{
				shouldSkipNextSourceWrite = true;
				return default(TSource);
			}

			if (converter is null)
			{
				return stringFormat is null && value is string text && IsShownInUICulture
					? ParseTextShownInUICulture(text)
					: value;
			}

			try
			{
				var sourceValue = converter.ConvertBack(value, targetType, parameter, culture);

				// A null for a non-nullable value type can't be written either; skipping here avoids MAUI's conversion-failure diagnostics.
				shouldSkipNextSourceWrite = ReferenceEquals(sourceValue, BindableProperty.UnsetValue) || (sourceValue is null && default(TSource) is not null);

				return shouldSkipNextSourceWrite ? default(TSource) : sourceValue;
			}
			catch (Exception ex) when (ex is InvalidCastException or FormatException or OverflowException or NotSupportedException)
			{
				shouldSkipNextSourceWrite = true;
				return default(TSource);
			}
		}

		public bool ConsumeSkipRequest()
		{
			var shouldSkip = shouldSkipNextSourceWrite;
			shouldSkipNextSourceWrite = false;

			return shouldSkip;
		}

		public override string? ToString() => converter?.ToString();

		// A numeric keyboard types CurrentCulture's separator, so when the UI culture's differs, either one is the decimal point and neither is a group separator.
		// Both cultures parse the text because each can accept a minus sign that the other rejects.
		static bool TryParseTypedDecimal(string text, NumberFormatInfo shownFormat, NumberFormatInfo typedFormat, out decimal parsedValue)
		{
			parsedValue = default;

			if (!DoDecimalSeparatorsDiffer(shownFormat, typedFormat))
			{
				return !text.EndsWith(shownFormat.NumberDecimalSeparator, StringComparison.Ordinal)
					&& decimal.TryParse(text, NumberStyles.Number, shownFormat, out parsedValue);
			}

			const NumberStyles numberWithoutGroupSeparators = NumberStyles.Number & ~NumberStyles.AllowThousands;

			return !text.EndsWith(shownFormat.NumberDecimalSeparator, StringComparison.Ordinal)
				&& !text.EndsWith(typedFormat.NumberDecimalSeparator, StringComparison.Ordinal)
				&& (decimal.TryParse(text.Replace(typedFormat.NumberDecimalSeparator, shownFormat.NumberDecimalSeparator, StringComparison.Ordinal), numberWithoutGroupSeparators, shownFormat, out parsedValue)
					|| decimal.TryParse(text.Replace(shownFormat.NumberDecimalSeparator, typedFormat.NumberDecimalSeparator, StringComparison.Ordinal), numberWithoutGroupSeparators, typedFormat, out parsedValue));
		}

		// The app can change its cultures after the text was typed. Once the separators match, "0.0" can still read as 0, but the next key would make it 005.
		static bool DoesTypedTextStillReadAs(string typedText, decimal sourceValue)
		{
			var shownFormat = CultureInfo.CurrentUICulture.NumberFormat;
			var typedFormat = CultureInfo.CurrentCulture.NumberFormat;

			return DoDecimalSeparatorsDiffer(shownFormat, typedFormat)
				&& TryParseTypedDecimal(typedText, shownFormat, typedFormat, out var typedValue)
				&& typedValue == sourceValue;
		}

		static bool DoDecimalSeparatorsDiffer(NumberFormatInfo shownFormat, NumberFormatInfo typedFormat)
			=> !string.Equals(shownFormat.NumberDecimalSeparator, typedFormat.NumberDecimalSeparator, StringComparison.Ordinal);

		// The control holds the number as its own type, such as the double 19.989999999999998436805981328 (.NET 11) for a decimal 19.99,
		// which only showing the value must not write back.
		static bool IsShownNumber(object? shownValue, object? targetValue)
		{
			if (shownValue is null || targetValue is null || !IsNumber(shownValue.GetType()) || !IsNumber(targetValue.GetType()))
			{
				return false;
			}

			try
			{
				return System.Convert.ChangeType(shownValue, targetValue.GetType(), CultureInfo.InvariantCulture).Equals(targetValue);
			}
			catch (OverflowException)
			{
				return false;
			}
		}

		// Mirrors how BindableProperty converts a value for a string property: simple types through Convert.ChangeType
		// (current culture), anything else IFormattable with the UI culture.
		static string? ConvertToTargetText(object value) => value switch
		{
			sbyte or byte or short or ushort or int or uint or long or ulong or char or float or double or bool => System.Convert.ToString(value, CultureInfo.CurrentCulture),
			IFormattable formattable => formattable.ToString(null, CultureInfo.CurrentUICulture),
			_ => value.ToString()
		};

		// MAUI shows decimal and DateTime with CurrentUICulture but parses the typed text with CurrentCulture, which stores 2.75 as 275 when the two differ.
		// They are the only types MAUI both shows in the UI culture and can parse back, so every other type keeps MAUI's parse.
		object? ParseTextShownInUICulture(string text)
		{
			var uiCulture = CultureInfo.CurrentUICulture;

			if (text.Length is 0 && default(TSource) is null)
			{
				return null;
			}

			if (typeof(TSource) == typeof(DateTime) || typeof(TSource) == typeof(DateTime?))
			{
				if (DateTime.TryParse(text, uiCulture, DateTimeStyles.None, out var parsedDate))
				{
					return parsedDate;
				}

				shouldSkipNextSourceWrite = true;
				return default(TSource);
			}

			var shownFormat = uiCulture.NumberFormat;
			var typedFormat = CultureInfo.CurrentCulture.NumberFormat;

			if (!TryParseTypedDecimal(text, shownFormat, typedFormat, out var parsedValue)
				|| (parsedValue is 0 && decimal.IsNegative(parsedValue)))
			{
				shouldSkipNextSourceWrite = true;
				return default(TSource);
			}

			if (DoDecimalSeparatorsDiffer(shownFormat, typedFormat))
			{
				lastTypedDecimalText = text;
			}

			return parsedValue;
		}

		// Mirrors BindingBase.GetSourceValue, which applies StringFormat after this converter.
		object? ApplyStringFormat(object? convertedValue)
		{
			if (stringFormat is null)
			{
				return convertedValue;
			}

			try
			{
				return string.Format(CultureInfo.CurrentCulture, stringFormat, convertedValue);
			}
			catch (FormatException)
			{
				return convertedValue;
			}
		}

		void ClearLastTargetValue()
		{
			lastTargetValue = null;
			hasLastTargetValue = false;
		}

		bool IsLastTargetValue(object? targetValue)
		{
			if (!hasLastTargetValue)
			{
				return false;
			}

			var expectedTargetValue = lastTargetValue;

			return Equals(expectedTargetValue, targetValue)
				|| IsShownNumber(expectedTargetValue, targetValue)
				|| (targetValue is string targetText
					&& expectedTargetValue is not null and not string
					&& string.Equals(targetText, ConvertToTargetText(expectedTargetValue), StringComparison.Ordinal));
		}
	}
}