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

		[Test]
		public void GetDefaultBindablePropertyForDerivedType()
			=> Assert.That(DefaultBindableProperties.GetDefaultProperty<DerivedFromBoxView>(), Is.Not.Null);

		[Test]
		public void GetDefaultBindablePropertyForUnsupportedType()
			=> Assert.Throws<ArgumentException>(
				() => DefaultBindableProperties.GetDefaultProperty<CustomView>(),
				"No default bindable property is registered for BindableObject type XamarinFormsMarkupUnitTestsDefaultBindablePropertiesViews.CustomView" +
				"\r\nEither specify a property when calling Bind() or register a default bindable property for this BindableObject type");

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
			=> Assert.Throws<ArgumentException>(
				() => DefaultBindableProperties.GetDefaultProperty<CustomView>(),
				"No command + command parameter properties are registered for BindableObject type XamarinFormsMarkupUnitTestsDefaultBindablePropertiesViews.CustomView" +
				"\r\nRegister command + command parameter properties for this BindableObject type");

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
		public void BindCommand_Typed_BindsCommandAndCommandParameter(Func<RegistrationViewModel, BindableObject> createBoundObject, BindableProperty commandProperty, BindableProperty parameterProperty)
		{
			// Arrange
			var viewModel = new RegistrationViewModel();

			// Act
			var bindable = createBoundObject(viewModel);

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
		public void GetDefaultProperty_TitleBar_KeepsControlTemplate()
		{
			// Act
			var defaultProperty = DefaultBindableProperties.GetDefaultProperty<TitleBar>();

			// Assert
			Assert.That(defaultProperty, Is.SameAs(TemplatedView.ControlTemplateProperty));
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
		public void RegisterForCommandForType_PropertiesDeclaredByBaseType_AppliesToTypeOnly()
		{
			// Arrange
			DefaultBindableProperties.RegisterForCommand<DerivedViewWithCommand>(CustomViewWithCommand.CommandProperty, CustomViewWithCommand.CommandParameterProperty);

			// Act
			DefaultBindableProperties.RegisterForCommand<DerivedViewWithCommand>(CustomViewWithCommand.CommandProperty, CustomViewWithCommand.OtherParameterProperty);

			// Assert
			Assert.Multiple(() =>
			{
				Assert.That(DefaultBindableProperties.GetCommandAndCommandParameterProperty<DerivedViewWithCommand>().CommandParameterProperty, Is.SameAs(CustomViewWithCommand.OtherParameterProperty));
				Assert.That(DefaultBindableProperties.TryGetCommandAndCommandParameterProperty<CustomViewWithCommand>(out _, out _), Is.False);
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
			yield return CreateCommandCase<LongPressGestureRecognizer>(LongPressGestureRecognizer.CommandProperty, LongPressGestureRecognizer.CommandParameterProperty);
		}

		static IEnumerable<TestCaseData> StringPathCommandCases()
		{
			yield return CreateStringPathCommandCase<CheckBox>(CheckBox.CommandProperty, CheckBox.CommandParameterProperty);
			yield return CreateStringPathCommandCase<SearchBar>(SearchBar.SearchCommandProperty, SearchBar.SearchCommandParameterProperty);
			yield return CreateStringPathCommandCase<SearchHandler>(SearchHandler.CommandProperty, SearchHandler.CommandParameterProperty);
			yield return CreateStringPathCommandCase<BackButtonBehavior>(BackButtonBehavior.CommandProperty, BackButtonBehavior.CommandParameterProperty);
			yield return CreateStringPathCommandCase<LongPressGestureRecognizer>(LongPressGestureRecognizer.CommandProperty, LongPressGestureRecognizer.CommandParameterProperty);
		}

		static TestCaseData CreateDefaultPropertyCase<TBindable>(BindableProperty expectedProperty) where TBindable : BindableObject, new() =>
			new TestCaseData((Func<BindableObject>)(static () => new TBindable().Bind(nameof(RegistrationViewModel.Value))), expectedProperty)
				.SetArgDisplayNames(typeof(TBindable).Name);

		static TestCaseData CreateCommandCase<TBindable>(BindableProperty commandProperty, BindableProperty parameterProperty) where TBindable : BindableObject, new() =>
			new TestCaseData(
					(Func<RegistrationViewModel, BindableObject>)(static viewModel => new TBindable().BindCommand(
						static (RegistrationViewModel vm) => vm.Command,
						source: viewModel,
						parameterGetter: static (RegistrationViewModel vm) => vm.Value,
						parameterSource: viewModel)),
					commandProperty,
					parameterProperty)
				.SetArgDisplayNames(typeof(TBindable).Name);

		static TestCaseData CreateStringPathCommandCase<TBindable>(BindableProperty commandProperty, BindableProperty parameterProperty) where TBindable : BindableObject, new() =>
			new TestCaseData(
					(Func<BindableObject>)(static () => new TBindable().BindCommand(nameof(RegistrationViewModel.Command), parameterPath: nameof(RegistrationViewModel.Value))),
					commandProperty,
					parameterProperty)
				.SetArgDisplayNames(typeof(TBindable).Name);

		[TearDown]
		public override void TearDown()
		{
			DefaultBindableProperties.Unregister<CustomViewWithText>();
			DefaultBindableProperties.Unregister<CustomEntry>();
			DefaultBindableProperties.Unregister<GenericView<int>>();
			DefaultBindableProperties.UnregisterForCommand<CustomViewWithCommand>();
			DefaultBindableProperties.UnregisterForCommand<DerivedViewWithCommand>();

			base.TearDown();
		}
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

	class GenericView<T> : View
	{
		public static readonly BindableProperty ValueProperty = BindableProperty.Create("Value", typeof(T), typeof(GenericView<T>));
	}

	class RegistrationViewModel
	{
		public ICommand Command { get; } = new Command(static () => { });

		public string Value { get; } = "value";
	}
}