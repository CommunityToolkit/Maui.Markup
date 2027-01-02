#pragma warning disable MCTM010 // These tests run the bindings that the analyzer reports, to prove what they do at run time
using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

[TestFixture]
class WrongBindingContextTypeTests : BaseMarkupTestFixture
{
	[Test]
	public void Bind_WrongTypeBindingContextAlreadySet_Throws()
	{
		// Arrange
		var label = new Label { BindingContext = new OtherViewModel() };

		// Act & Assert
		var exception = Assert.Throws<InvalidOperationException>(() => label.Bind(Label.TextProperty, static (ParentViewModel viewModel) => viewModel.Name));
		Assert.That(exception?.Message, Does.Contain(nameof(Label)).And.Contain(nameof(Label.Text)).And.Contain(nameof(ParentViewModel)).And.Contain(nameof(OtherViewModel)));
	}

	[Test]
	public void BindingContextAssigned_WrongTypeAfterBind_ThrowsFromAssignment()
	{
		// Arrange
		var label = new Label().Bind(Label.TextProperty, static (ParentViewModel viewModel) => viewModel.Name);

		// Act & Assert
		Assert.Throws<InvalidOperationException>(() => label.BindingContext = new OtherViewModel());
	}

	[Test]
	public void BindingContextInherited_WrongTypeFromParent_ThrowsFromParentAssignment()
	{
		// Arrange
		var label = new Label().Bind(Label.TextProperty, static (ParentViewModel viewModel) => viewModel.Name);
		var layout = new VerticalStackLayout { Children = { label } };

		// Act & Assert
		Assert.Throws<InvalidOperationException>(() => layout.BindingContext = new OtherViewModel());
	}

	[Test]
	public void BindingContextAssigned_Null_DoesNotThrow()
	{
		// Arrange
		var label = new Label { BindingContext = new ParentViewModel { Name = "a" } }.Bind(Label.TextProperty, static (ParentViewModel viewModel) => viewModel.Name);

		// Act
		label.BindingContext = null;

		// Assert
		Assert.That(label.Text, Is.Not.EqualTo("a"));
	}

	[Test]
	public void Bind_NullBindingContext_DoesNotThrow()
	{
		// Arrange
		var label = new Label();

		// Act & Assert
		Assert.DoesNotThrow(() => label.Bind(Label.TextProperty, static (ParentViewModel viewModel) => viewModel.Name));
	}

	[Test]
	public void BindingContextAssigned_Subclass_Binds()
	{
		// Arrange
		var label = new Label().Bind(Label.TextProperty, static (ParentViewModel viewModel) => viewModel.Name);

		// Act
		label.BindingContext = new ChildViewModel { Name = "child" };

		// Assert
		Assert.That(label.Text, Is.EqualTo("child"));
	}

	[Test]
	public void BindingContextAssigned_InterfaceImplementation_Binds()
	{
		// Arrange
		var label = new Label().Bind(Label.TextProperty, static (INamed viewModel) => viewModel.Name);

		// Act
		label.BindingContext = new ParentViewModel { Name = "named" };

		// Assert
		Assert.That(label.Text, Is.EqualTo("named"));
	}

	[Test]
	public void Bind_ExplicitSource_NeverChecksBindingContext()
	{
		// Arrange
		var label = new Label { BindingContext = new OtherViewModel() };
		var source = new ParentViewModel { Name = "explicit" };

		// Act
		label.Bind(Label.TextProperty, static (ParentViewModel viewModel) => viewModel.Name, source: source);
		label.BindingContext = new OtherViewModel();

		// Assert
		Assert.That(label.Text, Is.EqualTo("explicit"));
	}

	[Test]
	public void Bind_ReplacedByExplicitSource_RemovesEarlierCheck()
	{
		// Arrange
		var label = new Label().Bind(Label.TextProperty, static (ParentViewModel viewModel) => viewModel.Name);

		// Act
		label.Bind(Label.TextProperty, static (ParentViewModel viewModel) => viewModel.Name, source: new ParentViewModel { Name = "explicit" });

		// Assert
		Assert.DoesNotThrow(() => label.BindingContext = new OtherViewModel());
	}

