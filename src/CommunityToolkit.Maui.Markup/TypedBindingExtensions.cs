using System.Linq.Expressions;
using System.Runtime.CompilerServices;
using System.Windows.Input;
namespace CommunityToolkit.Maui.Markup;

/// <summary>
/// TypedBinding Extension Methods for Bindable Objects
/// </summary>
public static partial class TypedBindingExtensions
{
	/// <summary>Bind to the <typeparamref name="TBindable"/>'s default Command properties </summary>
	/// <remarks>The property depends on the type of <typeparamref name="TBindable"/> and its base types: <see cref="Entry.ReturnCommand"/>, <see cref="Editor.ReturnCommand"/>, <see cref="SearchBar.SearchCommand"/>, <see cref="SelectableItemsView.SelectionChangedCommand"/> (such as <see cref="CollectionView"/>), or <c>Command</c> on the other types, such as <see cref="Button"/>. An <see cref="Editor"/> runs its command when it loses focus, not when the user presses the return key. <see cref="DefaultBindableProperties.RegisterForCommand{TBindable}(BindableProperty, BindableProperty)"/> registers or replaces the command and command parameter properties of a type.</remarks>
	/// <param name="bindable">The view to bind.</param>
	/// <param name="getter">Reads the command from the source, such as <c>static (MyViewModel vm) =&gt; vm.SaveCommand</c>.</param>
	/// <param name="setter">Writes a changed value back to the source. Without one, the binding only reads.</param>
	/// <param name="mode">Which way the value flows. <see cref="BindingMode.Default"/> uses the default of the bound property.</param>
	/// <param name="source">What <c>getter</c> reads from: a <typeparamref name="TCommandBindingContext"/>, or a source from <see cref="Relative"/>, such as <c>Relative.AncestorBindingContext&lt;MyViewModel&gt;()</c>. <see langword="null"/> reads the <see cref="BindableObject.BindingContext"/>.</param>
	/// <exception cref="InvalidOperationException">The <see cref="BindableObject.BindingContext"/> is not <see langword="null"/> and not a <typeparamref name="TCommandBindingContext"/>, when this method is called or when it changes later, and no <c>source</c> is given. The exception reports a mistake in the binding or the BindingContext; catching it does not restore the view. If the view model comes later, set <see cref="BindableObject.BindingContext"/> to <see langword="null"/> on the view that will receive it, before you add that view to its parent. Analyzers MCTM001 and MCTM002 report this at build time when the code proves the BindingContext's type.</exception>
	/// <exception cref="InvalidOperationException">A <c>setter</c> is given for a <c>getter</c> that returns the <see cref="BindableObject.BindingContext"/> (or the <c>source</c>) itself.</exception>
	/// <exception cref="ArgumentException">The <c>source</c> can't supply what its getter takes: <see cref="Relative.Self"/> on a view of another type, a <see cref="Relative"/> source that looks for another type, or a <see cref="Relative"/> source other than <see cref="Relative.Self"/> on an object that isn't an <see cref="Element"/>.</exception>
	public static TBindable BindCommand<TBindable, TCommandBindingContext>(
		this TBindable bindable,
		Expression<Func<TCommandBindingContext, ICommand>> getter,
		Action<TCommandBindingContext, ICommand?>? setter = null,
		BindingMode mode = BindingMode.Default,
		BindingSource<TCommandBindingContext>? source = null)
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
	/// <remarks>
	/// <para>The properties depend on the type of <typeparamref name="TBindable"/> and its base types: <see cref="Entry.ReturnCommand"/>, <see cref="Editor.ReturnCommand"/>, <see cref="SearchBar.SearchCommand"/>, <see cref="SelectableItemsView.SelectionChangedCommand"/> (such as <see cref="CollectionView"/>), or <c>Command</c> on the other types, such as <see cref="Button"/>, each with its parameter property. An <see cref="Editor"/> runs its command when it loses focus, not when the user presses the return key. <see cref="DefaultBindableProperties.RegisterForCommand{TBindable}(BindableProperty, BindableProperty)"/> registers or replaces the command and command parameter properties of a type.</para>
	/// <para>To pass the <see cref="BindableObject.BindingContext"/> (or the <c>parameterSource</c>) itself as the command parameter, such as the item a <see cref="DataTemplate"/> shows, return it from the <c>parameterGetter</c>, for example <c>static (Story story) => story</c>. That binding only reads, and a <c>parameterSetter</c> throws an <see cref="InvalidOperationException"/>.</para>
	/// </remarks>
	/// <param name="bindable">The view to bind.</param>
	/// <param name="getter">Reads the command from the source, such as <c>static (MyViewModel vm) =&gt; vm.SaveCommand</c>.</param>
	/// <param name="setter">Writes a changed value back to the source. Without one, the binding only reads.</param>
	/// <param name="source">What <c>getter</c> reads from: a <typeparamref name="TCommandBindingContext"/>, or a source from <see cref="Relative"/>, such as <c>Relative.AncestorBindingContext&lt;MyViewModel&gt;()</c>. <see langword="null"/> reads the <see cref="BindableObject.BindingContext"/>.</param>
	/// <param name="commandBindingMode">Which way the command flows. <see cref="BindingMode.Default"/> uses the default of the command property.</param>
	/// <param name="parameterGetter">Reads the command parameter, such as <c>static (Story story) =&gt; story</c>. <see langword="null"/> binds no command parameter.</param>
	/// <param name="parameterSetter">Writes a changed command parameter back to its source.</param>
	/// <param name="parameterBindingMode">Which way the command parameter flows.</param>
	/// <param name="parameterSource">What <c>parameterGetter</c> reads from: a <typeparamref name="TParameterBindingContext"/>, or a source from <see cref="Relative"/>, such as <c>Relative.AncestorBindingContext&lt;MyViewModel&gt;()</c>. <see langword="null"/> reads the <see cref="BindableObject.BindingContext"/>.</param>
	/// <exception cref="InvalidOperationException">The <see cref="BindableObject.BindingContext"/> is not <see langword="null"/> and not a <typeparamref name="TCommandBindingContext"/> (or a <typeparamref name="TParameterBindingContext"/> for the parameter binding), when this method is called or when it changes later, and no <c>source</c> (or <c>parameterSource</c>) is given. The exception reports a mistake in the binding or the BindingContext; catching it does not restore the view. If the view model comes later, set <see cref="BindableObject.BindingContext"/> to <see langword="null"/> on the view that will receive it, before you add that view to its parent. Analyzers MCTM001 and MCTM002 report this at build time when the code proves the BindingContext's type.</exception>
	/// <exception cref="InvalidOperationException">A <c>parameterSetter</c> is given for a <c>parameterGetter</c> that returns the <see cref="BindableObject.BindingContext"/> (or the <c>parameterSource</c>) itself.</exception>
	/// <exception cref="ArgumentException">The <c>source</c> or <c>parameterSource</c> can't supply what its getter takes: <see cref="Relative.Self"/> on a view of another type, a <see cref="Relative"/> source that looks for another type, or a <see cref="Relative"/> source other than <see cref="Relative.Self"/> on an object that isn't an <see cref="Element"/>.</exception>
	public static TBindable BindCommand<TBindable, TCommandBindingContext, TParameterBindingContext, TParameterSource>(
		this TBindable bindable,
		Expression<Func<TCommandBindingContext, ICommand>> getter,
		Action<TCommandBindingContext, ICommand?>? setter = null,
		BindingSource<TCommandBindingContext>? source = null,
		BindingMode commandBindingMode = BindingMode.Default,
		Expression<Func<TParameterBindingContext, TParameterSource>>? parameterGetter = null,
		Action<TParameterBindingContext, TParameterSource?>? parameterSetter = null,
		BindingMode parameterBindingMode = BindingMode.Default,
		BindingSource<TParameterBindingContext>? parameterSource = null)
		where TBindable : BindableObject
		where TCommandBindingContext : class?
		where TParameterBindingContext : class?
	{
		var (commandProperty, parameterProperty) = DefaultBindableProperties.GetCommandAndCommandParameterProperty<TBindable>();
		_ = BindingSourceHelpers.GetValidSource<TParameterBindingContext>(parameterSource?.Value, bindable, nameof(parameterSource));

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

	/// <summary>Bind the default property of <typeparamref name="TBindable"/></summary>
	/// <remarks>
	/// <para>The property depends on the type of <typeparamref name="TBindable"/> and its base types: <see cref="ActivityIndicator.IsRunning"/>, <see cref="Button.Command"/> (also <see cref="ImageButton"/> and <see cref="RefreshView"/>), <see cref="CheckBox.IsChecked"/> (also <see cref="RadioButton"/>), <see cref="DatePicker.Date"/>, <see cref="InputView.Text"/> (<see cref="Entry"/> and <see cref="Editor"/>), <see cref="Label.Text"/>, <see cref="Span.Text"/>, <see cref="Image.Source"/>, <see cref="ItemsView.ItemsSource"/> (such as <see cref="CollectionView"/> and <see cref="CarouselView"/>), <see cref="Picker.SelectedIndex"/>, <see cref="ProgressBar.Progress"/>, <see cref="SearchBar.SearchCommand"/>, <see cref="Slider.Value"/> (also <see cref="Stepper"/>), <see cref="Switch.IsToggled"/>, <see cref="TimePicker.Time"/>, <see cref="Microsoft.Maui.Controls.Shapes.Shape.Fill"/> (but <c>Path.Data</c>, <c>Polygon.Points</c>, <c>Polyline.Points</c> and <c>Line.Stroke</c>), <see cref="BaseShellItem.Title"/> (such as <see cref="ShellContent"/> and <see cref="Tab"/>), <see cref="TitleBar.Title"/>, <see cref="Page.Title"/> (but <see cref="FlyoutPage.IsPresented"/>), <see cref="ContentView.Content"/> (also <see cref="Border"/>), <see cref="WebView.Source"/>, <see cref="MenuItem.Text"/> (but the <c>Command</c> of <see cref="ToolbarItem"/> and <see cref="SwipeItem"/>) and the <c>Command</c> of <see cref="SearchHandler"/> and of the tap, swipe and long press gesture recognizers. <see cref="DefaultBindableProperties.Register{TBindable}(BindableProperty)"/> registers or replaces one. For the selected item of a <see cref="Picker"/>, pass <see cref="Picker.SelectedItemProperty"/>.</para>
	/// <para>Without a <c>setter</c>, the binding only reads. To write back to the property that the <c>getter</c> reads, use <c>BindTwoWay</c>.</para>
	/// <para>A <c>getter</c> that returns the <see cref="BindableObject.BindingContext"/> (or the <c>source</c>) itself, such as <c>static (Story story) => story</c>, is different: like <c>{Binding .}</c> in XAML, it never writes back. Passing a <c>setter</c> with it throws.</para>
	/// </remarks>
	/// <typeparam name="TBindable">The type of the object to bind, which decides the property that is bound</typeparam>
	/// <typeparam name="TBindingContext">The type of the object that <c>getter</c> reads</typeparam>
	/// <typeparam name="TSource">The type that <c>getter</c> returns</typeparam>
	/// <param name="bindable">The object to bind</param>
	/// <param name="getter">Reads the value to show</param>
	/// <param name="setter">Writes a changed value back to the source. Without one, the binding only reads. To write back to the property that the getter reads, use BindTwoWay.</param>
	/// <param name="mode">The binding mode; <see cref="BindingMode.Default"/> uses the default mode of the property</param>
	/// <param name="stringFormat">The format string applied to the shown value</param>
	/// <param name="source">What <c>getter</c> reads from: a <typeparamref name="TBindingContext"/>, or a source from <see cref="Relative"/>, such as <c>Relative.AncestorBindingContext&lt;MyViewModel&gt;()</c>. <see langword="null"/> reads the <see cref="BindableObject.BindingContext"/>.</param>
	/// <returns><paramref name="bindable"/>, to chain more calls</returns>
	/// <exception cref="InvalidOperationException">The <see cref="BindableObject.BindingContext"/> is not <see langword="null"/> and not a <typeparamref name="TBindingContext"/>, when this method is called or when it changes later, and no <c>source</c> is given. The exception reports a mistake in the binding or the BindingContext; catching it does not restore the view. If the view model comes later, set <see cref="BindableObject.BindingContext"/> to <see langword="null"/> on the view that will receive it, before you add that view to its parent. Analyzers MCTM001 and MCTM002 report this at build time when the code proves the BindingContext's type.</exception>
	/// <exception cref="InvalidOperationException">A <c>setter</c> is given for a <c>getter</c> that returns the <see cref="BindableObject.BindingContext"/> (or the <c>source</c>) itself.</exception>
	/// <exception cref="ArgumentException">No default bindable property is registered for <typeparamref name="TBindable"/>, or it takes a command, such as <see cref="RefreshView"/>'s, and the bound value isn't one. Pass the property to bind, such as <see cref="RefreshView.IsRefreshingProperty"/>. Also thrown when the <c>source</c> can't supply what <c>getter</c> takes: <see cref="Relative.Self"/> on a view of another type, a <see cref="Relative"/> source that looks for another type, or a <see cref="Relative"/> source other than <see cref="Relative.Self"/> on an object that isn't an <see cref="Element"/>.</exception>
	public static TBindable Bind<TBindable, TBindingContext, TSource>(
		this TBindable bindable,
		Expression<Func<TBindingContext, TSource>> getter,
		Action<TBindingContext, TSource?>? setter = null,
		BindingMode mode = BindingMode.Default,
		string? stringFormat = null,
		BindingSource<TBindingContext>? source = null)
		where TBindable : BindableObject
		where TBindingContext : class?
	{
		return Bind<TBindable, TBindingContext, TSource>(
			bindable,
			DefaultBindableProperties.GetDefaultPropertyFor<TBindable, TSource>(),
			getter,
			setter,
			mode,
			stringFormat,
			source);
	}

	/// <summary>Bind the default property of <typeparamref name="TBindable"/> with inline conversion</summary>
	/// <remarks>
	/// <para>The property depends on the type of <typeparamref name="TBindable"/> and its base types: <see cref="ActivityIndicator.IsRunning"/>, <see cref="Button.Command"/> (also <see cref="ImageButton"/> and <see cref="RefreshView"/>), <see cref="CheckBox.IsChecked"/> (also <see cref="RadioButton"/>), <see cref="DatePicker.Date"/>, <see cref="InputView.Text"/> (<see cref="Entry"/> and <see cref="Editor"/>), <see cref="Label.Text"/>, <see cref="Span.Text"/>, <see cref="Image.Source"/>, <see cref="ItemsView.ItemsSource"/> (such as <see cref="CollectionView"/> and <see cref="CarouselView"/>), <see cref="Picker.SelectedIndex"/>, <see cref="ProgressBar.Progress"/>, <see cref="SearchBar.SearchCommand"/>, <see cref="Slider.Value"/> (also <see cref="Stepper"/>), <see cref="Switch.IsToggled"/>, <see cref="TimePicker.Time"/>, <see cref="Microsoft.Maui.Controls.Shapes.Shape.Fill"/> (but <c>Path.Data</c>, <c>Polygon.Points</c>, <c>Polyline.Points</c> and <c>Line.Stroke</c>), <see cref="BaseShellItem.Title"/> (such as <see cref="ShellContent"/> and <see cref="Tab"/>), <see cref="TitleBar.Title"/>, <see cref="Page.Title"/> (but <see cref="FlyoutPage.IsPresented"/>), <see cref="ContentView.Content"/> (also <see cref="Border"/>), <see cref="WebView.Source"/>, <see cref="MenuItem.Text"/> (but the <c>Command</c> of <see cref="ToolbarItem"/> and <see cref="SwipeItem"/>) and the <c>Command</c> of <see cref="SearchHandler"/> and of the tap, swipe and long press gesture recognizers. <see cref="DefaultBindableProperties.Register{TBindable}(BindableProperty)"/> registers or replaces one. For the selected item of a <see cref="Picker"/>, pass <see cref="Picker.SelectedItemProperty"/>.</para>
	/// <para>Without a <c>setter</c>, the binding only reads. To write back to the property that the <c>getter</c> reads, use <c>BindTwoWay</c>.</para>
	/// <para>A <c>getter</c> that returns the <see cref="BindableObject.BindingContext"/> (or the <c>source</c>) itself, such as <c>static (Story story) => story</c>, is different: like <c>{Binding .}</c> in XAML, it never writes back. Passing a <c>setter</c> with it throws.</para>
	/// </remarks>
	/// <typeparam name="TBindable">The type of the object to bind, which decides the property that is bound</typeparam>
	/// <typeparam name="TBindingContext">The type of the object that <c>getter</c> reads</typeparam>
	/// <typeparam name="TSource">The type that <c>getter</c> returns</typeparam>
	/// <typeparam name="TDest">The type that <c>convert</c> returns</typeparam>
	/// <param name="bindable">The object to bind</param>
	/// <param name="getter">Reads the value to show</param>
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
	/// <exception cref="InvalidOperationException">A <c>setter</c> is given for a <c>getter</c> that returns the <see cref="BindableObject.BindingContext"/> (or the <c>source</c>) itself.</exception>
	/// <exception cref="ArgumentException">No default bindable property is registered for <typeparamref name="TBindable"/>, or it takes a command, such as <see cref="RefreshView"/>'s, and the bound value isn't one. Pass the property to bind, such as <see cref="RefreshView.IsRefreshingProperty"/>. Also thrown when the <c>source</c> can't supply what <c>getter</c> takes: <see cref="Relative.Self"/> on a view of another type, a <see cref="Relative"/> source that looks for another type, or a <see cref="Relative"/> source other than <see cref="Relative.Self"/> on an object that isn't an <see cref="Element"/>.</exception>
	public static TBindable Bind<TBindable, TBindingContext, TSource, TDest>(
		this TBindable bindable,
		Expression<Func<TBindingContext, TSource>> getter,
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
		return Bind<TBindable, TBindingContext, TSource, TDest>(
			bindable,
			convert is null ? DefaultBindableProperties.GetDefaultPropertyFor<TBindable, TSource>() : DefaultBindableProperties.GetDefaultPropertyFor<TBindable, TDest>(),
			getter,
			setter,
			mode,
			convert,
			convertBack,
			stringFormat,
			source,
			targetNullValue,
			fallbackValue);
	}

	/// <summary>Bind to a specified property</summary>
	/// <remarks>To bind the <see cref="BindableObject.BindingContext"/> (or the <c>source</c>) itself, return it from the <c>getter</c>, for example <c>static (Story story) => story</c>. That binding only reads, also on a property that is two-way by default, such as <c>Entry.Text</c>. A <c>setter</c> throws an <see cref="InvalidOperationException"/>.</remarks>
	/// <typeparam name="TBindable">The type of the object to bind</typeparam>
	/// <typeparam name="TBindingContext">The type of the <see cref="BindableObject.BindingContext"/> or of <c>source</c></typeparam>
	/// <typeparam name="TSource">The type that <c>getter</c> returns</typeparam>
	/// <param name="bindable">The object to bind</param>
	/// <param name="targetProperty">The property of <paramref name="bindable"/> to bind</param>
	/// <param name="getter">Reads the value to show</param>
	/// <param name="setter">Writes a changed value back to the source. Without one, the binding only reads. To write back to the property that the getter reads, use BindTwoWay.</param>
	/// <param name="mode">The binding mode; <see cref="BindingMode.Default"/> uses the default mode of the property</param>
	/// <param name="stringFormat">The format string applied to the shown value</param>
	/// <param name="source">What <c>getter</c> reads from: a <typeparamref name="TBindingContext"/>, or a source from <see cref="Relative"/>, such as <c>Relative.AncestorBindingContext&lt;MyViewModel&gt;()</c>. <see langword="null"/> reads the <see cref="BindableObject.BindingContext"/>.</param>
	/// <returns><paramref name="bindable"/>, to chain more calls</returns>
	/// <exception cref="InvalidOperationException">The <see cref="BindableObject.BindingContext"/> is not <see langword="null"/> and not a <typeparamref name="TBindingContext"/>, when this method is called or when it changes later, and no <c>source</c> is given. The exception reports a mistake in the binding or the BindingContext; catching it does not restore the view. If the view model comes later, set <see cref="BindableObject.BindingContext"/> to <see langword="null"/> on the view that will receive it, before you add that view to its parent. Analyzers MCTM001 and MCTM002 report this at build time when the code proves the BindingContext's type.</exception>
	/// <exception cref="InvalidOperationException">A <c>setter</c> is given for a <c>getter</c> that returns the <see cref="BindableObject.BindingContext"/> (or the <c>source</c>) itself.</exception>
	/// <exception cref="ArgumentException">The <c>source</c> can't supply what its getter takes: <see cref="Relative.Self"/> on a view of another type, a <see cref="Relative"/> source that looks for another type, or a <see cref="Relative"/> source other than <see cref="Relative.Self"/> on an object that isn't an <see cref="Element"/>.</exception>
	public static TBindable Bind<TBindable, TBindingContext, TSource>(
		this TBindable bindable,
		BindableProperty targetProperty,
		Expression<Func<TBindingContext, TSource>> getter,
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
			setter,
			mode,
			convert: null,
			convertBack: null,
			stringFormat: stringFormat,
			source: source);
	}

