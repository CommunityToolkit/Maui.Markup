#pragma warning disable MCTM008 // These tests run the bindings that the analyzer reports, to prove what they do at run time
using System.ComponentModel;
using System.Windows.Input;
using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

[TestFixture(typeof(Label))] // Derived from View
class GesturesExtensionsTests<TGestureElement> : BaseMarkupTestFixture where TGestureElement : View, IGestureRecognizers, new()
{
	[Test]
	public void BindTapGestureDefaults()
	{
		var gestureElement = new TGestureElement();

		gestureElement.BindTapGesture(nameof(ViewModel.SetGuidCommand));

		Assert.That(gestureElement.GestureRecognizers, Has.Count.EqualTo(1));
		Assert.That(gestureElement.GestureRecognizers[0], Is.InstanceOf<TapGestureRecognizer>());
		BindingHelpers.AssertBindingExists((TapGestureRecognizer)gestureElement.GestureRecognizers[0], TapGestureRecognizer.CommandProperty, nameof(ViewModel.SetGuidCommand));
	}

	[Test]
	public void BindTapGesturePositionalParameters()
	{
		const int numberOfTaps = 2;

		var gestureElement = new TGestureElement();
		object commandSource = new ViewModel();
		object parameterSource = new ViewModel();

		gestureElement.BindTapGesture(nameof(ViewModel.SetGuidCommand), commandSource, nameof(ViewModel.Id), parameterSource, numberOfTaps);

		Assert.Multiple(() =>
		{
			Assert.That(gestureElement.GestureRecognizers, Has.Count.EqualTo(1));
			Assert.That(gestureElement.GestureRecognizers[0], Is.InstanceOf<TapGestureRecognizer>());
			Assert.That(((TapGestureRecognizer)gestureElement.GestureRecognizers[0]).NumberOfTapsRequired, Is.EqualTo(numberOfTaps));
		});
		BindingHelpers.AssertBindingExists((TapGestureRecognizer)gestureElement.GestureRecognizers[0], TapGestureRecognizer.CommandProperty, nameof(ViewModel.SetGuidCommand), source: commandSource);
		BindingHelpers.AssertBindingExists((TapGestureRecognizer)gestureElement.GestureRecognizers[0], TapGestureRecognizer.CommandParameterProperty, nameof(ViewModel.Id), source: parameterSource);
	}

	[Test]
	public void TapGesture()
	{
		const int numberOfTaps = 2;
		int taps = 0;

		var gestureElement = new TGestureElement();

		gestureElement.TapGesture(() => taps++, numberOfTaps);
		((TapGestureRecognizer)gestureElement.GestureRecognizers[0]).SendTapped(gestureElement);

		Assert.Multiple(() =>
		{
			Assert.That(taps, Is.GreaterThan(0));
			Assert.That(gestureElement.GestureRecognizers, Has.Count.EqualTo(1));
			Assert.That(gestureElement.GestureRecognizers[0], Is.InstanceOf<TapGestureRecognizer>());
			Assert.That(((TapGestureRecognizer)gestureElement.GestureRecognizers[0]).NumberOfTapsRequired, Is.EqualTo(numberOfTaps));
		});
	}

	[Test]
	public void BindSwipeGestureDefaults()
	{
		var gestureElement = new TGestureElement();

		gestureElement.BindSwipeGesture(nameof(ViewModel.SetGuidCommand));

		Assert.That(gestureElement.GestureRecognizers, Has.Count.EqualTo(1));
		Assert.That(gestureElement.GestureRecognizers[0], Is.InstanceOf<SwipeGestureRecognizer>());
		BindingHelpers.AssertBindingExists((SwipeGestureRecognizer)gestureElement.GestureRecognizers[0], SwipeGestureRecognizer.CommandProperty, nameof(ViewModel.SetGuidCommand));
	}