	[Test]
	public void Bind_SamePropertyBoundAgain_ReplacesCheckForNewType()
	{
		// Arrange
		var label = new Label()
			.Bind(Label.TextProperty, static (ParentViewModel viewModel) => viewModel.Name)
			.Bind(Label.TextProperty, static (OtherViewModel viewModel) => viewModel.Title);

		// Act
		label.BindingContext = new OtherViewModel { Title = "other" };

		// Assert
		Assert.That(label.Text, Is.EqualTo("other"));
		Assert.Throws<InvalidOperationException>(() => label.BindingContext = new ParentViewModel());
	}

	[Test]
	public void RemoveTypedBinding_AfterBind_StopsThrowing()
	{
		// Arrange
		var label = new Label().Bind(Label.TextProperty, static (ParentViewModel viewModel) => viewModel.Name);

		// Act
		label.RemoveTypedBinding(Label.TextProperty);

		// Assert
		Assert.DoesNotThrow(() => label.BindingContext = new OtherViewModel());
	}

	[Test]
	public void RemoveBinding_AfterBind_LeavesCheckInPlace()
	{
		// Arrange
		var label = new Label().Bind(Label.TextProperty, static (ParentViewModel viewModel) => viewModel.Name);

		// Act
		label.RemoveBinding(Label.TextProperty);

		// Assert
		var exception = Assert.Throws<InvalidOperationException>(() => label.BindingContext = new OtherViewModel());
		Assert.That(exception?.Message, Does.Contain(nameof(TypedBindingExtensions.RemoveTypedBinding)));
	}

	[Test]
	public void BindCommand_WrongTypeBindingContext_Throws()
	{
		// Arrange
		var button = new Button { BindingContext = new OtherViewModel() };

		// Act & Assert
		Assert.Throws<InvalidOperationException>(() => button.BindCommand(static (ParentViewModel viewModel) => viewModel.Command));
	}

	[Test]
	public void BindCommand_WrongTypeAssignedLater_Throws()
	{
		// Arrange
		var button = new Button().BindCommand(static (ParentViewModel viewModel) => viewModel.Command);

		// Act & Assert
		Assert.Throws<InvalidOperationException>(() => button.BindingContext = new OtherViewModel());
	}

	[Test]
	public void BindTapGesture_WrongTypeAssignedLater_Throws()
	{
		// Arrange
		var label = new Label().BindTapGesture(static (ParentViewModel viewModel) => viewModel.Command);

		// Act & Assert
		Assert.Throws<InvalidOperationException>(() => label.BindingContext = new OtherViewModel());
	}

	[Test]
	public void Bind_BindingContextProperty_DoesNotCheckOwnBindingContext()
	{
		// Arrange
		var childViewModel = new OtherViewModel { Title = "child" };
		var container = new VerticalStackLayout().Bind(BindableObject.BindingContextProperty, static (ParentViewModel viewModel) => viewModel.Child);

		var parent = new VerticalStackLayout { Children = { container } };

		// Act
		parent.BindingContext = new ParentViewModel { Child = childViewModel };

		// Assert
		Assert.That(container.BindingContext, Is.SameAs(childViewModel));
	}

	[Test]
	public void Bind_BindingContextPropertyBoundAgain_ReadsParentContext()
	{
		// Arrange
		var firstChild = new OtherViewModel { Title = "first" };
		var secondChild = new OtherViewModel { Title = "second" };
		var parentViewModel = new ParentViewModel { Child = firstChild };
		var container = new VerticalStackLayout().Bind(BindableObject.BindingContextProperty, static (ParentViewModel viewModel) => viewModel.Child);
		var parent = new VerticalStackLayout { Children = { container }, BindingContext = parentViewModel };

		// Act
		parentViewModel.Child = secondChild;
		container.Bind(BindableObject.BindingContextProperty, static (ParentViewModel viewModel) => viewModel.Child);

		// Assert
		Assert.That(container.BindingContext, Is.SameAs(secondChild));
	}

