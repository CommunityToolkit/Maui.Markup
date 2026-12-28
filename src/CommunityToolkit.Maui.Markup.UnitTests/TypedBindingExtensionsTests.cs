#pragma warning disable MCTM008, MCTM010 // These tests run the bindings that the analyzer reports, to prove what they do at run time
using System.ComponentModel;
using System.Globalization;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using CommunityToolkit.Maui.Converters;
using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;
using Switch = Microsoft.Maui.Controls.Switch;

namespace CommunityToolkit.Maui.Markup.UnitTests;

[TestFixture]
class TypedBindingExtensionsTests : BaseMarkupTestFixture
{
	static readonly IReadOnlyDictionary<string, Color> colors = typeof(Colors)
		.GetFields(BindingFlags.Static | BindingFlags.Public)
		.ToDictionary(c => c.Name, c => (Color)(c.GetValue(null) ?? throw new InvalidOperationException()));

	ViewModel? viewModel;

	[SetUp]
	public override void Setup()
	{
		base.Setup();
		viewModel = new ViewModel();
		Thread.CurrentThread.CurrentCulture = Thread.CurrentThread.CurrentUICulture = CultureInfo.InvariantCulture;
	}

	[TearDown]
	public override void TearDown()
	{
		viewModel = null;
		base.TearDown();
	}

	[Test]
	public void BindCommandSupportsParameterGetterWithoutHandlers()
	{
		var button = new Button
		{
			BindingContext = viewModel
		};

		button.BindCommand<Button, ViewModel, object?, Color>(
			vm => vm.Command,
			[
				(vm => vm, nameof(ViewModel.Command))
			],
			parameterGetter: _ => Colors.Black);

		BindingHelpers.AssertTypedBindingExists(button, Button.CommandParameterProperty, BindingMode.OneTime, viewModel);
		Assert.That(button.CommandParameter, Is.EqualTo(Colors.Black));
	}

	[Test]
	public void BindCommandSupportsExplicitParameterBindingModeWithoutHandlers()
	{
		var button = new Button
		{
			BindingContext = viewModel
		};

		button.BindCommand<Button, ViewModel, object?, Color>(
			vm => vm.Command,
			[
				(vm => vm, nameof(ViewModel.Command))
			],
			parameterGetter: _ => Colors.Black,
			parameterBindingMode: BindingMode.OneWay);

		BindingHelpers.AssertTypedBindingExists(button, Button.CommandParameterProperty, BindingMode.OneWay, viewModel);
		Assert.That(button.CommandParameter, Is.EqualTo(Colors.Black));
	}

	[Test]
	public void BindCommandParameterGetterWithoutHandlersDoesNotThrowForNullPath()
	{
		var button = new Button
		{
			BindingContext = new NestedViewModel()
		};

		Assert.DoesNotThrow(() => button.BindCommand<Button, NestedViewModel, NestedViewModel, Guid>(
			vm => vm.Command,
			[
				(vm => vm, nameof(ViewModel.Command))
			],
			parameterGetter: vm => vm.Model!.Id));

		BindingHelpers.AssertTypedBindingExists(button, Button.CommandParameterProperty, BindingMode.OneTime, button.BindingContext);
		Assert.That(button.CommandParameter, Is.Null);
	}

	[Test]
	public void BindCommandParameterSetterWithoutHandlersThrows()
	{
		var button = new Button
		{
			BindingContext = viewModel
		};

		var exception = Assert.Throws<ArgumentNullException>(() => button.BindCommand<Button, ViewModel, ViewModel, Guid>(
			vm => vm.Command,
			[
				(vm => vm, nameof(ViewModel.Command))
			],
			parameterGetter: vm => vm.Id,
			parameterSetter: static (_, _) => { }));

		Assert.That(exception?.ParamName, Is.EqualTo("parameterHandlers"));
	}

	[Test]
	public void BindCommandWithHandlersOverloadBindsCommandProperty()
	{
		ArgumentNullException.ThrowIfNull(viewModel);

		var button = new Button
		{
			BindingContext = viewModel
		};

		button.BindCommand<Button, ViewModel>(
			static vm => vm.Command,
			[
				(static vm => vm, nameof(ViewModel.Command))
			]);

		BindingHelpers.AssertTypedBindingExists(button, Button.CommandProperty, BindingMode.OneWay, viewModel);

		Assert.Multiple(() =>
		{
			Assert.That(button.Command, Is.EqualTo(viewModel.Command));
			Assert.That(BindingHelpers.GetTypedBinding(button, Button.CommandParameterProperty), Is.Null);
		});
	}

	[Test]
	public void BindWithEmptyHandlersThrowsInvalidOperationException()
	{
		var label = new Label();

		Assert.Throws<InvalidOperationException>(() => label.Bind<Label, ViewModel, double>(
			Label.HeightRequestProperty,
			static vm => vm.HeightRequest,
			[]));
	}

	[Test]
	public void BindWithWhitespaceHandlerNameThrowsInvalidOperationException()
	{
		var label = new Label();

		Assert.Throws<InvalidOperationException>(() => label.Bind<Label, ViewModel, double>(
			Label.HeightRequestProperty,
			static vm => vm.HeightRequest,
			[
				(static vm => vm, "  ")
			]));
	}

	[Test]
	public void MethodCallGetterThrowsInvalidOperationException()
	{
		var label = new Label();

		Assert.Throws<InvalidOperationException>(() => label.Bind(Label.TextProperty, static (ViewModel vm) => vm.ToString()));
	}

	[Test]
	public void IdentityGetterBindsTheBindingContextAndFollowsItsChanges()
	{
		// Arrange
		var nextViewModel = new ViewModel();
		var button = new Button();

		// Act
		button.Bind(Button.CommandParameterProperty, static (ViewModel vm) => vm);

		// Assert
		Assert.That(button.CommandParameter, Is.Null);

		// Act
		button.BindingContext = viewModel;

		// Assert
		Assert.That(button.CommandParameter, Is.SameAs(viewModel));

		// Act
		button.BindingContext = nextViewModel;

		// Assert
		Assert.That(button.CommandParameter, Is.SameAs(nextViewModel));
	}

	[Test]
	public void IdentityGetterWithSourceBindsTheSource()
	{
		// Arrange
		var button = new Button { BindingContext = new ViewModel() };

		// Act
		button.Bind(Button.CommandParameterProperty, static (ViewModel vm) => vm, source: viewModel);

		// Assert
		Assert.That(button.CommandParameter, Is.SameAs(viewModel));
	}

	[Test]
	public void IdentityGetterWithConvertConvertsTheBindingContext()
	{
		// Arrange
		var label = new Label { BindingContext = viewModel };

		// Act
		label.Bind(Label.TextProperty, static (ViewModel vm) => vm, convert: static (ViewModel? vm) => $"Id: {vm?.Id}");

		// Assert
		Assert.That(label.Text, Is.EqualTo($"Id: {viewModel?.Id}"));
	}