	/// <summary>Bind to a specified property with inline conversion</summary>
	/// <remarks>To bind the <see cref="BindableObject.BindingContext"/> (or the <c>source</c>) itself, return it from the <c>getter</c>, for example <c>static (Story story) => story</c>. That binding only reads, also on a property that is two-way by default, such as <c>Entry.Text</c>. A <c>setter</c> throws an <see cref="InvalidOperationException"/>.</remarks>
	/// <typeparam name="TBindable">The type of the object to bind</typeparam>
	/// <typeparam name="TBindingContext">The type of the <see cref="BindableObject.BindingContext"/> or of <c>source</c></typeparam>
	/// <typeparam name="TSource">The type that <c>getter</c> returns</typeparam>
	/// <typeparam name="TDest">The type of the value to show</typeparam>
	/// <param name="bindable">The object to bind</param>
	/// <param name="targetProperty">The property of <paramref name="bindable"/> to bind</param>
	/// <param name="getter">Reads the value to show</param>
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
	/// <exception cref="InvalidOperationException">A <c>setter</c> is given for a <c>getter</c> that returns the <see cref="BindableObject.BindingContext"/> (or the <c>source</c>) itself.</exception>
	/// <exception cref="ArgumentException">The <c>source</c> can't supply what its getter takes: <see cref="Relative.Self"/> on a view of another type, a <see cref="Relative"/> source that looks for another type, or a <see cref="Relative"/> source other than <see cref="Relative.Self"/> on an object that isn't an <see cref="Element"/>.</exception>
	// A call that gives only a targetNullValue, a fallbackValue or nulls also fits the overload with an IValueConverter, and would be ambiguous (CS0121).
	[OverloadResolutionPriority(1)]
	public static TBindable Bind<TBindable, TBindingContext, TSource, TDest>(
		this TBindable bindable,
		BindableProperty targetProperty,
		Expression<Func<TBindingContext, TSource>> getter,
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
	/// <remarks>To bind the <see cref="BindableObject.BindingContext"/> (or the <c>source</c>) itself, return it from the <c>getter</c>, for example <c>static (Story story) => story</c>. That binding only reads, also on a property that is two-way by default, such as <c>Entry.Text</c>. A <c>setter</c> throws an <see cref="InvalidOperationException"/>.</remarks>
	/// <typeparam name="TBindable">The type of the object to bind</typeparam>
	/// <typeparam name="TBindingContext">The type of the <see cref="BindableObject.BindingContext"/> or of <c>source</c></typeparam>
	/// <typeparam name="TSource">The type that <c>getter</c> returns</typeparam>
	/// <typeparam name="TDest">The type of the value to show</typeparam>
	/// <param name="bindable">The object to bind</param>
	/// <param name="targetProperty">The property of <paramref name="bindable"/> to bind</param>
	/// <param name="getter">Reads the value to show</param>
	/// <param name="setter">Writes a changed value back to the source. Without one, the binding only reads. To write back to the property that the getter reads, use BindTwoWay.</param>
	/// <param name="mode">The binding mode; <see cref="BindingMode.Default"/> uses the default mode of the property</param>
	/// <param name="converter">Converts the value in both directions</param>
	/// <param name="stringFormat">The format string applied to the shown value</param>
	/// <param name="source">What <c>getter</c> reads from: a <typeparamref name="TBindingContext"/>, or a source from <see cref="Relative"/>, such as <c>Relative.AncestorBindingContext&lt;MyViewModel&gt;()</c>. <see langword="null"/> reads the <see cref="BindableObject.BindingContext"/>.</param>
	/// <param name="targetNullValue">Shown when the converted value is <see langword="null"/></param>
	/// <param name="fallbackValue">Shown when <c>getter</c> can't be read, such as when an object on its path is <see langword="null"/></param>
	/// <returns><paramref name="bindable"/>, to chain more calls</returns>
	/// <exception cref="InvalidOperationException">The <see cref="BindableObject.BindingContext"/> is not <see langword="null"/> and not a <typeparamref name="TBindingContext"/>, when this method is called or when it changes later, and no <c>source</c> is given. The exception reports a mistake in the binding or the BindingContext; catching it does not restore the view. If the view model comes later, set <see cref="BindableObject.BindingContext"/> to <see langword="null"/> on the view that will receive it, before you add that view to its parent. Analyzers MCTM001 and MCTM002 report this at build time when the code proves the BindingContext's type.</exception>
	/// <exception cref="InvalidOperationException">A <c>setter</c> is given for a <c>getter</c> that returns the <see cref="BindableObject.BindingContext"/> (or the <c>source</c>) itself.</exception>
	/// <exception cref="ArgumentException">The <c>source</c> can't supply what its getter takes: <see cref="Relative.Self"/> on a view of another type, a <see cref="Relative"/> source that looks for another type, or a <see cref="Relative"/> source other than <see cref="Relative.Self"/> on an object that isn't an <see cref="Element"/>.</exception>
	public static TBindable Bind<TBindable, TBindingContext, TSource, TDest>(
		this TBindable bindable,
		BindableProperty targetProperty,
		Expression<Func<TBindingContext, TSource>> getter,
		Action<TBindingContext, TSource?>? setter = null,
		BindingMode mode = BindingMode.Default,
		IValueConverter? converter = null,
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
	/// <typeparam name="TBindable">The type of the object to bind</typeparam>
	/// <typeparam name="TBindingContext">The type of the <see cref="BindableObject.BindingContext"/> or of <c>source</c></typeparam>
	/// <typeparam name="TSource">The type that <c>getter</c> returns</typeparam>
	/// <typeparam name="TDest">The type of the value to show</typeparam>
	/// <param name="bindable">The object to bind</param>
	/// <param name="targetProperty">The property of <paramref name="bindable"/> to bind</param>
	/// <param name="getter">Reads the value to show</param>
	/// <param name="handlers">Each names one property to watch and returns the object that owns it</param>
	/// <param name="setter">Writes a changed value back to the source. Without one, the binding only reads. To write back to the property that the getter reads, use BindTwoWay.</param>
	/// <param name="mode">The binding mode; <see cref="BindingMode.Default"/> uses the default mode of the property</param>
	/// <param name="converter">Converts the value in both directions</param>
	/// <param name="stringFormat">The format string applied to the shown value</param>
	/// <param name="source">What <c>getter</c> reads from: a <typeparamref name="TBindingContext"/>, or a source from <see cref="Relative"/>, such as <c>Relative.AncestorBindingContext&lt;MyViewModel&gt;()</c>. <see langword="null"/> reads the <see cref="BindableObject.BindingContext"/>.</param>
	/// <param name="targetNullValue">Shown when the converted value is <see langword="null"/></param>
	/// <param name="fallbackValue">Shown when <c>getter</c> can't be read, such as when an object on its path is <see langword="null"/></param>
	/// <returns><paramref name="bindable"/>, to chain more calls</returns>
	/// <exception cref="InvalidOperationException">The <see cref="BindableObject.BindingContext"/> is not <see langword="null"/> and not a <typeparamref name="TBindingContext"/>, when this method is called or when it changes later, and no <c>source</c> is given. The exception reports a mistake in the binding or the BindingContext; catching it does not restore the view. If the view model comes later, set <see cref="BindableObject.BindingContext"/> to <see langword="null"/> on the view that will receive it, before you add that view to its parent. Analyzers MCTM001 and MCTM002 report this at build time when the code proves the BindingContext's type.</exception>
	/// <exception cref="ArgumentException">The <c>source</c> can't supply what its getter takes: <see cref="Relative.Self"/> on a view of another type, a <see cref="Relative"/> source that looks for another type, or a <see cref="Relative"/> source other than <see cref="Relative.Self"/> on an object that isn't an <see cref="Element"/>.</exception>
	public static TBindable Bind<TBindable, TBindingContext, TSource, TDest>(
		this TBindable bindable,
		BindableProperty targetProperty,
		Func<TBindingContext, TSource> getter,
		(Func<TBindingContext, object?>, string)[] handlers,
		Action<TBindingContext, TSource?>? setter = null,
		BindingMode mode = BindingMode.Default,
		IValueConverter? converter = null,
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
			converter,
			null,
			stringFormat,
			source,
			targetNullValue,
			fallbackValue);
	}

	/// <summary>Bind to a specified property with inline conversion and conversion parameter</summary>
	/// <remarks>To bind the <see cref="BindableObject.BindingContext"/> (or the <c>source</c>) itself, return it from the <c>getter</c>, for example <c>static (Story story) => story</c>. That binding only reads, also on a property that is two-way by default, such as <c>Entry.Text</c>. A <c>setter</c> throws an <see cref="InvalidOperationException"/>.</remarks>
	/// <typeparam name="TBindable">The type of the object to bind</typeparam>
	/// <typeparam name="TBindingContext">The type of the <see cref="BindableObject.BindingContext"/> or of <c>source</c></typeparam>
	/// <typeparam name="TSource">The type that <c>getter</c> returns</typeparam>
	/// <typeparam name="TParam">The type of <c>converterParameter</c></typeparam>
	/// <typeparam name="TDest">The type of the value to show</typeparam>
	/// <param name="bindable">The object to bind</param>
	/// <param name="targetProperty">The property of <paramref name="bindable"/> to bind</param>
	/// <param name="getter">Reads the value to show</param>
	/// <param name="setter">Writes a changed value back to the source. Without one, the binding only reads. To write back to the property that the getter reads, use BindTwoWay.</param>
	/// <param name="mode">The binding mode; <see cref="BindingMode.Default"/> uses the default mode of the property</param>
	/// <param name="convert">Converts the value from <c>getter</c> to the value to show</param>
	/// <param name="convertBack">Converts the shown value back to the value to write</param>
	/// <param name="converterParameter">Passed to the converter</param>
	/// <param name="stringFormat">The format string applied to the shown value</param>
	/// <param name="source">What <c>getter</c> reads from: a <typeparamref name="TBindingContext"/>, or a source from <see cref="Relative"/>, such as <c>Relative.AncestorBindingContext&lt;MyViewModel&gt;()</c>. <see langword="null"/> reads the <see cref="BindableObject.BindingContext"/>.</param>
	/// <param name="targetNullValue">Shown when the converted value is <see langword="null"/></param>
	/// <param name="fallbackValue">Shown when <c>getter</c> can't be read, such as when an object on its path is <see langword="null"/></param>
	/// <returns><paramref name="bindable"/>, to chain more calls</returns>
	/// <exception cref="InvalidOperationException">The <see cref="BindableObject.BindingContext"/> is not <see langword="null"/> and not a <typeparamref name="TBindingContext"/>, when this method is called or when it changes later, and no <c>source</c> is given. The exception reports a mistake in the binding or the BindingContext; catching it does not restore the view. If the view model comes later, set <see cref="BindableObject.BindingContext"/> to <see langword="null"/> on the view that will receive it, before you add that view to its parent. Analyzers MCTM001 and MCTM002 report this at build time when the code proves the BindingContext's type.</exception>
	/// <exception cref="InvalidOperationException">A <c>setter</c> is given for a <c>getter</c> that returns the <see cref="BindableObject.BindingContext"/> (or the <c>source</c>) itself.</exception>
	/// <exception cref="ArgumentException">The <c>source</c> can't supply what its getter takes: <see cref="Relative.Self"/> on a view of another type, a <see cref="Relative"/> source that looks for another type, or a <see cref="Relative"/> source other than <see cref="Relative.Self"/> on an object that isn't an <see cref="Element"/>.</exception>
	[OverloadResolutionPriority(1)]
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
		BindingSource<TBindingContext>? source = null,
		TDest? targetNullValue = default,
		TDest? fallbackValue = default)
		where TBindable : BindableObject
		where TBindingContext : class?

