using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using CommunityToolkit.Maui.Markup.UnitTests.Base;
using CommunityToolkit.Maui.Markup.UnitTests.Mocks;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

class SearchHandlerExtensionsTests : BaseMarkupTestFixture<SearchHandler>
{
	static IEnumerable<TestCaseData<Action<SearchHandler>>> NullHandlers =>
	[
		new TestCaseData<Action<SearchHandler>>(static handler => handler.OnQueryChanged((Action)null!)).SetArgDisplayNames("no parameters"),
		new TestCaseData<Action<SearchHandler>>(static handler => handler.OnQueryChanged((Func<Task>)null!)).SetArgDisplayNames("async, no parameters"),
		new TestCaseData<Action<SearchHandler>>(static handler => handler.OnQueryChanged((Action<string?>)null!)).SetArgDisplayNames("query"),
		new TestCaseData<Action<SearchHandler>>(static handler => handler.OnQueryChanged((Func<string?, Task>)null!)).SetArgDisplayNames("async, query"),
		new TestCaseData<Action<SearchHandler>>(static handler => handler.OnQueryChanged((Action<SearchHandler, string?>)null!)).SetArgDisplayNames("sender and query"),
		new TestCaseData<Action<SearchHandler>>(static handler => handler.OnQueryChanged((Func<SearchHandler, string?, Task>)null!)).SetArgDisplayNames("async, sender and query")
	];

	static IEnumerable<TestCaseData<Func<SearchHandler, Task, SearchHandler>>> AsyncOverloads =>
	[
		new TestCaseData<Func<SearchHandler, Task, SearchHandler>>(static (searchHandler, handledTask) => searchHandler.OnQueryChanged(() => handledTask)).SetArgDisplayNames("no parameters"),
		new TestCaseData<Func<SearchHandler, Task, SearchHandler>>(static (searchHandler, handledTask) => searchHandler.OnQueryChanged(query => handledTask)).SetArgDisplayNames("query"),
		new TestCaseData<Func<SearchHandler, Task, SearchHandler>>(static (searchHandler, handledTask) => searchHandler.OnQueryChanged((handler, query) => handledTask)).SetArgDisplayNames("handler and query")
	];

	[TestCaseSource(nameof(NullHandlers))]
	public void OnQueryChanged_NullHandler_ThrowsArgumentNullException(Action<SearchHandler> addNullHandler)
	{
		// Act & Assert
		Assert.Throws<ArgumentNullException>(() => addNullHandler(new SearchHandler()));
	}

	[Test]
	public void IsSearchEnabled_CommandThatCannotRunAnEmptyQuery_DisablesTheSearchBoxInEitherOrder([Values] bool isCommandSetFirst)
	{
		// Arrange
		var command = new Command<string>(static _ => { }, static query => !string.IsNullOrEmpty(query));
		var searchHandler = new SearchHandler();

		// Act
		if (isCommandSetFirst)
		{
			searchHandler.Command(command).IsSearchEnabled(true);
			command.ChangeCanExecute();
		}
		else
		{
			searchHandler.IsSearchEnabled(true).Command(command);
		}

		// Assert
		Assert.That(searchHandler.IsSearchEnabled, Is.False);
	}

	[Test]
	public void Command_WithParameter_AsksCanExecuteWithTheParameterOnly()
	{
		// Arrange
		var askedParameters = new List<string?>();
		var command = new Command<string>(static _ => { }, parameter =>
		{
			askedParameters.Add(parameter);
			return true;
		});

		// Act
		new SearchHandler().Command(command, "news");

		// Assert
		Assert.That(askedParameters, Is.EqualTo(new[] { "news" }));
	}

	[Test]
	public void BindCommand_QueryAsTheParameter_RunsTheCommandWithTheTextOfTheSearchBox()
	{
		// Arrange
		var searches = new List<string?>();
		var viewModel = new SearchViewModel { Search = new Command<string>(searches.Add) };
		var searchHandler = new SearchHandler();
		searchHandler.BindCommand(
			static (SearchViewModel vm) => vm.Search,
			source: viewModel,
			parameterGetter: static (SearchHandler handler) => handler.Query,
			parameterSource: searchHandler);
		searchHandler.Query = "maui";

		// Act
		((ISearchHandlerController)searchHandler).QueryConfirmed();

		// Assert
		Assert.That(searches, Is.EqualTo(new[] { "maui" }));
	}

	[Test]
	public void ClearPlaceholderCommand_WithParameter_AsksCanExecuteWithItsOwnParameter()
	{
		// Arrange
		var command = new Command<string>(static _ => { }, static parameter => parameter is "scan");

		// Act
		var searchHandler = new SearchHandler().CommandParameter("search").ClearPlaceholderCommand(command, "scan");

		// Assert
		Assert.That(searchHandler.ClearPlaceholderEnabled, Is.True);
	}