	[Test]
	public void IdentityGetterBehavesLikeXamlSelfBindingForEveryModeThatWritesBack(
		[Values(BindingMode.Default, BindingMode.TwoWay, BindingMode.OneWayToSource)] BindingMode mode,
		[Values] bool isConverted)
	{
		// Arrange
		Func<string?, string> addPrefix = static text => $"#{text}";
		var shownText = (mode, isConverted) switch
		{
			(BindingMode.OneWayToSource, _) => string.Empty,
			(_, true) => "#First",
			_ => "First"
		};
		var xamlEntry = new Entry { BindingContext = "First" };
		var entry = new Entry { BindingContext = "First" };
		xamlEntry.SetBinding(Entry.TextProperty, new Binding(Binding.SelfPath, mode, converter: isConverted ? new FuncConverter<string, string>(addPrefix) : null));

		// Act
		if (isConverted)
		{
			entry.Bind(Entry.TextProperty, static (string text) => text, mode: mode, convert: addPrefix);
		}
		else
		{
			entry.Bind(Entry.TextProperty, static (string text) => text, mode: mode);
		}

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(entry.Text ?? string.Empty, Is.EqualTo(shownText));
			Assert.That(entry.Text, Is.EqualTo(xamlEntry.Text));
		});

		// Act
		((ITextInput)xamlEntry).Text = "Typed";
		((ITextInput)entry).Text = "Typed";

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(entry.Text, Is.EqualTo("Typed"));
			Assert.That(entry.Text, Is.EqualTo(xamlEntry.Text));
			Assert.That(entry.BindingContext, Is.EqualTo("First"));
			Assert.That(xamlEntry.BindingContext, Is.EqualTo("First"));
		});

		// Act
		xamlEntry.BindingContext = "Second";
		entry.BindingContext = "Second";

		// Assert
		Assert.That(entry.Text, Is.EqualTo(xamlEntry.Text));
	}

	[Test]
	public void IdentityGetterInDataTemplatePassesTheItemToThePageViewModelCommand()
	{
		// Arrange
		var template = new DataTemplate(() => new Button()
			.BindCommand(
				static (ViewModel vm) => vm.Command,
				source: viewModel,
				parameterGetter: static (string item) => item));
		var button = (Button)template.CreateContent();

		// Act
		button.BindingContext = "First";

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(button.Command, Is.SameAs(viewModel?.Command));
			Assert.That(button.CommandParameter, Is.EqualTo("First"));
		});

		// Act
		button.BindingContext = "Second";

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(button.Command, Is.SameAs(viewModel?.Command));
			Assert.That(button.CommandParameter, Is.EqualTo("Second"));
		});
	}

	[Test]
	public void IdentityGetterWithSetterThrowsInvalidOperationException()
	{
		// Arrange
		var button = new Button();

		// Act & Assert
		Assert.Multiple(() =>
		{
			var exception = Assert.Throws<InvalidOperationException>(() => button.Bind(
				Button.CommandParameterProperty,
				static (ViewModel vm) => vm,
				static (_, _) => { }));
			Assert.That(exception?.Message, Does.Contain("no member to write back to"));
			Assert.Throws<InvalidOperationException>(() => button.Bind(
				Button.CommandParameterProperty,
				static (ViewModel vm) => (object)vm,
				static (_, _) => { }));
			Assert.Throws<InvalidOperationException>(() => button.Bind(
				Button.CommandParameterProperty,
				static (ViewModel vm) => vm,
				static (_, _) => { },
				converter: new FuncConverter<ViewModel, string>(static vm => vm?.ToString() ?? string.Empty),
				converterParameter: "parameter",
				targetNullValue: string.Empty));
			Assert.Throws<InvalidOperationException>(() => button.BindCommand(
				static (ViewModel vm) => vm.Command,
				parameterGetter: static (ViewModel vm) => vm,
				parameterSetter: static (_, _) => { }));
		});
	}

	[Test]
	public void ConstantLiteralGetterThrowsInvalidOperationException()
	{
		var label = new Label();

		Assert.Throws<InvalidOperationException>(() => label.Bind(Label.HeightRequestProperty, static (ViewModel _) => 12.0));
	}

	[Test]
	public void NegationGetterThrowsInvalidOperationException()
	{
		var label = new Label();

		Assert.Throws<InvalidOperationException>(() => label.Bind(Label.HeightRequestProperty, static (ViewModel vm) => -vm.HeightRequest));
	}

	[Test]
	public void CapturedValueTypedBindingWithSetterThrowsInvalidOperationException()
	{
		var label = new Label();

		Assert.Throws<InvalidOperationException>(() => label.Bind(
			Label.TextColorProperty,
			static (ViewModel _) => Colors.Red,
			static (viewModel, color) => viewModel.TextColor = color));
	}

	[Test]
	public void CapturedLocalVariableBindingEvaluatesGetterAgainstCapturedValue()
	{
		var capturedViewModel = new ViewModel
		{
			HeightRequest = 123
		};

		var label = new Label
		{
			BindingContext = viewModel
		}.Bind(Label.HeightRequestProperty, (ViewModel _) => capturedViewModel.HeightRequest);

		Assert.That(label.HeightRequest, Is.EqualTo(123));
	}

	[Test]
	public void StaticMemberGetterBindingEvaluatesGetterAsCapturedValue()
	{
		var label = new Label
		{
			BindingContext = viewModel
		}.Bind(Label.TextColorProperty, static (ViewModel _) => Colors.Fuchsia);

		Assert.That(label.TextColor, Is.EqualTo(Colors.Fuchsia));
	}

	[Test]
	public void BoxingConversionGetterWatchesTheMember()
	{
		// Arrange
		ArgumentNullException.ThrowIfNull(viewModel);

		var label = new Label
		{
			BindingContext = viewModel
		};

		// Act
		label.Bind<Label, ViewModel, object>(Label.HeightRequestProperty, static vm => vm.HeightRequest);

		// Assert
		Assert.That(label.HeightRequest, Is.EqualTo(ViewModel.DefaultHeightRequest));

		// Act
		viewModel.HeightRequest = 42;

		// Assert
		Assert.That(label.HeightRequest, Is.EqualTo(42));
	}

	[Test]
	public void CheckedConversionGetterWatchesTheMember()
	{
		// Arrange
		ArgumentNullException.ThrowIfNull(viewModel);

		var label = new Label
		{
			BindingContext = viewModel
		};

		// Act
		label.Bind<Label, ViewModel, long>(Label.HeightRequestProperty, static vm => checked((long)vm.HeightRequest));

		// Assert
		Assert.That(label.HeightRequest, Is.EqualTo(ViewModel.DefaultHeightRequest));

		// Act
		viewModel.HeightRequest = 42;

		// Assert
		Assert.That(label.HeightRequest, Is.EqualTo(42));
	}

	[Test]
	public void BindWithHandlersWithoutConversionSetsTargetValue()
	{
		var label = new Label
		{
			BindingContext = viewModel
		}.Bind<Label, ViewModel, double, double>(
			Label.HeightRequestProperty,
			static vm => vm.HeightRequest,
			[
				(static vm => vm, nameof(ViewModel.HeightRequest))
			],
			convert: null);

		Assert.That(label.HeightRequest, Is.EqualTo(ViewModel.DefaultHeightRequest));
	}

	[Test]
	public void BindWithHandlersAndFuncConversionConvertsTargetValue()
	{
		ArgumentNullException.ThrowIfNull(viewModel);

		var label = new Label
		{
			BindingContext = viewModel
		}.Bind<Label, ViewModel, double, double>(
			Label.HeightRequestProperty,
			static vm => vm.HeightRequest,
			[
				(static vm => vm, nameof(ViewModel.HeightRequest))
			],
			static (vm, height) => vm.HeightRequest = height,
			BindingMode.TwoWay,
			convert: static height => height / 2);

		Assert.That(label.HeightRequest, Is.EqualTo(ViewModel.DefaultHeightRequest / 2));

		label.HeightRequest = 100;

		Assert.That(viewModel.HeightRequest, Is.EqualTo(ViewModel.DefaultHeightRequest));
	}

	[Test]
	public void BindWithHandlersAndFuncTwoWayConversionWritesBackConvertedValue()
	{
		ArgumentNullException.ThrowIfNull(viewModel);

		var slider = new Slider
		{
			BindingContext = viewModel,
			Maximum = 100
		}.Bind<Slider, ViewModel, double, double>(
			Slider.ValueProperty,
			static vm => vm.Percentage,
			[
				(static vm => vm, nameof(ViewModel.Percentage))
			],
			static (vm, percentage) => vm.Percentage = percentage,
			BindingMode.TwoWay,
			convert: static percentage => percentage * 4,
			convertBack: static value => value / 4);

		Assert.That(slider.Value, Is.EqualTo(ViewModel.DefaultPercentage * 4));

		slider.Value = 3;

		Assert.That(viewModel.Percentage, Is.EqualTo(0.75));

		viewModel.Percentage = 0.25;

		Assert.That(slider.Value, Is.EqualTo(1));
	}

	[Test]
	public void BindWithHandlersAndConvertBackOnlyWritesBackConvertedValue()
	{
		ArgumentNullException.ThrowIfNull(viewModel);

		var slider = new Slider
		{
			BindingContext = viewModel,
			Maximum = 100
		}.Bind<Slider, ViewModel, double, double>(
			Slider.ValueProperty,
			static vm => vm.Percentage,
			[
				(static vm => vm, nameof(ViewModel.Percentage))
			],
			static (vm, percentage) => vm.Percentage = percentage,
			BindingMode.TwoWay,
			convertBack: static value => value / 4);

		Assert.That(slider.Value, Is.EqualTo(ViewModel.DefaultPercentage));

		slider.Value = 3;

		Assert.That(viewModel.Percentage, Is.EqualTo(0.75));
	}

	[Test]
	public void ExpressionBindWithoutConversionFuncsUsesNoConverter()
	{
		var slider = new Slider
		{
			BindingContext = viewModel
		}.Bind<Slider, ViewModel, double, double>(
			Slider.ValueProperty,
			static vm => vm.Percentage,
			convert: null);

		Assert.That(slider.Value, Is.EqualTo(ViewModel.DefaultPercentage));
	}

	[Test]
	public void ExpressionBindWithConvertOnlyConvertsTargetValue()
	{
		ArgumentNullException.ThrowIfNull(viewModel);

		var slider = new Slider
		{
			BindingContext = viewModel,
			Maximum = 100
		}.Bind<Slider, ViewModel, double, double>(
			Slider.ValueProperty,
			static vm => vm.Percentage,
			static (vm, percentage) => vm.Percentage = percentage,
			BindingMode.TwoWay,
			convert: static percentage => percentage * 4);

		Assert.That(slider.Value, Is.EqualTo(ViewModel.DefaultPercentage * 4));

		slider.Value = 3;

		Assert.That(viewModel.Percentage, Is.EqualTo(ViewModel.DefaultPercentage));
	}

	[Test]
	public void ExpressionBindWithConvertBackOnlyWritesBackConvertedValue()
	{
		ArgumentNullException.ThrowIfNull(viewModel);

		var slider = new Slider
		{
			BindingContext = viewModel,
			Maximum = 100
		}.Bind<Slider, ViewModel, double, double>(
			Slider.ValueProperty,
			static vm => vm.Percentage,
			static (vm, percentage) => vm.Percentage = percentage,
			BindingMode.TwoWay,
			convertBack: static value => value / 4);

		Assert.That(slider.Value, Is.EqualTo(ViewModel.DefaultPercentage));

		slider.Value = 3;

		Assert.That(viewModel.Percentage, Is.EqualTo(0.75));
	}

	[Test]
	public void BindCommandWithDefaults()
	{
		var button = new Button
		{
			BindingContext = viewModel
		};

		button.BindCommand(static (ViewModel vm) => vm.Command);

		BindingHelpers.AssertTypedBindingExists(button, Button.CommandProperty, BindingMode.OneWay, viewModel);
		Assert.That(BindingHelpers.GetTypedBinding(button, Button.CommandParameterProperty), Is.Null);
	}

	[Test]
	public void BindCommandWithParameters()
	{
		ArgumentNullException.ThrowIfNull(viewModel);

		var button = new Button
		{
			BindingContext = viewModel
		};

		button.BindCommand(
			static (ViewModel vm) => vm.Command,
			commandBindingMode: BindingMode.OneTime,
			parameterGetter: static (ViewModel vm) => vm.Id,
			parameterBindingMode: BindingMode.OneWay);

		BindingHelpers.AssertTypedBindingExists(button, Button.CommandProperty, BindingMode.OneTime, viewModel);
		BindingHelpers.AssertTypedBindingExists(button, Button.CommandParameterProperty, BindingMode.OneWay, viewModel);

		Assert.Multiple(() =>
		{
			Assert.That(viewModel.Command, Is.EqualTo(button.Command));
			Assert.That(viewModel.Id, Is.EqualTo(button.CommandParameter));
		});
	}

	[Test]
	public async Task ConfirmStringFormat()
	{
		ArgumentNullException.ThrowIfNull(viewModel);

		const string stringFormat = "{0}%";
		bool didPropertyChangeFire = false;
		TaskCompletionSource<string?> propertyChangedEventArgsTCS = new();

		var label = new Label
		{
			BindingContext = viewModel
		}.Bind(Label.TextProperty, static (ViewModel viewModel) => viewModel.Percentage, stringFormat: stringFormat);

		viewModel.PropertyChanged += HandlePropertyChanged;

		BindingHelpers.AssertTypedBindingExists(label, Label.TextProperty, BindingMode.OneWay, viewModel, stringFormat);
		Assert.That(label.Text, Is.EqualTo(string.Format(stringFormat, ViewModel.DefaultPercentage)));

		label.Text = string.Format(stringFormat, 0.1);

		Assert.Multiple(() =>
		{
			Assert.That(label.Text, Is.EqualTo("0.1%"));
			Assert.That(viewModel.Percentage, Is.EqualTo(ViewModel.DefaultPercentage));
		});

		viewModel.Percentage = 0.6;
		var propertyName = await propertyChangedEventArgsTCS.Task;

		Assert.Multiple(() =>
		{
			Assert.That(didPropertyChangeFire, Is.True);
			Assert.That(propertyName, Is.EqualTo(nameof(ViewModel.Percentage)));
		});

		void HandlePropertyChanged(object? sender, PropertyChangedEventArgs e)
		{
			didPropertyChangeFire = true;
			propertyChangedEventArgsTCS.SetResult(e.PropertyName);
		}
	}

	[Test]
	public async Task ConfirmReadOnlyTypedBindings()
	{
		ArgumentNullException.ThrowIfNull(viewModel);

		bool didViewModelPropertyChangeFire = false;
		TaskCompletionSource<string?> viewModelPropertyChangedEventArgsTCS = new();

		bool didLabelPropertyChangeFire = false;
		TaskCompletionSource<string?> labelPropertyChangedEventArgsTCS = new();

		var label = new Label
		{
			BindingContext = viewModel
		}.Bind(Label.TextColorProperty, static (ViewModel viewModel) => viewModel.TextColor);

		viewModel.PropertyChanged += HandleViewModelPropertyChanged;
		label.PropertyChanged += HandleLabelPropertyChanged;

		BindingHelpers.AssertTypedBindingExists(label, Label.TextColorProperty, BindingMode.OneWay, viewModel);
		Assert.That(label.TextColor, Is.EqualTo(ViewModel.DefaultColor));

		viewModel.TextColor = Colors.Green;
		var viewModelPropertyName = await viewModelPropertyChangedEventArgsTCS.Task;
		var labelPropertyName = await labelPropertyChangedEventArgsTCS.Task;

		Assert.Multiple(() =>
		{
			Assert.That(didViewModelPropertyChangeFire, Is.True);
			Assert.That(viewModelPropertyName, Is.EqualTo(nameof(ViewModel.TextColor)));

			Assert.That(didLabelPropertyChangeFire, Is.True);
			Assert.That(labelPropertyName, Is.EqualTo(nameof(Label.TextColor)));

			Assert.That(viewModel.TextColor, Is.EqualTo(Colors.Green));
			Assert.That(label.GetValue(Label.TextColorProperty), Is.EqualTo(Colors.Green));
		});

		label.TextColor = Colors.Red;

		Assert.Multiple(() =>
		{
			Assert.That(label.TextColor, Is.EqualTo(Colors.Red));
			Assert.That(viewModel.TextColor, Is.EqualTo(Colors.Green));
		});

		void HandleViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
		{
			didViewModelPropertyChangeFire = true;
			viewModelPropertyChangedEventArgsTCS.SetResult(e.PropertyName);
		}

		void HandleLabelPropertyChanged(object? sender, PropertyChangedEventArgs e)
		{
			didLabelPropertyChangeFire = true;
			labelPropertyChangedEventArgsTCS.TrySetResult(e.PropertyName);
		}
	}

	[Test]
	public void DefaultTwoWayTypedBindingWithoutSetterDoesNotWriteBack()
	{
		ArgumentNullException.ThrowIfNull(viewModel);

		var slider = new Slider
		{
			BindingContext = viewModel
		}.Bind(Slider.ValueProperty, static (ViewModel viewModel) => viewModel.Percentage);

		BindingHelpers.AssertTypedBindingExists(slider, Slider.ValueProperty, BindingMode.OneWay, viewModel);

		slider.Value = 1;

		Assert.Multiple(() =>
		{
			Assert.That(slider.Value, Is.EqualTo(1));
			Assert.That(viewModel.Percentage, Is.EqualTo(ViewModel.DefaultPercentage));
		});
	}

	[Test]
	public void BindTwoWay_SliderValue_WritesBack()
	{
		// Arrange
		ArgumentNullException.ThrowIfNull(viewModel);

		var slider = new Slider
		{
			BindingContext = viewModel
		}.BindTwoWay(Slider.ValueProperty, static (ViewModel viewModel) => viewModel.Percentage);

		// Act
		slider.Value = 1;

		// Assert
		BindingHelpers.AssertTypedBindingExists(slider, Slider.ValueProperty, BindingMode.TwoWay, viewModel);
		Assert.That(viewModel.Percentage, Is.EqualTo(1));
	}

	[Test]
	public void RemoveTypedBindingRemovesSetterWriteBackHandler()
	{
		ArgumentNullException.ThrowIfNull(viewModel);

		var slider = new Slider
		{
			BindingContext = viewModel
		}.Bind(Slider.ValueProperty, static (ViewModel viewModel) => viewModel.Percentage, static (viewModel, percentage) => viewModel.Percentage = percentage);

		slider.RemoveTypedBinding(Slider.ValueProperty);
		slider.Value = 1;

		Assert.That(viewModel.Percentage, Is.EqualTo(ViewModel.DefaultPercentage));
	}

	[Test]
	public void TypedBindingWritesBackWhenTargetChangesWithoutPropertyChangedNotification()
	{
		// Arrange
		ArgumentNullException.ThrowIfNull(viewModel);

		var writeBackCount = 0;
		var entry = new AllPropertiesChangedEntry
		{
			BindingContext = viewModel
		}.Bind(Entry.TextProperty, static (ViewModel viewModel) => viewModel.Age, (viewModel, age) =>
		{
			writeBackCount++;
			viewModel.Age = age;
		});

		// Act
		entry.SetTextWithoutNotification("13");

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(writeBackCount, Is.EqualTo(1));
			Assert.That(viewModel.Age, Is.EqualTo(13));
		});

		// Act
		entry.RaiseAllPropertiesChanged();

		// Assert
		Assert.That(writeBackCount, Is.EqualTo(1));
	}

	[Test]
	public void DefaultTwoWayObjectTypedBindingWithoutSetterDoesNotWriteBack()
	{
		ArgumentNullException.ThrowIfNull(viewModel);

		var selectedItem = new object();
		var updatedSelectedItem = new object();
		viewModel.SelectedItem = selectedItem;

		var collectionView = new CollectionView
		{
			BindingContext = viewModel
		}.Bind(SelectableItemsView.SelectedItemProperty, static (ViewModel viewModel) => viewModel.SelectedItem);

		BindingHelpers.AssertTypedBindingExists(collectionView, SelectableItemsView.SelectedItemProperty, BindingMode.OneWay, viewModel);

		collectionView.SelectedItem = updatedSelectedItem;

		Assert.That(viewModel.SelectedItem, Is.SameAs(selectedItem));
	}

	[Test]
	public void BindTwoWay_CollectionViewSelectedItem_WritesBack()
	{
		// Arrange
		ArgumentNullException.ThrowIfNull(viewModel);

		viewModel.SelectedItem = new object();
		var updatedSelectedItem = new object();

		var collectionView = new CollectionView
		{
			BindingContext = viewModel
		}.BindTwoWay(SelectableItemsView.SelectedItemProperty, static (ViewModel viewModel) => viewModel.SelectedItem);

		// Act
		collectionView.SelectedItem = updatedSelectedItem;

		// Assert
		BindingHelpers.AssertTypedBindingExists(collectionView, SelectableItemsView.SelectedItemProperty, BindingMode.TwoWay, viewModel);
		Assert.That(viewModel.SelectedItem, Is.SameAs(updatedSelectedItem));
	}

	[Test]
	public void BindingDoNothingConvertBackSkipsSetterWriteBack()
	{
		ArgumentNullException.ThrowIfNull(viewModel);

		var slider = new Slider
		{
			BindingContext = viewModel
		}.Bind<Slider, ViewModel, double, object?, double>(
			Slider.ValueProperty,
			static viewModel => viewModel.Percentage,
			static (viewModel, percentage) => viewModel.Percentage = percentage,
			converter: new DoNothingConvertBackConverter());

		slider.Value = 1;

		Assert.That(viewModel.Percentage, Is.EqualTo(ViewModel.DefaultPercentage));
	}

	[Test]
	public void ThrowingConvertBackSkipsSetterWriteBack()
	{
		ArgumentNullException.ThrowIfNull(viewModel);

		var slider = new Slider
		{
			BindingContext = viewModel
		}.Bind<Slider, ViewModel, double, object?, double>(
			Slider.ValueProperty,
			static viewModel => viewModel.Percentage,
			static (viewModel, percentage) => viewModel.Percentage = percentage,
			converter: new ThrowingConvertBackConverter());

		Assert.DoesNotThrow(() => slider.Value = 1);
		Assert.That(viewModel.Percentage, Is.EqualTo(ViewModel.DefaultPercentage));
	}

	[Test]
	public void NullConvertBackSkipsNonNullableValueTypeSetterWriteBack()
	{
		ArgumentNullException.ThrowIfNull(viewModel);

		var slider = new Slider
		{
			BindingContext = viewModel
		}.Bind<Slider, ViewModel, double, object?, double>(
			Slider.ValueProperty,
			static viewModel => viewModel.Percentage,
			static (viewModel, percentage) => viewModel.Percentage = percentage,
			converter: new NullConvertBackConverter());

		slider.Value = 1;

		Assert.That(viewModel.Percentage, Is.EqualTo(ViewModel.DefaultPercentage));
	}

	[Test]
	public void InvalidTargetValueDoesNotCrashSetterWriteBack()
	{
		ArgumentNullException.ThrowIfNull(viewModel);

		viewModel.Age = 1;
		var entry = new Entry
		{
			BindingContext = viewModel
		}.Bind(Entry.TextProperty, static (ViewModel viewModel) => viewModel.Age, static (viewModel, age) => viewModel.Age = age);

		Assert.DoesNotThrow(() => entry.Text = "abc");
		Assert.That(viewModel.Age, Is.EqualTo(1));
	}

	[Test]
	public void SetterWriteBackWithoutBindingContextDoesNotCrash()
	{
		var writeBackCount = 0;
		var entry = new Entry().Bind(Entry.TextProperty, static (ViewModel viewModel) => viewModel.Age, (viewModel, age) =>
		{
			writeBackCount++;
			viewModel.Age = age;
		});

		Assert.DoesNotThrow(() => entry.Text = "42");
		Assert.That(writeBackCount, Is.Zero);
	}

	[Test]
	public void SetterWriteBackSkipsWhenGetterThrowsNullReferenceException()
	{
		var nestedViewModel = new NestedViewModel();
		var writeBackCount = 0;

		var entry = new Entry
		{
			BindingContext = nestedViewModel
		}.Bind(Entry.TextProperty, static (NestedViewModel viewModel) => viewModel.Model!.Age, (viewModel, age) =>
		{
			writeBackCount++;
			viewModel.Model!.Age = age;
		});

		Assert.DoesNotThrow(() => entry.Text = "42");
		Assert.That(writeBackCount, Is.Zero);
	}

	[Test]
	public void SetterWriteBackSkipsWhenSourceValueAlreadyMatchesTargetValue()
	{
		ArgumentNullException.ThrowIfNull(viewModel);

		viewModel.Age = 42;
		var writeBackCount = 0;

		var entry = new Entry
		{
			BindingContext = viewModel,
			Text = "42"
		}.Bind(Entry.TextProperty, static (ViewModel viewModel) => viewModel.Age, (viewModel, age) =>
		{
			writeBackCount++;
			viewModel.Age = age;
		}, BindingMode.OneWayToSource);

		Assert.Multiple(() =>
		{
			Assert.That(writeBackCount, Is.Zero);
			Assert.That(viewModel.Age, Is.EqualTo(42));
		});
	}

	[Test]
	public void UnsetValueConvertBackSkipsSetterWriteBack()
	{
		ArgumentNullException.ThrowIfNull(viewModel);

		var slider = new Slider
		{
			BindingContext = viewModel
		}.Bind<Slider, ViewModel, double, object?, double>(
			Slider.ValueProperty,
			static viewModel => viewModel.Percentage,
			static (viewModel, percentage) => viewModel.Percentage = percentage,
			converter: new UnsetValueConvertBackConverter());

		slider.Value = 1;

		Assert.That(viewModel.Percentage, Is.EqualTo(ViewModel.DefaultPercentage));
	}

	[Test]
	public void NullConvertBackWritesNullToReferenceTypeSource()
	{
		ArgumentNullException.ThrowIfNull(viewModel);

		var label = new Label
		{
			BindingContext = viewModel
		}.Bind<Label, ViewModel, Color?, object?, Color?>(
			Label.TextColorProperty,
			static viewModel => viewModel.TextColor,
			static (viewModel, color) => viewModel.TextColor = color,
			BindingMode.TwoWay,
			converter: new NullConvertBackConverter());

		Assume.That(viewModel.TextColor, Is.Not.Null);

		label.TextColor = Colors.Red;

		Assert.That(viewModel.TextColor, Is.Null);
	}

	[Test]
	public void EmptyStringTargetValueWritesNullToNullableSource()
	{
		ArgumentNullException.ThrowIfNull(viewModel);

		viewModel.Age = 42;
		var entry = new Entry
		{
			BindingContext = viewModel
		}.Bind(Entry.TextProperty, static (ViewModel viewModel) => viewModel.Age, static (viewModel, age) => viewModel.Age = age);

		Assume.That(entry.Text, Is.EqualTo("42"));

		entry.Text = string.Empty;

		Assert.That(viewModel.Age, Is.Null);
	}

	[Test]
	public void ConvertReturningDoNothingKeepsTargetValue()
	{
		ArgumentNullException.ThrowIfNull(viewModel);

		var slider = new Slider
		{
			BindingContext = viewModel
		}.Bind<Slider, ViewModel, double, object?, double>(
			Slider.ValueProperty,
			static viewModel => viewModel.Percentage,
			static (viewModel, percentage) => viewModel.Percentage = percentage,
			converter: new DoNothingConvertConverter());

		Assert.That(slider.Value, Is.EqualTo((double)Slider.ValueProperty.DefaultValue));
	}

	[Test]
	public void RemoveTypedBindingRemovesBindingContextChangedHandler()
	{
		var writeBackCount = 0;
		var entry = new Entry
		{
			Text = "12"
		}.Bind(Entry.TextProperty, static (ViewModel viewModel) => viewModel.Age, (viewModel, age) =>
		{
			writeBackCount++;
			viewModel.Age = age;
		}, BindingMode.OneWayToSource);

		entry.RemoveTypedBinding(Entry.TextProperty);

		var lateViewModel = new ViewModel();
		entry.BindingContext = lateViewModel;

		Assert.Multiple(() =>
		{
			Assert.That(writeBackCount, Is.Zero);
			Assert.That(lateViewModel.Age, Is.Null);
		});
	}

	[Test]
	public void OneWayToSourceTypedBindingPushesInitialTargetValue()
	{
		ArgumentNullException.ThrowIfNull(viewModel);

		var entry = new Entry
		{
			BindingContext = viewModel,
			Text = "12"
		}.Bind(Entry.TextProperty, static (ViewModel viewModel) => viewModel.Age, static (viewModel, age) => viewModel.Age = age, BindingMode.OneWayToSource);

		Assert.That(viewModel.Age, Is.EqualTo(12));

		entry.Text = "13";

		Assert.That(viewModel.Age, Is.EqualTo(13));
	}

	[Test]
	public void OneWayToSourceTypedBindingPushesInitialTargetValueWhenBindingContextIsSetAfterBind()
	{
		var entry = new Entry
		{
			Text = "12"
		}.Bind(Entry.TextProperty, static (ViewModel viewModel) => viewModel.Age, static (viewModel, age) => viewModel.Age = age, BindingMode.OneWayToSource);
		var lateViewModel = new ViewModel();

		entry.BindingContext = lateViewModel;

		Assert.That(lateViewModel.Age, Is.EqualTo(12));

		entry.Text = "13";

		Assert.That(lateViewModel.Age, Is.EqualTo(13));
	}

	[Test]
	public void ConfirmOneTimeBinding()
	{
		ArgumentNullException.ThrowIfNull(viewModel);

		bool didLabelPropertyChangeFire = false;
		bool didViewModelPropertyChangeFire = false;

		var label = new Label
		{
			BindingContext = viewModel
		}.Bind(Label.TextColorProperty, static (ViewModel viewModel) => viewModel.TextColor, static (viewModel, color) => viewModel.TextColor = color, BindingMode.OneTime);

		viewModel.PropertyChanged += HandleViewModelPropertyChanged;
		label.PropertyChanged += HandleLabelPropertyChanged;

		BindingHelpers.AssertTypedBindingExists(label, Label.TextColorProperty, BindingMode.OneTime, viewModel);
		Assert.That(label.TextColor, Is.EqualTo(ViewModel.DefaultColor));

		viewModel.TextColor = Colors.Green;
		Assert.Multiple(() =>
		{
			Assert.That(viewModel.TextColor, Is.EqualTo(Colors.Green));
			Assert.That(label.GetValue(Label.TextColorProperty), Is.EqualTo(ViewModel.DefaultColor));
		});

		label.TextColor = Colors.Red;

		Assert.Multiple(() =>
		{
			Assert.That(label.TextColor, Is.EqualTo(Colors.Red));
			Assert.That(viewModel.TextColor, Is.EqualTo(Colors.Green));

			Assert.That(didViewModelPropertyChangeFire, Is.True);
			Assert.That(didLabelPropertyChangeFire, Is.True);
		});

		void HandleViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
		{
			didViewModelPropertyChangeFire = true;
		}

		void HandleLabelPropertyChanged(object? sender, PropertyChangedEventArgs e)
		{
			didLabelPropertyChangeFire = true;
		}
	}

	[Test]
	public async Task ConfirmReadWriteTypedBinding()
	{
		ArgumentNullException.ThrowIfNull(viewModel);

		bool didViewModelPropertyChangeFire = false;
		int viewModelPropertyChangedEventCount = 0;
		TaskCompletionSource<string?> viewModelPropertyChangedEventArgsTCS = new();

		bool didSliderPropertyChangeFire = false;
		int sliderPropertyChangedEventCount = 0;
		TaskCompletionSource<string?> sliderPropertyChangedEventArgsTCS = new();

		var slider = new Slider
		{
			BindingContext = viewModel
		}.Bind(Slider.ValueProperty, static (ViewModel viewModel) => viewModel.Percentage, static (viewModel, temperature) => viewModel.Percentage = temperature);

		slider.PropertyChanged += HandleSliderPropertyChanged;
		viewModel.PropertyChanged += HandleViewModelPropertyChanged;

		BindingHelpers.AssertTypedBindingExists(slider, Slider.ValueProperty, BindingMode.TwoWay, viewModel);
		Assert.That(slider.Value, Is.EqualTo(ViewModel.DefaultPercentage));

		slider.Value = 1;

		Assert.Multiple(() =>
		{
			Assert.That(slider.Value, Is.EqualTo(1));
			Assert.That(viewModel.Percentage, Is.EqualTo(1));
		});

		viewModel.Percentage = 0.6;
		var viewModelPropertyName = await viewModelPropertyChangedEventArgsTCS.Task;
		var sliderPropertyName = await sliderPropertyChangedEventArgsTCS.Task;

		Assert.Multiple(() =>
		{
			Assert.That(didViewModelPropertyChangeFire, Is.True);
			Assert.That(viewModelPropertyName, Is.EqualTo(nameof(ViewModel.Percentage)));
			Assert.That(viewModelPropertyChangedEventCount, Is.EqualTo(2));

			Assert.That(didSliderPropertyChangeFire, Is.True);
			Assert.That(sliderPropertyName, Is.EqualTo(nameof(Slider.Value)));
			Assert.That(sliderPropertyChangedEventCount, Is.EqualTo(2));

			Assert.That(slider.Value, Is.EqualTo(0.6));
			Assert.That(viewModel.Percentage, Is.EqualTo(0.6));
		});

		void HandleViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
		{
			didViewModelPropertyChangeFire = true;
			viewModelPropertyChangedEventCount++;
			viewModelPropertyChangedEventArgsTCS.TrySetResult(e.PropertyName);
		}

		void HandleSliderPropertyChanged(object? sender, PropertyChangedEventArgs e)
		{
			didSliderPropertyChangeFire = true;
			sliderPropertyChangedEventCount++;
			sliderPropertyChangedEventArgsTCS.TrySetResult(e.PropertyName);
		}
	}

	[Test]
	public void SourceUpdateWithNonReversibleConverterDoesNotWriteBackToSource()
	{
		ArgumentNullException.ThrowIfNull(viewModel);

		var slider = new Slider
		{
			BindingContext = viewModel
		}.Bind<Slider, ViewModel, double, object?, double>(
			Slider.ValueProperty,
			static viewModel => viewModel.Percentage,
			static (viewModel, percentage) => viewModel.Percentage = percentage,
			converter: new NonReversibleConverter());

		Assert.That(slider.Value, Is.EqualTo(ViewModel.DefaultPercentage / 2));

		viewModel.Percentage = 0.6;

		Assert.Multiple(() =>
		{
			Assert.That(slider.Value, Is.EqualTo(0.3));
			Assert.That(viewModel.Percentage, Is.EqualTo(0.6));
		});
	}

	[Test]
	public void SourceUpdateWithStringFormatDoesNotWriteBackToSource()
	{
		ArgumentNullException.ThrowIfNull(viewModel);

		var converter = new ConvertBackCountingConverter(0.1);
		var entry = new Entry
		{
			BindingContext = viewModel
		}.Bind<Entry, ViewModel, double, object?, string>(
			Entry.TextProperty,
			static viewModel => viewModel.Percentage,
			static (viewModel, percentage) => viewModel.Percentage = percentage,
			converter: converter,
			stringFormat: "{0}%");

		viewModel.Percentage = 0.6;

		Assert.Multiple(() =>
		{
			Assert.That(entry.Text, Is.EqualTo("0.6%"));
			Assert.That(viewModel.Percentage, Is.EqualTo(0.6));
			Assert.That(converter.ConvertBackCount, Is.Zero);
		});
	}

	[Test]
	public void SourceUpdateWithTargetNullValueDoesNotWriteBackToSource()
	{
		ArgumentNullException.ThrowIfNull(viewModel);

		viewModel.Age = 1;
		var converter = new ConvertBackCountingConverter(42);
		var entry = new Entry
		{
			BindingContext = viewModel
		}.Bind<Entry, ViewModel, int?, object?, string>(
			Entry.TextProperty,
			static viewModel => viewModel.Age,
			static (viewModel, age) => viewModel.Age = age,
			converter: converter,
			targetNullValue: "(none)");

		viewModel.Age = null;

		Assert.Multiple(() =>
		{
			Assert.That(entry.Text, Is.EqualTo("(none)"));
			Assert.That(viewModel.Age, Is.Null);
			Assert.That(converter.ConvertBackCount, Is.Zero);
		});
	}

	[Test]
	public void SourceUpdateWithFallbackValueDoesNotWriteBackToSource()
	{
		ArgumentNullException.ThrowIfNull(viewModel);

		viewModel.Age = 1;
		var converter = new ConvertBackCountingConverter(42, static value => value is null ? BindableProperty.UnsetValue : value);
		var entry = new Entry
		{
			BindingContext = viewModel
		}.Bind<Entry, ViewModel, int?, object?, string>(
			Entry.TextProperty,
			static viewModel => viewModel.Age,
			static (viewModel, age) => viewModel.Age = age,
			converter: converter,
			fallbackValue: "(fallback)");

		viewModel.Age = null;

		Assert.Multiple(() =>
		{
			Assert.That(entry.Text, Is.EqualTo("(fallback)"));
			Assert.That(viewModel.Age, Is.Null);
			Assert.That(converter.ConvertBackCount, Is.Zero);
		});
	}

	[TestCase(false, false)]
	[TestCase(false, true)]
	[TestCase(true, false)]
	[TestCase(true, true)]
	public void ValueSetOnOneWayWithNestedPathBinding(bool setContextFirst, bool isDefault)
	{
		var entry = new Entry();
		var bindingMode = isDefault ? BindingMode.Default : BindingMode.OneWay;

		var viewmodel = new NestedViewModel
		{
			Model = new NestedViewModel
			{
				Model = new NestedViewModel()
			}
		};

		if (setContextFirst)
		{
			entry.BindingContext = viewmodel;
			entry.Bind(Entry.TextColorProperty,
				static vm => vm.Model?.Model?.TextColor,
				[
					(vm => vm, nameof(NestedViewModel.Model)),
					(vm => vm.Model, nameof(NestedViewModel.Model)),
					(vm => vm.Model?.Model, nameof(NestedViewModel.Model.TextColor))
				],
				static (NestedViewModel vm, Color? color) =>
				{
					if (vm.Model?.Model?.TextColor is not null && color is not null)
					{
						vm.Model.Model.TextColor = color;
					}
				},
				bindingMode);
		}
		else
		{
			entry.Bind(Entry.TextColorProperty,
				static vm => vm.Model?.Model?.TextColor,
				[
					(vm => vm, nameof(NestedViewModel.Model)),
					(vm => vm.Model, nameof(NestedViewModel.Model)),
					(vm => vm.Model?.Model, nameof(NestedViewModel.Model.TextColor))
				],
				static (NestedViewModel vm, Color? color) =>
				{
					if (vm.Model?.Model?.TextColor is not null && color is not null)
					{
						vm.Model.Model.TextColor = color;
					}
				},
				bindingMode);

			entry.BindingContext = viewmodel;
		}

		Assert.Multiple(() =>
		{
			Assert.That(viewmodel.Model.Model.TextColor, Is.EqualTo(ViewModel.DefaultColor));
			Assert.That(entry.GetValue(Entry.TextColorProperty), Is.EqualTo(ViewModel.DefaultColor));
		});

		var textColor = Colors.Pink;

		viewmodel.Model.Model.TextColor = textColor;

		Assert.Multiple(() =>
		{
			Assert.That(viewmodel.Model.Model.TextColor, Is.EqualTo(textColor));
			Assert.That(entry.GetValue(Entry.TextColorProperty), Is.EqualTo(textColor));
		});
	}

	[TestCase(false, false)]
	[TestCase(false, true)]
	[TestCase(true, false)]
	[TestCase(true, true)]
	public void ValueSetOnOneWayWithNestedPathBindingWithIValueConverter(bool setContextFirst, bool isDefault)
	{
		var label = new Label();
		var bindingMode = isDefault ? BindingMode.Default : BindingMode.OneWay;

		var viewmodel = new NestedViewModel
		{
			Model = new NestedViewModel
			{
				Model = new NestedViewModel()
			}
		};

		var colorToHexRgbStringConverter = new ColorToHexRgbStringConverter();

		if (setContextFirst)
		{
			label.BindingContext = viewmodel;
			label.Bind<Label, NestedViewModel, Color?, string>(Label.TextProperty,
				static (NestedViewModel vm) => vm.Model?.Model?.TextColor,
				[
					(vm => vm, nameof(NestedViewModel.Model)),
					(vm => vm.Model, nameof(NestedViewModel.Model)),
					(vm => vm.Model?.Model, nameof(NestedViewModel.Model.TextColor))
				],
				static (NestedViewModel vm, Color? color) =>
				{
					if (vm.Model?.Model?.TextColor is not null && color is not null)
					{
						vm.Model.Model.TextColor = color;
					}
				},
				bindingMode,
				converter: colorToHexRgbStringConverter);
		}
		else
		{
			label.Bind<Label, NestedViewModel, Color?, string>(Label.TextProperty,
				static (NestedViewModel vm) => vm.Model?.Model?.TextColor,
				[
					(vm => vm, nameof(NestedViewModel.Model)),
					(vm => vm.Model, nameof(NestedViewModel.Model)),
					(vm => vm.Model?.Model, nameof(NestedViewModel.Model.TextColor))
				],
				static (NestedViewModel vm, Color? color) =>
				{
					if (vm.Model?.Model?.TextColor is not null && color is not null)
					{
						vm.Model.Model.TextColor = color;
					}
				},
				bindingMode,
				converter: colorToHexRgbStringConverter);

			label.BindingContext = viewmodel;
		}

		Assert.Multiple(() =>
		{
			Assert.That(viewmodel.Model.Model.TextColor, Is.EqualTo(ViewModel.DefaultColor));
			Assert.That(label.GetValue(Label.TextProperty), Is.EqualTo(colorToHexRgbStringConverter.ConvertFrom(ViewModel.DefaultColor)));
		});

		var textColor = Colors.Pink;

		viewmodel.Model.Model.TextColor = textColor;
		Assert.Multiple(() =>
		{
			Assert.That(viewmodel.Model.Model.TextColor, Is.EqualTo(textColor));
			Assert.That(label.GetValue(Label.TextProperty), Is.EqualTo(colorToHexRgbStringConverter.ConvertFrom(textColor)));
		});
	}

	[Test]
	public async Task ConfirmReadOnlyTypedBindingWithIValueConverter()
	{
		ArgumentNullException.ThrowIfNull(viewModel);

		var colorToHexRgbStringConverter = new ColorToHexRgbStringConverter();
		var updatedTextColor = Colors.Pink;

		bool didViewModelPropertyChangeFire = false;
		int viewModelPropertyChangedEventCount = 0;
		TaskCompletionSource<string?> viewModelPropertyChangedEventArgsTCS = new();

		bool didLabelPropertyChangeFire = false;
		int labelPropertyChangedEventCount = 0;
		TaskCompletionSource<string?> labelPropertyChangedEventArgsTCS = new();

		var label = new Label
		{
			BindingContext = viewModel
		}.Bind<Label, ViewModel, Color?, string>(Label.TextProperty,
			static viewModel => viewModel.TextColor,
			converter: colorToHexRgbStringConverter);

		label.PropertyChanged += HandleLabelPropertyChanged;
		viewModel.PropertyChanged += HandleViewModelPropertyChanged;

		BindingHelpers.AssertTypedBindingExists<Label, ViewModel, Color, object?, string>(
			label,
			Label.TextProperty,
			BindingMode.OneWay,
			viewModel,
			expectedConverter: colorToHexRgbStringConverter);

		viewModel.TextColor = updatedTextColor;
		var viewModelPropertyName = await viewModelPropertyChangedEventArgsTCS.Task;
		var labelPropertyName = await labelPropertyChangedEventArgsTCS.Task;

		Assert.Multiple(() =>
		{
			Assert.That(didViewModelPropertyChangeFire, Is.True);
			Assert.That(viewModelPropertyName, Is.EqualTo(nameof(ViewModel.TextColor)));
			Assert.That(viewModelPropertyChangedEventCount, Is.EqualTo(1));

			Assert.That(didLabelPropertyChangeFire, Is.True);
			Assert.That(labelPropertyName, Is.EqualTo(nameof(Label.Text)));
			Assert.That(labelPropertyChangedEventCount, Is.EqualTo(1));
			Assert.That(colorToHexRgbStringConverter.ConvertFrom(updatedTextColor), Is.EqualTo(label.Text));
		});

		void HandleViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
		{
			didViewModelPropertyChangeFire = true;
			viewModelPropertyChangedEventCount++;
			viewModelPropertyChangedEventArgsTCS.TrySetResult(e.PropertyName);
		}

		void HandleLabelPropertyChanged(object? sender, PropertyChangedEventArgs e)
		{
			didLabelPropertyChangeFire = true;
			labelPropertyChangedEventCount++;
			labelPropertyChangedEventArgsTCS.TrySetResult(e.PropertyName);
		}
	}

	[Test]
	public async Task ConfirmReadOnlyTypedBindingWithFuncConversion()
	{
		ArgumentNullException.ThrowIfNull(viewModel);

		bool didViewModelPropertyChangeFire = false;
		int viewModelPropertyChangedEventCount = 0;
		TaskCompletionSource<string?> viewModelPropertyChangedEventArgsTCS = new();

		bool didSliderPropertyChangeFire = false;
		int sliderPropertyChangedEventCount = 0;
		TaskCompletionSource<string?> sliderPropertyChangedEventArgsTCS = new();

		var slider = new Slider
		{
			BindingContext = viewModel
		}.Bind(Slider.ThumbColorProperty,
			static (ViewModel viewModel) => viewModel.Percentage,
			convert: percentage => percentage > 0.5 ? Colors.Green : Colors.Red);

		slider.PropertyChanged += HandleSliderPropertyChanged;
		viewModel.PropertyChanged += HandleViewModelPropertyChanged;

		BindingHelpers.AssertTypedBindingExists<Slider, ViewModel, double, Color>(
			slider,
			Slider.ThumbColorProperty,
			BindingMode.OneWay,
			viewModel,
			percentage => percentage > 0.5 ? Colors.Green : Colors.Red);

		viewModel.Percentage = 0.6;
		var viewModelPropertyName = await viewModelPropertyChangedEventArgsTCS.Task;
		var sliderPropertyName = await sliderPropertyChangedEventArgsTCS.Task;

		Assert.Multiple(() =>
		{
			Assert.That(didViewModelPropertyChangeFire, Is.True);
			Assert.That(viewModelPropertyName, Is.EqualTo(nameof(ViewModel.Percentage)));
			Assert.That(viewModelPropertyChangedEventCount, Is.EqualTo(1));

			Assert.That(didSliderPropertyChangeFire, Is.True);
			Assert.That(sliderPropertyName, Is.EqualTo(nameof(Slider.ThumbColor)));
			Assert.That(sliderPropertyChangedEventCount, Is.EqualTo(1));
			Assert.That(slider.ThumbColor, Is.EqualTo(Colors.Green));
		});

		void HandleViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
		{
			didViewModelPropertyChangeFire = true;
			viewModelPropertyChangedEventCount++;
			viewModelPropertyChangedEventArgsTCS.TrySetResult(e.PropertyName);
		}

		void HandleSliderPropertyChanged(object? sender, PropertyChangedEventArgs e)
		{
			didSliderPropertyChangeFire = true;
			sliderPropertyChangedEventCount++;
			sliderPropertyChangedEventArgsTCS.TrySetResult(e.PropertyName);
		}
	}

	[Test]
	public async Task ConfirmReadOnlyTypedBindingWithFuncConversionUsingValueType()
	{
		const double heightAdjustment = 5;
		const double updatedHeight = 600;

		ArgumentNullException.ThrowIfNull(viewModel);

		bool didViewModelPropertyChangeFire = false;
		int viewModelPropertyChangedEventCount = 0;
		TaskCompletionSource<string?> viewModelPropertyChangedEventArgsTCS = new();

		bool didSliderPropertyChangeFire = false;
		int sliderPropertyChangedEventCount = 0;
		TaskCompletionSource<string?> sliderPropertyChangedEventArgsTCS = new();

		var slider = new Slider
		{
			BindingContext = viewModel
		}.Bind(Slider.HeightRequestProperty,
			static (ViewModel viewModel) => viewModel.HeightRequest,
			convert: static (double height) => height + heightAdjustment);

		slider.PropertyChanged += HandleSliderPropertyChanged;
		viewModel.PropertyChanged += HandleViewModelPropertyChanged;

		BindingHelpers.AssertTypedBindingExists<Slider, ViewModel, double, double>(
			slider,
			Slider.HeightRequestProperty,
			BindingMode.OneWay,
			viewModel,
			height => height + heightAdjustment);

		viewModel.HeightRequest = updatedHeight;
		var viewModelPropertyName = await viewModelPropertyChangedEventArgsTCS.Task;
		var sliderPropertyName = await sliderPropertyChangedEventArgsTCS.Task;

		Assert.Multiple(() =>
		{
			Assert.That(didViewModelPropertyChangeFire, Is.True);
			Assert.That(viewModelPropertyName, Is.EqualTo(nameof(ViewModel.HeightRequest)));
			Assert.That(viewModelPropertyChangedEventCount, Is.EqualTo(1));

			Assert.That(didSliderPropertyChangeFire, Is.True);
			Assert.That(sliderPropertyName, Is.EqualTo(nameof(Slider.HeightRequest)));
			Assert.That(sliderPropertyChangedEventCount, Is.EqualTo(1));

			Assert.That(slider.HeightRequest, Is.EqualTo(updatedHeight + heightAdjustment));
		});

		void HandleViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
		{
			didViewModelPropertyChangeFire = true;
			viewModelPropertyChangedEventCount++;
			viewModelPropertyChangedEventArgsTCS.TrySetResult(e.PropertyName);
		}

		void HandleSliderPropertyChanged(object? sender, PropertyChangedEventArgs e)
		{
			didSliderPropertyChangeFire = true;
			sliderPropertyChangedEventCount++;
			sliderPropertyChangedEventArgsTCS.TrySetResult(e.PropertyName);
		}
	}

	/// <summary>
	/// Previously this was causing a System.InvalidOperationException : Unable to find target value.
	/// For more info: https://github.com/CommunityToolkit/Maui.Markup/issues/354
	/// </summary>
	[Test]
	public async Task ConfirmNullableTypedBindingWithValueNull()
	{
		ArgumentNullException.ThrowIfNull(viewModel);

		bool didViewModelPropertyChangeFire = false;
		int viewModelPropertyChangedEventCount = 0;
		TaskCompletionSource<string?> viewModelPropertyChangedEventArgsTCS = new();

		bool didEntryTextChangeFire = false;
		int entryTextChangedEventCount = 0;

		var entry = new Entry
		{
			BindingContext = viewModel,
			Keyboard = Keyboard.Numeric
		}.Bind(Entry.TextProperty, static (ViewModel viewModel) => viewModel.Age, static (viewModel, age) => viewModel.Age = age);

		entry.TextChanged += HandleEntryTextChanged;
		viewModel.PropertyChanged += HandleViewModelPropertyChanged;

		BindingHelpers.AssertTypedBindingExists(entry, Entry.TextProperty, BindingMode.TwoWay, viewModel);
		Assert.That(entry.Text, Is.Null);

		entry.Text = "1";

		Assert.Multiple(() =>
		{
			Assert.That(entry.Text, Is.EqualTo("1"));
			Assert.That(viewModel.Age, Is.EqualTo(1));
		});

		viewModel.Age = null;
		var viewModelPropertyName = await viewModelPropertyChangedEventArgsTCS.Task;

		Assert.Multiple(() =>
		{
			Assert.That(didViewModelPropertyChangeFire, Is.True);
			Assert.That(viewModelPropertyName, Is.EqualTo(nameof(ViewModel.Age)));
			Assert.That(viewModelPropertyChangedEventCount, Is.EqualTo(2));

			Assert.That(didEntryTextChangeFire, Is.True);
			Assert.That(entryTextChangedEventCount, Is.EqualTo(2));

			Assert.That(entry.Text, Is.Null);
			Assert.That(viewModel.Age, Is.Null);
		});

		void HandleViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
		{
			didViewModelPropertyChangeFire = true;
			viewModelPropertyChangedEventCount++;
			viewModelPropertyChangedEventArgsTCS.TrySetResult(e.PropertyName);
		}

		void HandleEntryTextChanged(object? sender, TextChangedEventArgs e)
		{
			didEntryTextChangeFire = true;
			entryTextChangedEventCount++;
		}
	}

	[Test]
	public void CapturedValueTypedBindingThrowsForMismatchedBindingContext()
	{
		// Arrange
		var label = new Label
		{
			BindingContext = new object()
		};

		// Act & Assert
		Assert.Throws<InvalidOperationException>(() => label.Bind(Label.TextColorProperty, static (ViewModel _) => Colors.Red));
		Assert.That(label.TextColor, Is.Not.EqualTo(Colors.Red));
	}

	[Test]
	public void BindWithHandlersEvaluatesGetterLogic()
	{
		// Arrange
		ArgumentNullException.ThrowIfNull(viewModel);

		var label = new Label
		{
			BindingContext = viewModel
		}.Bind<Label, ViewModel, double>(
			Label.HeightRequestProperty,
			static vm => vm.Percentage * 100,
			[
				(static vm => vm, nameof(ViewModel.Percentage))
			]);

		// Act
		viewModel.Percentage = 0.6;

		// Assert
		Assert.That(label.HeightRequest, Is.EqualTo(60).Within(0.0001));
	}

	[Test]
	public void BindWithHandlersUpdatesWhenAnyHandlerPropertyChanges()
	{
		// Arrange
		ArgumentNullException.ThrowIfNull(viewModel);

		var label = new Label
		{
			BindingContext = viewModel
		}.Bind<Label, ViewModel, double>(
			Label.HeightRequestProperty,
			static vm => vm.HeightRequest + vm.Percentage,
			[
				(static vm => vm, nameof(ViewModel.HeightRequest)),
				(static vm => vm, nameof(ViewModel.Percentage))
			]);

		// Assert
		Assert.That(label.HeightRequest, Is.EqualTo(ViewModel.DefaultHeightRequest + ViewModel.DefaultPercentage));

		// Act
		viewModel.Percentage = 0.75;

		// Assert
		Assert.That(label.HeightRequest, Is.EqualTo(ViewModel.DefaultHeightRequest + 0.75));
	}

	[Test]
	public void CapturedValueBindingAppliesStringFormatOnce()
	{
		// Arrange
		var capturedViewModel = new ViewModel();

		// Act
		var label = new Label
		{
			BindingContext = viewModel
		}.Bind(Label.TextProperty, (ViewModel _) => capturedViewModel.Percentage, stringFormat: "{0}%");

		// Assert
		Assert.That(label.Text, Is.EqualTo("0.5%"));
	}

	[Test]
	public void ExpressionBindUpdatesWhenNestedMemberOwnerIsReplaced()
	{
		// Arrange
		var nestedViewModel = new NestedViewModel
		{
			Model = new NestedViewModel { TextColor = Colors.Red }
		};

		var label = new Label
		{
			BindingContext = nestedViewModel
		}.Bind(Label.TextColorProperty, static (NestedViewModel vm) => vm.Model!.TextColor);

		// Act
		nestedViewModel.Model = new NestedViewModel { TextColor = Colors.Blue };

		// Assert
		Assert.That(label.TextColor, Is.EqualTo(Colors.Blue));

		// Act
		nestedViewModel.Model.TextColor = Colors.Green;

		// Assert
		Assert.That(label.TextColor, Is.EqualTo(Colors.Green));
	}

	[Test]
	public void TwoWayDoubleBindingDoesNotWriteBackTrailingDecimalSeparator()
	{
		// Arrange
		ArgumentNullException.ThrowIfNull(viewModel);

		var entry = new Entry
		{
			BindingContext = viewModel
		}.Bind(Entry.TextProperty, static (ViewModel vm) => vm.Percentage, static (vm, percentage) => vm.Percentage = percentage);

		// Act
		entry.Text = "1.";

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(entry.Text, Is.EqualTo("1."));
			Assert.That(viewModel.Percentage, Is.EqualTo(ViewModel.DefaultPercentage));
		});

		// Act
		entry.Text = "1.5";

		// Assert
		Assert.That(viewModel.Percentage, Is.EqualTo(1.5));
	}

	[TestCase("tr-TR", "en-US", "3,5")]
	[TestCase("en-US", "tr-TR", "3.5")]
	[TestCase("de-DE", "en-US", "3,5")]
	[TestCase("az-Latn-AZ", "en-US", "3,5")]
	[TestCase("tr-TR", "tr-TR", "3,5")]
	public void TwoWayBindingParsesTargetTextWithCurrentCulture(string cultureName, string uiCultureName, string typedText)
	{
		// Arrange
		ArgumentNullException.ThrowIfNull(viewModel);

		Thread.CurrentThread.CurrentCulture = new CultureInfo(cultureName);
		Thread.CurrentThread.CurrentUICulture = new CultureInfo(uiCultureName);

		var entry = new Entry
		{
			BindingContext = viewModel
		}.Bind(Entry.TextProperty, static (ViewModel vm) => vm.Percentage, static (vm, percentage) => vm.Percentage = percentage);

		// Act
		entry.Text = typedText;

		// Assert
		Assert.That(viewModel.Percentage, Is.EqualTo(3.5));
	}

	[TestCase("de-DE", "en-US", "2.75")]
	[TestCase("tr-TR", "en-US", "2.75")]
	[TestCase("en-US", "tr-TR", "2,75")]
	[TestCase("tr-TR", "tr-TR", "2,75")]
	[TestCase("en-US", "en-US", "2.75")]
	public void TwoWayDecimalBindingParsesTypedTextInTheCultureItIsShownIn(string cultureName, string uiCultureName, string typedText)
	{
		// Arrange
		ArgumentNullException.ThrowIfNull(viewModel);

		Thread.CurrentThread.CurrentCulture = new CultureInfo(cultureName);
		Thread.CurrentThread.CurrentUICulture = new CultureInfo(uiCultureName);
		viewModel.Amount = 2.5m;

		var entry = new Entry
		{
			BindingContext = viewModel
		}.Bind(Entry.TextProperty, static (ViewModel vm) => vm.Amount, static (vm, amount) => vm.Amount = amount);

		// Assert
		Assert.That(entry.Text, Is.EqualTo(2.5m.ToString(CultureInfo.CurrentUICulture)));

		// Act
		entry.Text = typedText;

		// Assert
		Assert.That(viewModel.Amount, Is.EqualTo(2.75m));
	}

	[TestCase("en-US", "2.")]
	[TestCase("tr-TR", "2,")]
	[TestCase("en-US", "abc")]
	[TestCase("en-US", "-0")]
	[TestCase("tr-TR", "-0")]
	[TestCase("sv-SE", "-0")]
	[TestCase("sv-SE", "\u22120")]
	public void TwoWayDecimalBindingKeepsSourceValueForUnfinishedOrInvalidText(string uiCultureName, string typedText)
	{
		// Arrange
		ArgumentNullException.ThrowIfNull(viewModel);

		Thread.CurrentThread.CurrentCulture = new CultureInfo(uiCultureName);
		Thread.CurrentThread.CurrentUICulture = new CultureInfo(uiCultureName);
		viewModel.Amount = 2.5m;

		var entry = new Entry
		{
			BindingContext = viewModel
		}.Bind(Entry.TextProperty, static (ViewModel vm) => vm.Amount, static (vm, amount) => vm.Amount = amount);

		// Act
		entry.Text = typedText;

		// Assert
		Assert.That(viewModel.Amount, Is.EqualTo(2.5m));
	}

	[Test]
	public void TwoWayNullableDecimalBindingWritesNullForEmptyText()
	{
		// Arrange
		ArgumentNullException.ThrowIfNull(viewModel);

		viewModel.NullableAmount = 2.5m;

		var entry = new Entry
		{
			BindingContext = viewModel
		}.Bind(Entry.TextProperty, static (ViewModel vm) => vm.NullableAmount, static (vm, amount) => vm.NullableAmount = amount);

		// Act
		entry.Text = string.Empty;

		// Assert
		Assert.That(viewModel.NullableAmount, Is.Null);
	}

	[TestCase("de-DE", "en-US", "2,75", "2.75")]
	[TestCase("tr-TR", "en-US", "2,75", "2.75")]
	[TestCase("az-Latn-AZ", "en-US", "2,75", "2.75")]
	[TestCase("sv-SE", "en-US", "2,75", "2.75")]
	[TestCase("fr-FR", "en-US", "2,75", "2.75")]
	[TestCase("en-US", "tr-TR", "2.75", "2.75")]
	[TestCase("en-US", "de-DE", "2.75", "2.75")]
	[TestCase("en-US", "sv-SE", "2.75", "2.75")]
	[TestCase("en-US", "fr-FR", "2.75", "2.75")]
	[TestCase("en-US", "ar-SA", "2.75", "2.75")]
	[TestCase("de-CH", "de-DE", "2.75", "2.75")]
	[TestCase("de-DE", "de-CH", "2,75", "2.75")]
	[TestCase("de-DE", "en-US", "-2,75", "-2.75")]
	[TestCase("de-DE", "en-US", "-0,5", "-0.5")]
	[TestCase("en-US", "sv-SE", "-2.75", "-2.75")]
	public void TwoWayDecimalBindingStoresNumberTypedWithTheRegionDecimalSeparator(string cultureName, string uiCultureName, string typedText, string expectedAmount)
	{
		// Arrange
		ArgumentNullException.ThrowIfNull(viewModel);

		Thread.CurrentThread.CurrentCulture = new CultureInfo(cultureName);
		Thread.CurrentThread.CurrentUICulture = new CultureInfo(uiCultureName);
		viewModel.Amount = 2.5m;

		var entry = new Entry
		{
			BindingContext = viewModel
		}.Bind(Entry.TextProperty, static (ViewModel vm) => vm.Amount, static (vm, amount) => vm.Amount = amount);

		// Act
		entry.Text = typedText;

		// Assert
		Assert.That(viewModel.Amount, Is.EqualTo(decimal.Parse(expectedAmount, CultureInfo.InvariantCulture)));
	}

	[TestCase("ar-SA", "en-US")]
	public void TwoWayDecimalBindingStoresNumberTypedWithTheArabicRegionDecimalSeparator(string cultureName, string uiCultureName)
	{
		// Arrange
		ArgumentNullException.ThrowIfNull(viewModel);

		Thread.CurrentThread.CurrentCulture = new CultureInfo(cultureName);
		Thread.CurrentThread.CurrentUICulture = new CultureInfo(uiCultureName);
		var typedText = string.Concat("2", CultureInfo.CurrentCulture.NumberFormat.NumberDecimalSeparator, "75");
		viewModel.Amount = 2.5m;

		var entry = new Entry
		{
			BindingContext = viewModel
		}.Bind(Entry.TextProperty, static (ViewModel vm) => vm.Amount, static (vm, amount) => vm.Amount = amount);

		// Act
		entry.Text = typedText;

		// Assert
		Assert.That(viewModel.Amount, Is.EqualTo(2.75m));
	}

	[TestCase("de-DE", "en-US", "2,")]
	[TestCase("de-DE", "en-US", "2.")]
	[TestCase("en-US", "de-DE", "2.")]
	[TestCase("en-US", "de-DE", "2,")]
	[TestCase("tr-TR", "en-US", "2,")]
	[TestCase("de-DE", "en-US", "-0,")]
	[TestCase("de-DE", "en-US", "-0")]
	[TestCase("de-DE", "en-US", "-0,0")]
	[TestCase("en-US", "de-DE", "-0.0")]
	public void TwoWayDecimalBindingKeepsSourceValueForUnfinishedTextWhenRegionAndUIDecimalSeparatorsDiffer(string cultureName, string uiCultureName, string typedText)
	{
		// Arrange
		ArgumentNullException.ThrowIfNull(viewModel);

		Thread.CurrentThread.CurrentCulture = new CultureInfo(cultureName);
		Thread.CurrentThread.CurrentUICulture = new CultureInfo(uiCultureName);
		viewModel.Amount = 2.5m;

		var entry = new Entry
		{
			BindingContext = viewModel
		}.Bind(Entry.TextProperty, static (ViewModel vm) => vm.Amount, static (vm, amount) => vm.Amount = amount);

		// Act
		entry.Text = typedText;

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(viewModel.Amount, Is.EqualTo(2.5m));
			Assert.That(entry.Text, Is.EqualTo(typedText));
		});
	}

	[TestCase("de-DE", "en-US")]
	[TestCase("en-US", "de-DE")]
	[TestCase("tr-TR", "en-US")]
	public void TwoWayDecimalBindingStoresEachKeyTypedWithTheRegionDecimalSeparator(string cultureName, string uiCultureName)
	{
		// Arrange
		ArgumentNullException.ThrowIfNull(viewModel);

		Thread.CurrentThread.CurrentCulture = new CultureInfo(cultureName);
		Thread.CurrentThread.CurrentUICulture = new CultureInfo(uiCultureName);
		viewModel.Amount = 2.5m;
		var regionSeparator = CultureInfo.CurrentCulture.NumberFormat.NumberDecimalSeparator;

		var entry = new Entry
		{
			BindingContext = viewModel
		}.Bind(Entry.TextProperty, static (ViewModel vm) => vm.Amount, static (vm, amount) => vm.Amount = amount);

		// Act
		entry.Text = string.Empty;

		// Assert
		Assert.That(viewModel.Amount, Is.EqualTo(2.5m));

		// Act
		entry.Text += "2";

		// Assert
		Assert.That(viewModel.Amount, Is.EqualTo(2m));

		// Act
		entry.Text += regionSeparator;

		// Assert
		Assert.That(viewModel.Amount, Is.EqualTo(2m));

		// Act
		entry.Text += "7";

		// Assert
		Assert.That(viewModel.Amount, Is.EqualTo(2.7m));

		// Act
		entry.Text += "5";

		// Assert
		Assert.That(viewModel.Amount, Is.EqualTo(2.75m));
	}

	[TestCase("de-DE", "en-US", "2,75")]
	[TestCase("en-US", "tr-TR", "2.75")]
	[TestCase("en-US", "de-DE", "2.75")]
	public void TwoWayNullableDecimalBindingStoresNumberTypedWithTheRegionDecimalSeparator(string cultureName, string uiCultureName, string typedText)
	{
		// Arrange
		ArgumentNullException.ThrowIfNull(viewModel);

		Thread.CurrentThread.CurrentCulture = new CultureInfo(cultureName);
		Thread.CurrentThread.CurrentUICulture = new CultureInfo(uiCultureName);
		viewModel.NullableAmount = 2.5m;

		var entry = new Entry
		{
			BindingContext = viewModel
		}.Bind(Entry.TextProperty, static (ViewModel vm) => vm.NullableAmount, static (vm, amount) => vm.NullableAmount = amount);

		// Act
		entry.Text = typedText;

		// Assert
		Assert.That(viewModel.NullableAmount, Is.EqualTo(2.75m));

		// Act
		entry.Text = string.Empty;

		// Assert
		Assert.That(viewModel.NullableAmount, Is.Null);
	}

	[TestCase("en-US", "en-US")]
	[TestCase("de-DE", "de-DE")]
	[TestCase("tr-TR", "tr-TR")]
	[TestCase("az-Latn-AZ", "az-Latn-AZ")]
	[TestCase("sv-SE", "sv-SE")]
	[TestCase("fr-FR", "fr-FR")]
	[TestCase("de-CH", "de-CH")]
	[TestCase("ar-SA", "ar-SA")]
	[TestCase("de-DE", "tr-TR")]
	[TestCase("en-GB", "en-US")]
	public void TwoWayDecimalBindingReadsGroupSeparatorsWhenRegionAndUIDecimalSeparatorsMatch(string cultureName, string uiCultureName)
	{
		// Arrange
		ArgumentNullException.ThrowIfNull(viewModel);

		Thread.CurrentThread.CurrentCulture = new CultureInfo(cultureName);
		Thread.CurrentThread.CurrentUICulture = new CultureInfo(uiCultureName);
		var shownFormat = CultureInfo.CurrentUICulture.NumberFormat;
		var typedText = string.Concat("1", shownFormat.NumberGroupSeparator, "234", shownFormat.NumberDecimalSeparator, "5");
		viewModel.Amount = 2.5m;

		var entry = new Entry
		{
			BindingContext = viewModel
		}.Bind(Entry.TextProperty, static (ViewModel vm) => vm.Amount, static (vm, amount) => vm.Amount = amount);

		// Act
		entry.Text = typedText;

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(viewModel.Amount, Is.EqualTo(1234.5m));
			Assert.That(entry.Text, Is.EqualTo(1234.5m.ToString(CultureInfo.CurrentUICulture)));
		});
	}

	[TestCase("de-DE", "en-US", "1,000", "1")]
	[TestCase("de-DE", "en-US", "1,234.5", "2.5")]
	[TestCase("en-US", "de-DE", "1.234,5", "2.5")]
	public void TwoWayDecimalBindingReadsNoGroupSeparatorsWhenRegionAndUIDecimalSeparatorsDiffer(string cultureName, string uiCultureName, string typedText, string expectedAmount)
	{
		// Arrange
		ArgumentNullException.ThrowIfNull(viewModel);

		Thread.CurrentThread.CurrentCulture = new CultureInfo(cultureName);
		Thread.CurrentThread.CurrentUICulture = new CultureInfo(uiCultureName);
		viewModel.Amount = 2.5m;

		var entry = new Entry
		{
			BindingContext = viewModel
		}.Bind(Entry.TextProperty, static (ViewModel vm) => vm.Amount, static (vm, amount) => vm.Amount = amount);

		// Act
		entry.Text = typedText;

		// Assert
		Assert.That(viewModel.Amount, Is.EqualTo(decimal.Parse(expectedAmount, CultureInfo.InvariantCulture)));
	}

	[TestCase("de-DE", "en-US", "2,75")]
	[TestCase("en-US", "de-DE", "2.75")]
	[TestCase("de-DE", "en-US", "2.75")]
	[TestCase("en-US", "de-DE", "2,75")]
	public void TwoWayDecimalBindingStoresNumberTypedWithEitherDecimalSeparatorAfterTheUICultureChanges(string cultureName, string newUICultureName, string typedText)
	{
		// Arrange
		ArgumentNullException.ThrowIfNull(viewModel);

		Thread.CurrentThread.CurrentCulture = new CultureInfo(cultureName);
		Thread.CurrentThread.CurrentUICulture = new CultureInfo(cultureName);
		viewModel.Amount = 2.5m;

		var entry = new Entry
		{
			BindingContext = viewModel
		}.Bind(Entry.TextProperty, static (ViewModel vm) => vm.Amount, static (vm, amount) => vm.Amount = amount);

		Thread.CurrentThread.CurrentUICulture = new CultureInfo(newUICultureName);

		// Act
		entry.Text = typedText;

		// Assert
		Assert.That(viewModel.Amount, Is.EqualTo(2.75m));
	}

	[TestCase("de-DE", "en-US", "2,75")]
	[TestCase("en-US", "de-DE", "2.75")]
	[TestCase("de-DE", "de-DE", "2,75")]
	public void TwoWayFloatBindingParsesTextTypedInTheRegionCulture(string cultureName, string uiCultureName, string typedText)
	{
		// Arrange
		ArgumentNullException.ThrowIfNull(viewModel);

		Thread.CurrentThread.CurrentCulture = new CultureInfo(cultureName);
		Thread.CurrentThread.CurrentUICulture = new CultureInfo(uiCultureName);
		viewModel.Rating = 2.5f;

		var entry = new Entry
		{
			BindingContext = viewModel
		}.Bind(Entry.TextProperty, static (ViewModel vm) => vm.Rating, static (vm, rating) => vm.Rating = rating);

		// Act
		entry.Text = typedText;

		// Assert
		Assert.That(viewModel.Rating, Is.EqualTo(2.75f));
	}

	[TestCase("de-DE", "en-US", "2,75", "2.75")]
	[TestCase("en-US", "de-DE", "2.75", "2.75")]
	[TestCase("en-US", "sv-SE", "-2.75", "-2.75")]
	[TestCase("de-DE", "en-US", "2,70", "2.7")]
	public void TwoWayDecimalBindingKeepsTheTypedTextWhenRegionAndUIDecimalSeparatorsDiffer(string cultureName, string uiCultureName, string typedText, string expectedAmount)
	{
		// Arrange
		ArgumentNullException.ThrowIfNull(viewModel);

		Thread.CurrentThread.CurrentCulture = new CultureInfo(cultureName);
		Thread.CurrentThread.CurrentUICulture = new CultureInfo(uiCultureName);
		viewModel.Amount = 2.5m;

		var entry = new Entry
		{
			BindingContext = viewModel
		}.Bind(Entry.TextProperty, static (ViewModel vm) => vm.Amount, static (vm, amount) => vm.Amount = amount);

		// Act
		entry.Text = typedText;

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(viewModel.Amount, Is.EqualTo(decimal.Parse(expectedAmount, CultureInfo.InvariantCulture)));
			Assert.That(entry.Text, Is.EqualTo(typedText));
		});

		// Act
		viewModel.Amount = 3.5m;

		// Assert
		Assert.That(entry.Text, Is.EqualTo(3.5m.ToString(CultureInfo.CurrentUICulture)));

		// Act
		viewModel.Amount = decimal.Parse(expectedAmount, CultureInfo.InvariantCulture);

		// Assert
		Assert.That(entry.Text, Is.EqualTo(viewModel.Amount.ToString(CultureInfo.CurrentUICulture)));
	}

	[TestCase("de-DE", "en-US", "2,75")]
	public void TwoWayNullableDecimalBindingKeepsTheTypedTextWhenRegionAndUIDecimalSeparatorsDiffer(string cultureName, string uiCultureName, string typedText)
	{
		// Arrange
		ArgumentNullException.ThrowIfNull(viewModel);

		Thread.CurrentThread.CurrentCulture = new CultureInfo(cultureName);
		Thread.CurrentThread.CurrentUICulture = new CultureInfo(uiCultureName);
		viewModel.NullableAmount = 2.5m;

		var entry = new Entry
		{
			BindingContext = viewModel
		}.Bind(Entry.TextProperty, static (ViewModel vm) => vm.NullableAmount, static (vm, amount) => vm.NullableAmount = amount);

		// Act
		entry.Text = typedText;

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(viewModel.NullableAmount, Is.EqualTo(2.75m));
			Assert.That(entry.Text, Is.EqualTo(typedText));
		});
	}

	[TestCase("en-US", "sv-SE", "en-US")]
	[TestCase("ar-EG", "en-US", "ar-EG")]
	[TestCase("ar-MA", "en-US", "ar-MA")]
	[TestCase("en-US", "ar-EG", "ar-EG")]
	public void TwoWayDecimalBindingStoresEachKeyOfANegativeNumberWhenTheCulturesUseDifferentMinusSigns(string cultureName, string uiCultureName, string typedSeparatorCultureName)
	{
		// Arrange
		ArgumentNullException.ThrowIfNull(viewModel);

		Thread.CurrentThread.CurrentCulture = new CultureInfo(cultureName);
		Thread.CurrentThread.CurrentUICulture = new CultureInfo(uiCultureName);
		viewModel.Amount = 2.5m;

		var typedSeparator = new CultureInfo(typedSeparatorCultureName).NumberFormat.NumberDecimalSeparator;

		var entry = new Entry
		{
			BindingContext = viewModel
		}.Bind(Entry.TextProperty, static (ViewModel vm) => vm.Amount, static (vm, amount) => vm.Amount = amount);

		entry.Text = string.Empty;

		// Act
		entry.Text += "-";
		entry.Text += "2";

		// Assert
		Assert.That(viewModel.Amount, Is.EqualTo(-2m));

		// Act
		entry.Text += typedSeparator;
		entry.Text += "7";
		entry.Text += "5";

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(viewModel.Amount, Is.EqualTo(-2.75m));
			Assert.That(entry.Text, Is.EqualTo($"-2{typedSeparator}75"));
		});
	}

	[TestCase("en-US", "sv-SE")]
	[TestCase("en-US", "ar-EG")]
	public void TwoWayDecimalBindingStoresEditOfANegativeSourceValueWhenTheUICultureUsesAnotherMinusSign(string cultureName, string uiCultureName)
	{
		// Arrange
		ArgumentNullException.ThrowIfNull(viewModel);

		Thread.CurrentThread.CurrentCulture = new CultureInfo(cultureName);
		Thread.CurrentThread.CurrentUICulture = new CultureInfo(uiCultureName);
		viewModel.Amount = -2.5m;

		var entry = new Entry
		{
			BindingContext = viewModel
		}.Bind(Entry.TextProperty, static (ViewModel vm) => vm.Amount, static (vm, amount) => vm.Amount = amount);

		// Act
		entry.Text = entry.Text[..^1];
		entry.Text = entry.Text[..^1];
		entry.Text += CultureInfo.CurrentCulture.NumberFormat.NumberDecimalSeparator;
		entry.Text += "7";

		// Assert
		Assert.That(viewModel.Amount, Is.EqualTo(-2.7m));
	}

	[TestCase("de-DE", "en-US", "de-DE", "2.75", "2.75", "2.755")]
	[TestCase("en-US", "de-DE", "en-US", "2,75", "2.75", "2.755")]
	[TestCase("de-DE", "en-US", "de-DE", "0.0", "0.0", "0.05")]
	public void TwoWayDecimalBindingShowsTheNewUIFormatWhenTheSourceRefreshesAfterTheUICultureChanges(string cultureName, string uiCultureName, string newUICultureName, string typedText, decimal typedAmount, decimal nextAmount)
	{
		// Arrange
		ArgumentNullException.ThrowIfNull(viewModel);

		Thread.CurrentThread.CurrentCulture = new CultureInfo(cultureName);
		Thread.CurrentThread.CurrentUICulture = new CultureInfo(uiCultureName);
		viewModel.Amount = 2.5m;

		var entry = new Entry
		{
			BindingContext = viewModel
		}.Bind(Entry.TextProperty, static (ViewModel vm) => vm.Amount, static (vm, amount) => vm.Amount = amount);

		entry.Text = typedText;

		// Act
		Thread.CurrentThread.CurrentUICulture = new CultureInfo(newUICultureName);
		viewModel.RaiseAllPropertiesChanged();

		// Assert
		Assert.That(entry.Text, Is.EqualTo(typedAmount.ToString(CultureInfo.CurrentUICulture)));

		// Act
		entry.Text += "5";

		// Assert
		Assert.That(viewModel.Amount, Is.EqualTo(nextAmount));
	}

	[Test]
	public void HandlersEntryThatSkipsALevelDoesNotThrowWhenAnIntermediateIsNull()
	{
		// Arrange
		var nestedViewModel = new NestedViewModel();

		Label? label = null;

		// Act & Assert
		Assert.DoesNotThrow(() => label = new Label
		{
			BindingContext = nestedViewModel
		}.Bind(
			Label.TextProperty,
			static (NestedViewModel vm) => vm.Model?.Model?.Title,
			[
				(static vm => vm, nameof(NestedViewModel.Model)),
				(static vm => vm.Model!.Model, nameof(ViewModel.Title))
			]));
		Assert.That(label?.Text, Is.Null);
	}

	[TestCase("tr-TR", "en-US", "1.234,50")]
	[TestCase("en-US", "tr-TR", "1,234.50")]
	[TestCase("de-DE", "de-DE", "1.234,50")]
	public void StringFormatUsesCurrentCultureWithAndWithoutSetter(string cultureName, string uiCultureName, string expectedText)
	{
		// Arrange
		ArgumentNullException.ThrowIfNull(viewModel);

		Thread.CurrentThread.CurrentCulture = new CultureInfo(cultureName);
		Thread.CurrentThread.CurrentUICulture = new CultureInfo(uiCultureName);
		viewModel.Percentage = 1234.5;

		// Act
		var entry = new Entry
		{
			BindingContext = viewModel
		}.Bind(Entry.TextProperty, static (ViewModel vm) => vm.Percentage, static (vm, percentage) => vm.Percentage = percentage, stringFormat: "{0:N2}");

		var label = new Label
		{
			BindingContext = viewModel
		}.Bind(Label.TextProperty, static (ViewModel vm) => vm.Percentage, stringFormat: "{0:N2}");

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(entry.Text, Is.EqualTo(expectedText));
			Assert.That(label.Text, Is.EqualTo(expectedText));
			Assert.That(viewModel.Percentage, Is.EqualTo(1234.5));
		});
	}

	[Test]
	public void TwoWayStringFormatDoesNotWriteRoundedValueBack()
	{
		// Arrange
		ArgumentNullException.ThrowIfNull(viewModel);

		viewModel.Percentage = 1.23456;

		var entry = new Entry
		{
			BindingContext = viewModel
		}.Bind(Entry.TextProperty, static (ViewModel vm) => vm.Percentage, static (vm, percentage) => vm.Percentage = percentage, stringFormat: "{0:F2}");

		// Act
		viewModel.Percentage = 2.34567;

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(entry.Text, Is.EqualTo("2.35"));
			Assert.That(viewModel.Percentage, Is.EqualTo(2.34567));
		});
	}

	[TestCase("", "")]
	[TestCase("tr-TR", "en-US")]
	[TestCase("en-US", "tr-TR")]
	public void TwoWayEntryDoesNotWriteTruncatedDateTimeBack(string cultureName, string uiCultureName)
	{
		// Arrange
		Thread.CurrentThread.CurrentCulture = new CultureInfo(cultureName);
		Thread.CurrentThread.CurrentUICulture = new CultureInfo(uiCultureName);

		var appointment = new DateTime(2026, 12, 18, 13, 14, 15, 678, DateTimeKind.Unspecified);
		var appointmentViewModel = new AppointmentViewModel { Start = appointment };

		// Act
		var entry = new Entry
		{
			BindingContext = appointmentViewModel
		}.Bind(Entry.TextProperty, static (AppointmentViewModel vm) => vm.Start, static (vm, start) => vm.Start = start);

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(entry.Text, Is.Not.Empty);
			Assert.That(appointmentViewModel.Start, Is.EqualTo(appointment));
		});
	}

	[TestCase("", "")]
	[TestCase("tr-TR", "en-US")]
	[TestCase("en-US", "en-US")]
	public void TwoWayEntryDoesNotWriteTruncatedDateTimeBackWhenSourceOrBindingContextChanges(string cultureName, string uiCultureName)
	{
		// Arrange
		Thread.CurrentThread.CurrentCulture = new CultureInfo(cultureName);
		Thread.CurrentThread.CurrentUICulture = new CultureInfo(uiCultureName);

		var changedStart = new DateTime(2026, 12, 18, 13, 14, 15, 678, DateTimeKind.Utc);
		var otherStart = new DateTime(2025, 12, 31, 23, 59, 59, 999, DateTimeKind.Utc);
		var appointmentViewModel = new AppointmentViewModel { Start = new DateTime(2026, 3, 4, 10, 0, 0) };
		var otherAppointmentViewModel = new AppointmentViewModel { Start = otherStart };

		var entry = new Entry
		{
			BindingContext = appointmentViewModel
		}.Bind(Entry.TextProperty, static (AppointmentViewModel vm) => vm.Start, static (vm, start) => vm.Start = start);

		// Act
		appointmentViewModel.Start = changedStart;

		// Assert
		Assert.That(appointmentViewModel.Start, Is.EqualTo(changedStart));
		Assert.That(appointmentViewModel.Start.Kind, Is.EqualTo(DateTimeKind.Utc));

		// Act
		entry.BindingContext = otherAppointmentViewModel;

		// Assert
		Assert.That(otherAppointmentViewModel.Start, Is.EqualTo(otherStart));
		Assert.That(otherAppointmentViewModel.Start.Kind, Is.EqualTo(DateTimeKind.Utc));
	}

	[TestCase("en-GB", "en-US")]
	[TestCase("en-US", "en-GB")]
	[TestCase("de-DE", "en-US")]
	[TestCase("tr-TR", "en-US")]
	[TestCase("en-US", "en-US")]
	public void TwoWayDateTimeBindingParsesTypedTextInTheCultureItIsShownIn(string cultureName, string uiCultureName)
	{
		// Arrange
		Thread.CurrentThread.CurrentCulture = new CultureInfo(cultureName);
		Thread.CurrentThread.CurrentUICulture = new CultureInfo(uiCultureName);

		var shownDate = new DateTime(2026, 3, 4, 10, 0, 0);
		var appointmentViewModel = new AppointmentViewModel { Start = shownDate };
		var typedText = new DateTime(2026, 3, 5, 10, 0, 0).ToString(CultureInfo.CurrentUICulture);

		// Act
		var entry = new Entry
		{
			BindingContext = appointmentViewModel
		}.Bind(Entry.TextProperty, static (AppointmentViewModel vm) => vm.Start, static (vm, start) => vm.Start = start);

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(entry.Text, Is.EqualTo(shownDate.ToString(CultureInfo.CurrentUICulture)));
			Assert.That(appointmentViewModel.Start, Is.EqualTo(shownDate));
		});

		// Act
		entry.Text = typedText;

		// Assert
		Assert.That(appointmentViewModel.Start, Is.EqualTo(new DateTime(2026, 3, 5, 10, 0, 0)));
	}

	[TestCase("en-GB", "en-US", "05/03/2026")]
	[TestCase("tr-TR", "en-US", "05.03.2026")]
	public void TwoWayDateTimeBindingWithStringFormatParsesTypedTextInTheRegionCulture(string cultureName, string uiCultureName, string typedText)
	{
		// Arrange
		Thread.CurrentThread.CurrentCulture = new CultureInfo(cultureName);
		Thread.CurrentThread.CurrentUICulture = new CultureInfo(uiCultureName);

		var appointmentViewModel = new AppointmentViewModel { Start = new DateTime(2026, 3, 4) };

		var entry = new Entry
		{
			BindingContext = appointmentViewModel
		}.Bind(Entry.TextProperty, static (AppointmentViewModel vm) => vm.Start, static (vm, start) => vm.Start = start, stringFormat: "{0:d}");

		// Act
		entry.Text = typedText;

		// Assert
		Assert.That(appointmentViewModel.Start, Is.EqualTo(new DateTime(2026, 3, 5)));
	}

	[TestCase("de-DE", "en-US", "2.75")]
	[TestCase("en-US", "tr-TR", "2,75")]
	public void TwoWayNullableDecimalBindingParsesTypedTextInTheCultureItIsShownIn(string cultureName, string uiCultureName, string typedText)
	{
		// Arrange
		ArgumentNullException.ThrowIfNull(viewModel);

		Thread.CurrentThread.CurrentCulture = new CultureInfo(cultureName);
		Thread.CurrentThread.CurrentUICulture = new CultureInfo(uiCultureName);
		viewModel.NullableAmount = 2.5m;

		var entry = new Entry
		{
			BindingContext = viewModel
		}.Bind(Entry.TextProperty, static (ViewModel vm) => vm.NullableAmount, static (vm, amount) => vm.NullableAmount = amount);

		// Act
		entry.Text = typedText;

		// Assert
		Assert.That(viewModel.NullableAmount, Is.EqualTo(2.75m));
	}

	[TestCase("en-GB", "en-US")]
	[TestCase("en-US", "en-GB")]
	public void TwoWayNullableDateTimeBindingShowsAndParsesTextInTheUICulture(string cultureName, string uiCultureName)
	{
		// Arrange
		Thread.CurrentThread.CurrentCulture = new CultureInfo(cultureName);
		Thread.CurrentThread.CurrentUICulture = new CultureInfo(uiCultureName);

		var shownDate = new DateTime(2026, 3, 4, 10, 0, 0);
		var typedDate = new DateTime(2026, 3, 5, 10, 0, 0);
		var appointmentViewModel = new AppointmentViewModel { End = shownDate };

		// Act
		var entry = new Entry
		{
			BindingContext = appointmentViewModel
		}.Bind(Entry.TextProperty, static (AppointmentViewModel vm) => vm.End, static (vm, end) => vm.End = end);

		// Assert
		Assert.That(entry.Text, Is.EqualTo(shownDate.ToString(CultureInfo.CurrentUICulture)));

		// Act
		entry.Text = typedDate.ToString(CultureInfo.CurrentUICulture);

		// Assert
		Assert.That(appointmentViewModel.End, Is.EqualTo(typedDate));
	}

	[Test]
	public void RemoveBindingStopsTypedBindingWriteBack()
	{
		// Arrange
		ArgumentNullException.ThrowIfNull(viewModel);

		var slider = new Slider
		{
			BindingContext = viewModel
		}.Bind(Slider.ValueProperty, static (ViewModel vm) => vm.Percentage, static (vm, percentage) => vm.Percentage = percentage);

		// Act
		slider.RemoveBinding(Slider.ValueProperty);
		slider.Value = 0.9;
		viewModel.Percentage = 0.1;

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(viewModel.Percentage, Is.EqualTo(0.1));
			Assert.That(slider.Value, Is.EqualTo(0.9));
		});
	}

	[Test]
	public void TwoWayBindingWithFallbackValueShowsFallbackWhenGetterCannotResolve()
	{
		// Arrange
		var nestedViewModel = new NestedViewModel();

		// Act
		var label = new Label
		{
			BindingContext = nestedViewModel
		}.Bind<Label, NestedViewModel, Color?, object?, Color>(
			Label.TextColorProperty,
			static vm => vm.Model!.TextColor,
			static (vm, color) => vm.Model!.TextColor = color,
			BindingMode.TwoWay,
			converter: null,
			fallbackValue: Colors.Orange);

		// Assert
		Assert.That(label.TextColor, Is.EqualTo(Colors.Orange));
	}

	[Test]
	public void TwoWayBindingShowsConverterNullResult()
	{
		// Arrange
		ArgumentNullException.ThrowIfNull(viewModel);

		viewModel.TextColor = Colors.Red;

		// Act
		var label = new Label
		{
			BindingContext = viewModel
		}.Bind<Label, ViewModel, Color?, object?, Color>(
			Label.TextColorProperty,
			static vm => vm.TextColor,
			static (vm, color) => vm.TextColor = color,
			BindingMode.TwoWay,
			converter: new NullConvertConverter());

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(label.TextColor, Is.Null);
			Assert.That(viewModel.TextColor, Is.EqualTo(Colors.Red));
		});
	}

	[TestCase("tr-TR")]
	[TestCase("az-Latn-AZ")]
	public void TypedBindingMatchesPropertyNamesOrdinallyInTurkishCulture(string cultureName)
	{
		// Arrange
		ArgumentNullException.ThrowIfNull(viewModel);

		Thread.CurrentThread.CurrentCulture = Thread.CurrentThread.CurrentUICulture = new CultureInfo(cultureName);

		var label = new Label
		{
			BindingContext = viewModel
		}.Bind(Label.TextProperty, static (ViewModel vm) => vm.SelectedItem);

		// Act
		viewModel.SelectedItem = "İstanbul ılık";

		// Assert
		Assert.That(label.Text, Is.EqualTo("İstanbul ılık"));
	}

	[Test]
	public void ExpressionGetterWithCastSetsCastValue()
	{
		// Arrange
		ArgumentNullException.ThrowIfNull(viewModel);

		viewModel.HeightRequest = 3.7;
		var label = new Label
		{
			BindingContext = viewModel
		};

		// Act
		label.Bind<Label, ViewModel, int>(Label.HeightRequestProperty, static vm => (int)vm.HeightRequest);

		// Assert
		Assert.That(label.HeightRequest, Is.EqualTo(3));
	}

	[Test]
	public void ExpressionGetterOverFieldSetsTargetValue()
	{
		// Arrange
		ArgumentNullException.ThrowIfNull(viewModel);

		viewModel.Nickname = "field";
		var label = new Label
		{
			BindingContext = viewModel
		};

		// Act
		label.Bind(Label.TextProperty, static (ViewModel vm) => vm.Nickname);

		// Assert
		Assert.That(label.Text, Is.EqualTo("field"));
	}

	[Test]
	public void BindingContextOfAnotherTypeWithSameMemberNameThrows()
	{
		// Arrange
		var label = new Label
		{
			BindingContext = new OtherViewModel { Title = "Rex" }
		};

		// Act & Assert
		Assert.Throws<InvalidOperationException>(() => label.Bind<Label, ViewModel, string?, object?, string>(Label.TextProperty, static vm => vm.Title, converter: (IValueConverter?)null, fallbackValue: "fallback"));
		Assert.That(label.Text, Is.Not.EqualTo("Rex"));
	}

	[Test]
	public void ConverterThatThrowsDoesNotThrowFromBind()
	{
		// Arrange
		var label = new Label
		{
			BindingContext = viewModel
		};

		// Act & Assert
		Assert.DoesNotThrow(() => label.Bind<Label, ViewModel, string?, object?, string>(Label.TextProperty, static vm => vm.Title, converter: new ThrowingConvertConverter()));
	}

	[Test]
	public void ConvertReturningDoNothingWithStringFormatAndSetterKeepsTargetValue()
	{
		// Arrange
		var entry = new Entry
		{
			BindingContext = viewModel,
			Text = "start"
		};

		// Act
		entry.Bind<Entry, ViewModel, double, object?, string>(
			Entry.TextProperty,
			static vm => vm.Percentage,
			static (vm, percentage) => vm.Percentage = percentage,
			BindingMode.TwoWay,
			converter: new DoNothingConvertConverter(),
			stringFormat: "{0}%");

		// Assert
		Assert.That(entry.Text, Is.EqualTo("start"));
	}

	[Test]
	public void ConvertBackReturningDoNothingDoesNotWriteToObjectSource()
	{
		// Arrange
		ArgumentNullException.ThrowIfNull(viewModel);

		var selectedItem = new object();
		viewModel.SelectedItem = selectedItem;
		var collectionView = new CollectionView
		{
			BindingContext = viewModel
		}.Bind<CollectionView, ViewModel, object?, object?, object?>(
			SelectableItemsView.SelectedItemProperty,
			static vm => vm.SelectedItem,
			static (vm, item) => vm.SelectedItem = item,
			BindingMode.TwoWay,
			converter: new DoNothingConvertBackConverter());

		// Act
		collectionView.SelectedItem = "picked";

		// Assert
		Assert.That(viewModel.SelectedItem, Is.SameAs(selectedItem));
	}

	[Test]
	public void BindDoesNotThrowWhenGetterThrows()
	{
		// Arrange
		var label = new Label
		{
			BindingContext = viewModel
		};

		// Act & Assert
		Assert.DoesNotThrow(() => label.Bind(Label.TextProperty, static (ViewModel vm) => vm.ThrowingText));
		Assert.That(label.Text, Is.EqualTo(Label.TextProperty.DefaultValue));
	}

	[Test]
	public void AppTwoWaySetBindingReplacesTypedBindingWithSetter()
	{
		// Arrange
		var firstViewModel = new ViewModel { Title = "first" };
		var secondViewModel = new ViewModel { Title = "second" };
		var entry = new Entry { BindingContext = firstViewModel }
			.Bind(Entry.TextProperty, static (ViewModel vm) => vm.Title, static (vm, title) => vm.Title = title, BindingMode.TwoWay);

		// Act
		entry.SetBinding(Entry.TextProperty, new Binding(nameof(ViewModel.Title), BindingMode.TwoWay, source: secondViewModel));

		// Assert
		Assert.That(entry.Text, Is.EqualTo("second"));

		// Act
		entry.Text = "typed";

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(firstViewModel.Title, Is.EqualTo("first"));
			Assert.That(secondViewModel.Title, Is.EqualTo("typed"));
		});
	}

	[Test]
	public void NestedPathWithNullOwner_ShowsFallbackWithoutFirstChanceNullReferenceException()
	{
		// Arrange
		var nestedViewModel = new NestedViewModel();
		var label = new Label { BindingContext = nestedViewModel };

		// Act
		var firstChanceNullReferenceExceptionCount = CountFirstChanceNullReferenceExceptions(() =>
			label.Bind(Label.TextProperty, static (NestedViewModel vm) => vm.Model!.Title, convert: static (string? title) => title, fallbackValue: "fallback"));

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(firstChanceNullReferenceExceptionCount, Is.Zero);
			Assert.That(label.Text, Is.EqualTo("fallback"));
		});

		// Act
		nestedViewModel.Model = new NestedViewModel { Title = "nested" };

		// Assert
		Assert.That(label.Text, Is.EqualTo("nested"));
	}

	[Test]
	public void NestedPathWithNullOwnerAndValueConverter_ShowsFallbackWithoutFirstChanceNullReferenceException()
	{
		// Arrange
		var nestedViewModel = new NestedViewModel();
		var label = new Label { BindingContext = nestedViewModel };
		var converter = new FuncConverter<string, string>(static title => title ?? string.Empty);

		// Act
		var firstChanceNullReferenceExceptionCount = CountFirstChanceNullReferenceExceptions(() =>
			label.Bind(Label.TextProperty, static (NestedViewModel vm) => vm.Model!.Title, converter: converter, fallbackValue: "fallback"));

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(firstChanceNullReferenceExceptionCount, Is.Zero);
			Assert.That(label.Text, Is.EqualTo("fallback"));
		});
	}

	[Test]
	public void HasValueGetter_SetsFalseWhileTheNullableIsNull()
	{
		// Arrange
		var viewModel = new ViewModel { Age = null };
		var button = new Button { BindingContext = viewModel };

		// Act
		button.Bind(Button.IsEnabledProperty, static (ViewModel vm) => vm.Age.HasValue);

		// Assert
		Assert.That(button.IsEnabled, Is.False);

		// Act
		viewModel.Age = 5;

		// Assert
		Assert.That(button.IsEnabled, Is.True);

		// Act
		viewModel.Age = null;

		// Assert
		Assert.That(button.IsEnabled, Is.False);
	}

	[Test]
	public void HasValueGetterWithValueConverter_ConvertsFalseWhileTheNullableIsNull()
	{
		// Arrange
		var label = new Label { BindingContext = new ViewModel { Age = null } };
		var converter = new FuncConverter<bool, string>(static hasAge => hasAge ? "known" : "unknown");

		// Act
		label.Bind(Label.TextProperty, static (ViewModel vm) => vm.Age.HasValue, converter: converter, fallbackValue: "fallback");

		// Assert
		Assert.That(label.Text, Is.EqualTo("unknown"));
	}

	[Test]
	public void NestedHasValueGetter_ShowsFallbackOnlyWhileTheOwnerOfTheNullableIsNull()
	{
		// Arrange
		var nestedViewModel = new NestedViewModel();
		var label = new Label { BindingContext = nestedViewModel };

		// Act
		var firstChanceNullReferenceExceptionCount = CountFirstChanceNullReferenceExceptions(() =>
			label.Bind(Label.TextProperty, static (NestedViewModel vm) => vm.Model!.Age.HasValue, convert: static (bool hasAge) => hasAge ? "known" : "unknown", fallbackValue: "fallback"));

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(firstChanceNullReferenceExceptionCount, Is.Zero);
			Assert.That(label.Text, Is.EqualTo("fallback"));
		});

		// Act
		nestedViewModel.Model = new NestedViewModel { Age = null };

		// Assert
		Assert.That(label.Text, Is.EqualTo("unknown"));

		// Act
		nestedViewModel.Model.Age = 5;

		// Assert
		Assert.That(label.Text, Is.EqualTo("known"));
	}

	[Test]
	public void NullableValueGetter_ShowsFallbackWithoutFirstChanceInvalidOperationExceptionWhileTheNullableIsNull()
	{
		// Arrange
		var viewModel = new ViewModel { Age = null };
		var label = new Label { BindingContext = viewModel };

		// Act
		var firstChanceInvalidOperationExceptionCount = CountFirstChanceExceptions<InvalidOperationException>(() =>
			label.Bind(Label.TextProperty, static (ViewModel vm) => vm.Age!.Value, convert: static (int age) => $"{age} years", fallbackValue: "fallback"));

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(firstChanceInvalidOperationExceptionCount, Is.Zero);
			Assert.That(label.Text, Is.EqualTo("fallback"));
		});

		// Act
		viewModel.Age = 5;

		// Assert
		Assert.That(label.Text, Is.EqualTo("5 years"));
	}

	[Test]
	public void SecondOneWayBindReplacesTwoWayBindingWithSetter()
	{
		// Arrange
		var firstViewModel = new ViewModel { Percentage = 0.1 };
		var secondViewModel = new ViewModel { Percentage = 0.2 };
		var slider = new Slider().Bind(Slider.ValueProperty, static (ViewModel vm) => vm.Percentage, static (vm, percentage) => vm.Percentage = percentage, source: firstViewModel);

		// Act
		slider.Bind(Slider.ValueProperty, static (ViewModel vm) => vm.Percentage, mode: BindingMode.OneWay, source: secondViewModel);

		// Assert
		Assert.That(slider.Value, Is.EqualTo(0.2));

		// Act
		secondViewModel.Percentage = 0.3;

		// Assert
		Assert.That(slider.Value, Is.EqualTo(0.3));

		// Act
		slider.Value = 0.9;

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(firstViewModel.Percentage, Is.EqualTo(0.1));
			Assert.That(secondViewModel.Percentage, Is.EqualTo(0.3));
		});
	}

	[Test]
	public void RemoveTypedBindingAfterRebindLeavesNoEarlierBinding()
	{
		// Arrange
		var firstViewModel = new ViewModel { Percentage = 0.1 };
		var secondViewModel = new ViewModel { Percentage = 0.2 };
		var slider = new Slider()
			.Bind(Slider.ValueProperty, static (ViewModel vm) => vm.Percentage, mode: BindingMode.OneWay, source: firstViewModel)
			.Bind(Slider.ValueProperty, static (ViewModel vm) => vm.Percentage, static (vm, percentage) => vm.Percentage = percentage, source: secondViewModel);

		// Act
		slider.RemoveTypedBinding(Slider.ValueProperty);
		firstViewModel.Percentage = 0.7;
		secondViewModel.Percentage = 0.8;

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(BindingHelpers.GetTypedBinding(slider, Slider.ValueProperty), Is.Null);
			Assert.That(slider.Value, Is.Not.EqualTo(0.7));
			Assert.That(slider.Value, Is.Not.EqualTo(0.8));
		});
	}

	[TestCase("de-DE")]
	[TestCase("tr-TR")]
	[TestCase("sv-SE")]
	[TestCase("az-Latn-AZ")]
	public void TwoWayBindingKeepsSourceValueWhenSourceChangesInCommaDecimalRegion(string cultureName)
	{
		// Arrange
		ArgumentNullException.ThrowIfNull(viewModel);

		Thread.CurrentThread.CurrentCulture = new CultureInfo(cultureName);
		Thread.CurrentThread.CurrentUICulture = new CultureInfo("en-US");

		var entry = new Entry
		{
			BindingContext = viewModel
		}.Bind(Entry.TextProperty, static (ViewModel vm) => vm.Percentage, static (vm, percentage) => vm.Percentage = percentage);

		// Act
		viewModel.Percentage = 2.5;

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(viewModel.Percentage, Is.EqualTo(2.5));
			Assert.That(entry.Text, Is.EqualTo("2,5"));
		});

		// Act
		entry.Text = "3,25";

		// Assert
		Assert.That(viewModel.Percentage, Is.EqualTo(3.25));
	}

	[Test]
	public void TwoWayBindingWritesUserEditAfterSourceChangeThatKeepsDisplayedText()
	{
		// Arrange
		ArgumentNullException.ThrowIfNull(viewModel);

		viewModel.Percentage = 0.66;
		var entry = new Entry
		{
			BindingContext = viewModel
		}.Bind(Entry.TextProperty, static (ViewModel vm) => vm.Percentage, static (vm, percentage) => vm.Percentage = percentage, stringFormat: "{0:F1}");

		Assume.That(entry.Text, Is.EqualTo("0.7"));

		// Act
		viewModel.Percentage = 0.71;

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(entry.Text, Is.EqualTo("0.7"));
			Assert.That(viewModel.Percentage, Is.EqualTo(0.71));
		});

		// Act
		entry.Text = "0.9";

		// Assert
		Assert.That(viewModel.Percentage, Is.EqualTo(0.9));
	}

	[Test]
	public void TwoWayBindingWithSetterDoesNotCallSetterWhenBoundOrWhenSourceChanges()
	{
		// Arrange
		ArgumentNullException.ThrowIfNull(viewModel);

		var setterCallCount = 0;
		var entry = new Entry
		{
			BindingContext = viewModel
		};

		// Act
		entry.Bind(Entry.TextProperty, static (ViewModel vm) => vm.Percentage, (vm, percentage) =>
		{
			setterCallCount++;
			vm.Percentage = percentage;
		});

		// Assert
		Assert.That(setterCallCount, Is.Zero);

		// Act
		viewModel.Percentage = 0.25;

		// Assert
		Assert.That(setterCallCount, Is.Zero);

		// Act
		entry.Text = "0.75";

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(setterCallCount, Is.EqualTo(1));
			Assert.That(viewModel.Percentage, Is.EqualTo(0.75));
		});
	}

	[Test]
	public void TwoWayStepperKeepsEditThatSourceCapsUntilSourceRaisesPropertyChanged()
	{
		// Arrange
		ArgumentNullException.ThrowIfNull(viewModel);

		viewModel.Percentage = 10;
		using var warnings = new TraceWarningRecorder();
		var stepper = new Stepper
		{
			BindingContext = viewModel
		}.Bind(Stepper.ValueProperty, static (ViewModel vm) => vm.Percentage, static (vm, percentage) => vm.Percentage = Math.Min(percentage, 10));

		// Act
		stepper.Value = 11;

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(stepper.Value, Is.EqualTo(11));
			Assert.That(viewModel.Percentage, Is.EqualTo(10));
			Assert.That(warnings.Messages, Is.Empty);
		});

		// Act
		viewModel.RaiseAllPropertiesChanged();

		// Assert
		Assert.That(stepper.Value, Is.EqualTo(10));
	}

	[Test]
	public void TwoWaySwitchShowsSourceValueWhenSetterIgnoresEditAndRaisesPropertyChanged()
	{
		// Arrange
		ArgumentNullException.ThrowIfNull(viewModel);

		var toggle = new Switch
		{
			BindingContext = viewModel
		}.Bind(Switch.IsToggledProperty, static (ViewModel vm) => vm.IsSubscribed, static (vm, _) => vm.RaiseAllPropertiesChanged());

		// Act
		((ISwitch)toggle).IsOn = true;

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(toggle.IsToggled, Is.False);
			Assert.That(viewModel.IsSubscribed, Is.False);
		});
	}

	[Test]
	public void TwoWayEntryKeepsSpaceTypedBetweenWordsWhenSourceTrims()
	{
		// Arrange
		ArgumentNullException.ThrowIfNull(viewModel);

		var entry = new Entry
		{
			BindingContext = viewModel
		}.Bind(Entry.TextProperty, static (ViewModel vm) => vm.Title, static (vm, title) => vm.Title = title?.Trim());

		// Act
		foreach (var key in "ab cd")
		{
			entry.Text += key;
		}

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(entry.Text, Is.EqualTo("ab cd"));
			Assert.That(viewModel.Title, Is.EqualTo("ab cd"));
		});
	}

	[Test]
	public void TwoWayEntryStoresNumberWhoseFirstDigitIsBelowTheMinimumOfTheSource()
	{
		// Arrange
		ArgumentNullException.ThrowIfNull(viewModel);

		viewModel.Percentage = 10;
		var entry = new Entry
		{
			BindingContext = viewModel
		}.Bind(Entry.TextProperty, static (ViewModel vm) => vm.Percentage, static (vm, percentage) => vm.Percentage = Math.Max(percentage, 10));

		// Act
		entry.Text = "2";

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(entry.Text, Is.EqualTo("2"));
			Assert.That(viewModel.Percentage, Is.EqualTo(10));
		});

		// Act
		entry.Text = "25";

		// Assert
		Assert.That(viewModel.Percentage, Is.EqualTo(25));
	}

	[Test]
	public void TwoWayEntryShowsCappedValueOnlyWhenSourceRaisesPropertyChanged()
	{
		// Arrange
		ArgumentNullException.ThrowIfNull(viewModel);

		var doesSourceRaisePropertyChanged = false;
		viewModel.Percentage = 10;
		var entry = new Entry
		{
			BindingContext = viewModel
		}.Bind(Entry.TextProperty, static (ViewModel vm) => vm.Percentage, (vm, percentage) =>
		{
			vm.Percentage = Math.Min(percentage, 10);
			if (doesSourceRaisePropertyChanged)
			{
				vm.RaiseAllPropertiesChanged();
			}
		});

		// Act
		entry.Text = "15";

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(entry.Text, Is.EqualTo("15"));
			Assert.That(viewModel.Percentage, Is.EqualTo(10));
		});

		// Act
		doesSourceRaisePropertyChanged = true;
		entry.Text = "155";

		// Assert
		Assert.That(entry.Text, Is.EqualTo("10"));
	}

	[TestCase(15)]
	[TestCase(-5)]
	public void TwoWayStepperTracesWarningWhenSourceValueIsOutsideItsLimits(double percentage)
	{
		// Arrange
		ArgumentNullException.ThrowIfNull(viewModel);

		viewModel.Percentage = 5;
		using var warnings = new TraceWarningRecorder();
		var stepper = new Stepper
		{
			Maximum = 10,
			BindingContext = viewModel
		}.Bind(Stepper.ValueProperty, static (ViewModel vm) => vm.Percentage, static (vm, value) => vm.Percentage = value);

		// Act
		viewModel.Percentage = percentage;

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(warnings.Messages, Has.Count.EqualTo(1));
			Assert.That(warnings.Messages[0], Does.Contain("Microsoft.Maui.Controls.Stepper.Value").And.Not.Contain(percentage.ToString(CultureInfo.InvariantCulture)));
			Assert.That(stepper.Value, Is.EqualTo(Math.Clamp(percentage, 0, 10)));
			Assert.That(viewModel.Percentage, Is.EqualTo(stepper.Value));
		});
	}

	[Test]
	public void TwoWayStepperTracesWarningWhenIntSourceValueIsOutsideItsLimits()
	{
		// Arrange
		ArgumentNullException.ThrowIfNull(viewModel);

		viewModel.Age = 150;
		using var warnings = new TraceWarningRecorder();
		var stepper = new Stepper
		{
			BindingContext = viewModel
		};

		// Act
		stepper.Bind(Stepper.ValueProperty, static (ViewModel vm) => vm.Age, static (vm, age) => vm.Age = age);

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(warnings.Messages, Has.Count.EqualTo(1));
			Assert.That(stepper.Value, Is.EqualTo(100));
			Assert.That(viewModel.Age, Is.EqualTo(100));
		});
	}

	[Test]
	public void TwoWaySliderTracesWarningWhenBoundBeforeItsMaximumIsSet()
	{
		// Arrange
		ArgumentNullException.ThrowIfNull(viewModel);

		viewModel.Percentage = 50;
		using var warnings = new TraceWarningRecorder();
		var slider = new Slider
		{
			BindingContext = viewModel
		};

		// Act
		slider.Bind(Slider.ValueProperty, static (ViewModel vm) => vm.Percentage, static (vm, value) => vm.Percentage = value);

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(warnings.Messages, Has.Count.EqualTo(1));
			Assert.That(slider.Value, Is.EqualTo(1));
			Assert.That(viewModel.Percentage, Is.EqualTo(1));
		});
	}

	[Test]
	public void TwoWaySliderTracesNothingWhenItsMaximumIsBoundFirst()
	{
		// Arrange
		ArgumentNullException.ThrowIfNull(viewModel);

		viewModel.HeightRequest = 100;
		viewModel.Percentage = 50;
		using var warnings = new TraceWarningRecorder();
		var slider = new Slider()
			.Bind(Slider.MaximumProperty, static (ViewModel vm) => vm.HeightRequest)
			.Bind(Slider.ValueProperty, static (ViewModel vm) => vm.Percentage, static (vm, value) => vm.Percentage = value);

		// Act
		slider.BindingContext = viewModel;

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(warnings.Messages, Is.Empty);
			Assert.That(slider.Value, Is.EqualTo(50));
			Assert.That(viewModel.Percentage, Is.EqualTo(50));
		});
	}

	[Test]
	public void TwoWaySliderTracesNothingWhenFloatSourceStoresItsMaximum()
	{
		// Arrange
		ArgumentNullException.ThrowIfNull(viewModel);

		viewModel.Rating = 0;
		using var warnings = new TraceWarningRecorder();
		var slider = new Slider
		{
			Maximum = 0.8,
			BindingContext = viewModel
		}.Bind(Slider.ValueProperty, static (ViewModel vm) => vm.Rating, static (vm, value) => vm.Rating = value);

		// Act
		slider.Value = 0.8;

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(warnings.Messages, Is.Empty);
			Assert.That(slider.Value, Is.EqualTo(0.8));
			Assert.That(viewModel.Rating, Is.EqualTo(0.8f));
		});
	}

	[Test]
	public void TwoWayDatePickerTracesWarningOnlyWhenSourceDateIsOutsideItsLimits()
	{
		// Arrange
		ArgumentNullException.ThrowIfNull(viewModel);

		var maximumDate = new DateTime(2026, 12, 22);
		viewModel.SelectedItem = maximumDate.AddHours(10);
		using var warnings = new TraceWarningRecorder();
		var datePicker = new DatePicker
		{
			MaximumDate = maximumDate,
			BindingContext = viewModel
		};

		// Act
		datePicker.Bind(DatePicker.DateProperty, static (ViewModel vm) => vm.SelectedItem, static (vm, date) => vm.SelectedItem = date);

		// Assert
		Assert.That(warnings.Messages, Is.Empty);

		// Act
		viewModel.SelectedItem = maximumDate.AddDays(1);

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(warnings.Messages, Has.Count.EqualTo(1));
			Assert.That(datePicker.Date, Is.EqualTo(maximumDate));
		});

		// Act
		viewModel.SelectedItem = default(DateTime);

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(warnings.Messages, Has.Count.EqualTo(2));
			Assert.That(datePicker.Date, Is.EqualTo(datePicker.MinimumDate));
		});
	}

	[Test]
	public void OneWaySliderTracesNothingAndShowsSourceValueOnceItsMaximumAllowsIt()
	{
		// Arrange
		ArgumentNullException.ThrowIfNull(viewModel);

		viewModel.Percentage = 50;
		using var warnings = new TraceWarningRecorder();
		var slider = new Slider
		{
			BindingContext = viewModel
		}.Bind(Slider.ValueProperty, static (ViewModel vm) => vm.Percentage, mode: BindingMode.OneWay);

		// Act
		slider.Maximum = 100;

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(warnings.Messages, Is.Empty);
			Assert.That(slider.Value, Is.EqualTo(50));
			Assert.That(viewModel.Percentage, Is.EqualTo(50));
		});
	}

	[Test]
	public void ThrowingSetterDoesNotThrowFromTargetChange()
	{
		// Arrange
		var entry = new Entry
		{
			BindingContext = viewModel
		}.Bind(Entry.TextProperty, static (ViewModel vm) => vm.Percentage, static (_, _) => throw new InvalidOperationException("The setter failed"));

		// Act & Assert
		Assert.DoesNotThrow(() => entry.Text = "0.75");
	}

	[Test]
	public void InvalidStringFormatWithSetterDoesNotThrow()
	{
		// Arrange
		var entry = new Entry
		{
			BindingContext = viewModel
		};

		// Act & Assert
		Assert.DoesNotThrow(() => entry.Bind(Entry.TextProperty, static (ViewModel vm) => vm.Percentage, static (vm, percentage) => vm.Percentage = percentage, stringFormat: "{0:F1"));
		Assert.That(entry.Text, Is.EqualTo("0.5"));
	}

	[Test]
	public void ReplacedContentKeepsPickerSelectionAndSliderValueInItsViewModel()
	{
		// Arrange
		var sizeViewModel = new SizeViewModel("Small", "Large") { SelectedSize = "Large", Quantity = 50 };
		var picker = CreateSizePicker();
		var slider = new Slider()
			.Bind(Slider.MaximumProperty, static (SizeViewModel vm) => vm.MaximumQuantity)
			.Bind(Slider.ValueProperty, static (SizeViewModel vm) => vm.Quantity, static (vm, quantity) => vm.Quantity = quantity);
		var host = new ContentView { BindingContext = sizeViewModel, Content = new VerticalStackLayout { Children = { picker, slider } } };

		// Act
		host.Content = new Label();

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(picker.SelectedItem, Is.Null);
			Assert.That(sizeViewModel.SelectedSize, Is.EqualTo("Large"));
			Assert.That(sizeViewModel.Quantity, Is.EqualTo(50));
		});
	}

	[Test]
	public void BindingContextChangeKeepsPickerSelectionInBothViewModels()
	{
		// Arrange
		var shirtViewModel = new SizeViewModel("Small", "Large") { SelectedSize = "Large" };
		var shoeViewModel = new SizeViewModel("38", "42") { SelectedSize = "42" };
		var picker = CreateSizePicker();
		picker.BindingContext = shirtViewModel;

		// Act
		picker.BindingContext = shoeViewModel;

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(shirtViewModel.SelectedSize, Is.EqualTo("Large"));
			Assert.That(shoeViewModel.SelectedSize, Is.EqualTo("42"));
			Assert.That(picker.SelectedItem, Is.EqualTo("42"));
		});

		// Act
		picker.SelectedItem = "38";

		// Assert
		Assert.That(shoeViewModel.SelectedSize, Is.EqualTo("38"));

		// Act
		picker.BindingContext = shirtViewModel;

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(shirtViewModel.SelectedSize, Is.EqualTo("Large"));
			Assert.That(shoeViewModel.SelectedSize, Is.EqualTo("38"));
			Assert.That(picker.SelectedItem, Is.EqualTo("Large"));
		});
	}

	[Test]
	public void TwoWayStepperWithSourceWritesToSourceWhenBindingContextIsAnotherObject()
	{
		// Arrange
		ArgumentNullException.ThrowIfNull(viewModel);

		var bindingContextViewModel = new ViewModel();
		var stepper = new Stepper
		{
			BindingContext = bindingContextViewModel
		}.Bind(Stepper.ValueProperty, static (ViewModel vm) => vm.Percentage, static (vm, percentage) => vm.Percentage = percentage, source: viewModel);
		var initialBindingContextPercentage = bindingContextViewModel.Percentage;

		// Act
		stepper.Value = 11;

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(viewModel.Percentage, Is.EqualTo(11));
			Assert.That(bindingContextViewModel.Percentage, Is.EqualTo(initialBindingContextPercentage));
		});
	}

	static Picker CreateSizePicker() => new Picker()
		.Bind(Picker.ItemsSourceProperty, static (SizeViewModel vm) => vm.Sizes)
		.Bind(Picker.SelectedItemProperty, static (SizeViewModel vm) => vm.SelectedSize, static (SizeViewModel vm, string? size) => vm.SelectedSize = size);

	static int CountFirstChanceNullReferenceExceptions(Action bind) => CountFirstChanceExceptions<NullReferenceException>(bind);

	static int CountFirstChanceExceptions<TException>(Action bind) where TException : Exception
	{
		var exceptionCount = 0;
		var testThreadId = Environment.CurrentManagedThreadId;
		void countExceptions(object? sender, System.Runtime.ExceptionServices.FirstChanceExceptionEventArgs eventArgs)
		{
			if (eventArgs.Exception is TException && Environment.CurrentManagedThreadId == testThreadId)
			{
				exceptionCount++;
			}
		}

		AppDomain.CurrentDomain.FirstChanceException += countExceptions;
		try
		{
			bind();
		}
		finally
		{
			AppDomain.CurrentDomain.FirstChanceException -= countExceptions;
		}

		return exceptionCount;
	}

	sealed class ThrowingConvertConverter : IValueConverter
	{
		public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new InvalidOperationException("The converter failed");

		public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => value;
	}

	sealed class OtherViewModel
	{
		public string? Title { get; init; }
	}

	sealed class SizeViewModel(params string[] sizes)
	{
		public string[] Sizes { get; } = sizes;

		public string? SelectedSize { get; set; }

		public double MaximumQuantity { get; } = 100;

		public double Quantity { get; set; }
	}

	sealed class DoNothingConvertBackConverter : IValueConverter
	{
		public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value;

		public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => Binding.DoNothing;
	}

	sealed class NullConvertConverter : IValueConverter
	{
		public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => null;

		public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => value;
	}

	sealed class ThrowingConvertBackConverter : IValueConverter
	{
		public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value;

		public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new FormatException();
	}

	sealed class NullConvertBackConverter : IValueConverter
	{
		public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value;

		public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => null;
	}

	sealed class UnsetValueConvertBackConverter : IValueConverter
	{
		public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value;

		public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => BindableProperty.UnsetValue;
	}

	sealed class DoNothingConvertConverter : IValueConverter
	{
		public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => Binding.DoNothing;

		public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => value;
	}

	sealed class NonReversibleConverter : IValueConverter
	{
		public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value is double sourceValue ? sourceValue / 2 : value;

		public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => value is double targetValue ? targetValue / 10 : value;
	}

	sealed class ConvertBackCountingConverter(object? convertBackValue, Func<object?, object?>? convert = null) : IValueConverter
	{
		public int ConvertBackCount { get; private set; }

		public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => convert?.Invoke(value) ?? value;

		public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
		{
			ConvertBackCount++;
			return convertBackValue;
		}
	}

	class ViewModel : INotifyPropertyChanged
	{
		public const double DefaultPercentage = 0.5;
		public const double DefaultHeightRequest = 500;

		public ViewModel()
		{
			Command = new Command(() => TextColor = colors.Skip(Random.Shared.Next(colors.Keys.Count())).First().Value);
		}

		public event PropertyChangedEventHandler? PropertyChanged;

		public static Color DefaultColor { get; } = Colors.Transparent;

		public bool IsRed => Equals(TextColor, Colors.Red);

		public Guid Id { get; } = Guid.NewGuid();

		public ICommand Command { get; }

		public object? SelectedItem
		{
			get;
			set => SetProperty(ref field, value);
		}

		public double HeightRequest
		{
			get;
			set => SetProperty(ref field, value);
		} = DefaultHeightRequest;

		public double Percentage
		{
			get;
			set => SetProperty(ref field, value);
		} = DefaultPercentage;

		public Color? TextColor
		{
			get;
			set => SetProperty(ref field, value);
		} = DefaultColor;

		public float Rating
		{
			get;
			set => SetProperty(ref field, value);
		}

		public decimal Amount
		{
			get;
			set => SetProperty(ref field, value);
		}

		public decimal? NullableAmount
		{
			get;
			set => SetProperty(ref field, value);
		}

		public int? Age
		{
			get;
			set => SetProperty(ref field, value);
		}

		public string? Title
		{
			get;
			set => SetProperty(ref field, value);
		}

		public bool IsSubscribed
		{
			get;
			set => SetProperty(ref field, value);
		}

		public string ThrowingText => Title ?? throw new InvalidOperationException("The getter failed");

#pragma warning disable CA1051 // A field is the point: expression getters must also bind fields
		public string? Nickname;
#pragma warning restore CA1051

		protected void SetProperty<T>(ref T backingStore, in T value, [CallerMemberName] in string propertyName = "")
		{
			if (EqualityComparer<T>.Default.Equals(backingStore, value))
			{
				return;
			}

			backingStore = value;

			OnPropertyChanged(propertyName);
		}

		public void RaiseAllPropertiesChanged() => OnPropertyChanged(string.Empty);

		void OnPropertyChanged([CallerMemberName] string propertyName = "") =>
			PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
	}

	sealed class NestedViewModel : ViewModel
	{
		public NestedViewModel? Model
		{
			get;
			set => SetProperty(ref field, value);
		}
	}

	sealed class AppointmentViewModel : INotifyPropertyChanged
	{
		public event PropertyChangedEventHandler? PropertyChanged;

		public DateTime? End
		{
			get;
			set
			{
				if (field == value)
				{
					return;
				}

				field = value;
				PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(End)));
			}
		}

		public DateTime Start
		{
			get;
			set
			{
				if (field == value)
				{
					return;
				}

				field = value;
				PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Start)));
			}
		}
	}

	sealed class AllPropertiesChangedEntry : Entry
	{
		bool suppressTextPropertyChanged;

		public void SetTextWithoutNotification(string text)
		{
			suppressTextPropertyChanged = true;
			Text = text;
			suppressTextPropertyChanged = false;
		}

		public void RaiseAllPropertiesChanged() => base.OnPropertyChanged(string.Empty);

		protected override void OnPropertyChanged(string? propertyName = null)
		{
			if (suppressTextPropertyChanged && string.Equals(propertyName, TextProperty.PropertyName, StringComparison.Ordinal))
			{
				return;
			}

			base.OnPropertyChanged(propertyName);
		}
	}
}