	[Test]
	public void BindSwipeGesturePositionalParameters()
	{
		const SwipeDirection direction = SwipeDirection.Up;
		const uint threshold = 2000;

		var gestureElement = new TGestureElement();
		object commandSource = new ViewModel();
		object parameterSource = new ViewModel();

		gestureElement.BindSwipeGesture(nameof(ViewModel.SetGuidCommand), commandSource, nameof(ViewModel.Id), parameterSource, direction, threshold);

		Assert.Multiple(() =>
		{
			Assert.That(gestureElement.GestureRecognizers, Has.Count.EqualTo(1));
			Assert.That(gestureElement.GestureRecognizers[0], Is.InstanceOf<SwipeGestureRecognizer>());
			Assert.That(((SwipeGestureRecognizer)gestureElement.GestureRecognizers[0]).Direction, Is.EqualTo(direction));
			Assert.That(((SwipeGestureRecognizer)gestureElement.GestureRecognizers[0]).Threshold, Is.EqualTo(threshold));
		});

		BindingHelpers.AssertBindingExists((SwipeGestureRecognizer)gestureElement.GestureRecognizers[0], SwipeGestureRecognizer.CommandProperty, nameof(ViewModel.SetGuidCommand), source: commandSource);
		BindingHelpers.AssertBindingExists((SwipeGestureRecognizer)gestureElement.GestureRecognizers[0], SwipeGestureRecognizer.CommandParameterProperty, nameof(ViewModel.Id), source: parameterSource);
	}

	[Test]
	public void PanGesture()
	{
		const int touchPoints = 2;
		int panCount = 0;

		var gestureElement = new TGestureElement();

		gestureElement.PanGesture(OnPan, touchPoints);
		((IPanGestureController)gestureElement.GestureRecognizers[0]).SendPan(null, 1, 2, 1);

		Assert.Multiple(() =>
		{
			Assert.That(panCount, Is.EqualTo(1));
			Assert.That(gestureElement.GestureRecognizers, Has.Count.EqualTo(1));
			Assert.That(gestureElement.GestureRecognizers[0], Is.InstanceOf<PanGestureRecognizer>());
			Assert.That(((PanGestureRecognizer)gestureElement.GestureRecognizers[0]).TouchPoints, Is.EqualTo(touchPoints));
		});

		void OnPan(object? sender, PanUpdatedEventArgs e) => panCount++;
	}

	[Test]
	public void PinchGesture()
	{
		int pinchCount = 0;

		var gestureElement = new TGestureElement();

		gestureElement.PinchGesture(OnPinch);
		((IPinchGestureController)gestureElement.GestureRecognizers[0]).SendPinch(null, 2, new Microsoft.Maui.Graphics.Point());

		Assert.Multiple(() =>
		{
			Assert.That(pinchCount, Is.EqualTo(1));
			Assert.That(gestureElement.GestureRecognizers, Has.Count.EqualTo(pinchCount));
			Assert.That(gestureElement.GestureRecognizers[0], Is.InstanceOf<PinchGestureRecognizer>());
		});

		void OnPinch(object? sender, PinchGestureUpdatedEventArgs e) => pinchCount++;
	}

	[Test]
	public void SwipeGesture()
	{
		const SwipeDirection direction = SwipeDirection.Up;
		const uint threshold = 2000;
		int swipeCount = 0;

		var gestureElement = new TGestureElement();

		gestureElement.SwipeGesture(OnSwipe, direction, threshold);
		((SwipeGestureRecognizer)gestureElement.GestureRecognizers[0]).SendSwiped(null, direction);

		Assert.Multiple(() =>
		{
			Assert.That(swipeCount, Is.EqualTo(1));
			Assert.That(gestureElement.GestureRecognizers, Has.Count.EqualTo(1));
			Assert.That(gestureElement.GestureRecognizers[0], Is.InstanceOf<SwipeGestureRecognizer>());
			Assert.That(((SwipeGestureRecognizer)gestureElement.GestureRecognizers[0]).Direction, Is.EqualTo(direction));
			Assert.That(((SwipeGestureRecognizer)gestureElement.GestureRecognizers[0]).Threshold, Is.EqualTo(threshold));
		});

		void OnSwipe(object? sender, SwipedEventArgs e) => swipeCount++;
	}

