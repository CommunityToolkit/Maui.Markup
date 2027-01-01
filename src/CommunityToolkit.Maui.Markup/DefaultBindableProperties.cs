using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Windows.Input;
using Microsoft.Maui.Controls.Shapes;
using Path = Microsoft.Maui.Controls.Shapes.Path;
namespace CommunityToolkit.Maui.Markup;

/// <summary>
/// Default Bindable Properties
/// </summary>
public static class DefaultBindableProperties
{
	// Kept apart from the built-in tables, and each of those in its own class, so that registering at app launch or calling BindCommand doesn't build the tables it doesn't need
	static readonly Dictionary<Type, BindableProperty> registeredDefaultProperties = [];
	static readonly Dictionary<Type, (BindableProperty, BindableProperty)> registeredCommandAndParameterProperties = [];

	/// <summary>
	/// Registers each property as the default bindable property of the type that declares it, used by <c>Bind()</c> and <c>BindTwoWay()</c> when no property is named
	/// </summary>
	/// <remarks>
	/// Some controls share a property that another type declares: <c>Entry.PlaceholderProperty</c> and <c>SearchBar.TextProperty</c> are not declared by <c>Entry</c> and <c>SearchBar</c>, so registering them here doesn't change those controls.
	/// Use <see cref="Register{TBindable}(BindableProperty)"/> to name the control.
	/// Registering a type again, including one that Markup already knows, replaces its default property.
	/// </remarks>
	/// <param name="properties">The default bindable properties</param>
	public static void Register(params ReadOnlySpan<BindableProperty> properties)
	{
		foreach (var property in properties)
		{
			registeredDefaultProperties[property.DeclaringType] = property;
		}
	}

	/// <summary>
	/// Registers the default bindable property of <typeparamref name="TBindable"/>, used by <c>Bind()</c> and <c>BindTwoWay()</c> when no property is named
	/// </summary>
	/// <remarks>
	/// Use this overload when another type declares <paramref name="defaultProperty"/>, such as <c>Entry.PlaceholderProperty</c>, or when it is an attached property.
	/// The registration also applies to types derived from <typeparamref name="TBindable"/>, unless a closer type has its own default, built in or registered. A default registered for <c>View</c> doesn't change <c>Label</c>.
	/// Registering a type again, including one that Markup already knows, replaces its default property.
	/// </remarks>
	/// <typeparam name="TBindable">The type whose default property is registered; a type derived from <see cref="BindableObject"/></typeparam>
	/// <param name="defaultProperty">The default bindable property</param>
	public static void Register<TBindable>(BindableProperty defaultProperty)
		where TBindable : BindableObject
	{
		ArgumentNullException.ThrowIfNull(defaultProperty);

		registeredDefaultProperties[typeof(TBindable)] = defaultProperty;
	}

	/// <summary>
	/// Registers each command and command parameter pair for the type that declares the command property, used by <c>BindCommand()</c>
	/// </summary>
	/// <remarks>
	/// Some controls share a command property that another type declares: <c>Button.CommandProperty</c> and <c>ImageButton.CommandProperty</c> are not declared by <c>Button</c> and <c>ImageButton</c>, so registering them here doesn't change those controls.
	/// Use <see cref="RegisterForCommand{TBindable}(BindableProperty, BindableProperty)"/> to name the control.
	/// Registering a type again, including one that Markup already knows, replaces its pair.
	/// </remarks>
	/// <param name="propertyPairs">The command properties and their command parameter properties</param>
	public static void RegisterForCommand(params ReadOnlySpan<(BindableProperty commandProperty, BindableProperty parameterProperty)> propertyPairs)
	{
		foreach (var propertyPair in propertyPairs)
		{
			registeredCommandAndParameterProperties[propertyPair.commandProperty.DeclaringType] = propertyPair;
		}
	}

	/// <summary>
	/// Registers the command and command parameter properties of <typeparamref name="TBindable"/>, used by <c>BindCommand()</c>
	/// </summary>
	/// <remarks>
	/// Use this overload when <paramref name="commandProperty"/> is declared by another type, such as <c>Button.CommandProperty</c>.
	/// The registration also applies to types derived from <typeparamref name="TBindable"/>, unless a closer type has its own pair, built in or registered.
	/// Registering a type again, including one that Markup already knows, replaces its pair.
	/// </remarks>
	/// <typeparam name="TBindable">The type whose command properties are registered; a type derived from <see cref="BindableObject"/></typeparam>
	/// <param name="commandProperty">The bindable property that holds the command</param>
	/// <param name="commandParameterProperty">The bindable property that holds the command parameter</param>
	public static void RegisterForCommand<TBindable>(BindableProperty commandProperty, BindableProperty commandParameterProperty)
		where TBindable : BindableObject
	{
		ArgumentNullException.ThrowIfNull(commandProperty);
		ArgumentNullException.ThrowIfNull(commandParameterProperty);

		registeredCommandAndParameterProperties[typeof(TBindable)] = (commandProperty, commandParameterProperty);
	}

