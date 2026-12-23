using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using Microsoft.Maui.Controls.Shapes;
using Path = Microsoft.Maui.Controls.Shapes.Path;
namespace CommunityToolkit.Maui.Markup;

/// <summary>
/// Default Bindable Properties
/// </summary>
public static class DefaultBindableProperties
{
	static readonly Dictionary<Type, BindableProperty> bindableObjectTypeDefaultProperty = new()
	{ // Key: BindableObject type, Value: the default BindableProperty
	  // Note that we don't specify default properties for unconstructed generic types
		{ typeof(ActivityIndicator), ActivityIndicator.IsRunningProperty },
		{ typeof(BackButtonBehavior), BackButtonBehavior.CommandProperty },
		{ typeof(BaseShellItem), BaseShellItem.TitleProperty },
		{ typeof(Border), Border.ContentProperty },
		{ typeof(BoxView), BoxView.ColorProperty },
		{ typeof(Button), Button.CommandProperty },
		{ typeof(CheckBox), CheckBox.IsCheckedProperty },
		{ typeof(CollectionView), CollectionView.ItemsSourceProperty },
		{ typeof(ContentPage), Page.TitleProperty },
		{ typeof(ContentPresenter), ContentPresenter.ContentProperty },
		{ typeof(ContentView), ContentView.ContentProperty },
		{ typeof(DatePicker), DatePicker.DateProperty },
		{ typeof(Editor), Editor.TextProperty },
		{ typeof(Entry), Entry.TextProperty },
#pragma warning disable CS0618 // Type or member is obsolete
		{ typeof(EntryCell), EntryCell.TextProperty },
#pragma warning restore CS0618 // Type or member is obsolete
		{ typeof(FileImageSource), FileImageSource.FileProperty },
#pragma warning disable CS0618 // Type or member is obsolete
		{ typeof(Frame), Frame.ContentProperty },
#pragma warning restore CS0618 // Type or member is obsolete
		{ typeof(FlyoutPage), FlyoutPage.IsPresentedProperty },
		{ typeof(GraphicsView), GraphicsView.DrawableProperty },
		{ typeof(HtmlWebViewSource), HtmlWebViewSource.HtmlProperty },
		{ typeof(Image), Image.SourceProperty },
		{ typeof(ImageButton), ImageButton.CommandProperty },
#pragma warning disable CS0618 // Type or member is obsolete
		{ typeof(ImageCell), ImageCell.ImageSourceProperty },
#pragma warning restore CS0618 // Type or member is obsolete
		{ typeof(IndicatorView), IndicatorView.ItemsSourceProperty },
		{ typeof(ItemsView), ItemsView.ItemsSourceProperty },
		{ typeof(Label), Label.TextProperty },
#pragma warning disable CS0618 // Type or member is obsolete
		{ typeof(ListView), ListView.ItemsSourceProperty },
#pragma warning restore CS0618 // Type or member is obsolete
		{ typeof(Line), Line.StrokeProperty }, // A Line draws only its stroke, never its fill
		{ typeof(LongPressGestureRecognizer), LongPressGestureRecognizer.CommandProperty },
		{ typeof(MenuFlyoutItem), MenuFlyoutItem.TextProperty },
		{ typeof(MenuFlyoutSubItem), MenuFlyoutSubItem.TextProperty },
		{ typeof(MenuItem), MenuItem.TextProperty },
		{ typeof(MenuBarItem), MenuBarItem.TextProperty },
		{ typeof(NavigationPage), Page.TitleProperty },
		{ typeof(Page), Page.TitleProperty },
		{ typeof(Path), Path.DataProperty },
		{ typeof(Picker), Picker.SelectedIndexProperty },
		{ typeof(Polygon), Polygon.PointsProperty },
		{ typeof(Polyline), Polyline.PointsProperty },
		{ typeof(ProgressBar), ProgressBar.ProgressProperty },
		{ typeof(ReorderableItemsView), ReorderableItemsView.ItemsSourceProperty },
		{ typeof(RadioButton), RadioButton.IsCheckedProperty },
		{ typeof(RefreshView), RefreshView.CommandProperty },
		{ typeof(SearchBar), SearchBar.SearchCommandProperty },
		{ typeof(SearchHandler), SearchHandler.CommandProperty },
		{ typeof(Shadow), Shadow.BrushProperty },
		{ typeof(Shape), Shape.FillProperty },
		{ typeof(ShellContentQueryParameter), ShellContentQueryParameter.ValueProperty },
		{ typeof(Slider), Slider.ValueProperty },
		{ typeof(SolidColorBrush), SolidColorBrush.ColorProperty },
		{ typeof(Span), Span.TextProperty },
		{ typeof(Stepper), Stepper.ValueProperty },
		{ typeof(StreamImageSource), StreamImageSource.StreamProperty },
		{ typeof(SwipeGestureRecognizer), SwipeGestureRecognizer.CommandProperty },
		{ typeof(SwipeItem), SwipeItem.CommandProperty },
		{ typeof(Switch), Switch.IsToggledProperty },
		{ typeof(SwipeItemView), SwipeItemView.ContentProperty },
		{ typeof(SwipeView), SwipeView.ContentProperty },
#pragma warning disable CS0618 // Type or member is obsolete
		{ typeof(SwitchCell), SwitchCell.OnProperty },
#pragma warning restore CS0618 // Type or member is obsolete
		{ typeof(TabbedPage), Page.TitleProperty },
		{ typeof(TableRoot), TableRoot.TitleProperty },
		{ typeof(TableSection), TableSection.TitleProperty },
		{ typeof(TableSectionBase), TableSectionBase.TitleProperty },
		{ typeof(TapGestureRecognizer), TapGestureRecognizer.CommandProperty },
		{ typeof(TemplatedPage), Page.TitleProperty },
#pragma warning disable CS0618 // Type or member is obsolete
		{ typeof(TextCell), TextCell.TextProperty },
#pragma warning restore CS0618 // Type or member is obsolete
		{ typeof(TemplatedView), TemplatedView.ControlTemplateProperty },
		{ typeof(TimePicker), TimePicker.TimeProperty },
		{ typeof(ToolbarItem), ToolbarItem.CommandProperty },
		{ typeof(UriImageSource), UriImageSource.UriProperty },
		{ typeof(UrlWebViewSource), UrlWebViewSource.UrlProperty },
		{ typeof(WebView), WebView.SourceProperty },
		{ typeof(Window), Window.PageProperty },
	};