	[Test]
	public void ChildWithViewModelAssignedLater_BindingContextSetToNullBeforeAdding_DoesNotThrowAndBindsLaterViewModel()
	{
		// Arrange
		var label = new Label().Bind(Label.TextProperty, static (OtherViewModel viewModel) => viewModel.Title);
		var card = new ContentView { BindingContext = null, Content = label };
		var page = new ContentPage { BindingContext = new ParentViewModel() };

		// Act
		page.Content = card;

		// Assert
		Assert.That(label.Text, Is.Not.EqualTo("loaded"));

		// Act
		card.BindingContext = new OtherViewModel { Title = "loaded" };

		// Assert
		Assert.That(label.Text, Is.EqualTo("loaded"));
	}

	[Test]
	public void BackgroundBrushUnderWrongViewModelDoesNotThrowButLabelBesideItDoes()
	{
		// Arrange
		var wrongViewModel = new OtherViewModel();
		var border = new Border { Background = new SolidColorBrush().Bind(SolidColorBrush.ColorProperty, static (ParentViewModel viewModel) => viewModel.Accent) };
		var label = new Label().Bind(Label.TextProperty, static (ParentViewModel viewModel) => viewModel.Name);
		var layout = new VerticalStackLayout { Children = { border, label } };

		// Act & Assert
		var exception = Assert.Throws<InvalidOperationException>(() => layout.BindingContext = wrongViewModel);
		Assert.That(exception?.Message, Does.StartWith($"{typeof(Label)}.{Label.TextProperty.PropertyName} "));
	}

	[Test]
	public void GridItemsLayoutSpanOfCollectionViewUnderWrongViewModel_DoesNotThrow()
	{
		// Arrange
		var itemsLayout = new GridItemsLayout(2, ItemsLayoutOrientation.Vertical).Bind(GridItemsLayout.SpanProperty, static (ParentViewModel viewModel) => viewModel.Span);
		var collectionView = new CollectionView { ItemsLayout = itemsLayout };
		var page = new ContentPage { Content = collectionView };

		// Act & Assert
		Assert.DoesNotThrow(() => page.BindingContext = new OtherViewModel());
	}

	[Test]
	public void BindableLayout_ItemTemplateTypedToItemUnderParentViewModel_BindsItems()
	{
		// Arrange
		var layout = new VerticalStackLayout { BindingContext = new ParentViewModel() };
		BindableLayout.SetItemTemplate(layout, new DataTemplate(static () => new Label().Bind(Label.TextProperty, static (OtherViewModel item) => item.Title)));

		// Act
		BindableLayout.SetItemsSource(layout, new[] { new OtherViewModel { Title = "one" } });

		// Assert
		Assert.That(((Label)layout.Children[0]).Text, Is.EqualTo("one"));
	}

	[TestCase(true)]
	[TestCase(false)]
	public void ContainerWithBoundBindingContext_ChildBoundToChildViewModel_Binds(bool isViewModelAssignedBeforeContent)
	{
		// Arrange
		var parentViewModel = new ParentViewModel { Child = new OtherViewModel { Title = "child" } };
		var label = new Label().Bind(Label.TextProperty, static (OtherViewModel viewModel) => viewModel.Title);
		var container = new ContentView { Content = label }.Bind(BindableObject.BindingContextProperty, static (ParentViewModel viewModel) => viewModel.Child);
		var page = new ContentPage();

		// Act
		if (isViewModelAssignedBeforeContent)
		{
			page.BindingContext = parentViewModel;
			page.Content = container;
		}
		else
		{
			page.Content = container;
			page.BindingContext = parentViewModel;
		}

		// Assert
		Assert.That(label.Text, Is.EqualTo("child"));
	}

	[Test]
	public void BindTapGesture_PageInheritsHostViewModel_DoesNotThrow()
	{
		// Arrange
		var label = new Label().BindTapGesture(static (ParentViewModel viewModel) => viewModel.Command);
		var page = new ContentPage { Content = label };

		// Act & Assert
		Assert.DoesNotThrow(() => _ = new NavigationPage(page) { BindingContext = new OtherViewModel() });
	}

