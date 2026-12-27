using CommunityToolkit.Maui.Markup.UnitTests.Mocks;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

// Pages that fill or build their UI in OnSizeAllocated or OnHandlerChanging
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