	static readonly Dictionary<Type, (BindableProperty, BindableProperty)> bindableObjectTypeDefaultCommandAndParameterProperties = new()
	{ // Key: BindableObject type, Value: command property and corresponding commandParameter property
		{ typeof(BackButtonBehavior), (BackButtonBehavior.CommandProperty, BackButtonBehavior.CommandParameterProperty) },
		{ typeof(Button), (Button.CommandProperty, Button.CommandParameterProperty) },
		{ typeof(CheckBox), (CheckBox.CommandProperty, CheckBox.CommandParameterProperty) },
#pragma warning disable CS0618 // Type or member is obsolete
		{ typeof(TextCell), (TextCell.CommandProperty, TextCell.CommandParameterProperty) },
#pragma warning restore CS0618 // Type or member is obsolete
		{ typeof(ImageButton), (ImageButton.CommandProperty, ImageButton.CommandParameterProperty) },
		{ typeof(LongPressGestureRecognizer), (LongPressGestureRecognizer.CommandProperty, LongPressGestureRecognizer.CommandParameterProperty) },
		{ typeof(MenuItem), (MenuItem.CommandProperty, MenuItem.CommandParameterProperty) },
		{ typeof(RefreshView), (RefreshView.CommandProperty, RefreshView.CommandParameterProperty) },
		{ typeof(SearchBar), (SearchBar.SearchCommandProperty, SearchBar.SearchCommandParameterProperty) },
		{ typeof(SearchHandler), (SearchHandler.CommandProperty, SearchHandler.CommandParameterProperty) },
		{ typeof(SwipeGestureRecognizer), (SwipeGestureRecognizer.CommandProperty, SwipeGestureRecognizer.CommandParameterProperty) },
		{ typeof(SwipeItemView), (SwipeItemView.CommandProperty, SwipeItemView.CommandParameterProperty) },
		{ typeof(TapGestureRecognizer), (TapGestureRecognizer.CommandProperty, TapGestureRecognizer.CommandParameterProperty) }
	};

	/// <summary>
	/// Registers each property as the default bindable property of the type that declares it, used by <c>Bind()</c> when no property is named
	/// </summary>
	/// <remarks>Registering a type again, including one that Markup already knows, replaces its default property.</remarks>
	/// <param name="properties">The default bindable properties</param>
	public static void Register(params ReadOnlySpan<BindableProperty> properties)
	{
		foreach (var property in properties)
		{
			bindableObjectTypeDefaultProperty[property.DeclaringType] = property;
		}
	}