	[Test]
	public void ToolbarItemBindCommand_PageInheritsHostViewModel_DoesNotThrow()
	{
		// Arrange
		var page = new ContentPage { ToolbarItems = { new ToolbarItem().BindCommand(static (ParentViewModel viewModel) => viewModel.Command) } };

		// Act & Assert
		Assert.DoesNotThrow(() => _ = new NavigationPage(page) { BindingContext = new OtherViewModel() });
	}

	[TestCaseSource(nameof(PageHosts))]
	public void PageWithoutOwnBindingContext_HostHasOtherViewModel_DoesNotThrow(Func<Page, Element> createHost)
	{
		// Arrange
		var label = new Label().Bind(Label.TextProperty, static (ParentViewModel viewModel) => viewModel.Name);
		var page = new ContentPage { Content = label };

		// Act
		var host = createHost(page);

		// Assert
		Assert.That(label.BindingContext, Is.SameAs(host.BindingContext));
	}

	[TestCaseSource(nameof(PageHosts))]
	public void PageUnderHostWithOtherViewModel_PageSetsViewModelLater_Binds(Func<Page, Element> createHost)
	{
		// Arrange
		var label = new Label().Bind(Label.TextProperty, static (ParentViewModel viewModel) => viewModel.Name);
		var page = new ContentPage { Content = label };
		createHost(page);

		// Act
		page.BindingContext = new ParentViewModel { Name = "page" };

		// Assert
		Assert.That(label.Text, Is.EqualTo("page"));
	}

	[TestCaseSource(nameof(PageHosts))]
	public void PageUnderHostWithOtherViewModel_PageSetsWrongViewModel_Throws(Func<Page, Element> createHost)
	{
		// Arrange
		var label = new Label().Bind(Label.TextProperty, static (ParentViewModel viewModel) => viewModel.Name);
		var page = new ContentPage { Content = label };
		createHost(page);

		// Act & Assert
		Assert.Throws<InvalidOperationException>(() => page.BindingContext = new OtherViewModel());
	}

	[TestCaseSource(nameof(PageHosts))]
	public void SearchHandlerOfPageWithoutOwnBindingContext_HostHasOtherViewModel_DoesNotThrow(Func<Page, Element> createHost)
	{
		// Arrange
		var page = new ContentPage { Content = new Label() };
		Shell.SetSearchHandler(page, new SearchHandler().Bind(SearchHandler.QueryProperty, static (ParentViewModel viewModel) => viewModel.Name));

		// Act & Assert
		Assert.DoesNotThrow(() => createHost(page));
	}

	[TestCaseSource(nameof(PageHosts))]
	public void BackButtonBehaviorOfPageWithoutOwnBindingContext_HostHasOtherViewModel_DoesNotThrow(Func<Page, Element> createHost)
	{
		// Arrange
		var page = new ContentPage { Content = new Label() };
		Shell.SetBackButtonBehavior(page, new BackButtonBehavior().Bind(BackButtonBehavior.CommandProperty, static (ParentViewModel viewModel) => viewModel.Command));

		// Act & Assert
		Assert.DoesNotThrow(() => createHost(page));
	}

	[TestCaseSource(nameof(PageHosts))]
	public void BehaviorInPageWithoutOwnBindingContext_HostHasOtherViewModel_DoesNotThrow(Func<Page, Element> createHost)
	{
		// Arrange
		var behavior = new ProbeBehavior().Bind(ProbeBehavior.TextProperty, static (ParentViewModel viewModel) => viewModel.Name);
		var page = new ContentPage { Content = new Label().Behaviors(inheritBindingContext: true, behavior) };

		// Act & Assert
		Assert.DoesNotThrow(() => createHost(page));
	}

	[TestCaseSource(nameof(PageHosts))]
	public void RowDefinitionOfGridInPageWithoutOwnBindingContext_HostHasOtherViewModel_DoesNotThrow(Func<Page, Element> createHost)
	{
		// Arrange
		var grid = new Grid { RowDefinitions = { new RowDefinition().Bind(RowDefinition.HeightProperty, static (ParentViewModel viewModel) => viewModel.RowHeight) } };
		var page = new ContentPage { Content = grid };

		// Act & Assert
		Assert.DoesNotThrow(() => createHost(page));
	}

