using System.ComponentModel;
using CommunityToolkit.Maui.Markup.UnitTests.Mocks;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

// Pages that fill or build their UI in OnSizeAllocated, OnHandlerChanging, an event of the page or an async method
partial class RebuildOnHotReloadTests
{
	[Test]
	public void PageThatFillsItsViewsInOnSizeAllocated_FillsTheNewOnesAfterTwoEdits()
	{
		// Arrange
		var page = new FretboardPage();
		OpenWindow(page);
		GiveSize(page);
		var previousContent = page.Content;

		// Act
		ApplyHotReload();
		ApplyHotReload();

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(page.Content, Is.Not.SameAs(previousContent));
			Assert.That(((Layout)page.Content).Children, Has.Count.EqualTo(1));
			Assert.That(page.Widths, Has.All.EqualTo(100));
		});
	}

	[Test]
	public void PageWithoutASize_DoesNotRunOnSizeAllocated()
	{
		// Arrange
		var page = new FretboardPage();
		OpenWindow(page);

		// Act
		ApplyHotReload();

		// Assert
		Assert.That(page.Widths, Is.Empty);
	}

	[Test]
	public void PageThatBuildsInOnHandlerChanging_SubscribesOnceToItsNewViewsAfterTwoEdits()
	{
		// Arrange
		var page = new ColorPage();
		OpenWindow(page);
		page.Handler = new PageHandlerStub();
		var previousContent = page.Content;

		// Act
		ApplyHotReload();
		ApplyHotReload();
		page.MoveSlider(10);

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(page.Content, Is.Not.SameAs(previousContent));
			Assert.That(page.TextOnScreen, Is.EqualTo("10"));
			Assert.That(page.CountOfSubscriptions, Is.EqualTo(1));
		});
	}

	[Test]
	public void PageThatBuildsInOnHandlerChanging_BuildsOnceWhenItGetsItsHandlerAfterAnEdit()
	{
		// Arrange
		var page = new ColorPage();
		OpenWindow(page);

		// Act
		ApplyHotReload();
		var contentWithoutHandler = page.Content;
		page.Handler = new PageHandlerStub();
		page.MoveSlider(10);

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(contentWithoutHandler, Is.Null);
			Assert.That(page.TextOnScreen, Is.EqualTo("10"));
			Assert.That(page.CountOfSubscriptions, Is.EqualTo(1));
		});
	}

	// Each edit adds one more handler, and each handler only changes the views of its own UI
	[Test]
	public void PageEventThatChangesLocalViews_ChangesTheNewOnesAfterFiftyEdits_AndTheViewModelOnce()
	{
		// Arrange
		var volume = new VolumeViewModel();
		var page = new VolumePage(volume);
		OpenWindow(page);

		// Act
		for (var edit = 0; edit < 50; edit++)
		{
			ApplyHotReload();
		}

		GiveSize(page);

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(((Layout)page.Content).Children.OfType<Label>().Single().Text, Is.EqualTo("100"));
			Assert.That(volume.ReceivedLevels, Is.EqualTo(new[] { 100d }));
		});
	}

	[Test]
	public async Task PageThatLoadsItsDataBeforeItBuildsItsUI_KeepsItsOldUI_AndSaysSo()
	{
		// Arrange
		var page = new ForecastPage();
		OpenWindow(page);
		await page.LoadAsync("Sunny");
		var previousContent = page.Content;
		using var log = new RecordingTraceListener();

		// Act
		ApplyHotReload();

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(page.Content, Is.SameAs(previousContent));
			Assert.That(page.BuildCount, Is.EqualTo(1));
			Assert.That(log.Text, Does.Contain($"{nameof(ForecastPage)} keeps its old UI after a Hot Reload"));
		});
	}

	[Test]
	public async Task PageThatBuildsItsUIInAnAsyncCallback_KeepsItsOldUI_AndTheViewModelKeepsItsValue()
	{
		// Arrange
		var pizza = new PizzaViewModel();
		var page = new PizzaPage(pizza);
		OpenWindow(page);
		await page.FinishLoadingAsync();
		var previousContent = page.Content;
		pizza.Size = "Large";
		using var log = new RecordingTraceListener();

		// Act
		ApplyHotReload();
		await page.FinishLoadingAsync();

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(page.Content, Is.SameAs(previousContent));
			Assert.That(pizza.Size, Is.EqualTo("Large"));
			Assert.That(log.Text, Does.Contain($"{nameof(PizzaPage)} keeps its old UI after a Hot Reload"));
		});
	}

	[Test]
	public void PageThatReplacesItsLoadingIndicatorOnTheMainThread_ShowsItsUIAfterAnEdit()
	{
		// Arrange
		var page = new WeatherPage();
		OpenWindow(page);

		// Act
		page.Forecast = "Rain";
		ApplyHotReload();

		// Assert
		Assert.That(page.Content, Is.TypeOf<Label>().With.Property(nameof(Label.Text)).EqualTo("Rain"));
	}

	[Test]
	public async Task PageWhoseAsyncEventHandlerReplacesItsUI_IsRebuilt_AndTheNewButtonReplacesIt()
	{
		// Arrange
		var page = new ReceiptPage();
		OpenWindow(page);
		var previousContent = page.Content;

		// Act
		ApplyHotReload();
		var rebuiltContent = page.Content;
		((IButtonController)rebuiltContent).SendClicked();
		await page.FinishLoadingAsync();

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(rebuiltContent, Is.TypeOf<Button>().And.Not.SameAs(previousContent));
			Assert.That(((Label)page.Content).Text, Is.EqualTo("Paid"));
		});
	}

	[RebuildOnHotReload]
	sealed partial class FretboardPage : ContentPage
	{
		readonly VerticalStackLayout rootLayout = new();

		public FretboardPage() => Content = rootLayout;

		public List<double> Widths { get; } = [];

		protected override void OnSizeAllocated(double width, double height)
		{
			UpdateLayout();
			Widths.Add(width);
			base.OnSizeAllocated(width, height);
		}

		void UpdateLayout()
		{
			rootLayout.Clear();
			rootLayout.Add(new Label().Text("Fretboard"));
		}
	}

	abstract class PageWithSubscriptions : ContentPage
	{
		public int CountOfSubscriptions => Subscriptions.Count;

		protected List<IDisposable> Subscriptions { get; } = [];

		protected abstract void SetupUserInterface();

		protected abstract void SetupObservables();

		protected override void OnHandlerChanging(HandlerChangingEventArgs args)
		{
			base.OnHandlerChanging(args);

			if (args.OldHandler is not null)
			{
				Subscriptions.ForEach(static subscription => subscription.Dispose());
				Subscriptions.Clear();
			}

			if (args.NewHandler is not null)
			{
				SetupUserInterface();
				SetupObservables();
			}
		}
	}

	[RebuildOnHotReload]
	sealed partial class ColorPage : PageWithSubscriptions
	{
		Label? colorLabel;
		Slider? redSlider;

		public string? TextOnScreen => (Content as Layout)?.Children.OfType<Label>().Single().Text;

		public void MoveSlider(double red) => ((Layout)Content).Children.OfType<Slider>().Single().Value = red;

		protected override void SetupUserInterface() => Content = new VerticalStackLayout
		{
			new Label().Assign(out colorLabel),
			new Slider(0, 255, 0).Assign(out redSlider)
		};

		protected override void SetupObservables()
		{
			if (redSlider is not null && colorLabel is not null)
			{
				Subscriptions.Add(new SliderValues(redSlider).Subscribe(new TextOfLabel(colorLabel)));
			}
		}
	}

	[RebuildOnHotReload]
	sealed partial class VolumePage : ContentPage
	{
		public VolumePage(VolumeViewModel volume)
		{
			BindingContext = volume;
			var label = new Label();
			var slider = new Slider(0, 1000, 0)
				.Bind(Slider.ValueProperty, static (VolumeViewModel volume) => volume.Level, static (VolumeViewModel volume, double level) => volume.Level = level);
			SizeChanged += (_, _) =>
			{
				label.Text = FormattableString.Invariant($"{Width}");
				slider.Value = Width;
			};
			Content = new VerticalStackLayout { label, slider };
		}
	}

	sealed class VolumeViewModel
	{
		public List<double> ReceivedLevels { get; } = [];

		public double Level
		{
			get => ReceivedLevels.LastOrDefault();
			set => ReceivedLevels.Add(value);
		}
	}

	[RebuildOnHotReload]
	sealed partial class ForecastPage : ContentPage
	{
		readonly TaskCompletionSource<string> forecastSource = new();
		readonly TaskCompletionSource contentShownSource = new();

		public ForecastPage() => Build();

		public int BuildCount { get; private set; }

		public Task LoadAsync(string forecast)
		{
			forecastSource.SetResult(forecast);
			return contentShownSource.Task;
		}

		async void Build()
		{
			BuildCount++;
#pragma warning disable MCTM024 // The test proves what the warning says
			Content = new Label { Text = await forecastSource.Task };
#pragma warning restore MCTM024
			contentShownSource.SetResult();
		}
	}

	sealed class PizzaViewModel : INotifyPropertyChanged
	{
		public event PropertyChangedEventHandler? PropertyChanged;

		public IReadOnlyList<string> Sizes { get; } = ["Small", "Large"];

		public string? Size
		{
			get;
			set
			{
				field = value;
				PropertyChanged?.Invoke(this, new(nameof(Size)));
			}
		} = "Small";
	}

	abstract class LoadingPage : ContentPage
	{
		TaskCompletionSource loadedSource = new();

		protected Task LoadAsync() => loadedSource.Task;

		// The mocked dispatcher has no queue, so the code after the await runs inside SetResult
		public Task FinishLoadingAsync()
		{
			var previousSource = loadedSource;
			loadedSource = new();
			previousSource.SetResult();
			return previousSource.Task;
		}
	}

	[RebuildOnHotReload]
	sealed partial class PizzaPage : LoadingPage
	{
		public PizzaPage(PizzaViewModel pizza)
		{
			BindingContext = pizza;
			Build();
		}

		void Build() => Dispatcher.Dispatch(async () =>
		{
#pragma warning disable MCTM024 // The test proves what the warning says
			await LoadAsync();
#pragma warning restore MCTM024
			var sizePicker = new Picker();
			sizePicker.SetBinding(Picker.ItemsSourceProperty, new Binding(nameof(PizzaViewModel.Sizes)));
			sizePicker.SetBinding(Picker.SelectedItemProperty, new Binding(nameof(PizzaViewModel.Size)));
			Content = sizePicker;
		});
	}

	[RebuildOnHotReload]
	sealed partial class WeatherPage : ContentPage
	{
		public WeatherPage()
		{
			Content = new ActivityIndicator();
			ShowForecast();
		}

		public string Forecast { get; set; } = "Sun";

		void ShowForecast() => Dispatcher.Dispatch(() => Content = new Label { Text = Forecast });
	}

	[RebuildOnHotReload]
	sealed partial class ReceiptPage : LoadingPage
	{
		public ReceiptPage() => Build();

		void Build() => Content = new Button().OnClicked(async () =>
		{
			await LoadAsync();
			Content = new Label { Text = "Paid" };
		});
	}

	sealed class SliderValues(Slider slider) : IObservable<double>
	{
		public IDisposable Subscribe(IObserver<double> observer)
		{
			slider.ValueChanged += HandleValueChanged;
			return new Subscription(() => slider.ValueChanged -= HandleValueChanged);

			void HandleValueChanged(object? sender, ValueChangedEventArgs args) => observer.OnNext(args.NewValue);
		}
	}

	sealed class TextOfLabel(Label label) : IObserver<double>
	{
		public void OnNext(double value) => label.Text = FormattableString.Invariant($"{value}");

		public void OnCompleted()
		{
		}

		public void OnError(Exception error)
		{
		}
	}

	sealed class Subscription(Action unsubscribe) : IDisposable
	{
		public void Dispose() => unsubscribe();
	}
}