	/// <summary>
	/// Registers the default bindable property of <typeparamref name="TBindable"/>, used by <c>Bind()</c> when no property is named
	/// </summary>
	/// <remarks>
	/// Use this overload when <paramref name="defaultProperty"/> is declared by a base type or is an attached property.
	/// The registration also applies to types derived from <typeparamref name="TBindable"/> that don't have their own.
	/// Registering a type again, including one that Markup already knows, replaces its default property.
	/// </remarks>
	/// <typeparam name="TBindable">The type whose default property is registered; a type derived from <see cref="BindableObject"/></typeparam>
	/// <param name="defaultProperty">The default bindable property</param>
	public static void Register<TBindable>(BindableProperty defaultProperty)
		where TBindable : BindableObject
	{
		ArgumentNullException.ThrowIfNull(defaultProperty);

		bindableObjectTypeDefaultProperty[typeof(TBindable)] = defaultProperty;
	}

	/// <summary>
	/// Registers each command and command parameter pair for the type that declares the command property, used by <c>BindCommand()</c>
	/// </summary>
	/// <remarks>Registering a type again, including one that Markup already knows, replaces its pair.</remarks>
	/// <param name="propertyPairs">The command properties and their command parameter properties</param>
	public static void RegisterForCommand(params ReadOnlySpan<(BindableProperty commandProperty, BindableProperty parameterProperty)> propertyPairs)
	{
		foreach (var propertyPair in propertyPairs)
		{
			bindableObjectTypeDefaultCommandAndParameterProperties[propertyPair.commandProperty.DeclaringType] = propertyPair;
		}
	}

	/// <summary>
	/// Registers the command and command parameter properties of <typeparamref name="TBindable"/>, used by <c>BindCommand()</c>
	/// </summary>
	/// <remarks>
	/// Use this overload when <paramref name="commandProperty"/> is declared by a base type.
	/// The registration also applies to types derived from <typeparamref name="TBindable"/> that don't have their own.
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

		bindableObjectTypeDefaultCommandAndParameterProperties[typeof(TBindable)] = (commandProperty, commandParameterProperty);
	}

	internal static void Unregister(BindableProperty property) => bindableObjectTypeDefaultProperty.Remove(property.DeclaringType);

	internal static void Unregister<T>() where T : BindableObject => bindableObjectTypeDefaultProperty.Remove(typeof(T));

	internal static BindableProperty GetDefaultProperty<T>() where T : BindableObject
	{
		if (!TryGetDefaultProperty<T>(out var defaultProperty))
		{
			throw new ArgumentException(
				"No default bindable property is registered for BindableObject type " + typeof(T).FullName +
				"\r\nEither specify a property when calling Bind() or register a default bindable property for this BindableObject type");
		}

		return defaultProperty;
	}

	internal static bool TryGetDefaultProperty<T>([NotNullWhen(true)] out BindableProperty? defaultBindableProperty) where T : BindableObject
	{
		defaultBindableProperty = null;
		var bindableObjectType = typeof(T);

		do
		{
			if (bindableObjectTypeDefaultProperty.TryGetValue(bindableObjectType, out defaultBindableProperty))
			{
				return true;
			}

			bindableObjectType = bindableObjectType.GetTypeInfo().BaseType;
		}
		while (bindableObjectType is not null && bindableObjectType != typeof(BindableObject));

		return false;
	}

	internal static void UnregisterForCommand(BindableProperty commandProperty) => bindableObjectTypeDefaultCommandAndParameterProperties.Remove(commandProperty.DeclaringType);

	internal static void UnregisterForCommand<T>() where T : BindableObject => bindableObjectTypeDefaultCommandAndParameterProperties.Remove(typeof(T));

	internal static (BindableProperty CommandProperty, BindableProperty CommandParameterProperty) GetCommandAndCommandParameterProperty<T>() where T : BindableObject
	{
		if (!TryGetCommandAndCommandParameterProperty<T>(out var commandProperty, out var parameterProperty))
		{
			throw new ArgumentException(
				"No command + command parameter properties are registered for BindableObject type " + typeof(T).FullName +
				"\r\nRegister command + command parameter properties for this BindableObject type");
		}

		return (commandProperty, parameterProperty);
	}

	internal static bool TryGetCommandAndCommandParameterProperty<T>([NotNullWhen(true)] out BindableProperty? commandProperty, [NotNullWhen(true)] out BindableProperty? commandParameterProperty) where T : BindableObject
	{
		commandProperty = commandParameterProperty = null;
		var bindableObjectType = typeof(T);

		do
		{
			if (bindableObjectTypeDefaultCommandAndParameterProperties.TryGetValue(bindableObjectType, out var dictionaryResult))
			{
				commandProperty = dictionaryResult.Item1;
				commandParameterProperty = dictionaryResult.Item2;

				return true;
			}

			bindableObjectType = bindableObjectType.GetTypeInfo().BaseType;
		}
		while (bindableObjectType is not null && bindableObjectType != typeof(BindableObject));

		return false;
	}
}