	[TestCaseSource(nameof(PageHosts))]
	public void BackgroundBrushOfViewInPageWithoutOwnBindingContext_HostHasOtherViewModel_DoesNotThrow(Func<Page, Element> createHost)
	{
		// Arrange
		var border = new Border { Background = new SolidColorBrush().Bind(SolidColorBrush.ColorProperty, static (ParentViewModel viewModel) => viewModel.Accent) };
		var page = new ContentPage { Content = border };

		// Act & Assert
		Assert.DoesNotThrow(() => createHost(page));
	}

	[TestCaseSource(nameof(PageHosts))]
	public void GradientStopOfBackgroundInPageWithoutOwnBindingContext_HostHasOtherViewModel_DoesNotThrow(Func<Page, Element> createHost)
	{
		// Arrange
		var gradientStop = new GradientStop().Bind(GradientStop.ColorProperty, static (ParentViewModel viewModel) => viewModel.Accent);
		var border = new Border { Background = new LinearGradientBrush { GradientStops = { gradientStop } } };
		var page = new ContentPage { Content = border };

		// Act & Assert
		Assert.DoesNotThrow(() => createHost(page));
	}

	[Test]
	public void SearchHandler_OwnWrongBindingContext_Throws()
	{
		// Arrange
		var searchHandler = new SearchHandler { BindingContext = new OtherViewModel() };

		// Act & Assert
		Assert.Throws<InvalidOperationException>(() => searchHandler.Bind(SearchHandler.QueryProperty, static (ParentViewModel viewModel) => viewModel.Name));
	}

	[TestCaseSource(nameof(PageHosts))]
	public void SearchHandlerOfPageUnderHostWithOtherViewModel_PageSetsViewModelLater_Binds(Func<Page, Element> createHost)
	{
		// Arrange
		var page = new ContentPage { Content = new Label() };
		var searchHandler = new SearchHandler().Bind(SearchHandler.QueryProperty, static (ParentViewModel viewModel) => viewModel.Name);
		Shell.SetSearchHandler(page, searchHandler);
		createHost(page);

		// Act
		page.BindingContext = new ParentViewModel { Name = "query" };

		// Assert
		Assert.That(searchHandler.Query, Is.EqualTo("query"));
	}

	[Test]
	public void PageBindsOwnProperty_HostHasOtherViewModel_DoesNotThrow()
	{
		// Arrange
		var page = new ContentPage().Bind(Page.TitleProperty, static (ParentViewModel viewModel) => viewModel.Name);

		// Act & Assert
		Assert.DoesNotThrow(() => _ = new NavigationPage(page) { BindingContext = new OtherViewModel() });
	}

	[Test]
	public void Bind_PageInheritsHostViewModel_DoesNotThrow()
	{
		// Arrange
		var label = new Label();
		_ = new NavigationPage(new ContentPage { Content = label }) { BindingContext = new OtherViewModel() };

		// Act & Assert
		Assert.DoesNotThrow(() => label.Bind(Label.TextProperty, static (ParentViewModel viewModel) => viewModel.Name));
	}

	static IEnumerable<TestCaseData> PageHosts()
	{
		yield return new TestCaseData(new Func<Page, Element>(static page => new NavigationPage(page) { BindingContext = new OtherViewModel() })).SetArgDisplayNames(nameof(NavigationPage));
		yield return new TestCaseData(new Func<Page, Element>(static page => new TabbedPage { BindingContext = new OtherViewModel(), Children = { page } })).SetArgDisplayNames(nameof(TabbedPage));
		yield return new TestCaseData(new Func<Page, Element>(static page => new FlyoutPage { BindingContext = new OtherViewModel(), Flyout = new ContentPage { Title = "Flyout" }, Detail = page })).SetArgDisplayNames(nameof(FlyoutPage));
		yield return new TestCaseData(new Func<Page, Element>(static page => new Window(page) { BindingContext = new OtherViewModel() })).SetArgDisplayNames(nameof(Window));
		yield return new TestCaseData(new Func<Page, Element>(static page => new Shell { BindingContext = new OtherViewModel(), Items = { new ShellContent { Content = page } } })).SetArgDisplayNames(nameof(Shell));
	}