	[Test]
	public void ItemsSource_BoundOneWay_FollowsTheViewModel()
	{
		// Arrange
		var viewModel = new SearchViewModel { Results = ["a"] };
		var searchHandler = new SearchHandler { BindingContext = viewModel }
			.Bind(SearchHandler.ItemsSourceProperty, static (SearchViewModel vm) => vm.Results, mode: BindingMode.OneWay);

		// Act
		viewModel.Results = ["b", "c"];

		// Assert
		Assert.That(searchHandler.ItemsSource, Is.EqualTo(new[] { "b", "c" }));
	}

	[Test]
	public void OnQueryChanged_SameTextAgain_RunsEachHandlerOncePerChange()
	{
		// Arrange
		var calls = new List<string>();
		var searchHandler = new SearchHandler()
			.OnQueryChanged(() => calls.Add("no parameters"))
			.OnQueryChanged(query => calls.Add($"query {query}"))
			.OnQueryChanged((handler, query) => calls.Add($"handler has {handler.Query}, query {query}"));

		// Act
		searchHandler.Query = "c";
		searchHandler.Query = "c";
		searchHandler.Placeholder("Search").IsSearchEnabled(false);

		// Assert
		Assert.That(calls, Is.EqualTo(new[] { "no parameters", "query c", "handler has c, query c" }));
	}

	[Test]
	public void OnQueryChanged_QuerySetToNull_RunsWithNull()
	{
		// Arrange
		var queries = new List<string?>();
		var searchHandler = new SearchHandler { Query = "a" }.OnQueryChanged(queries.Add);

		// Act
		searchHandler.Query = null;

		// Assert
		Assert.That(queries, Is.EqualTo(new string?[] { null }));
	}

	[Test]
	public void OnQueryChanged_ViewModelSetsTheQuery_BindingAndHandlerSeeIt()
	{
		// Arrange
		var viewModel = new SearchViewModel();
		var queriesOfTheViewModel = new List<string?>();
		var searchHandler = new SearchHandler { BindingContext = viewModel }
			.OnQueryChanged(() => queriesOfTheViewModel.Add(viewModel.Query))
			.Bind(SearchHandler.QueryProperty, static (SearchViewModel vm) => vm.Query, static (SearchViewModel vm, string? query) => vm.Query = query);
		queriesOfTheViewModel.Clear();

		// Act
		searchHandler.Query = "typed";
		viewModel.Query = "set by the view model";

		// Assert
		Assert.That(queriesOfTheViewModel, Is.EqualTo(new[] { "typed", "set by the view model" }));
	}

	[TestCaseSource(nameof(AsyncOverloads))]
	public void OnQueryChanged_AsyncHandlerFailsLater_ExceptionSurfaces(Func<SearchHandler, Task, SearchHandler> addHandler)
	{
		// Arrange
		using var context = new RecordingSynchronizationContext();
		var handledSource = new TaskCompletionSource();
		var searchHandler = addHandler(new SearchHandler(), handledSource.Task);
		searchHandler.Query = "a";

		// Act
		handledSource.SetException(new InvalidOperationException("search failed"));

		// Assert
		Assert.That(context.Exceptions.Select(static exception => exception.Message), Is.EqualTo(new[] { "search failed" }));
	}

	[Test]
	public void OnQueryChanged_DerivedSearchHandler_RunsNextToItsOverride()
	{
		// Arrange
		var searchHandler = new NewsSearchHandler().Placeholder("Search").ShowsResults(true);

		// Act
		searchHandler.Query = "maui";

		// Assert
		Assert.That(searchHandler.Calls, Is.EqualTo(new[] { "handler maui", "override maui" }));
	}

	[Test]
	public void OnQueryChanged_TurkishOrAzerbaijaniCulture_GetsTheTextUnchanged([Values("tr-TR", "az-Latn-AZ")] string cultureName, [Values("İstanbul", "istanbul", "ISPARTA", "ısparta")] string text)
	{
		// Arrange
		CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = new CultureInfo(cultureName);
		string? received = null;
		var searchHandler = new SearchHandler().OnQueryChanged(query => received = query);

		// Act
		searchHandler.Query = text;

		// Assert
		Assert.That(received, Is.EqualTo(text));
	}

	[Test]
	public void OnQueryChanged_HandlerOfADroppedPage_DoesNotLeak()
	{
		// Arrange
		var viewModel = new SearchViewModel();

		// Act
		var (pageReference, searchHandlerReference) = CreateDroppedPage(viewModel);
		for (var i = 0; i < 3; i++)
		{
			GC.Collect();
			GC.WaitForPendingFinalizers();
		}

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(pageReference.IsAlive, Is.False);
			Assert.That(searchHandlerReference.IsAlive, Is.False);
		}