	internal static void ClearRegistrations()
	{
		registeredDefaultProperties.Clear();
		registeredCommandAndParameterProperties.Clear();
	}

	internal static BindableProperty GetDefaultProperty<T>() where T : BindableObject
	{
		if (!TryGetDefaultProperty<T>(out var defaultProperty))
		{
			throw new ArgumentException(
				"No default bindable property is registered for BindableObject type " + typeof(T).FullName +
				"\r\nEither pass the property to bind as the targetProperty, or register a default for this type with DefaultBindableProperties.Register<TBindable>()");
		}

		return defaultProperty;
	}

	/// <summary>Gets the default property, and throws when it takes a command and <typeparamref name="TValue"/> can't be one, which MAUI would only log.</summary>
	internal static BindableProperty GetDefaultPropertyFor<TBindable, TValue>() where TBindable : BindableObject
	{
		var defaultProperty = GetDefaultProperty<TBindable>();

		return defaultProperty.ReturnType != typeof(ICommand) || typeof(TValue).IsAssignableTo(typeof(ICommand)) || typeof(TValue).IsAssignableFrom(typeof(ICommand))
			? defaultProperty
			: throw new ArgumentException($"The default property of {typeof(TBindable)} is {defaultProperty.PropertyName}, which takes a command, not a {typeof(TValue)}. To bind another property, pass it as the targetProperty.");
	}

	internal static bool TryGetDefaultProperty<T>([NotNullWhen(true)] out BindableProperty? defaultBindableProperty) where T : BindableObject
	{
		defaultBindableProperty = null;
		var bindableObjectType = typeof(T);

		do
		{
			if (registeredDefaultProperties.TryGetValue(bindableObjectType, out defaultBindableProperty))
			{
				return true;
			}

			if (BuiltInDefaultProperties.ByType.TryGetValue(bindableObjectType, out var getDefaultProperty))
			{
				defaultBindableProperty = getDefaultProperty();
				return true;
			}

			bindableObjectType = bindableObjectType.GetTypeInfo().BaseType;
		}
		while (bindableObjectType is not null && bindableObjectType != typeof(BindableObject));

		return false;
	}

	internal static (BindableProperty CommandProperty, BindableProperty CommandParameterProperty) GetCommandAndCommandParameterProperty<T>() where T : BindableObject
	{
		if (!TryGetCommandAndCommandParameterProperty<T>(out var commandProperty, out var parameterProperty))
		{
			throw new ArgumentException(
				"No command + command parameter properties are registered for BindableObject type " + typeof(T).FullName +
				"\r\nEither specify the command property when calling Bind(), or register a pair for this type with DefaultBindableProperties.RegisterForCommand<TBindable>()");
		}

		return (commandProperty, parameterProperty);
	}

	internal static bool TryGetCommandAndCommandParameterProperty<T>([NotNullWhen(true)] out BindableProperty? commandProperty, [NotNullWhen(true)] out BindableProperty? commandParameterProperty) where T : BindableObject
	{
		commandProperty = commandParameterProperty = null;
		var bindableObjectType = typeof(T);

		do
		{
			if (registeredCommandAndParameterProperties.TryGetValue(bindableObjectType, out var registeredProperties))
			{
				(commandProperty, commandParameterProperty) = registeredProperties;
				return true;
			}

			if (BuiltInCommandProperties.ByType.TryGetValue(bindableObjectType, out var getCommandProperties))
			{
				(commandProperty, commandParameterProperty) = getCommandProperties();
				return true;
			}

			bindableObjectType = bindableObjectType.GetTypeInfo().BaseType;
		}
		while (bindableObjectType is not null && bindableObjectType != typeof(BindableObject));

		return false;
	}