	sealed class ProbeBehavior : Behavior<Label>
	{
		public static readonly BindableProperty TextProperty = BindableProperty.Create("Text", typeof(string), typeof(ProbeBehavior));
	}

#pragma warning disable CS0618 // Type or member is obsolete
	// Same order as MAUI's Windows ListView (CellControl.SetCell): the new cell gets the ListView as its parent, then its item.
	[Test]
	public void ListViewCell_ParentSetBeforeItem_BindsToItem()
	{
		// Arrange
		var item = new OtherViewModel { Title = "item" };
		var label = new Label().Bind(Label.TextProperty, static (OtherViewModel viewModel) => viewModel.Title);
		var cell = new ViewCell { View = label };
		var listView = new ListView();
		_ = new ContentPage { Content = listView, BindingContext = new ParentViewModel() };

		// Act
		cell.Parent = listView;
		BindableObject.SetInheritedBindingContext(cell, item);

		// Assert
		Assert.That(label.Text, Is.EqualTo("item"));
	}

	[Test]
	public void ListViewCell_ItemHasWrongType_Throws()
	{
		// Arrange
		var label = new Label().Bind(Label.TextProperty, static (OtherViewModel viewModel) => viewModel.Title);
		var cell = new ViewCell { View = label };
		var listView = new ListView();
		_ = new ContentPage { Content = listView, BindingContext = new ParentViewModel() };
		cell.Parent = listView;

		// Act & Assert
		Assert.Throws<InvalidOperationException>(() => BindableObject.SetInheritedBindingContext(cell, new ParentViewModel()));
	}

	[Test]
	public void CellOutsideListView_InheritsWrongType_Throws()
	{
		// Arrange
		var label = new Label().Bind(Label.TextProperty, static (OtherViewModel viewModel) => viewModel.Title);
		var cell = new ViewCell { View = label };
		var layout = new VerticalStackLayout { BindingContext = new ParentViewModel() };

		// Act & Assert
		Assert.Throws<InvalidOperationException>(() => cell.Parent = layout);
	}
#pragma warning restore CS0618 // Type or member is obsolete

	[Test]
	public void HeaderTemplateView_EmptyStringPlaceholder_DoesNotThrow()
	{
		// Arrange
		var label = new Label().Bind(Label.TextProperty, static (OtherViewModel viewModel) => viewModel.Title);

		// Act & Assert
		Assert.DoesNotThrow(() => label.BindingContext = string.Empty);
	}

	[Test]
	public void HeaderTemplateView_DataTemplatePlaceholder_DoesNotThrow()
	{
		// Arrange
		var label = new Label().Bind(Label.TextProperty, static (OtherViewModel viewModel) => viewModel.Title);

		// Act & Assert
		Assert.DoesNotThrow(() => label.BindingContext = new DataTemplate(static () => new Label()));
	}

	[Test]
	public void BindingContextAssigned_NonEmptyString_Throws()
	{
		// Arrange
		var label = new Label().Bind(Label.TextProperty, static (OtherViewModel viewModel) => viewModel.Title);

		// Act & Assert
		Assert.Throws<InvalidOperationException>(() => label.BindingContext = "Header");
	}

	[Test]
	public void ContainerBindingContextBoundAfterAttach_ChildSeesPageViewModelFirst_Throws()
	{
		// Arrange
		var label = new Label().Bind(Label.TextProperty, static (OtherViewModel viewModel) => viewModel.Title);
		var container = new ContentView { Content = label };
		var page = new ContentPage { BindingContext = new ParentViewModel { Child = new OtherViewModel() } };

		// Act & Assert
		Assert.Throws<InvalidOperationException>(() => page.Content = container);
	}

