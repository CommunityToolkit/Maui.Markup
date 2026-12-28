using System.Windows.Input;
using CommunityToolkit.Maui.Markup.UnitTests.Base;
using CommunityToolkit.Maui.Markup.UnitTests.DefaultBindablePropertiesViews;
using Microsoft.Maui.Controls.Shapes;
using NUnit.Framework;
using Path = Microsoft.Maui.Controls.Shapes.Path;
namespace CommunityToolkit.Maui.Markup.UnitTests
{
	// These usings are placed here to avoid ambiguities

	[TestFixture]
	class DefaultBindablePropertiesTests : BaseMarkupTestFixture
	{
		[Test]
		public void GetDefaultBindablePropertyForBuiltInType()
			=> Assert.That(DefaultBindableProperties.GetDefaultProperty<Label>(), Is.Not.Null);

		// MCTM001 relies on this: it reports a Bind without a targetProperty as if the binding is always created
		[Test]
		public void BuiltInDefaultPropertiesNeverDefaultToOneWayToSource()
		{
			// Arrange
			var field = typeof(DefaultBindableProperties).GetNestedType("BuiltInDefaultProperties", System.Reflection.BindingFlags.NonPublic)?.GetField("ByType", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
			var table = (Dictionary<Type, Func<BindableProperty>>?)field?.GetValue(null) ?? throw new InvalidOperationException("The default property table was not found");

			// Act
			var oneWayToSourceTypes = table
				.Where(static pair => pair.Key.Assembly == typeof(Label).Assembly && pair.Value().DefaultBindingMode is BindingMode.OneWayToSource)
				.Select(static pair => pair.Key.Name);

			// Assert
			Assert.That(oneWayToSourceTypes, Is.Empty);
		}

		[Test]
		public void GetDefaultBindablePropertyForDerivedType()
			=> Assert.That(DefaultBindableProperties.GetDefaultProperty<DerivedFromBoxView>(), Is.Not.Null);

		[Test]
		public void GetDefaultBindablePropertyForUnsupportedType()
		{
			// Act & Assert
			Assert.That(
				static () => DefaultBindableProperties.GetDefaultProperty<CustomView>(),
				Throws.ArgumentException.With.Message.Contains("DefaultBindableProperties.Register<TBindable>()"));
		}

		[Test]
		public void RegisterDefaultBindableProperty()
		{
			Assert.Throws<ArgumentException>(() => DefaultBindableProperties.GetDefaultProperty<CustomViewWithText>());

			DefaultBindableProperties.Register(CustomViewWithText.TextProperty);
		}

		[Test]
		public void GetDefaultBindablePropertiesForBuiltInType()
			=> Assert.That(DefaultBindableProperties.GetDefaultProperty<Button>(), Is.Not.Null);

		[Test]
		public void GetDefaultBindablePropertiesForDerivedType()
			=> Assert.That(DefaultBindableProperties.GetDefaultProperty<DerivedFromButton>(), Is.Not.Null);

		[Test]
		public void GetDefaultBindablePropertiesForMauiDerivedType()
			=> Assert.That(DefaultBindableProperties.GetDefaultProperty<MenuFlyoutItem>(), Is.Not.Null);

		[Test]
		public void GetDefaultBindableCommandPropertiesForUnsupportedType()
		{
			// Act & Assert
			Assert.That(
				static () => DefaultBindableProperties.GetCommandAndCommandParameterProperty<CustomView>(),
				Throws.ArgumentException.With.Message.Contains("DefaultBindableProperties.RegisterForCommand<TBindable>()"));
		}

		// Two pairs are equally likely, so Markup doesn't choose one without telling the developer
		[Test]
		public void BindCommand_CarouselView_ThrowsArgumentException()
		{
			// Arrange
			var carouselView = new CarouselView();

			// Act & Assert
			Assert.Throws<ArgumentException>(() => carouselView.BindCommand(static (RegistrationViewModel vm) => vm.Command));
		}

		[Test]
		public void BindCommand_CollectionView_RunsTheCommandWhenAnItemIsSelected()
		{
			// Arrange
			var receivedParameters = new List<object?>();
			var viewModel = new RegistrationViewModel { Command = new Command<object?>(receivedParameters.Add) };
			var collectionView = new CollectionView { SelectionMode = SelectionMode.Single, ItemsSource = new[] { "first" }, BindingContext = viewModel }
				.BindCommand(static (RegistrationViewModel vm) => vm.Command, parameterGetter: static (RegistrationViewModel vm) => vm.Value);

			// Act
			collectionView.SelectedItem = "first";

			// Assert
			Assert.That(receivedParameters, Is.EqualTo(new object?[] { viewModel.Value }));
		}

		[Test]
		public void RegisterDefaultBindableCommandProperties()
		{
			Assert.Throws<ArgumentException>(() => DefaultBindableProperties.GetCommandAndCommandParameterProperty<CustomViewWithCommand>());

			DefaultBindableProperties.RegisterForCommand((CustomViewWithCommand.CommandProperty, CustomViewWithCommand.CommandParameterProperty));
		}

		[TestCaseSource(nameof(DefaultPropertyCases))]
		public void Bind_WithoutTargetProperty_BindsDefaultProperty(Func<BindableObject> createBoundObject, BindableProperty expectedProperty)
		{
			// Act
			var bindable = createBoundObject();

			// Assert
			BindingHelpers.AssertBindingExists(bindable, expectedProperty, nameof(RegistrationViewModel.Value));
		}

		[TestCaseSource(nameof(CommandPropertyCases))]
		public void BindCommand_Typed_BindsCommandAndCommandParameter(Func<BindableObject> createBoundObject, BindableProperty commandProperty, BindableProperty parameterProperty)
		{
			// Arrange
			var viewModel = new RegistrationViewModel();

			// Act
			var bindable = createBoundObject();
			bindable.BindingContext = viewModel;

			// Assert
			Assert.Multiple(() =>
			{
				Assert.That(bindable.GetValue(commandProperty), Is.SameAs(viewModel.Command));
				Assert.That(bindable.GetValue(parameterProperty), Is.EqualTo(viewModel.Value));
			});
		}

		[TestCaseSource(nameof(StringPathCommandCases))]
		public void BindCommand_StringPath_BindsCommandAndCommandParameter(Func<BindableObject> createBoundObject, BindableProperty commandProperty, BindableProperty parameterProperty)
		{
			// Act
			var bindable = createBoundObject();

			// Assert
			BindingHelpers.AssertBindingExists(bindable, commandProperty, nameof(RegistrationViewModel.Command));
			BindingHelpers.AssertBindingExists(bindable, parameterProperty, nameof(RegistrationViewModel.Value));
		}

		[Test]
		[SetCulture("tr-TR")]
		[SetUICulture("tr-TR")]
		public void Bind_UnderTurkishCulture_BindsNewDefaultProperties()
		{
			// Arrange
			var line = new Line();
			var tab = new Tab();
			var searchBar = new SearchBar();
			var viewModel = new RegistrationViewModel();

			// Act
			line.Bind(nameof(RegistrationViewModel.Value));
			tab.Bind(nameof(RegistrationViewModel.Value));
			searchBar.BindCommand(static (RegistrationViewModel vm) => vm.Command, source: viewModel);

			// Assert
			BindingHelpers.AssertBindingExists(line, Line.StrokeProperty, nameof(RegistrationViewModel.Value));
			BindingHelpers.AssertBindingExists(tab, BaseShellItem.TitleProperty, nameof(RegistrationViewModel.Value));
			Assert.That(searchBar.SearchCommand, Is.SameAs(viewModel.Command));
		}

		[Test]
		public void GetDefaultProperty_TitleBar_ReturnsTitle()
		{
			// Act
			var defaultProperty = DefaultBindableProperties.GetDefaultProperty<TitleBar>();

			// Assert
			Assert.That(defaultProperty, Is.SameAs(TitleBar.TitleProperty));
		}

		[Test]
		public void GetDefaultProperty_DerivedFromMultiPage_ReturnsPageTitle()
		{
			// Act
			var defaultProperty = DefaultBindableProperties.GetDefaultProperty<CustomMultiPage>();

			// Assert
			Assert.That(defaultProperty, Is.SameAs(Page.TitleProperty));
		}

		[Test]
		public void Register_SameTypeTwice_ReplacesDefaultProperty()
		{
			// Arrange
			DefaultBindableProperties.Register(CustomViewWithText.TextProperty);

			// Act
			DefaultBindableProperties.Register(CustomViewWithText.DetailProperty);

			// Assert
			Assert.That(DefaultBindableProperties.GetDefaultProperty<CustomViewWithText>(), Is.SameAs(CustomViewWithText.DetailProperty));
		}

		[Test]
		public void Register_SeveralProperties_RegistersEachOne()
		{
			// Act
			DefaultBindableProperties.Register(CustomViewWithText.TextProperty, GenericView<int>.ValueProperty);

			// Assert
			Assert.Multiple(() =>
			{
				Assert.That(DefaultBindableProperties.GetDefaultProperty<CustomViewWithText>(), Is.SameAs(CustomViewWithText.TextProperty));
				Assert.That(DefaultBindableProperties.GetDefaultProperty<GenericView<int>>(), Is.SameAs(GenericView<int>.ValueProperty));
			});
		}

		[Test]
		public void RegisterForCommand_SeveralPairs_RegistersEachOne()
		{
			// Act
			DefaultBindableProperties.RegisterForCommand(
				(CustomViewWithCommand.CommandProperty, CustomViewWithCommand.CommandParameterProperty),
				(CustomCard.CommandProperty, CustomCard.CommandParameterProperty));

			// Assert
			Assert.Multiple(() =>
			{
				Assert.That(DefaultBindableProperties.GetCommandAndCommandParameterProperty<CustomViewWithCommand>(), Is.EqualTo((CustomViewWithCommand.CommandProperty, CustomViewWithCommand.CommandParameterProperty)));
				Assert.That(DefaultBindableProperties.GetCommandAndCommandParameterProperty<CustomCard>(), Is.EqualTo((CustomCard.CommandProperty, CustomCard.CommandParameterProperty)));
			});
		}

		[Test]
		public void Register_BuiltInTypeAgain_DoesNotThrow()
		{
			// Act & Assert
			Assert.DoesNotThrow(() => DefaultBindableProperties.Register(SearchBar.SearchCommandProperty, Label.TextProperty));
		}

		[Test]
		public void RegisterForCommand_BuiltInTypesAgain_DoesNotThrow()
		{
			// Act & Assert
			Assert.DoesNotThrow(() => DefaultBindableProperties.RegisterForCommand(
				(CheckBox.CommandProperty, CheckBox.CommandParameterProperty),
				(SearchBar.SearchCommandProperty, SearchBar.SearchCommandParameterProperty)));
		}

		[Test]
		public void RegisterForCommand_SameTypeTwice_ReplacesProperties()
		{
			// Arrange
			DefaultBindableProperties.RegisterForCommand((CustomViewWithCommand.CommandProperty, CustomViewWithCommand.CommandParameterProperty));

			// Act
			DefaultBindableProperties.RegisterForCommand((CustomViewWithCommand.CommandProperty, CustomViewWithCommand.OtherParameterProperty));

			// Assert
			Assert.That(DefaultBindableProperties.GetCommandAndCommandParameterProperty<CustomViewWithCommand>().CommandParameterProperty, Is.SameAs(CustomViewWithCommand.OtherParameterProperty));
		}

		[Test]
		public void Register_OtherPropertyOfBuiltInType_ReplacesBuiltInDefault()
		{
			// Act
			DefaultBindableProperties.Register(BaseShellItem.IconProperty);

			// Assert
			Assert.That(DefaultBindableProperties.GetDefaultProperty<Tab>(), Is.SameAs(BaseShellItem.IconProperty));
		}

		[Test]
		public void RegisterForCommand_OtherParameterOfBuiltInType_ReplacesBuiltInPair()
		{
			// Act
			DefaultBindableProperties.RegisterForCommand((SearchBar.SearchCommandProperty, SearchBar.TextProperty));

			// Assert
			Assert.That(DefaultBindableProperties.GetCommandAndCommandParameterProperty<SearchBar>().CommandParameterProperty, Is.SameAs(SearchBar.TextProperty));
		}

		[Test]
		public void Register_PropertyDeclaredByAnotherType_LeavesBuiltInDefaults()
		{
			// Act
			DefaultBindableProperties.Register(Entry.PlaceholderProperty, SearchBar.TextProperty);

			// Assert
			Assert.Multiple(() =>
			{
				Assert.That(DefaultBindableProperties.GetDefaultProperty<Entry>(), Is.SameAs(Entry.TextProperty));
				Assert.That(DefaultBindableProperties.GetDefaultProperty<SearchBar>(), Is.SameAs(SearchBar.SearchCommandProperty));
			});
		}

		[Test]
		public void Register_PropertyOfABaseTypeOfShape_LeavesTheBuiltInDefaultsOfShapes()
		{
			// Act
			DefaultBindableProperties.Register(VisualElement.BackgroundProperty);

			// Assert
			Assert.Multiple(() =>
			{
				Assert.That(DefaultBindableProperties.GetDefaultProperty<Polygon>(), Is.SameAs(Polygon.PointsProperty));
				Assert.That(DefaultBindableProperties.GetDefaultProperty<Ellipse>(), Is.SameAs(Shape.FillProperty));
			});
		}

		[Test]
		public void RegisterForCommand_PropertyDeclaredByAnotherType_LeavesBuiltInPair()
		{
			// Act
			DefaultBindableProperties.RegisterForCommand((Button.CommandProperty, Button.TextProperty));

			// Assert
			Assert.That(DefaultBindableProperties.GetCommandAndCommandParameterProperty<Button>().CommandParameterProperty, Is.SameAs(Button.CommandParameterProperty));
		}

		[Test]
		public void RegisterForType_PropertyDeclaredByBaseType_AppliesToTypeAndItsSubclassesOnly()
		{
			// Act
			DefaultBindableProperties.Register<CustomEntry>(Entry.PlaceholderProperty);

			// Assert
			Assert.Multiple(() =>
			{
				Assert.That(DefaultBindableProperties.GetDefaultProperty<CustomEntry>(), Is.SameAs(Entry.PlaceholderProperty));
				Assert.That(DefaultBindableProperties.GetDefaultProperty<DerivedFromCustomEntry>(), Is.SameAs(Entry.PlaceholderProperty));
				Assert.That(DefaultBindableProperties.GetDefaultProperty<Entry>(), Is.SameAs(Entry.TextProperty));
			});
		}

		[Test]
		public void RegisterForType_SameTypeTwice_ReplacesDefaultProperty()
		{
			// Arrange
			DefaultBindableProperties.Register<CustomEntry>(Entry.PlaceholderProperty);

			// Act
			DefaultBindableProperties.Register<CustomEntry>(Entry.FontFamilyProperty);

			// Assert
			Assert.That(DefaultBindableProperties.GetDefaultProperty<CustomEntry>(), Is.SameAs(Entry.FontFamilyProperty));
		}

		[Test]
		public void RegisterForCommandForType_PropertiesDeclaredByBaseType_AppliesToTypeAndItsSubclassesOnly()
		{
			// Arrange
			DefaultBindableProperties.RegisterForCommand<DerivedViewWithCommand>(CustomViewWithCommand.CommandProperty, CustomViewWithCommand.CommandParameterProperty);

			// Act
			DefaultBindableProperties.RegisterForCommand<DerivedViewWithCommand>(CustomViewWithCommand.CommandProperty, CustomViewWithCommand.OtherParameterProperty);

			// Assert
			Assert.Multiple(() =>
			{
				Assert.That(DefaultBindableProperties.GetCommandAndCommandParameterProperty<DerivedViewWithCommand>(), Is.EqualTo((CustomViewWithCommand.CommandProperty, CustomViewWithCommand.OtherParameterProperty)));
				Assert.That(DefaultBindableProperties.GetCommandAndCommandParameterProperty<SubclassOfDerivedViewWithCommand>(), Is.EqualTo((CustomViewWithCommand.CommandProperty, CustomViewWithCommand.OtherParameterProperty)));
				Assert.That(DefaultBindableProperties.TryGetCommandAndCommandParameterProperty<CustomViewWithCommand>(out _, out _), Is.False);
			});
		}

		[Test]
		public void RegisterForCommandForType_BaseTypeOfBuiltInType_LeavesBuiltInPair()
		{
			// Act
			DefaultBindableProperties.RegisterForCommand<View>(CustomCard.CommandProperty, CustomCard.CommandParameterProperty);

			// Assert
			Assert.Multiple(() =>
			{
				Assert.That(DefaultBindableProperties.GetCommandAndCommandParameterProperty<CustomView>(), Is.EqualTo((CustomCard.CommandProperty, CustomCard.CommandParameterProperty)));
				Assert.That(DefaultBindableProperties.GetCommandAndCommandParameterProperty<SearchBar>(), Is.EqualTo((SearchBar.SearchCommandProperty, SearchBar.SearchCommandParameterProperty)));
			});
		}

		[Test]
		public void RegisterForType_NullProperty_ThrowsArgumentNullException()
		{
			// Act & Assert
			Assert.Multiple(() =>
			{
				Assert.Throws<ArgumentNullException>(() => DefaultBindableProperties.Register<CustomEntry>(null!));
				Assert.Throws<ArgumentNullException>(() => DefaultBindableProperties.RegisterForCommand<CustomEntry>(null!, Button.CommandParameterProperty));
				Assert.Throws<ArgumentNullException>(() => DefaultBindableProperties.RegisterForCommand<CustomEntry>(Button.CommandProperty, null!));
			});
		}

		[Test]
		public void Register_ClosedGenericType_DoesNotApplyToOtherTypeArguments()
		{
			// Act
			DefaultBindableProperties.Register(GenericView<int>.ValueProperty);

			// Assert
			Assert.Multiple(() =>
			{
				Assert.That(DefaultBindableProperties.GetDefaultProperty<GenericView<int>>(), Is.SameAs(GenericView<int>.ValueProperty));
				Assert.That(DefaultBindableProperties.TryGetDefaultProperty<GenericView<string>>(out _), Is.False);
			});
		}

		[TestCaseSource(nameof(BuiltInDefaultPropertyCases))]
		public void GetDefaultProperty_BuiltInType_ReturnsItsProperty(Func<BindableProperty> getDefaultProperty, BindableProperty expectedProperty)
		{
			// Act
			var defaultProperty = getDefaultProperty();

			// Assert
			Assert.That(defaultProperty, Is.SameAs(expectedProperty));
		}

		[TestCaseSource(nameof(BuiltInCommandPropertyCases))]
		public void GetCommandAndCommandParameterProperty_BuiltInType_ReturnsItsPair(Func<(BindableProperty, BindableProperty)> getCommandProperties, BindableProperty commandProperty, BindableProperty parameterProperty)
		{
			// Act
			var propertyPair = getCommandProperties();

			// Assert
			Assert.That(propertyPair, Is.EqualTo((commandProperty, parameterProperty)));
		}

		[TearDown]
		public override void TearDown()
		{
			DefaultBindableProperties.ClearRegistrations();

			base.TearDown();
		}

		static IEnumerable<TestCaseData> BuiltInDefaultPropertyCases()
		{
			yield return CreateBuiltInDefaultCase<ActivityIndicator>(ActivityIndicator.IsRunningProperty);
			yield return CreateBuiltInDefaultCase<BackButtonBehavior>(BackButtonBehavior.CommandProperty);
			yield return CreateBuiltInDefaultCase<BaseShellItem>(BaseShellItem.TitleProperty);
			yield return CreateBuiltInDefaultCase<Border>(Border.ContentProperty);
			yield return CreateBuiltInDefaultCase<BoxView>(BoxView.ColorProperty);
			yield return CreateBuiltInDefaultCase<Button>(Button.CommandProperty);
			yield return CreateBuiltInDefaultCase<CheckBox>(CheckBox.IsCheckedProperty);
			yield return CreateBuiltInDefaultCase<CollectionView>(CollectionView.ItemsSourceProperty);
			yield return CreateBuiltInDefaultCase<ContentPage>(Page.TitleProperty);
			yield return CreateBuiltInDefaultCase<ContentPresenter>(ContentPresenter.ContentProperty);
			yield return CreateBuiltInDefaultCase<ContentView>(ContentView.ContentProperty);
			yield return CreateBuiltInDefaultCase<DatePicker>(DatePicker.DateProperty);
			yield return CreateBuiltInDefaultCase<Editor>(Editor.TextProperty);
			yield return CreateBuiltInDefaultCase<Entry>(Entry.TextProperty);
#pragma warning disable CS0618 // Type or member is obsolete
			yield return CreateBuiltInDefaultCase<EntryCell>(EntryCell.TextProperty);
#pragma warning restore CS0618 // Type or member is obsolete
			yield return CreateBuiltInDefaultCase<FileImageSource>(FileImageSource.FileProperty);
#pragma warning disable CS0618 // Type or member is obsolete
			yield return CreateBuiltInDefaultCase<Frame>(Frame.ContentProperty);
#pragma warning restore CS0618 // Type or member is obsolete
			yield return CreateBuiltInDefaultCase<FlyoutPage>(FlyoutPage.IsPresentedProperty);
			yield return CreateBuiltInDefaultCase<GradientStop>(GradientStop.ColorProperty);
			yield return CreateBuiltInDefaultCase<GraphicsView>(GraphicsView.DrawableProperty);
			yield return CreateBuiltInDefaultCase<HtmlWebViewSource>(HtmlWebViewSource.HtmlProperty);
			yield return CreateBuiltInDefaultCase<Image>(Image.SourceProperty);
			yield return CreateBuiltInDefaultCase<ImageButton>(ImageButton.CommandProperty);
#pragma warning disable CS0618 // Type or member is obsolete
			yield return CreateBuiltInDefaultCase<ImageCell>(ImageCell.ImageSourceProperty);
#pragma warning restore CS0618 // Type or member is obsolete
			yield return CreateBuiltInDefaultCase<IndicatorView>(IndicatorView.ItemsSourceProperty);
			yield return CreateBuiltInDefaultCase<ItemsView>(ItemsView.ItemsSourceProperty);
			yield return CreateBuiltInDefaultCase<Label>(Label.TextProperty);
#pragma warning disable CS0618 // Type or member is obsolete
			yield return CreateBuiltInDefaultCase<ListView>(ListView.ItemsSourceProperty);
#pragma warning restore CS0618 // Type or member is obsolete
			yield return CreateBuiltInDefaultCase<Line>(Line.StrokeProperty);
			yield return CreateBuiltInDefaultCase<LongPressGestureRecognizer>(LongPressGestureRecognizer.CommandProperty);
			yield return CreateBuiltInDefaultCase<MenuFlyoutItem>(MenuFlyoutItem.TextProperty);
			yield return CreateBuiltInDefaultCase<MenuFlyoutSubItem>(MenuFlyoutSubItem.TextProperty);
			yield return CreateBuiltInDefaultCase<MenuItem>(MenuItem.TextProperty);
			yield return CreateBuiltInDefaultCase<MenuBarItem>(MenuBarItem.TextProperty);
			yield return CreateBuiltInDefaultCase<NavigationPage>(Page.TitleProperty);
			yield return CreateBuiltInDefaultCase<Page>(Page.TitleProperty);
			yield return CreateBuiltInDefaultCase<Path>(Path.DataProperty);
			yield return CreateBuiltInDefaultCase<Picker>(Picker.SelectedIndexProperty);
			yield return CreateBuiltInDefaultCase<Polygon>(Polygon.PointsProperty);
			yield return CreateBuiltInDefaultCase<Polyline>(Polyline.PointsProperty);
			yield return CreateBuiltInDefaultCase<ProgressBar>(ProgressBar.ProgressProperty);
			yield return CreateBuiltInDefaultCase<ReorderableItemsView>(ReorderableItemsView.ItemsSourceProperty);
			yield return CreateBuiltInDefaultCase<RadioButton>(RadioButton.IsCheckedProperty);
			yield return CreateBuiltInDefaultCase<RefreshView>(RefreshView.CommandProperty);
			yield return CreateBuiltInDefaultCase<SearchBar>(SearchBar.SearchCommandProperty);
			yield return CreateBuiltInDefaultCase<SearchHandler>(SearchHandler.CommandProperty);
			yield return CreateBuiltInDefaultCase<Shadow>(Shadow.BrushProperty);
			yield return CreateBuiltInDefaultCase<Shape>(Shape.FillProperty);
			yield return CreateBuiltInDefaultCase<ShellContentQueryParameter>(ShellContentQueryParameter.ValueProperty);
			yield return CreateBuiltInDefaultCase<Slider>(Slider.ValueProperty);
			yield return CreateBuiltInDefaultCase<SolidColorBrush>(SolidColorBrush.ColorProperty);
			yield return CreateBuiltInDefaultCase<Span>(Span.TextProperty);
			yield return CreateBuiltInDefaultCase<Stepper>(Stepper.ValueProperty);
			yield return CreateBuiltInDefaultCase<StreamImageSource>(StreamImageSource.StreamProperty);
			yield return CreateBuiltInDefaultCase<SwipeGestureRecognizer>(SwipeGestureRecognizer.CommandProperty);
			yield return CreateBuiltInDefaultCase<SwipeItem>(SwipeItem.CommandProperty);
			yield return CreateBuiltInDefaultCase<Switch>(Switch.IsToggledProperty);
			yield return CreateBuiltInDefaultCase<SwipeItemView>(SwipeItemView.ContentProperty);
			yield return CreateBuiltInDefaultCase<SwipeView>(SwipeView.ContentProperty);
#pragma warning disable CS0618 // Type or member is obsolete
			yield return CreateBuiltInDefaultCase<SwitchCell>(SwitchCell.OnProperty);
#pragma warning restore CS0618 // Type or member is obsolete
			yield return CreateBuiltInDefaultCase<TabbedPage>(Page.TitleProperty);
			yield return CreateBuiltInDefaultCase<TableRoot>(TableRoot.TitleProperty);
			yield return CreateBuiltInDefaultCase<TableSection>(TableSection.TitleProperty);
			yield return CreateBuiltInDefaultCase<TableSectionBase>(TableSectionBase.TitleProperty);
			yield return CreateBuiltInDefaultCase<TapGestureRecognizer>(TapGestureRecognizer.CommandProperty);
			yield return CreateBuiltInDefaultCase<TemplatedPage>(Page.TitleProperty);
#pragma warning disable CS0618 // Type or member is obsolete
			yield return CreateBuiltInDefaultCase<TextCell>(TextCell.TextProperty);
#pragma warning restore CS0618 // Type or member is obsolete
			yield return CreateBuiltInDefaultCase<TemplatedView>(TemplatedView.ControlTemplateProperty);
			yield return CreateBuiltInDefaultCase<TitleBar>(TitleBar.TitleProperty);
			yield return CreateBuiltInDefaultCase<TimePicker>(TimePicker.TimeProperty);
			yield return CreateBuiltInDefaultCase<ToolbarItem>(ToolbarItem.CommandProperty);
			yield return CreateBuiltInDefaultCase<UriImageSource>(UriImageSource.UriProperty);
			yield return CreateBuiltInDefaultCase<UrlWebViewSource>(UrlWebViewSource.UrlProperty);
			yield return CreateBuiltInDefaultCase<WebView>(WebView.SourceProperty);
			yield return CreateBuiltInDefaultCase<Window>(Window.PageProperty);
		}

		static IEnumerable<TestCaseData> BuiltInCommandPropertyCases()
		{
			yield return CreateBuiltInCommandCase<BackButtonBehavior>(BackButtonBehavior.CommandProperty, BackButtonBehavior.CommandParameterProperty);
			yield return CreateBuiltInCommandCase<Button>(Button.CommandProperty, Button.CommandParameterProperty);
			yield return CreateBuiltInCommandCase<CheckBox>(CheckBox.CommandProperty, CheckBox.CommandParameterProperty);
			yield return CreateBuiltInCommandCase<Editor>(Editor.ReturnCommandProperty, Editor.ReturnCommandParameterProperty);
			yield return CreateBuiltInCommandCase<Entry>(Entry.ReturnCommandProperty, Entry.ReturnCommandParameterProperty);
#pragma warning disable CS0618 // Type or member is obsolete
			yield return CreateBuiltInCommandCase<TextCell>(TextCell.CommandProperty, TextCell.CommandParameterProperty);
#pragma warning restore CS0618 // Type or member is obsolete
			yield return CreateBuiltInCommandCase<ImageButton>(ImageButton.CommandProperty, ImageButton.CommandParameterProperty);
			yield return CreateBuiltInCommandCase<LongPressGestureRecognizer>(LongPressGestureRecognizer.CommandProperty, LongPressGestureRecognizer.CommandParameterProperty);
			yield return CreateBuiltInCommandCase<MenuItem>(MenuItem.CommandProperty, MenuItem.CommandParameterProperty);
			yield return CreateBuiltInCommandCase<RefreshView>(RefreshView.CommandProperty, RefreshView.CommandParameterProperty);
			yield return CreateBuiltInCommandCase<SearchBar>(SearchBar.SearchCommandProperty, SearchBar.SearchCommandParameterProperty);
			yield return CreateBuiltInCommandCase<SearchHandler>(SearchHandler.CommandProperty, SearchHandler.CommandParameterProperty);
			yield return CreateBuiltInCommandCase<SelectableItemsView>(SelectableItemsView.SelectionChangedCommandProperty, SelectableItemsView.SelectionChangedCommandParameterProperty);
			yield return CreateBuiltInCommandCase<SwipeGestureRecognizer>(SwipeGestureRecognizer.CommandProperty, SwipeGestureRecognizer.CommandParameterProperty);
			yield return CreateBuiltInCommandCase<SwipeItemView>(SwipeItemView.CommandProperty, SwipeItemView.CommandParameterProperty);
			yield return CreateBuiltInCommandCase<TapGestureRecognizer>(TapGestureRecognizer.CommandProperty, TapGestureRecognizer.CommandParameterProperty);
		}

		static TestCaseData CreateBuiltInDefaultCase<TBindable>(BindableProperty expectedProperty) where TBindable : BindableObject =>
			new TestCaseData((Func<BindableProperty>)DefaultBindableProperties.GetDefaultProperty<TBindable>, expectedProperty)
				.SetArgDisplayNames(typeof(TBindable).Name);

		static TestCaseData CreateBuiltInCommandCase<TBindable>(BindableProperty commandProperty, BindableProperty parameterProperty) where TBindable : BindableObject =>
			new TestCaseData((Func<(BindableProperty, BindableProperty)>)DefaultBindableProperties.GetCommandAndCommandParameterProperty<TBindable>, commandProperty, parameterProperty)
				.SetArgDisplayNames(typeof(TBindable).Name);

		static IEnumerable<TestCaseData> DefaultPropertyCases()
		{
			yield return CreateDefaultPropertyCase<LongPressGestureRecognizer>(LongPressGestureRecognizer.CommandProperty);
			yield return CreateDefaultPropertyCase<Path>(Path.DataProperty);
			yield return CreateDefaultPropertyCase<Polygon>(Polygon.PointsProperty);
			yield return CreateDefaultPropertyCase<Polyline>(Polyline.PointsProperty);
			yield return CreateDefaultPropertyCase<Line>(Shape.StrokeProperty);
			yield return CreateDefaultPropertyCase<CustomShape>(Shape.FillProperty);
			yield return CreateDefaultPropertyCase<Ellipse>(Shape.FillProperty);
			yield return CreateDefaultPropertyCase<Rectangle>(Shape.FillProperty);
			yield return CreateDefaultPropertyCase<RoundRectangle>(Shape.FillProperty);
			yield return CreateDefaultPropertyCase<CustomShellItem>(BaseShellItem.TitleProperty);
			yield return CreateDefaultPropertyCase<ShellContent>(BaseShellItem.TitleProperty);
			yield return CreateDefaultPropertyCase<ShellSection>(BaseShellItem.TitleProperty);
			yield return CreateDefaultPropertyCase<ShellItem>(BaseShellItem.TitleProperty);
			yield return CreateDefaultPropertyCase<Tab>(BaseShellItem.TitleProperty);
			yield return CreateDefaultPropertyCase<TabBar>(BaseShellItem.TitleProperty);
			yield return CreateDefaultPropertyCase<FlyoutItem>(BaseShellItem.TitleProperty);
			yield return CreateDefaultPropertyCase<ShellContentQueryParameter>(ShellContentQueryParameter.ValueProperty);
		}

		static IEnumerable<TestCaseData> CommandPropertyCases()
		{
			yield return CreateCommandCase<CheckBox>(CheckBox.CommandProperty, CheckBox.CommandParameterProperty);
			yield return CreateCommandCase<SearchBar>(SearchBar.SearchCommandProperty, SearchBar.SearchCommandParameterProperty);
			yield return CreateCommandCase<SearchHandler>(SearchHandler.CommandProperty, SearchHandler.CommandParameterProperty);
			yield return CreateCommandCase<BackButtonBehavior>(BackButtonBehavior.CommandProperty, BackButtonBehavior.CommandParameterProperty);
			yield return CreateCommandCase<CollectionView>(SelectableItemsView.SelectionChangedCommandProperty, SelectableItemsView.SelectionChangedCommandParameterProperty);
			yield return CreateCommandCase<LongPressGestureRecognizer>(LongPressGestureRecognizer.CommandProperty, LongPressGestureRecognizer.CommandParameterProperty);
		}

		static IEnumerable<TestCaseData> StringPathCommandCases()
		{
			yield return CreateStringPathCommandCase<CheckBox>(CheckBox.CommandProperty, CheckBox.CommandParameterProperty);
			yield return CreateStringPathCommandCase<SearchBar>(SearchBar.SearchCommandProperty, SearchBar.SearchCommandParameterProperty);
			yield return CreateStringPathCommandCase<SearchHandler>(SearchHandler.CommandProperty, SearchHandler.CommandParameterProperty);
			yield return CreateStringPathCommandCase<BackButtonBehavior>(BackButtonBehavior.CommandProperty, BackButtonBehavior.CommandParameterProperty);
			yield return CreateStringPathCommandCase<CollectionView>(SelectableItemsView.SelectionChangedCommandProperty, SelectableItemsView.SelectionChangedCommandParameterProperty);
			yield return CreateStringPathCommandCase<LongPressGestureRecognizer>(LongPressGestureRecognizer.CommandProperty, LongPressGestureRecognizer.CommandParameterProperty);
		}

		static TestCaseData CreateDefaultPropertyCase<TBindable>(BindableProperty expectedProperty) where TBindable : BindableObject, new() =>
			new TestCaseData((Func<BindableObject>)(static () => new TBindable().Bind(nameof(RegistrationViewModel.Value))), expectedProperty)
				.SetArgDisplayNames(typeof(TBindable).Name);

		static TestCaseData CreateCommandCase<TBindable>(BindableProperty commandProperty, BindableProperty parameterProperty) where TBindable : BindableObject, new() =>
			new TestCaseData(
					(Func<BindableObject>)(static () => new TBindable().BindCommand(
						static (RegistrationViewModel vm) => vm.Command,
						parameterGetter: static (RegistrationViewModel vm) => vm.Value)),
					commandProperty,
					parameterProperty)
				.SetArgDisplayNames(typeof(TBindable).Name);

		static TestCaseData CreateStringPathCommandCase<TBindable>(BindableProperty commandProperty, BindableProperty parameterProperty) where TBindable : BindableObject, new() =>
			new TestCaseData(
					(Func<BindableObject>)(static () => new TBindable().BindCommand(nameof(RegistrationViewModel.Command), parameterPath: nameof(RegistrationViewModel.Value))),
					commandProperty,
					parameterProperty)
				.SetArgDisplayNames(typeof(TBindable).Name);
	}
}

namespace CommunityToolkit.Maui.Markup.UnitTests.DefaultBindablePropertiesViews // This namespace simulates derived controls defined in a separate app, for use in the tests in this file only
{
	// These usings are placed here to avoid ambiguities