	static class BuiltInDefaultProperties
	{
		internal static readonly Dictionary<Type, Func<BindableProperty>> ByType = new()
		{ // Key: BindableObject type, Value: reads the default BindableProperty; a delegate, so that first use doesn't create the bindable properties of every control in the table
		  // Note that we don't specify default properties for unconstructed generic types
			{ typeof(ActivityIndicator), static () => ActivityIndicator.IsRunningProperty },
			{ typeof(BackButtonBehavior), static () => BackButtonBehavior.CommandProperty },
			{ typeof(BaseShellItem), static () => BaseShellItem.TitleProperty },
			{ typeof(Border), static () => Border.ContentProperty },
			{ typeof(BoxView), static () => BoxView.ColorProperty },
			{ typeof(Button), static () => Button.CommandProperty },
			{ typeof(CheckBox), static () => CheckBox.IsCheckedProperty },
			{ typeof(CollectionView), static () => CollectionView.ItemsSourceProperty },
			{ typeof(ContentPage), static () => Page.TitleProperty },
			{ typeof(ContentPresenter), static () => ContentPresenter.ContentProperty },
			{ typeof(ContentView), static () => ContentView.ContentProperty },
			{ typeof(DatePicker), static () => DatePicker.DateProperty },
			{ typeof(Editor), static () => Editor.TextProperty },
			{ typeof(Entry), static () => Entry.TextProperty },
#pragma warning disable CS0618 // Type or member is obsolete
			{ typeof(EntryCell), static () => EntryCell.TextProperty },
#pragma warning restore CS0618 // Type or member is obsolete
			{ typeof(FileImageSource), static () => FileImageSource.FileProperty },
#pragma warning disable CS0618 // Type or member is obsolete
			{ typeof(Frame), static () => Frame.ContentProperty },
#pragma warning restore CS0618 // Type or member is obsolete
			{ typeof(FlyoutPage), static () => FlyoutPage.IsPresentedProperty },
			{ typeof(GradientStop), static () => GradientStop.ColorProperty },
			{ typeof(GraphicsView), static () => GraphicsView.DrawableProperty },
			{ typeof(HtmlWebViewSource), static () => HtmlWebViewSource.HtmlProperty },
			{ typeof(Image), static () => Image.SourceProperty },
			{ typeof(ImageButton), static () => ImageButton.CommandProperty },
#pragma warning disable CS0618 // Type or member is obsolete
			{ typeof(ImageCell), static () => ImageCell.ImageSourceProperty },
#pragma warning restore CS0618 // Type or member is obsolete
			{ typeof(IndicatorView), static () => IndicatorView.ItemsSourceProperty },
			{ typeof(ItemsView), static () => ItemsView.ItemsSourceProperty },
			{ typeof(Label), static () => Label.TextProperty },
#pragma warning disable CS0618 // Type or member is obsolete
			{ typeof(ListView), static () => ListView.ItemsSourceProperty },
#pragma warning restore CS0618 // Type or member is obsolete
			{ typeof(Line), static () => Line.StrokeProperty }, // A Line draws only its stroke, never its fill
			{ typeof(LongPressGestureRecognizer), static () => LongPressGestureRecognizer.CommandProperty },
			{ typeof(MenuFlyoutItem), static () => MenuFlyoutItem.TextProperty },
			{ typeof(MenuFlyoutSubItem), static () => MenuFlyoutSubItem.TextProperty },
			{ typeof(MenuItem), static () => MenuItem.TextProperty },
			{ typeof(MenuBarItem), static () => MenuBarItem.TextProperty },
			{ typeof(NavigationPage), static () => Page.TitleProperty },
			{ typeof(Page), static () => Page.TitleProperty },
			{ typeof(Path), static () => Path.DataProperty },
			{ typeof(Picker), static () => Picker.SelectedIndexProperty },
			{ typeof(Polygon), static () => Polygon.PointsProperty },
			{ typeof(Polyline), static () => Polyline.PointsProperty },
			{ typeof(ProgressBar), static () => ProgressBar.ProgressProperty },
			{ typeof(ReorderableItemsView), static () => ReorderableItemsView.ItemsSourceProperty },
			{ typeof(RadioButton), static () => RadioButton.IsCheckedProperty },
			{ typeof(RefreshView), static () => RefreshView.CommandProperty },
			{ typeof(SearchBar), static () => SearchBar.SearchCommandProperty },
			{ typeof(SearchHandler), static () => SearchHandler.CommandProperty },
			{ typeof(Shadow), static () => Shadow.BrushProperty },
			{ typeof(Shape), static () => Shape.FillProperty },
			{ typeof(ShellContentQueryParameter), static () => ShellContentQueryParameter.ValueProperty },
			{ typeof(Slider), static () => Slider.ValueProperty },
			{ typeof(SolidColorBrush), static () => SolidColorBrush.ColorProperty },
			{ typeof(Span), static () => Span.TextProperty },
			{ typeof(Stepper), static () => Stepper.ValueProperty },
			{ typeof(StreamImageSource), static () => StreamImageSource.StreamProperty },
			{ typeof(SwipeGestureRecognizer), static () => SwipeGestureRecognizer.CommandProperty },
			{ typeof(SwipeItem), static () => SwipeItem.CommandProperty },
			{ typeof(Switch), static () => Switch.IsToggledProperty },
			{ typeof(SwipeItemView), static () => SwipeItemView.ContentProperty },
			{ typeof(SwipeView), static () => SwipeView.ContentProperty },
#pragma warning disable CS0618 // Type or member is obsolete
			{ typeof(SwitchCell), static () => SwitchCell.OnProperty },
#pragma warning restore CS0618 // Type or member is obsolete
			{ typeof(TabbedPage), static () => Page.TitleProperty },
			{ typeof(TableRoot), static () => TableRoot.TitleProperty },
			{ typeof(TableSection), static () => TableSection.TitleProperty },
			{ typeof(TableSectionBase), static () => TableSectionBase.TitleProperty },
			{ typeof(TapGestureRecognizer), static () => TapGestureRecognizer.CommandProperty },
			{ typeof(TemplatedPage), static () => Page.TitleProperty },
#pragma warning disable CS0618 // Type or member is obsolete
			{ typeof(TextCell), static () => TextCell.TextProperty },
#pragma warning restore CS0618 // Type or member is obsolete
			{ typeof(TemplatedView), static () => TemplatedView.ControlTemplateProperty },
			{ typeof(TimePicker), static () => TimePicker.TimeProperty },
			{ typeof(TitleBar), static () => TitleBar.TitleProperty },
			{ typeof(ToolbarItem), static () => ToolbarItem.CommandProperty },
			{ typeof(UriImageSource), static () => UriImageSource.UriProperty },
			{ typeof(UrlWebViewSource), static () => UrlWebViewSource.UrlProperty },
			{ typeof(WebView), static () => WebView.SourceProperty },
			{ typeof(Window), static () => Window.PageProperty },
		};
	}