	[TestCaseSource(nameof(ContentHosts))]
	public void ContentAndViewModelSwapped_NewViewHasOwnBindingContext_ShowsNewViewModel(Func<VisualElement> createHost, Action<VisualElement, View?> setContent)
	{
		// Arrange
		var newLabel = CreateLabelForOtherViewModel();
		var host = createHost();
		host.BindingContext = new ParentViewModel();
		setContent(host, CreateLabelForParentViewModel());

		// Act
		newLabel.BindingContext = new OtherViewModel { Title = "new" };
		setContent(host, newLabel);

		// Assert
		Assert.That(newLabel.Text, Is.EqualTo("new"));
	}

	[TestCaseSource(nameof(ContentHosts))]
	public void ContentAndViewModelSwapped_OldContentRemovedFirst_ShowsNewViewModel(Func<VisualElement> createHost, Action<VisualElement, View?> setContent)
	{
		// Arrange
		var newLabel = CreateLabelForOtherViewModel();
		var host = createHost();
		host.BindingContext = new ParentViewModel();
		setContent(host, CreateLabelForParentViewModel());

		// Act
		setContent(host, null);
		host.BindingContext = new OtherViewModel { Title = "new" };
		setContent(host, newLabel);

		// Assert
		Assert.That(newLabel.Text, Is.EqualTo("new"));
	}

	[TestCaseSource(nameof(ContentHosts))]
	public void ContentAndViewModelSwapped_BindingContextSetToNullFirst_ShowsNewViewModel(Func<VisualElement> createHost, Action<VisualElement, View?> setContent)
	{
		// Arrange
		var newLabel = CreateLabelForOtherViewModel();
		var host = createHost();
		host.BindingContext = new ParentViewModel();
		setContent(host, CreateLabelForParentViewModel());

		// Act
		host.BindingContext = null;
		setContent(host, newLabel);
		host.BindingContext = new OtherViewModel { Title = "new" };

		// Assert
		Assert.That(newLabel.Text, Is.EqualTo("new"));
	}

	[Test]
	public void ContentAndViewModelSwapped_ViewModelChangedFirst_ThrowsFromOldContent()
	{
		// Arrange
		var host = new ContentView { BindingContext = new ParentViewModel(), Content = CreateLabelForParentViewModel() };

		// Act & Assert
		var exception = Assert.Throws<InvalidOperationException>(() => host.BindingContext = new OtherViewModel());
		Assert.That(exception?.Message, Does.Contain($"for a BindingContext of type {typeof(ParentViewModel)}").And.Contain("set that view's own BindingContext, not its parent's"));
	}

	[Test]
	public void WrongBindingContext_ViewModelGetter_AdvisesAncestorBindingContext()
	{
		// Arrange
		var label = new Label().Bind(Label.TextProperty, static (ParentViewModel vm) => vm.Name);

		// Act
		var exception = Assert.Throws<InvalidOperationException>(() => label.BindingContext = new OtherViewModel());

		// Assert
		Assert.That(exception?.Message, Does.Contain($"Relative.AncestorBindingContext<{nameof(ParentViewModel)}>()"));
	}

	[Test]
	public void WrongBindingContext_ViewGetter_AdvisesAncestor()
	{
		// Arrange
		var label = new Label().Bind(Label.TextProperty, static (ContentPage page) => page.Title);

		// Act
		var exception = Assert.Throws<InvalidOperationException>(() => label.BindingContext = new OtherViewModel());

		// Assert
		Assert.That(exception?.Message, Does.Contain("Relative.Ancestor<ContentPage>()"));
	}

	// The binding was meant to read the control itself; Relative.Ancestor would find no Entry around it and show nothing without an error
	[Test]
	public void WrongBindingContext_GetterOfTheControlsOwnType_AdvisesSelf()
	{
		// Arrange
		var entry = new Entry().Bind(Entry.PlaceholderProperty, static (Entry entry) => entry.AutomationId);

		// Act
		var exception = Assert.Throws<InvalidOperationException>(() => entry.BindingContext = new OtherViewModel());

		// Assert
		Assert.That(exception?.Message, Does.Contain("Relative.Self").And.Not.Contain("Relative.Ancestor"));
	}