	class DerivedFromBoxView : BoxView
	{
	}

	class DerivedFromButton : Button
	{
	}

	class CustomView : View
	{
	}

	class CustomViewWithText : View
	{
		public static readonly BindableProperty TextProperty = BindableProperty.Create(nameof(Text), typeof(string), typeof(CustomViewWithText));

		public static readonly BindableProperty DetailProperty = BindableProperty.Create(nameof(Detail), typeof(string), typeof(CustomViewWithText));

		public string Text
		{
			get => (string)GetValue(TextProperty);
			set => SetValue(TextProperty, value);
		}

		public string Detail
		{
			get => (string)GetValue(DetailProperty);
			set => SetValue(DetailProperty, value);
		}
	}

	class CustomViewWithCommand : View
	{
		public static readonly BindableProperty CommandProperty = BindableProperty.Create(nameof(Command), typeof(ICommand), typeof(CustomViewWithCommand));
		public static readonly BindableProperty CommandParameterProperty = BindableProperty.Create(nameof(CommandParameter), typeof(object), typeof(CustomViewWithCommand));
		public static readonly BindableProperty OtherParameterProperty = BindableProperty.Create("OtherParameter", typeof(object), typeof(CustomViewWithCommand));

		public ICommand Command
		{
			get => (ICommand)GetValue(CommandProperty);
			set => SetValue(CommandProperty, value);
		}