	[Test]
	public void MultipleGestures()
	{
		var gestureElement = new TGestureElement();

		gestureElement.PanGesture();
		gestureElement.SwipeGesture();

		Assert.Multiple(() =>
		{
			Assert.That(gestureElement.GestureRecognizers, Has.Count.EqualTo(2));
			Assert.That(gestureElement.GestureRecognizers[0], Is.InstanceOf<PanGestureRecognizer>());
			Assert.That(gestureElement.GestureRecognizers[1], Is.InstanceOf<SwipeGestureRecognizer>());
		});
	}

	[Test]
	public void SupportDerivedFromLabel() // A View
	{
		Assert.That(new DerivedFromLabel().PanGesture(), Is.InstanceOf<DerivedFromLabel>());
	}
}

[TestFixture(typeof(Label))] // Derived from View
class GesturesExtensionsTypedBindingsTests<TGestureElement> : BaseMarkupTestFixture where TGestureElement : View, IGestureRecognizers, new()
{
	[Test]
	public void BindTapGestureDefaults()
	{
		var viewModel = new ViewModel();

		var gestureElement = new TGestureElement
		{
			BindingContext = viewModel
		};

		gestureElement.BindTapGesture(getter: static (ViewModel vm) => vm.SetGuidCommand);

		Assert.Multiple(() =>
		{
			Assert.That(gestureElement.GestureRecognizers, Has.Count.EqualTo(1));
			Assert.That(gestureElement.GestureRecognizers[0], Is.InstanceOf<TapGestureRecognizer>());
		});

		BindingHelpers.AssertTypedBindingExists((TapGestureRecognizer)gestureElement.GestureRecognizers[0], TapGestureRecognizer.CommandProperty, BindingMode.OneWay, gestureElement.BindingContext);
	}

