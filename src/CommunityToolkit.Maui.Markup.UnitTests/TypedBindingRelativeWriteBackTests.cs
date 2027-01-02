#pragma warning disable MCTM010, MCTM012 // These tests run the bindings that the analyzer reports, to prove what they do at run time
using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

class TypedBindingRelativeWriteBackTests : BaseMarkupTestFixture
{
	[Test]
	public void AncestorBindingContext_BindTwoWay_ReadsAndWritesTheViewModelItShows()
	{
		// Arrange
		var first = new SearchViewModel { Query = "first" };
		var second = new SearchViewModel { Query = "second" };
		var entry = new Entry().BindTwoWay(Entry.TextProperty, static (SearchViewModel vm) => vm.Query, source: Relative.AncestorBindingContext<SearchViewModel>());
		var page = new SearchPage { BindingContext = first, Content = new VerticalStackLayout { entry } };

		// Act
		((ITextInput)entry).Text = "typed in the first";
		page.BindingContext = second;
		var textOfTheSecond = entry.Text;
		((ITextInput)entry).Text = "typed in the second";

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(textOfTheSecond, Is.EqualTo("second"));
			Assert.That((first.Query, second.Query), Is.EqualTo(("typed in the first", "typed in the second")));
		}
	}

	[Test]
	public void Ancestor_BindTwoWay_WritesThePageUntilTheViewLeavesIt()
	{
		// Arrange
		var entry = new Entry().BindTwoWay(Entry.TextProperty, static (ContentPage page) => page.Title, source: Relative.Ancestor<ContentPage>());
		var layout = new VerticalStackLayout { entry };
		var page = new ContentPage { Title = "News", Content = layout };

		// Act
		entry.Text = "typed";
		var titleOnThePage = page.Title;
		layout.Remove(entry);

		// Assert
		Assert.That((titleOnThePage, page.Title), Is.EqualTo(("typed", "typed")));
	}

	[Test]
	public void AncestorBindingContext_BindTwoWay_SliderMaximumShrinksWithTheViewModel_LeavesTheOldViewModelAlone()
	{
		// Arrange
		var source = Relative.AncestorBindingContext<SearchViewModel>();
		var first = new SearchViewModel { Maximum = 100, Volume = 80 };
		var second = new SearchViewModel { Maximum = 10, Volume = 5 };
		var slider = new Slider()
			.Bind(Slider.MaximumProperty, static (SearchViewModel vm) => vm.Maximum, source: source)
			.BindTwoWay(Slider.ValueProperty, static (SearchViewModel vm) => vm.Volume, source: source);
		var page = new ContentPage { BindingContext = first, Content = new VerticalStackLayout { slider } };

		// Act
		page.BindingContext = second;

		// Assert
		Assert.That((first.Volume, second.Volume), Is.EqualTo((80d, 5d)));
	}

	[TestCase(true)]
	[TestCase(false)]
	public void BindTwoWay_PropertyThatCannotBeWritten_ThroughARelativeSource_OnlyReads(bool isBindingContext)
	{
		// Arrange
		var viewModel = new SearchViewModel();
		var entry = new Entry();
		var page = new SearchPage { BindingContext = viewModel, Content = new VerticalStackLayout { entry } };
		if (isBindingContext)
		{
			entry.BindTwoWay(Entry.TextProperty, static (SearchViewModel vm) => vm.Summary, source: Relative.AncestorBindingContext<SearchViewModel>());
		}
		else
		{
			entry.BindTwoWay(Entry.TextProperty, static (SearchPage searchPage) => searchPage.Summary, source: Relative.Ancestor<SearchPage>());
		}

		var firstText = entry.Text;

		// Act
		entry.Text = "typed";

		// Assert
		Assert.That((firstText, viewModel.Summary, page.Summary), Is.EqualTo(("summary", "summary", "summary")));
	}

	[Test]
	public void BindWithoutASetter_ThroughARelativeSource_TracesForAPropertyThatIsNotMauis()
	{
		// Arrange
		using var warnings = new TraceWarningRecorder();
		var control = new SearchControl();

		// Act
		control.Bind(SearchControl.QueryProperty, static (SearchViewModel vm) => vm.Summary, source: Relative.AncestorBindingContext<SearchViewModel>());
		control.Bind(SearchControl.QueryProperty, static (SearchPage page) => page.Summary, source: Relative.Ancestor<SearchPage>());

		// Assert
		Assert.That(warnings.Messages, Has.Count.EqualTo(2));
	}

	[Test]
	public void OneWayToSource_BindWithoutASetter_ThroughARelativeSource_BindsNothing()
	{
		// Arrange
		var entry = new Entry { Text = "kept" }
			.Bind(Entry.TextProperty, static (SearchViewModel vm) => vm.Query, mode: BindingMode.OneWayToSource, source: Relative.AncestorBindingContext<SearchViewModel>());
		var viewModel = new SearchViewModel();

		// Act
		_ = new SearchPage { BindingContext = viewModel, Content = new VerticalStackLayout { entry } };

		// Assert
		Assert.That((entry.Text, viewModel.Query), Is.EqualTo(("kept", "")));
	}

	// The bindings are written inside SearchPage, which is where C# lets its private property be written
	[TestCase(true)]
	[TestCase(false)]
	public void BindTwoWay_PrivatePropertyOfThePage_WithThisOrAnAncestorAsSource_IsWritten(bool isAncestor)
	{
		// Arrange
		var page = new SearchPage();

		// Act
		page.TypeIntoThePrivateProperty(isAncestor, "typed");

		// Assert
		Assert.That(page.Filter, Is.EqualTo("typed"));
	}

	[Test]
	public void BindTwoWay_DefaultPropertyWithAViewModelAsSource_ReadsAndWritesIt()
	{
		// Arrange
		var viewModel = new SearchViewModel { Query = "first" };
		var entry = new Entry { BindingContext = "unrelated" }.BindTwoWay(static (SearchViewModel vm) => vm.Query, source: viewModel);
		var firstText = entry.Text;

		// Act
		entry.Text = "typed";

		// Assert
		Assert.That((firstText, viewModel.Query), Is.EqualTo(("first", "typed")));
	}

	[Test]
	public void Bind_DefaultPropertyWithASetterConvertAndARelativeSource_ReadsAndWritesTheViewModel()
	{
		// Arrange
		var viewModel = new SearchViewModel { Volume = 2 };
		var entry = new Entry().Bind(
			static (SearchViewModel vm) => vm.Volume,
			setter: static (SearchViewModel vm, double volume) => vm.Volume = volume,
			convert: static (double volume) => volume.ToString(CultureInfo.InvariantCulture),
			convertBack: static (string? text) => double.Parse(text!, CultureInfo.InvariantCulture),
			source: Relative.AncestorBindingContext<SearchViewModel>());
		_ = new SearchPage { BindingContext = viewModel, Content = new VerticalStackLayout { entry } };
		var firstText = entry.Text;

		// Act
		entry.Text = "3.5";

		// Assert
		Assert.That((firstText, viewModel.Volume), Is.EqualTo(("2", 3.5d)));
	}

	[Test]
	public void BindTwoWay_ConvertAndARelativeSource_ReadsAndWritesTheViewModel()
	{
		// Arrange
		var viewModel = new SearchViewModel { Volume = 2 };
		var entry = new Entry().BindTwoWay(
			Entry.TextProperty,
			static (SearchViewModel vm) => vm.Volume,
			convert: static (double volume) => volume.ToString(CultureInfo.InvariantCulture),
			convertBack: static (string? text) => double.Parse(text!, CultureInfo.InvariantCulture),
			source: Relative.AncestorBindingContext<SearchViewModel>());
		_ = new SearchPage { BindingContext = viewModel, Content = new VerticalStackLayout { entry } };
		var firstText = entry.Text;

		// Act
		entry.Text = "3.5";

		// Assert
		Assert.That((firstText, viewModel.Volume), Is.EqualTo(("2", 3.5d)));
	}

	[Test]
	public void BindWithoutASetter_ThroughEveryKindOfSource_OnlyReads()
	{
		// Arrange
		var viewModel = new SearchViewModel { Query = "view model" };
		var fromViewModel = new Entry().Bind(Entry.TextProperty, static (SearchViewModel vm) => vm.Query, source: viewModel);
		var fromBindingContext = new Entry().Bind(Entry.TextProperty, static (SearchViewModel vm) => vm.Query, source: Relative.AncestorBindingContext<SearchViewModel>());
		var fromAncestor = new Entry().Bind(Entry.TextProperty, static (ContentPage page) => page.Title, source: Relative.Ancestor<ContentPage>());
		var fromSelf = new Entry { Placeholder = "self" }.Bind(Entry.TextProperty, static (Entry entry) => entry.Placeholder, source: Relative.Self);
		var page = new ContentPage { Title = "page", BindingContext = viewModel, Content = new VerticalStackLayout { fromViewModel, fromBindingContext, fromAncestor, fromSelf } };

		// Act
		fromViewModel.Text = "typed";
		fromBindingContext.Text = "typed";
		fromAncestor.Text = "typed";
		fromSelf.Text = "typed";

		// Assert
		Assert.That((viewModel.Query, page.Title, fromSelf.Placeholder), Is.EqualTo(("view model", "page", "self")));
	}

	[Test]
	public void DefaultProperty_SelfOnAnotherType_ThrowsAndNamesTheSource()
	{
		// Arrange
		var entry = new Entry();

		// Act & Assert
		var exception = Assert.Throws<ArgumentException>(() => entry.BindTwoWay(static (SearchViewModel vm) => vm.Query, source: Relative.Self));
		Assert.That(exception?.ParamName, Is.EqualTo("source"));
	}

	sealed class SearchPage : ContentPage
	{
		// An element holds its parent weakly, so without this a garbage collection could take the page away in the middle of a test
		static SearchPage? shownPage;

		public SearchPage() => shownPage = this;

		public string Summary { get; } = "summary";

		public string Filter => PrivateFilter;

		string PrivateFilter { get; set; } = "";

		public void TypeIntoThePrivateProperty(bool isAncestor, string text)
		{
			var entry = new Entry();
			Content = new VerticalStackLayout { entry };
			BindingSource<SearchPage>? source = this;
			if (isAncestor)
			{
				source = Relative.Ancestor<SearchPage>();
			}

			entry.BindTwoWay(Entry.TextProperty, static (SearchPage page) => page.PrivateFilter, source: source);
			entry.Text = text;
		}
	}

	sealed class SearchControl : View
	{
		public static readonly BindableProperty QueryProperty = BindableProperty.Create("Query", typeof(string), typeof(SearchControl), string.Empty, BindingMode.TwoWay);
	}

	sealed class SearchViewModel : INotifyPropertyChanged
	{
		public event PropertyChangedEventHandler? PropertyChanged;

		public string Summary { get; } = "summary";
		public string Query { get; set { field = value; OnPropertyChanged(); } } = string.Empty;
		public double Maximum { get; init; } = 1;
		public double Volume { get; set { field = value; OnPropertyChanged(); } }

		void OnPropertyChanged([CallerMemberName] string? propertyName = null) => PropertyChanged?.Invoke(this, new(propertyName));
	}
}