	{
		ExpressionPathHelpers.ThrowIfIdentityGetterHasSetter(getter, setter);

		var getterFunc = ExpressionPathHelpers.ConvertExpressionToFunc(getter);
		var handlers = ExpressionPathHelpers.GetHandlersOrNull(getter);
		var hasEveryNestedOwner = ExpressionPathHelpers.CreateHasEveryNestedOwner(getter, handlers);
		var converter = CreateTypedBindingFuncConverter(convert, convertBack);
		TraceWhenEditsAreLost(bindable, targetProperty, getter, handlers, setter, mode);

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
	/// <remarks>To bind the <see cref="BindableObject.BindingContext"/> (or the <c>source</c>) itself, return it from the <c>getter</c>, for example <c>static (Story story) => story</c>. That binding only reads, also on a property that is two-way by default, such as <c>Entry.Text</c>. A <c>setter</c> throws an <see cref="InvalidOperationException"/>.</remarks>
	/// <typeparam name="TBindable">The type of the object to bind</typeparam>
	/// <typeparam name="TBindingContext">The type of the <see cref="BindableObject.BindingContext"/> or of <c>source</c></typeparam>
	/// <typeparam name="TSource">The type that <c>getter</c> returns</typeparam>
	/// <typeparam name="TParam">The type of <c>converterParameter</c></typeparam>
	/// <typeparam name="TDest">The type of the value to show</typeparam>
	/// <param name="bindable">The object to bind</param>
	/// <param name="targetProperty">The property of <paramref name="bindable"/> to bind</param>
	/// <param name="getter">Reads the value to show</param>
	/// <param name="setter">Writes a changed value back to the source. Without one, the binding only reads. To write back to the property that the getter reads, use BindTwoWay.</param>
	/// <param name="mode">The binding mode; <see cref="BindingMode.Default"/> uses the default mode of the property</param>
	/// <param name="converter">Converts the value in both directions</param>
	/// <param name="converterParameter">Passed to the converter</param>
	/// <param name="stringFormat">The format string applied to the shown value</param>
	/// <param name="source">What <c>getter</c> reads from: a <typeparamref name="TBindingContext"/>, or a source from <see cref="Relative"/>, such as <c>Relative.AncestorBindingContext&lt;MyViewModel&gt;()</c>. <see langword="null"/> reads the <see cref="BindableObject.BindingContext"/>.</param>
	/// <param name="targetNullValue">Shown when the converted value is <see langword="null"/></param>
	/// <param name="fallbackValue">Shown when <c>getter</c> can't be read, such as when an object on its path is <see langword="null"/></param>
	/// <returns><paramref name="bindable"/>, to chain more calls</returns>
	/// <exception cref="InvalidOperationException">The <see cref="BindableObject.BindingContext"/> is not <see langword="null"/> and not a <typeparamref name="TBindingContext"/>, when this method is called or when it changes later, and no <c>source</c> is given. The exception reports a mistake in the binding or the BindingContext; catching it does not restore the view. If the view model comes later, set <see cref="BindableObject.BindingContext"/> to <see langword="null"/> on the view that will receive it, before you add that view to its parent. Analyzers MCTM001 and MCTM002 report this at build time when the code proves the BindingContext's type.</exception>
	/// <exception cref="InvalidOperationException">A <c>setter</c> is given for a <c>getter</c> that returns the <see cref="BindableObject.BindingContext"/> (or the <c>source</c>) itself.</exception>
	/// <exception cref="ArgumentException">The <c>source</c> can't supply what its getter takes: <see cref="Relative.Self"/> on a view of another type, a <see cref="Relative"/> source that looks for another type, or a <see cref="Relative"/> source other than <see cref="Relative.Self"/> on an object that isn't an <see cref="Element"/>.</exception>
	public static TBindable Bind<TBindable, TBindingContext, TSource, TParam, TDest>(
		this TBindable bindable,
		BindableProperty targetProperty,
		Expression<Func<TBindingContext, TSource>> getter,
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
		ExpressionPathHelpers.ThrowIfIdentityGetterHasSetter(getter, setter);

		var getterFunc = ExpressionPathHelpers.ConvertExpressionToFunc(getter);
		var handlers = ExpressionPathHelpers.GetHandlersOrNull(getter);
		var hasEveryNestedOwner = ExpressionPathHelpers.CreateHasEveryNestedOwner(getter, handlers);
		TraceWhenEditsAreLost(bindable, targetProperty, getter, handlers, setter, mode);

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