	[Test]
	[SetCulture("tr-TR")]
	[SetUICulture("tr-TR")]
	public void WrongBindingContext_GenericViewModelGetter_AdvisesTheTypeAsWrittenInCSharp()
	{
		// Arrange
		var label = new Label().Bind(Label.TextProperty, static (List<List<int>> numbers) => numbers.Count);

		// Act
		var exception = Assert.Throws<InvalidOperationException>(() => label.BindingContext = new OtherViewModel());

		// Assert
		Assert.That(exception?.Message, Does.Contain("Relative.AncestorBindingContext<List<List<Int32>>>()"));
	}

	[Test]
	public void ContentAndViewModelSwapped_ContentChangedFirst_ThrowsFromNewContent()
	{
		// Arrange
		var host = new ContentView { BindingContext = new ParentViewModel(), Content = CreateLabelForParentViewModel() };

		// Act & Assert
		var exception = Assert.Throws<InvalidOperationException>(() => host.Content = CreateLabelForOtherViewModel());
		Assert.That(exception?.Message, Does.Contain($"for a BindingContext of type {typeof(OtherViewModel)}").And.Contain("set that view's own BindingContext, not its parent's"));
	}

	[TestCase(true)]
	[TestCase(false)]
	public void EmptyHostInPageWithOtherViewModel_FirstContentAdded_ShowsItsViewModel(bool hasContentItsOwnBindingContext)
	{
		// Arrange
		var label = CreateLabelForOtherViewModel();
		var viewModel = new OtherViewModel { Title = "first" };
		var host = new ContentView();
		_ = new ContentPage { BindingContext = new ParentViewModel(), Content = host };
		View viewModelOwner = hasContentItsOwnBindingContext ? label : host;

		// Act
		viewModelOwner.BindingContext = viewModel;
		host.Content = label;

		// Assert
		Assert.That(label.Text, Is.EqualTo("first"));
	}

	[Test]
	public void ContentCreatedInOnBindingContextChanged_ReplacedBeforeBaseCall_ShowsNewViewModel()
	{
		// Arrange
		var host = new ContentFromViewModelView { BindingContext = new ParentViewModel { Name = "old" } };

		// Act
		host.BindingContext = new OtherViewModel { Title = "new" };

		// Assert
		Assert.That((host.Content as Label)?.Text, Is.EqualTo("new"));
	}

	static IEnumerable<TestCaseData> ContentHosts()
	{
		yield return CreateContentHost<ContentView>(static (host, content) => host.Content = content);
		yield return CreateContentHost<ContentPage>(static (host, content) => host.Content = content);
		yield return CreateContentHost<Border>(static (host, content) => host.Content = content);
		yield return CreateContentHost<ScrollView>(static (host, content) => host.Content = content);

		static TestCaseData CreateContentHost<THost>(Action<THost, View?> setContent) where THost : VisualElement, new()
			=> new TestCaseData(new Func<VisualElement>(static () => new THost()), new Action<VisualElement, View?>((host, content) => setContent((THost)host, content))).SetArgDisplayNames(typeof(THost).Name);
	}

	static Label CreateLabelForParentViewModel() => new Label().Bind(Label.TextProperty, static (ParentViewModel viewModel) => viewModel.Name);

	static Label CreateLabelForOtherViewModel() => new Label().Bind(Label.TextProperty, static (OtherViewModel viewModel) => viewModel.Title);

	class ContentFromViewModelView : ContentView
	{
		protected override void OnBindingContextChanged()
		{
			// The base call passes the new view model to the content, so the old content has to be gone by then.
			Content = BindingContext is ParentViewModel ? CreateLabelForParentViewModel() : CreateLabelForOtherViewModel();

			base.OnBindingContextChanged();
		}
	}

	interface INamed
	{
		string? Name { get; }
	}

	class ParentViewModel : INamed
	{
		public string? Name { get; set; }

		public GridLength RowHeight { get; set; } = new(10);

		public Color Accent { get; set; } = Colors.Red;

		public int Span { get; set; } = 3;

		public OtherViewModel? Child { get; set; }

		public System.Windows.Input.ICommand Command { get; } = new Command(static () => { });
	}

	class ChildViewModel : ParentViewModel;

	class OtherViewModel
	{
		public string? Title { get; set; }
	}
}