	[Test]
	public void BindTapGestureDefaultsWithNestedBindings()
	{
		// Arrange
		var gestureElement = new TGestureElement
		{
			BindingContext = new ViewModel()
		};

		// Act
		gestureElement.BindTapGesture(
			getter: static (ViewModel vm) => vm.NestedCommand.SetGuidCommand,
			[
				(static vm => vm, nameof(ViewModel.NestedCommand)),
				(static vm => vm.NestedCommand, nameof(ViewModel.NestedCommand.SetGuidCommand))
			],
			mode: BindingMode.OneTime);

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(gestureElement.GestureRecognizers, Has.Count.EqualTo(1));
			Assert.That(gestureElement.GestureRecognizers[0], Is.InstanceOf<TapGestureRecognizer>());
		});

		BindingHelpers.AssertTypedBindingExists((TapGestureRecognizer)gestureElement.GestureRecognizers[0], TapGestureRecognizer.CommandProperty, BindingMode.OneTime, gestureElement.BindingContext);
		Assert.That(((TapGestureRecognizer)gestureElement.GestureRecognizers[0]).Command, Is.SameAs(((ViewModel)gestureElement.BindingContext).NestedCommand.SetGuidCommand));
	}

	[Test]
	public void BindTapGestureExpressionOverloadBindsNestedCommandAndParameter()
	{
		// Arrange
		var gestureElement = new TGestureElement
		{
			BindingContext = new ViewModel()
		};

		// Act
		gestureElement.BindTapGesture(
			getter: static (ViewModel vm) => vm.NestedCommand.SetGuidCommand,
			commandBindingMode: BindingMode.OneTime,
			parameterGetter: static (ViewModel vm) => vm.NestedCommand.Id);

		// Assert
		var tapGestureRecognizer = (TapGestureRecognizer)gestureElement.GestureRecognizers[0];

		Assert.Multiple(() =>
		{
			Assert.That(tapGestureRecognizer.Command, Is.SameAs(((ViewModel)gestureElement.BindingContext).NestedCommand.SetGuidCommand));
			Assert.That(tapGestureRecognizer.CommandParameter, Is.EqualTo(((ViewModel)gestureElement.BindingContext).NestedCommand.Id));
		});
	}

	[Test]
	public void BindTapGesturePositionalParameters()
	{
		const int numberOfTaps = 2;
		var guid = Guid.NewGuid();
		var viewModel = new ViewModel();

		var gestureElement = new TGestureElement
		{
			BindingContext = viewModel
		};

		gestureElement.BindTapGesture(
			getter: static (ViewModel vm) => vm.SetGuidCommand,
			commandBindingMode: BindingMode.OneTime,
			parameterGetter: (ViewModel vm) => guid,
			parameterBindingMode: BindingMode.OneTime,
			numberOfTapsRequired: numberOfTaps);

		var tapGestureRecognizer = (TapGestureRecognizer)gestureElement.GestureRecognizers[0];

		Assert.That(viewModel.Id, Is.EqualTo(Guid.Empty));

		tapGestureRecognizer.SendTapped(gestureElement);

		Assert.Multiple(() =>
		{
			Assert.That(viewModel.Id, Is.EqualTo(guid));
			Assert.That(gestureElement.GestureRecognizers, Has.Count.EqualTo(1));
			Assert.That(gestureElement.GestureRecognizers[0], Is.InstanceOf<TapGestureRecognizer>());
			Assert.That(tapGestureRecognizer.NumberOfTapsRequired, Is.EqualTo(numberOfTaps));
		});

		BindingHelpers.AssertTypedBindingExists(tapGestureRecognizer, TapGestureRecognizer.CommandProperty, BindingMode.OneTime, gestureElement.BindingContext);
		BindingHelpers.AssertTypedBindingExists(tapGestureRecognizer, TapGestureRecognizer.CommandParameterProperty, BindingMode.OneTime, gestureElement.BindingContext);
	}

	[Test]
	public void BindTapGesturePositionalParametersWithNestedBindings()
	{
		// Arrange
		const int numberOfTaps = 2;

		var gestureElement = new TGestureElement
		{
			BindingContext = new ViewModel()
		};
		object commandSource = gestureElement.BindingContext;
		object parameterSource = gestureElement.BindingContext;

		// Act
		gestureElement.BindTapGesture(
			getter: static (ViewModel vm) => vm.NestedCommand.SetGuidCommand,
			[
				(static vm => vm, nameof(ViewModel.NestedCommand)),
				(static vm => vm.NestedCommand, nameof(ViewModel.NestedCommand.SetGuidCommand))
			],
			commandBindingMode: BindingMode.OneTime,
			parameterGetter: static (ViewModel vm) => vm.NestedCommand.Id,
			parameterHandlers:
			[
				(static vm => vm, nameof(ViewModel.NestedCommand)),
				(static vm => vm.NestedCommand, nameof(ViewModel.NestedCommand.Id))
			],
			numberOfTapsRequired: numberOfTaps);

		// Assert
		var tapGestureRecognizer = (TapGestureRecognizer)gestureElement.GestureRecognizers[0];

		Assert.Multiple(() =>
		{
			Assert.That(gestureElement.GestureRecognizers, Has.Count.EqualTo(1));
			Assert.That(gestureElement.GestureRecognizers[0], Is.InstanceOf<TapGestureRecognizer>());
			Assert.That(tapGestureRecognizer.NumberOfTapsRequired, Is.EqualTo(numberOfTaps));
		});

		BindingHelpers.AssertTypedBindingExists(tapGestureRecognizer, TapGestureRecognizer.CommandProperty, BindingMode.OneTime, gestureElement.BindingContext);
		BindingHelpers.AssertTypedBindingExists(tapGestureRecognizer, TapGestureRecognizer.CommandParameterProperty, BindingMode.OneWay, gestureElement.BindingContext);
		Assert.Multiple(() =>
		{
			Assert.That(tapGestureRecognizer.Command, Is.SameAs(((ViewModel)gestureElement.BindingContext).NestedCommand.SetGuidCommand));
			Assert.That(tapGestureRecognizer.CommandParameter, Is.EqualTo(((ViewModel)gestureElement.BindingContext).NestedCommand.Id));
		});
	}

	[Test]
	public void BindSwipeGestureDefaults()
	{
		var gestureElement = new TGestureElement
		{
			BindingContext = new ViewModel()
		};

		gestureElement.BindSwipeGesture(getter: static (ViewModel vm) => vm.SetGuidCommand);

		Assert.That(gestureElement.GestureRecognizers, Has.Count.EqualTo(1));
		Assert.That(gestureElement.GestureRecognizers[0], Is.InstanceOf<SwipeGestureRecognizer>());
		BindingHelpers.AssertTypedBindingExists((SwipeGestureRecognizer)gestureElement.GestureRecognizers[0], SwipeGestureRecognizer.CommandProperty, BindingMode.OneWay, gestureElement.BindingContext);
	}

	[Test]
	public void BindSwipeGestureWithNestedBindings()
	{
		// Arrange
		var gestureElement = new TGestureElement
		{
			BindingContext = new ViewModel()
		};

		// Act
		gestureElement.BindSwipeGesture(
			getter: static (ViewModel vm) => vm.NestedCommand.SetGuidCommand,
			[
				(static vm => vm, nameof(ViewModel.NestedCommand)),
				(static vm => vm.NestedCommand, nameof(ViewModel.NestedCommand.SetGuidCommand))
			],
			mode: BindingMode.OneTime);

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(gestureElement.GestureRecognizers, Has.Count.EqualTo(1));
			Assert.That(gestureElement.GestureRecognizers[0], Is.InstanceOf<SwipeGestureRecognizer>());
		});

		BindingHelpers.AssertTypedBindingExists((SwipeGestureRecognizer)gestureElement.GestureRecognizers[0], SwipeGestureRecognizer.CommandProperty, BindingMode.OneTime, gestureElement.BindingContext);
		Assert.That(((SwipeGestureRecognizer)gestureElement.GestureRecognizers[0]).Command, Is.SameAs(((ViewModel)gestureElement.BindingContext).NestedCommand.SetGuidCommand));
	}

	[Test]
	public void BindSwipeGestureExpressionOverloadBindsNestedCommandAndParameter()
	{
		// Arrange
		var gestureElement = new TGestureElement
		{
			BindingContext = new ViewModel()
		};

		// Act
		gestureElement.BindSwipeGesture(
			getter: static (ViewModel vm) => vm.NestedCommand.SetGuidCommand,
			commandBindingMode: BindingMode.OneTime,
			parameterGetter: static (ViewModel vm) => vm.NestedCommand.Id);

		// Assert
		var swipeGestureRecognizer = (SwipeGestureRecognizer)gestureElement.GestureRecognizers[0];

		Assert.Multiple(() =>
		{
			Assert.That(swipeGestureRecognizer.Command, Is.SameAs(((ViewModel)gestureElement.BindingContext).NestedCommand.SetGuidCommand));
			Assert.That(swipeGestureRecognizer.CommandParameter, Is.EqualTo(((ViewModel)gestureElement.BindingContext).NestedCommand.Id));
		});
	}

	[Test]
	public void BindSwipeGesturePositionalParameters()
	{
		const SwipeDirection direction = SwipeDirection.Up;
		const uint threshold = 2000;

		var guid = Guid.NewGuid();
		var viewModel = new ViewModel();

		var gestureElement = new TGestureElement
		{
			BindingContext = viewModel
		};

		gestureElement.BindSwipeGesture(
			getter: static (ViewModel vm) => vm.SetGuidCommand,
			commandBindingMode: BindingMode.OneTime,
			parameterGetter: (ViewModel vm) => guid,
			parameterBindingMode: BindingMode.OneTime,
			direction: direction,
			threshold: threshold);

		Assert.That(viewModel.Id, Is.EqualTo(Guid.Empty));

		var swipeGestureRecognizer = (SwipeGestureRecognizer)gestureElement.GestureRecognizers[0];
		Assert.That(viewModel.Id, Is.EqualTo(Guid.Empty));

		swipeGestureRecognizer.SendSwiped(gestureElement, direction);

		Assert.Multiple(() =>
		{
			Assert.That(viewModel.Id, Is.EqualTo(guid));
			Assert.That(gestureElement.GestureRecognizers, Has.Count.EqualTo(1));
			Assert.That(gestureElement.GestureRecognizers[0], Is.InstanceOf<SwipeGestureRecognizer>());
			Assert.That(((SwipeGestureRecognizer)gestureElement.GestureRecognizers[0]).Direction, Is.EqualTo(direction));
			Assert.That(((SwipeGestureRecognizer)gestureElement.GestureRecognizers[0]).Threshold, Is.EqualTo(threshold));
		});

		BindingHelpers.AssertTypedBindingExists((SwipeGestureRecognizer)gestureElement.GestureRecognizers[0], SwipeGestureRecognizer.CommandProperty, BindingMode.OneTime, gestureElement.BindingContext);
		BindingHelpers.AssertTypedBindingExists((SwipeGestureRecognizer)gestureElement.GestureRecognizers[0], SwipeGestureRecognizer.CommandParameterProperty, BindingMode.OneTime, gestureElement.BindingContext);
	}

	[Test]
	public void BindSwipeGesturePositionalParametersWithNestedBindings()
	{
		// Arrange
		const SwipeDirection direction = SwipeDirection.Up;
		const uint threshold = 2000;

		var gestureElement = new TGestureElement
		{
			BindingContext = new ViewModel()
		};

		// Act
		gestureElement.BindSwipeGesture(
			getter: static (ViewModel vm) => vm.NestedCommand.SetGuidCommand,
			[
				(static vm => vm, nameof(ViewModel.NestedCommand)),
				(static vm => vm.NestedCommand, nameof(ViewModel.NestedCommand.SetGuidCommand))
			],
			commandBindingMode: BindingMode.OneTime,
			parameterGetter: static (ViewModel vm) => vm.NestedCommand.Id,
			parameterHandlers:
			[
				(static vm => vm, nameof(ViewModel.NestedCommand)),
				(static vm => vm.NestedCommand, nameof(ViewModel.NestedCommand.Id))
			],
			direction: direction,
			threshold: threshold);

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(gestureElement.GestureRecognizers, Has.Count.EqualTo(1));
			Assert.That(gestureElement.GestureRecognizers[0], Is.InstanceOf<SwipeGestureRecognizer>());
			Assert.That(((SwipeGestureRecognizer)gestureElement.GestureRecognizers[0]).Direction, Is.EqualTo(direction));
			Assert.That(((SwipeGestureRecognizer)gestureElement.GestureRecognizers[0]).Threshold, Is.EqualTo(threshold));
		});

		BindingHelpers.AssertTypedBindingExists((SwipeGestureRecognizer)gestureElement.GestureRecognizers[0], SwipeGestureRecognizer.CommandProperty, BindingMode.OneTime, gestureElement.BindingContext);
		BindingHelpers.AssertTypedBindingExists((SwipeGestureRecognizer)gestureElement.GestureRecognizers[0], SwipeGestureRecognizer.CommandParameterProperty, BindingMode.OneWay, gestureElement.BindingContext);
		Assert.Multiple(() =>
		{
			var swipeGestureRecognizer = (SwipeGestureRecognizer)gestureElement.GestureRecognizers[0];
			Assert.That(swipeGestureRecognizer.Command, Is.SameAs(((ViewModel)gestureElement.BindingContext).NestedCommand.SetGuidCommand));
			Assert.That(swipeGestureRecognizer.CommandParameter, Is.EqualTo(((ViewModel)gestureElement.BindingContext).NestedCommand.Id));
		});
	}

	[Test]
	public void BindTapGestureExpressionOverloadUpdatesCommandWhenNestedMemberChanges()
	{
		// Arrange
		var firstCommand = new Command(static () => { });
		var secondCommand = new Command(static () => { });
		var viewModel = new ObservableParentViewModel
		{
			Child = new ObservableChildViewModel(firstCommand)
		};

		var gestureElement = new TGestureElement
		{
			BindingContext = viewModel
		}.BindTapGesture(static (ObservableParentViewModel vm) => vm.Child!.Command);

		var tapGestureRecognizer = (TapGestureRecognizer)gestureElement.GestureRecognizers[0];
		Assume.That(tapGestureRecognizer.Command, Is.SameAs(firstCommand));

		// Act
		viewModel.Child.Command = secondCommand;

		// Assert
		Assert.That(tapGestureRecognizer.Command, Is.SameAs(secondCommand));
	}

	[Test]
	public void BindTapGestureExpressionOverloadUpdatesCommandWhenIntermediateObjectIsReplaced()
	{
		// Arrange
		var firstCommand = new Command(static () => { });
		var secondCommand = new Command(static () => { });
		var viewModel = new ObservableParentViewModel
		{
			Child = new ObservableChildViewModel(firstCommand)
		};

		var gestureElement = new TGestureElement
		{
			BindingContext = viewModel
		}.BindTapGesture(static (ObservableParentViewModel vm) => vm.Child!.Command);

		var tapGestureRecognizer = (TapGestureRecognizer)gestureElement.GestureRecognizers[0];
		Assume.That(tapGestureRecognizer.Command, Is.SameAs(firstCommand));

		// Act
		viewModel.Child = new ObservableChildViewModel(secondCommand);

		// Assert
		Assert.That(tapGestureRecognizer.Command, Is.SameAs(secondCommand));
	}

	[Test]
	[Obsolete]
	public void MultipleGestureBindings()
	{
		var gestureElement = new TGestureElement
		{
			BindingContext = new ViewModel()
		}.BindSwipeGesture(getter: static (ViewModel vm) => vm.SetGuidCommand)
			.BindTapGesture(getter: static (ViewModel vm) => vm.SetGuidCommand);

		Assert.Multiple(() =>
		{
			Assert.That(gestureElement.GestureRecognizers, Has.Count.EqualTo(2));
			Assert.That(gestureElement.GestureRecognizers[0], Is.InstanceOf<SwipeGestureRecognizer>());
			Assert.That(gestureElement.GestureRecognizers[1], Is.InstanceOf<TapGestureRecognizer>());
		});
	}

	[Test]
	public void BindTapGestureWithCapturedCommandGetterThrowsInvalidOperationException()
	{
		var capturedCommand = new Command(static () => { });
		var gestureElement = new TGestureElement
		{
			BindingContext = new ViewModel()
		};

		Assert.Throws<InvalidOperationException>(() => gestureElement.BindTapGesture((ViewModel _) => capturedCommand));
	}

	[Test]
	public void BindSwipeGestureWithCapturedCommandGetterThrowsInvalidOperationException()
	{
		var capturedCommand = new Command(static () => { });
		var gestureElement = new TGestureElement
		{
			BindingContext = new ViewModel()
		};

		Assert.Throws<InvalidOperationException>(() => gestureElement.BindSwipeGesture((ViewModel _) => capturedCommand));
	}

	[Test]
	public void BindTapGestureIdentityParameterGetterBindsTheBindingContextAndFollowsItsChanges()
	{
		// Arrange
		var viewModel = new ViewModel();
		var nextViewModel = new ViewModel();
		var gestureElement = new TGestureElement { BindingContext = viewModel };

		// Act
		gestureElement.BindTapGesture(
			static (ViewModel vm) => vm.SetGuidCommand,
			parameterGetter: static (ViewModel vm) => vm);

		// Assert
		var tapGestureRecognizer = (TapGestureRecognizer)gestureElement.GestureRecognizers[0];
		Assert.Multiple(() =>
		{
			Assert.That(tapGestureRecognizer.Command, Is.SameAs(viewModel.SetGuidCommand));
			Assert.That(tapGestureRecognizer.CommandParameter, Is.SameAs(viewModel));
		});

		// Act
		gestureElement.BindingContext = nextViewModel;

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(tapGestureRecognizer.Command, Is.SameAs(nextViewModel.SetGuidCommand));
			Assert.That(tapGestureRecognizer.CommandParameter, Is.SameAs(nextViewModel));
		});
	}

	[Test]
	public void BindSwipeGestureIdentityParameterGetterBindsTheBindingContextAndFollowsItsChanges()
	{
		// Arrange
		var viewModel = new ViewModel();
		var nextViewModel = new ViewModel();
		var gestureElement = new TGestureElement { BindingContext = viewModel };

		// Act
		gestureElement.BindSwipeGesture(
			static (ViewModel vm) => vm.SetGuidCommand,
			parameterGetter: static (ViewModel vm) => vm);

		// Assert
		var swipeGestureRecognizer = (SwipeGestureRecognizer)gestureElement.GestureRecognizers[0];
		Assert.Multiple(() =>
		{
			Assert.That(swipeGestureRecognizer.Command, Is.SameAs(viewModel.SetGuidCommand));
			Assert.That(swipeGestureRecognizer.CommandParameter, Is.SameAs(viewModel));
		});

		// Act
		gestureElement.BindingContext = nextViewModel;

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(swipeGestureRecognizer.Command, Is.SameAs(nextViewModel.SetGuidCommand));
			Assert.That(swipeGestureRecognizer.CommandParameter, Is.SameAs(nextViewModel));
		});
	}

	[Test]
	public void BindGestureIdentityParameterGetterWithTwoWayModePassesTheBindingContext()
	{
		// Arrange
		var bindingContext = new ViewModel();
		var gestureElement = new TGestureElement { BindingContext = bindingContext };

		// Act
		gestureElement
			.BindTapGesture(
				static (ViewModel vm) => vm.SetGuidCommand,
				parameterGetter: static (ViewModel vm) => vm,
				parameterBindingMode: BindingMode.TwoWay)
			.BindSwipeGesture(
				static (ViewModel vm) => vm.SetGuidCommand,
				parameterGetter: static (ViewModel vm) => vm,
				parameterBindingMode: BindingMode.TwoWay);

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(((TapGestureRecognizer)gestureElement.GestureRecognizers[0]).CommandParameter, Is.SameAs(bindingContext));
			Assert.That(((SwipeGestureRecognizer)gestureElement.GestureRecognizers[1]).CommandParameter, Is.SameAs(bindingContext));
		});
	}

	[Test]
	public void BindGestureIdentityParameterGetterWithSetterThrowsAndAddsNoGesture()
	{
		// Arrange
		var gestureElement = new TGestureElement();

		// Act & Assert
		Assert.Multiple(() =>
		{
			Assert.Throws<InvalidOperationException>(() => gestureElement.BindTapGesture(
				static (ViewModel vm) => vm.SetGuidCommand,
				parameterGetter: static (ViewModel vm) => vm,
				parameterSetter: static (_, _) => { }));
			Assert.Throws<InvalidOperationException>(() => gestureElement.BindSwipeGesture(
				static (ViewModel vm) => vm.SetGuidCommand,
				parameterGetter: static (ViewModel vm) => vm,
				parameterSetter: static (_, _) => { }));
			Assert.That(gestureElement.GestureRecognizers, Is.Empty);
		});
	}
}

class DerivedFromLabel : Label
{
}

class DerivedFromGestureRecognizer : GestureRecognizer
{
}

class ViewModel
{
	public ViewModel()
	{
		SetGuidCommand = new Command<Guid>(guid => Id = guid);
	}

	public ICommand SetGuidCommand { get; }

	public NestedCommand NestedCommand { get; } = new();

	public Guid Id { get; private set; }
}

class NestedCommand
{
	public NestedCommand()
	{
		SetGuidCommand = new Command<Guid>(guid => Id = guid);
	}

	public ICommand SetGuidCommand { get; }

	public Guid Id { get; private set; }
}

sealed class ObservableParentViewModel : INotifyPropertyChanged
{
	public event PropertyChangedEventHandler? PropertyChanged;

	public ObservableChildViewModel? Child
	{
		get;
		set
		{
			field = value;
			PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Child)));
		}
	}
}

sealed class ObservableChildViewModel(ICommand command) : INotifyPropertyChanged
{
	public event PropertyChangedEventHandler? PropertyChanged;

	public ICommand Command
	{
		get;
		set
		{
			field = value;
			PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Command)));
		}
	} = command;
}