		GC.KeepAlive(viewModel);
	}

	[Test]
	public void TextStart_SetsHorizontalAlignmentToStart()
	{
		// Act & Assert
		TestPropertiesSet(searchHandler => searchHandler.TextStart(), (SearchHandler.HorizontalTextAlignmentProperty, TextAlignment.End, TextAlignment.Start));
	}

	[Test]
	public void TextCenterHorizontal_SetsHorizontalAlignmentToCenter()
	{
		// Act & Assert
		TestPropertiesSet(searchHandler => searchHandler.TextCenterHorizontal(), (SearchHandler.HorizontalTextAlignmentProperty, TextAlignment.Start, TextAlignment.Center));
	}

	[Test]
	public void TextEnd_SetsHorizontalAlignmentToEnd()
	{
		// Act & Assert
		TestPropertiesSet(searchHandler => searchHandler.TextEnd(), (SearchHandler.HorizontalTextAlignmentProperty, TextAlignment.Start, TextAlignment.End));
	}

	[Test]
	public void TextJustify_SetsHorizontalAlignmentToJustify()
	{
		// Act & Assert
		TestPropertiesSet(searchHandler => searchHandler.TextJustify(), (SearchHandler.HorizontalTextAlignmentProperty, TextAlignment.Start, TextAlignment.Justify));
	}

	[Test]
	public void TextTop_SetsVerticalAlignmentToStart()
	{
		// Act & Assert
		TestPropertiesSet(searchHandler => searchHandler.TextTop(), (SearchHandler.VerticalTextAlignmentProperty, TextAlignment.End, TextAlignment.Start));
	}

	[Test]
	public void TextCenterVertical_SetsVerticalAlignmentToCenter()
	{
		// Act & Assert
		TestPropertiesSet(searchHandler => searchHandler.TextCenterVertical(), (SearchHandler.VerticalTextAlignmentProperty, TextAlignment.Start, TextAlignment.Center));
	}

	[Test]
	public void TextBottom_SetsVerticalAlignmentToEnd()
	{
		// Act & Assert
		TestPropertiesSet(searchHandler => searchHandler.TextBottom(), (SearchHandler.VerticalTextAlignmentProperty, TextAlignment.Start, TextAlignment.End));
	}

	[Test]
	public void TextCenter_SetsBothAlignmentsToCenter()
	{
		// Act & Assert
		TestPropertiesSet(searchHandler => searchHandler.TextCenter(), (SearchHandler.HorizontalTextAlignmentProperty, TextAlignment.Start, TextAlignment.Center), (SearchHandler.VerticalTextAlignmentProperty, TextAlignment.Start, TextAlignment.Center));
	}

	[Test]
	public void Uppercase_SetsUppercaseTextTransform()
	{
		// Act & Assert
		TestPropertiesSet(element => element.Uppercase(), (SearchHandler.TextTransformProperty, TextTransform.None, TextTransform.Uppercase));
	}

	[Test]
	public void Lowercase_SetsLowercaseTextTransform()
	{
		// Act & Assert
		TestPropertiesSet(element => element.Lowercase(), (SearchHandler.TextTransformProperty, TextTransform.None, TextTransform.Lowercase));
	}

	[Test]
	public void TextMethods_DerivedSearchHandler_ReturnTheSameSearchHandler()
	{
		// Arrange
		var searchHandler = new DerivedFromSearchHandler();

		// Act
		DerivedFromSearchHandler result = searchHandler
			.TextStart()
			.TextCenterHorizontal()
			.TextEnd()
			.TextJustify()
			.TextTop()
			.TextCenterVertical()
			.TextBottom()
			.TextCenter()
			.Uppercase()
			.Lowercase();

		// Assert
		Assert.That(result, Is.SameAs(searchHandler));
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	static (WeakReference Page, WeakReference SearchHandler) CreateDroppedPage(SearchViewModel viewModel)
	{
		var page = new ContentPage { BindingContext = viewModel };
		var searchHandler = new SearchHandler()
			.OnQueryChanged(query => page.Title = query)
			.Bind(SearchHandler.QueryProperty, static (SearchViewModel vm) => vm.Query, mode: BindingMode.OneWay);
		page.ShellSearchHandler(searchHandler);
		searchHandler.Query = "a";

		return (new WeakReference(page), new WeakReference(searchHandler));
	}

	sealed class NewsSearchHandler : SearchHandler
	{
		public NewsSearchHandler() => this.OnQueryChanged(query => Calls.Add($"handler {query}"));

		public List<string> Calls { get; } = [];

		protected override void OnQueryChanged(string oldValue, string newValue)
		{
			base.OnQueryChanged(oldValue, newValue);
			Calls.Add($"override {newValue}");
		}
	}

	sealed class SearchViewModel : INotifyPropertyChanged
	{
		public event PropertyChangedEventHandler? PropertyChanged;

		public ICommand Search { get; init; } = new Command(static () => { });

		public string? Query
		{
			get;
			set
			{
				field = value;
				PropertyChanged?.Invoke(this, new(nameof(Query)));
			}
		}

		public IReadOnlyList<string> Results
		{
			get;
			set
			{
				field = value;
				PropertyChanged?.Invoke(this, new(nameof(Results)));
			}
		} = [];
	}

	class DerivedFromSearchHandler : SearchHandler { }
}