		public object CommandParameter
		{
			get => GetValue(CommandParameterProperty);
			set => SetValue(CommandParameterProperty, value);
		}
	}

	class DerivedViewWithCommand : CustomViewWithCommand
	{
	}

	class SubclassOfDerivedViewWithCommand : DerivedViewWithCommand
	{
	}

	class CustomEntry : Entry
	{
	}

	class DerivedFromCustomEntry : CustomEntry
	{
	}

	class CustomShape : Shape
	{
		public override Microsoft.Maui.Graphics.PathF GetPath() => new();
	}

	class CustomShellItem : BaseShellItem
	{
	}

	class CustomMultiPage : MultiPage<ContentPage>
	{
		protected override ContentPage CreateDefault(object item) => new();
	}

	class CustomCard : View
	{
		public static readonly BindableProperty CommandProperty = BindableProperty.Create("Command", typeof(ICommand), typeof(CustomCard));
		public static readonly BindableProperty CommandParameterProperty = BindableProperty.Create("CommandParameter", typeof(object), typeof(CustomCard));
	}

	class GenericView<T> : View
	{
		public static readonly BindableProperty ValueProperty = BindableProperty.Create("Value", typeof(T), typeof(GenericView<T>));
	}

	class RegistrationViewModel
	{
		public ICommand Command { get; init; } = new Command(static () => { });

		public string Value { get; } = "value";
	}
}