	static class BuiltInCommandProperties
	{
		internal static readonly Dictionary<Type, Func<(BindableProperty, BindableProperty)>> ByType = new()
		{
			{ typeof(BackButtonBehavior), static () => (BackButtonBehavior.CommandProperty, BackButtonBehavior.CommandParameterProperty) },
			{ typeof(Button), static () => (Button.CommandProperty, Button.CommandParameterProperty) },
			{ typeof(CheckBox), static () => (CheckBox.CommandProperty, CheckBox.CommandParameterProperty) },
			{ typeof(Editor), static () => (Editor.ReturnCommandProperty, Editor.ReturnCommandParameterProperty) },
			{ typeof(Entry), static () => (Entry.ReturnCommandProperty, Entry.ReturnCommandParameterProperty) },
#pragma warning disable CS0618 // Type or member is obsolete
			{ typeof(TextCell), static () => (TextCell.CommandProperty, TextCell.CommandParameterProperty) },
#pragma warning restore CS0618 // Type or member is obsolete
			{ typeof(ImageButton), static () => (ImageButton.CommandProperty, ImageButton.CommandParameterProperty) },
			{ typeof(LongPressGestureRecognizer), static () => (LongPressGestureRecognizer.CommandProperty, LongPressGestureRecognizer.CommandParameterProperty) },
			{ typeof(MenuItem), static () => (MenuItem.CommandProperty, MenuItem.CommandParameterProperty) },
			{ typeof(RefreshView), static () => (RefreshView.CommandProperty, RefreshView.CommandParameterProperty) },
			{ typeof(SearchBar), static () => (SearchBar.SearchCommandProperty, SearchBar.SearchCommandParameterProperty) },
			{ typeof(SearchHandler), static () => (SearchHandler.CommandProperty, SearchHandler.CommandParameterProperty) },
			{ typeof(SelectableItemsView), static () => (SelectableItemsView.SelectionChangedCommandProperty, SelectableItemsView.SelectionChangedCommandParameterProperty) },
			{ typeof(SwipeGestureRecognizer), static () => (SwipeGestureRecognizer.CommandProperty, SwipeGestureRecognizer.CommandParameterProperty) },
			{ typeof(SwipeItemView), static () => (SwipeItemView.CommandProperty, SwipeItemView.CommandParameterProperty) },
			{ typeof(TapGestureRecognizer), static () => (TapGestureRecognizer.CommandProperty, TapGestureRecognizer.CommandParameterProperty) }
		};
	}
}